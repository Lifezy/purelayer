using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PureLayer {
    static class Platform {
        const uint FILE_ATTRIBUTE_REPARSE_POINT=0x400;
        const uint IO_REPARSE_TAG_MOUNT_POINT=0xA0000003;
        const uint IO_REPARSE_TAG_SYMLINK=0xA000000C;
        const uint IO_REPARSE_TAG_LX_SYMLINK=0xA000001D;

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct WIN32_FIND_DATA {
            public uint dwFileAttributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME ftCreationTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME ftLastAccessTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME ftLastWriteTime;
            public uint nFileSizeHigh;
            public uint nFileSizeLow;
            public uint dwReserved0;
            public uint dwReserved1;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]
            public string cFileName;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=14)]
            public string cAlternateFileName;
        }

        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr FindFirstFileW(string lpFileName,out WIN32_FIND_DATA lpFindFileData);

        [DllImport("kernel32.dll")]
        [return:MarshalAs(UnmanagedType.Bool)]
        static extern bool FindClose(IntPtr hFindFile);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int attrValue,int attrSize);

        static readonly IntPtr INVALID_HANDLE_VALUE=new IntPtr(-1);

        public static bool IsSystemDarkMode() {
            try {
                using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) {
                    if(key==null) return false;
                    object val=key.GetValue("AppsUseLightTheme");
                    if(val is int) return ((int)val)==0;
                }
            } catch {}
            return false;
        }

        public static void ApplyWindowTheme(IntPtr hwnd,bool dark) {
            if(hwnd==IntPtr.Zero) return;
            try {
                int useDark=dark?1:0;
                int hr=DwmSetWindowAttribute(hwnd,20,ref useDark,sizeof(int));
                if(hr!=0) DwmSetWindowAttribute(hwnd,19,ref useDark,sizeof(int));
                int corner=2;
                DwmSetWindowAttribute(hwnd,33,ref corner,sizeof(int));
            } catch {}
        }

        public static void EnableLongPaths() {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);
            AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
        }

        internal static bool IsLinkTag(uint tag) {
            return tag==IO_REPARSE_TAG_MOUNT_POINT
                || tag==IO_REPARSE_TAG_SYMLINK
                || tag==IO_REPARSE_TAG_LX_SYMLINK;
        }

        static string ExtendedPath(string fullPath) {
            if(fullPath.StartsWith(@"\\?\",StringComparison.Ordinal)) return fullPath;
            if(fullPath.StartsWith(@"\\",StringComparison.Ordinal)) return @"\\?\UNC\"+fullPath.Substring(2);
            return @"\\?\"+fullPath;
        }

        public static bool IsLink(string fullPath) {
            WIN32_FIND_DATA data;
            IntPtr handle=FindFirstFileW(ExtendedPath(fullPath),out data);
            if(handle==INVALID_HANDLE_VALUE) return true;
            try {
                if((data.dwFileAttributes & FILE_ATTRIBUTE_REPARSE_POINT)==0) return false;
                return IsLinkTag(data.dwReserved0);
            } finally {
                FindClose(handle);
            }
        }
    }
}
