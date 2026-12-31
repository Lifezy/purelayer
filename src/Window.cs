using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly:AssemblyTitle(PureLayer.Product.Name)]
[assembly:AssemblyProduct(PureLayer.Product.Name)]
[assembly:AssemblyDescription("Lightweight XMP cleaner for PSD and PSB files.")]
[assembly:AssemblyCompany(PureLayer.Product.Author)]
[assembly:AssemblyCopyright("Copyright (c) "+PureLayer.Product.Author)]
[assembly:AssemblyVersion(PureLayer.Product.Version+".0")]
[assembly:AssemblyFileVersion(PureLayer.Product.Version+".0")]
[assembly:AssemblyInformationalVersion(PureLayer.Product.Version)]
namespace PureLayer {
    static class Product {
        internal const string Name="PureLayer";
        internal const string Version="0.5.0";
        internal const string Author="PaceSpace";
        internal const string LicenseLabel="GPL-3.0";
        internal const string RepoUrl="https://github.com/Lifezy/purelayer";
        internal const string IssuesUrl=RepoUrl+"/issues";
        internal const string Subtitle="轻量级 PSD / PSB 元数据瘦身工具";
        internal const string ShortSub="PSD / PSB 元数据瘦身";
        internal const string Caption=Name+" v"+Version;
    }
    static class App {
        [STAThread] public static void Main(string[] paths) {
            Platform.EnableLongPaths();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new Window()) {
                if(paths.Length>0) form.Shown+=(s,e)=>form.AddFiles(paths);
                Application.Run(form);
            }
        }
    }

    sealed class Window : Form {
        const int WM_DPICHANGED=0x02E0;
        const string DefaultInfo="双击定位文件  ·  空格切换勾选  ·  Ctrl+F 搜索  ·  F5 重扫  ·  Delete 移除  ·  右键更多操作";

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left,Top,Right,Bottom; }
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);

        bool dark;
        Palette theme;
        float dpi=1f;
        List<Font> fonts=new List<Font>();
        Font badgeFont, smallFont, kindFont, numFont, numBoldFont, secTitleFont;
        Grid grid;
        readonly SlimScroll vScroll=new SlimScroll();
        readonly EdgeDropZone drop=new EdgeDropZone();
        readonly TelemetryCard telemetry=new TelemetryCard();
        readonly SaveModeCard save=new SaveModeCard();
        readonly ScopeCard scope=new ScopeCard();
        readonly AuthorFooter authorFooter=new AuthorFooter();
        readonly PivotSearchBar pivots=new PivotSearchBar();
        readonly InfoBarStrip infoBar=new InfoBarStrip();
        readonly ToolTip tips=new ToolTip {AutoPopDelay=15000};
        readonly System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer {Interval=80};
        readonly FluentButton add,folder,rescan,clear,themeBtn,openDir,go;
        readonly Label brand,subtitle;
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly ContextMenuStrip repoMenu=new ContextMenuStrip();
        readonly ToolStripMenuItem miReveal,miOpenDir,miCopyPath,miToggle,miRescan,miRemove;
        readonly HashSet<string> seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool busy,processing,dragHot,showParentDir,inSync;
        int hoverRow=-1;
        CancellationTokenSource cancel;
        volatile int percent;
        string action="";
        string lastWarning;
        string summaryText="等待添加文件";
        string statusText="支持拖拽或快捷键导入";

        internal string SummaryText { get { return summaryText; } }
        internal string StatusText { get { return statusText; } }

        int U(int n) { return (int)Math.Round(n*dpi); }
        void Place(Control c,int x,int y,int w,int h) { c.SetBounds(U(x),U(y),U(w),U(h)); }
        Font Track(List<Font> list,Font f) { list.Add(f); return f; }

        float ReadDpi() {
            try {
                uint v=GetDpiForWindow(Handle);
                if(v>0) return v/96f;
            } catch(EntryPointNotFoundException) {}
            using(var g=CreateGraphics()) return g.DpiX/96f;
        }

        Label MakeLabel(string text) {
            var label=new Label {
                AutoSize=false,Text=text,TextAlign=ContentAlignment.MiddleLeft,
                AutoEllipsis=true,UseMnemonic=false
            };
            Controls.Add(label);
            return label;
        }

        FluentButton MakeBtn(string text,Glyph icon,ButtonKind kind) {
            var b=new FluentButton { Text=text, Icon=icon, Kind=kind };
            Controls.Add(b);
            return b;
        }

        public Window() {
            AutoScaleMode=AutoScaleMode.None;
            KeyPreview=true;
            Text=Product.Caption+"  ·  "+Product.Subtitle;
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition=FormStartPosition.CenterScreen;
            DoubleBuffered=true;
            SetStyle(ControlStyles.ResizeRedraw,true);

            dark=Platform.IsSystemDarkMode();
            theme=dark?Palette.DarkTheme:Palette.LightTheme;

            brand=MakeLabel(Product.Name);
            subtitle=MakeLabel(Product.ShortSub);

            add=MakeBtn("添加文件",Glyph.Plus,ButtonKind.Primary);
            folder=MakeBtn("文件夹",Glyph.Folder,ButtonKind.Toolbar);
            rescan=MakeBtn("重扫",Glyph.Refresh,ButtonKind.Toolbar);
            clear=MakeBtn("清空",Glyph.Trash,ButtonKind.Toolbar);
            themeBtn=MakeBtn("",dark?Glyph.Sun:Glyph.Moon,ButtonKind.Toolbar);

            add.Click+=(s,e)=>Browse();
            folder.Click+=(s,e)=>ChooseFolder();
            rescan.Click+=(s,e)=>Rescan(false);
            clear.Click+=(s,e)=>ClearAll();
            themeBtn.Click+=(s,e)=>ApplyTheme(!dark);
            tips.SetToolTip(add,"添加 PSD / PSB 文件 (Ctrl+O)");
            tips.SetToolTip(folder,"添加并递归扫描文件夹 (Ctrl+Shift+O)");
            tips.SetToolTip(rescan,"重新扫描当前列表 (F5 / Ctrl+R)");
            tips.SetToolTip(clear,"清空列表（不删除磁盘文件）");
            tips.SetToolTip(themeBtn,"切换深色 / 浅色主题 (Ctrl+T)");

            // Left sidebar cards
            Controls.Add(telemetry);
            save.SelectedIndexChanged+=(s,e)=>{
                lastWarning=null;
                RefreshState();
            };
            Controls.Add(save);
            scope.HistoryChanged+=(s,e)=>{ if(grid!=null) UpdatePlans(); };
            scope.CheckChanged+=(s,e)=>RefreshState();
            Controls.Add(scope);
            tips.SetToolTip(scope,"控制是否同步删除 xmpMM:History 以及写入后校验级别");

            authorFooter.AuthorText=Product.Author;
            authorFooter.TagText=Product.LicenseLabel;
            authorFooter.LinkClicked+=idx=>OpenExternalUrl(idx==1?Product.IssuesUrl:Product.RepoUrl);
            authorFooter.HoveredLinkChanged+=idx=>{
                if(idx==1) tips.SetToolTip(authorFooter,"提交问题与建议  ·  "+Product.IssuesUrl);
                else tips.SetToolTip(authorFooter,"访问 GitHub 开源仓库  ·  "+Product.RepoUrl);
            };
            tips.SetToolTip(authorFooter,"访问 GitHub 开源仓库  ·  "+Product.RepoUrl);
            var rmOpen=new ToolStripMenuItem("打开 GitHub 仓库");
            rmOpen.Click+=(s,e)=>OpenExternalUrl(Product.RepoUrl);
            var rmIssues=new ToolStripMenuItem("提交问题反馈 (Issues)");
            rmIssues.Click+=(s,e)=>OpenExternalUrl(Product.IssuesUrl);
            var rmCopy=new ToolStripMenuItem("复制仓库地址");
            rmCopy.Click+=(s,e)=>{
                try {
                    Clipboard.SetText(Product.RepoUrl);
                    if(infoBar.Visible) {
                        infoBar.Kind=0;
                        infoBar.Message="已复制仓库地址: "+Product.RepoUrl;
                        infoBar.Invalidate();
                    }
                } catch(Exception ex) { lastWarning=ex.Message; UpdateInfoBar(); }
            };
            repoMenu.ShowImageMargin=false;
            repoMenu.Items.AddRange(new ToolStripItem[]{ rmOpen, rmIssues, new ToolStripSeparator(), rmCopy });
            authorFooter.ContextMenuStrip=repoMenu;
            Controls.Add(authorFooter);

            openDir=MakeBtn("打开「瘦身副本」目录",Glyph.OpenFolder,ButtonKind.Subtle);
            openDir.Visible=false;
            openDir.Click+=(s,e)=>OpenOutputFolder();
            tips.SetToolTip(openDir,"打开最近一次输出文件夹");

            go=MakeBtn("开始清理",Glyph.Play,ButtonKind.Primary);
            go.Click+=(s,e)=>{
                if(busy) {
                    if(cancel!=null) cancel.Cancel();
                    go.Enabled=false;
                    go.Text="正在取消";
                } else Clean();
            };

            // Right workspace island controls
            drop.BrowseFiles+=(s,e)=>Browse();
            drop.BrowseFolder+=(s,e)=>ChooseFolder();
            Controls.Add(drop);

            pivots.Visible=false;
            pivots.FilterChanged+=(s,e)=>ApplyFilter();
            pivots.QueryChanged+=(s,e)=>ApplyFilter();
            Controls.Add(pivots);

            vScroll.Visible=false;
            vScroll.ScrollRequested+=visIdx=>{
                if(grid==null || grid.RowCount==0) return;
                int rawIdx=GetRawIndexFromVisible(visIdx);
                if(rawIdx>=0 && grid.FirstDisplayedScrollingRowIndex!=rawIdx) {
                    grid.FirstDisplayedScrollingRowIndex=rawIdx;
                    SyncScroll();
                }
            };
            Controls.Add(vScroll);

            infoBar.Visible=false;
            infoBar.Message=DefaultInfo;
            Controls.Add(infoBar);

            // Context menu
            miReveal=new ToolStripMenuItem("在资源管理器中定位");
            miReveal.Click+=(s,e)=>RevealCurrent();
            miOpenDir=new ToolStripMenuItem("打开输出文件夹");
            miOpenDir.Click+=(s,e)=>OpenOutputFolder();
            miCopyPath=new ToolStripMenuItem("复制完整路径");
            miCopyPath.Click+=(s,e)=>CopySelectedPaths();
            miToggle=new ToolStripMenuItem("切换勾选状态");
            miToggle.Click+=(s,e)=>ToggleSelectedChecks();
            miRescan=new ToolStripMenuItem("重新扫描选中项");
            miRescan.Click+=(s,e)=>Rescan(true);
            miRemove=new ToolStripMenuItem("从列表移除");
            miRemove.Click+=(s,e)=>RemoveSelected();
            menu.ShowImageMargin=false;
            menu.Items.AddRange(new ToolStripItem[]{
                miReveal,miOpenDir,miCopyPath,
                new ToolStripSeparator(),
                miToggle,miRescan,
                new ToolStripSeparator(),
                miRemove
            });
            menu.Opening+=(s,e)=>{
                var cur=CurrentItem();
                bool hasRow=cur!=null;
                miReveal.Enabled=hasRow && File.Exists(cur.Output??cur.Path);
                miOpenDir.Enabled=LastOutputDir()!=null || (hasRow && Directory.Exists(Path.GetDirectoryName(cur.Output??cur.Path)));
                miCopyPath.Enabled=hasRow;
                miToggle.Enabled=!busy && hasRow && grid!=null && grid.SelectedRows.Cast<DataGridViewRow>().Any(r=>!r.Cells[0].ReadOnly);
                miRescan.Enabled=!busy && hasRow;
                miRemove.Enabled=!busy && hasRow;
            };

            AllowDrop=true;
            DragEnter+=OnAnyDragEnter;
            DragLeave+=OnAnyDragLeave;
            DragDrop+=OnAnyDragDrop;
            drop.AllowDrop=true;
            drop.DragEnter+=OnAnyDragEnter;
            drop.DragLeave+=OnAnyDragLeave;
            drop.DragDrop+=OnAnyDragDrop;

            KeyDown+=OnWindowKeyDown;
            FormClosing+=(s,e)=>{ if(busy) { if(cancel!=null) cancel.Cancel(); e.Cancel=true; action="正在安全取消，完成后可关闭窗口"; } };
            FormClosed+=(s,e)=>{
                tips.Dispose();
                clock.Dispose();
                menu.Dispose();
                repoMenu.Dispose();
                if(Icon!=null) { Icon.Dispose(); Icon=null; }
                foreach(var f in fonts) f.Dispose();
                fonts.Clear();
            };
            clock.Tick+=(s,e)=>{
                telemetry.Headline=processing?(percent+"%"):(percent>0?percent+"%":"扫描中");
                telemetry.BadgeText=processing?"清理中":"扫描中";
                telemetry.BadgeKind=1;
                telemetry.Caption=action;
                telemetry.ProgressPercent=percent;
                telemetry.Invalidate();
            };
            Resize+=(s,e)=>Arrange();

            ApplyScale(ReadDpi());
            ApplyTheme(dark);
            ClientSize=new Size(U(1020),U(640));
            Arrange();
            RefreshState();
            UpdateInfoBar();
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            Platform.ApplyWindowTheme(Handle,dark);
        }

        void ClearAll() {
            if(busy || grid==null) return;
            seen.Clear();
            hoverRow=-1;
            lastWarning=null;
            grid.Rows.Clear();
            pivots.FilterIndex=0;
            pivots.ClearSearch();
            showParentDir=false;
            RefreshState();
            UpdateInfoBar();
        }

        void OnAnyDragEnter(object sender,DragEventArgs e) {
            if(!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) {
                e.Effect=DragDropEffects.Copy;
                dragHot=true;
                drop.Hot=true;
                drop.Invalidate();
                UpdateInfoBar();
                InvalidateIslandBorder();
            } else {
                e.Effect=DragDropEffects.None;
            }
        }
        void OnAnyDragLeave(object sender,EventArgs e) {
            dragHot=false;
            drop.Hot=false;
            drop.Invalidate();
            UpdateInfoBar();
            InvalidateIslandBorder();
        }
        void OnAnyDragDrop(object sender,DragEventArgs e) {
            dragHot=false;
            drop.Hot=false;
            drop.Invalidate();
            InvalidateIslandBorder();
            if(!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) {
                AddFiles((string[])e.Data.GetData(DataFormats.FileDrop));
            }
        }

        void OnWindowKeyDown(object sender,KeyEventArgs e) {
            if(e.KeyCode==Keys.Escape && busy) {
                e.SuppressKeyPress=true;
                if(cancel!=null) cancel.Cancel();
                go.Enabled=false;
                go.Text="正在取消";
                return;
            }
            if(e.Control && e.KeyCode==Keys.T) {
                e.SuppressKeyPress=true;
                ApplyTheme(!dark);
                return;
            }
            if(e.Control && e.KeyCode==Keys.F && grid!=null && grid.Rows.Count>0) {
                e.SuppressKeyPress=true;
                pivots.FocusSearch();
                return;
            }
            if(busy) return;
            if(e.Control && e.Shift && e.KeyCode==Keys.O) {
                e.SuppressKeyPress=true;
                ChooseFolder();
            } else if(e.Control && e.KeyCode==Keys.O) {
                e.SuppressKeyPress=true;
                Browse();
            } else if(e.KeyCode==Keys.F5 || (e.Control && e.KeyCode==Keys.R)) {
                e.SuppressKeyPress=true;
                Rescan(false);
            } else if(e.Control && e.KeyCode==Keys.Enter) {
                e.SuppressKeyPress=true;
                if(go.Enabled) Clean();
            } else if(e.Control && e.KeyCode==Keys.C && grid!=null && grid.Focused && grid.SelectedRows.Count>0) {
                e.SuppressKeyPress=true;
                CopySelectedPaths();
            }
        }

        protected override void WndProc(ref Message m) {
            if(m.Msg==WM_DPICHANGED) {
                int newDpi=(int)(m.WParam.ToInt64() & 0xFFFF);
                if(newDpi>0) {
                    var rect=(RECT)Marshal.PtrToStructure(m.LParam,typeof(RECT));
                    ApplyScale(newDpi/96f);
                    SetBounds(rect.Left,rect.Top,rect.Right-rect.Left,rect.Bottom-rect.Top);
                    return;
                }
            }
            base.WndProc(ref m);
        }

        void FitColumns() {
            if(grid==null || grid.Columns.Count!=6) return;
            bool narrow=grid.Width<U(590);
            grid.Columns[0].Width=U(44);
            grid.Columns[2].Width=U(narrow?76:86);
            grid.Columns[3].Width=U(narrow?78:90);
            grid.Columns[4].Width=U(narrow?68:116);
            grid.Columns[5].Width=U(narrow?138:158);
            grid.Invalidate();
        }

        void ScaleGrid(List<Font> list) {
            if(grid==null) return;
            grid.ColumnHeadersHeight=U(36);
            grid.RowTemplate.Height=U(42);
            foreach(DataGridViewRow row in grid.Rows) row.Height=U(42);
            grid.ColumnHeadersDefaultCellStyle.Font=Track(list,Art.Font(11.5f*dpi,true));
            vScroll.HeaderHeight=U(36);
            FitColumns();
        }

        internal void ApplyScale(float s) {
            if(s<=0f) s=1f;
            dpi=s;
            var next=new List<Font>();
            var baseFont=Track(next,Art.Font(12.5f*dpi));
            var btnFont=Track(next,Art.Font(12f*dpi));
            var subSmallFont=Track(next,Art.Font(11f*dpi));
            secTitleFont=Track(next,Art.Font(11.5f*dpi,false));
            Font=baseFont;
            brand.Font=Track(next,Art.UiFont(16.5f*dpi,true));
            subtitle.Font=Track(next,Art.Font(12f*dpi));
            badgeFont=Track(next,Art.UiFont(10.5f*dpi,true));
            smallFont=Track(next,Art.Font(11.5f*dpi));
            kindFont=Track(next,Art.UiFont(10f*dpi,true));
            numFont=Track(next,Art.UiFont(12.5f*dpi,false));
            numBoldFont=Track(next,Art.UiFont(12.5f*dpi,true));

            add.Font=folder.Font=rescan.Font=clear.Font=themeBtn.Font=openDir.Font=btnFont;
            go.Font=Track(next,Art.Font(13f*dpi,true));

            telemetry.Font=baseFont;
            telemetry.ValueFont=Track(next,Art.UiFont(24f*dpi,true));
            telemetry.CaptionFont=smallFont;
            telemetry.BadgeFont=badgeFont;

            save.Font=baseFont;
            save.TagFont=Track(next,Art.Font(10.5f*dpi));

            scope.Font=baseFont;
            scope.SubFont=subSmallFont;
            scope.SegFont=btnFont;

            authorFooter.Font=subSmallFont;
            authorFooter.MetaFont=Track(next,Art.UiFont(11f*dpi,false));
            authorFooter.NameFont=Track(next,Art.UiFont(11.5f*dpi,true));
            authorFooter.LinkFont=smallFont;
            authorFooter.Zoom=dpi;

            pivots.ApplyThemeAndScale(theme,dpi,baseFont,badgeFont);
            infoBar.Font=smallFont;

            add.Zoom=folder.Zoom=rescan.Zoom=clear.Zoom=themeBtn.Zoom=openDir.Zoom=go.Zoom=dpi;
            telemetry.Zoom=save.Zoom=scope.Zoom=drop.Zoom=infoBar.Zoom=vScroll.Zoom=dpi;

            menu.Font=baseFont;
            repoMenu.Font=baseFont;
            MinimumSize=new Size(U(860),U(590));
            ScaleGrid(next);

            var old=fonts;
            fonts=next;
            foreach(var f in old) f.Dispose();
            Arrange();
        }

        internal void ApplyTheme(bool useDark) {
            dark=useDark;
            theme=dark?Palette.DarkTheme:Palette.LightTheme;
            if(IsHandleCreated) Platform.ApplyWindowTheme(Handle,dark);

            BackColor=theme.ShellBg;
            ForeColor=theme.TextPrimary;

            brand.BackColor=subtitle.BackColor=theme.ShellBg;
            brand.ForeColor=theme.TextPrimary;
            subtitle.ForeColor=theme.TextSecondary;

            add.Theme=folder.Theme=rescan.Theme=clear.Theme=themeBtn.Theme=openDir.Theme=go.Theme=theme;
            telemetry.Theme=save.Theme=scope.Theme=authorFooter.Theme=drop.Theme=infoBar.Theme=vScroll.Theme=theme;
            pivots.ApplyThemeAndScale(theme,dpi,Font,kindFont??Font);
            themeBtn.Icon=dark?Glyph.Sun:Glyph.Moon;

            if(grid!=null) {
                grid.BackgroundColor=theme.CardBg;
                grid.GridColor=theme.Divider;
                grid.EmptyTextColor=theme.TextTertiary;
                grid.DefaultCellStyle.BackColor=theme.CardBg;
                grid.DefaultCellStyle.ForeColor=theme.TextPrimary;
                grid.DefaultCellStyle.SelectionBackColor=theme.RowSelected;
                grid.DefaultCellStyle.SelectionForeColor=theme.TextPrimary;
                grid.ColumnHeadersDefaultCellStyle.BackColor=theme.CardBg;
                grid.ColumnHeadersDefaultCellStyle.ForeColor=theme.TextSecondary;
                grid.Invalidate();
            }
            vScroll.Invalidate();
            drop.Invalidate();
            telemetry.Invalidate();
            save.Invalidate();
            scope.Invalidate();
            authorFooter.Invalidate();
            infoBar.Invalidate();

            var renderer=new ThemedMenuRenderer(theme);
            menu.Renderer=renderer;
            menu.BackColor=theme.CardBg;
            foreach(ToolStripItem it in menu.Items) it.ForeColor=theme.TextPrimary;
            repoMenu.Renderer=renderer;
            repoMenu.BackColor=theme.CardBg;
            foreach(ToolStripItem it in repoMenu.Items) it.ForeColor=theme.TextPrimary;

            UpdateInfoBar();
            RefreshState();
            Invalidate(true);
        }

        void ApplyCornerClip(Control c,bool tl,bool tr,bool br,bool bl,float radiusPx) {
            if(c==null || c.Width<=0 || c.Height<=0) return;
            float w=c.Width, h=c.Height;
            float d=Math.Min(radiusPx*2f,Math.Min(w,h));
            var path=new GraphicsPath();
            if(tl) path.AddArc(0,0,d,d,180,90); else path.AddLine(0,0,0,0);
            if(tr) path.AddArc(w-d,0,d,d,270,90); else path.AddLine(w,0,w,0);
            if(br) path.AddArc(w-d,h-d,d,d,0,90); else path.AddLine(w,h,w,h);
            if(bl) path.AddArc(0,h-d,d,d,90,90); else path.AddLine(0,h,0,h);
            path.CloseFigure();
            var old=c.Region;
            c.Region=new Region(path);
            path.Dispose();
            if(old!=null) old.Dispose();
        }

        int GetVisibleRowIndex(int rawIndex) {
            if(grid==null || rawIndex<0 || rawIndex>=grid.Rows.Count) return 0;
            int idx=0;
            for(int i=0;i<rawIndex;i++) if(grid.Rows[i].Visible) idx++;
            return idx;
        }

        int GetRawIndexFromVisible(int visIndex) {
            if(grid==null || grid.Rows.Count==0) return -1;
            int cur=0, last=-1;
            for(int i=0;i<grid.Rows.Count;i++) {
                if(!grid.Rows[i].Visible) continue;
                last=i;
                if(cur==visIndex) return i;
                cur++;
            }
            return last;
        }

        internal void SyncScroll() {
            if(inSync) return;
            inSync=true;
            try {
                bool hasRows=grid!=null && grid.Rows.Count>0;
                int total=hasRows?grid.Rows.GetRowCount(DataGridViewElementStates.Visible):0;
                int vis=hasRows?Math.Max(1,grid.DisplayedRowCount(false)):0;
                bool need=hasRows && total>vis;
                int firstRaw=hasRows?grid.FirstDisplayedScrollingRowIndex:0;
                int firstVis=hasRows?GetVisibleRowIndex(firstRaw):0;
                if(firstVis<0) firstVis=0;
                vScroll.TotalRows=total;
                vScroll.VisibleRows=vis;
                vScroll.FirstRow=firstVis;
                if(vScroll.Visible!=need) {
                    vScroll.Visible=need;
                    if(grid!=null) {
                        int w=(int)Math.Round(ClientSize.Width/dpi);
                        int h=(int)Math.Round(ClientSize.Height/dpi);
                        int gw=(w-298)-(need?10:0);
                        Place(grid,281,95,gw,h-146);
                        Place(vScroll,281+gw,95,10,h-146);
                        FitColumns();
                    }
                }
                vScroll.Invalidate();
            } finally {
                inSync=false;
            }
        }

        void Arrange() {
            if(WindowState==FormWindowState.Minimized || brand.Font==null) return;
            int w=(int)Math.Round(ClientSize.Width/dpi);
            int h=(int)Math.Round(ClientSize.Height/dpi);
            SuspendLayout();

            bool empty=grid==null || grid.Rows.Count==0;

            // Header (52px, outer margin 16px left / 16px right)
            int bw=TextRenderer.MeasureText(Product.Name,brand.Font).Width+U(4);
            brand.SetBounds(U(48),U(12),bw,U(28));
            int vx=brand.Right+U(8);
            string vText="v"+Product.Version;
            Size vs=TextRenderer.MeasureText(vText,badgeFont??brand.Font,new Size(120,30),TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);
            int subX=vx+vs.Width+U(12)+U(24);
            subtitle.SetBounds(subX,U(13),Math.Max(40,U(w-(empty?296:420))-subX),U(26));

            Place(themeBtn,w-50,10,34,32);
            if(empty) {
                rescan.Visible=false;
                clear.Visible=false;
                Place(folder,w-174,10,108,32);
                Place(add,w-284,10,104,32);
            } else {
                rescan.Visible=true;
                clear.Visible=true;
                Place(clear,w-132,10,66,32);
                Place(rescan,w-200,10,66,32);
                Place(folder,w-302,10,84,32);
                Place(add,w-406,10,98,32);
            }

            // Left sidebar (x=16, width=252, external section headers above cards)
            Place(telemetry,16,72,252,78);
            Place(save,16,182,252,106);
            Place(scope,16,320,252,118);
            int btnTop=openDir.Visible?(h-92):(h-54);
            int footerGap=btnTop-438;
            if(footerGap>=58) {
                authorFooter.Compact=false;
                authorFooter.Visible=true;
                Place(authorFooter,13,btnTop-56,258,48);
            } else if(footerGap>=30) {
                authorFooter.Compact=true;
                authorFooter.Visible=true;
                Place(authorFooter,13,btnTop-28,258,22);
            } else {
                authorFooter.Visible=false;
            }
            Place(openDir,16,h-92,252,32);
            Place(go,16,h-54,252,38);

            // Right workspace island (280, 52, w-296, h-68)
            int ix=281, iy=53, iw=w-298, ih=h-70;
            Place(drop,ix,iy,iw,ih);
            ApplyCornerClip(drop,true,true,true,true,9f*dpi);

            Place(pivots,ix,iy,iw,42);
            ApplyCornerClip(pivots,true,true,false,false,9f*dpi);

            Place(infoBar,ix,h-51,iw,34);
            ApplyCornerClip(infoBar,false,false,true,true,9f*dpi);

            if(grid!=null) {
                int vis=empty?0:Math.Max(1,grid.DisplayedRowCount(false));
                int visCount=empty?0:grid.Rows.GetRowCount(DataGridViewElementStates.Visible);
                bool need=!empty && visCount>vis;
                int gw=iw-(need?10:0);
                Place(grid,ix,95,gw,h-146);
                Place(vScroll,ix+gw,95,10,h-146);
                vScroll.Visible=need;
                vScroll.HeaderHeight=U(36);
                FitColumns();
            } else {
                vScroll.Visible=false;
            }

            ResumeLayout();
            Invalidate();
        }

        RectangleF IslandRect() {
            return new RectangleF(U(280)+0.5f,U(52)+0.5f,ClientSize.Width-U(296)-1f,ClientSize.Height-U(68)-1f);
        }

        void InvalidateIslandBorder() {
            var r=IslandRect();
            Invalidate(new Rectangle((int)r.X-3,(int)r.Y-3,(int)r.Width+6,(int)r.Height+6));
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if(dpi<=0 || theme==null || badgeFont==null) return;
            Graphics g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            int w=(int)Math.Round(ClientSize.Width/dpi);
            bool empty=grid==null || grid.Rows.Count==0;

            // Header Edge layered glass prism mark (optically flush with x=16px rail) & version pill
            Art.Mark(g,U(12),U(11),U(30));
            string vText="v"+Product.Version;
            var vFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
            Size vs=TextRenderer.MeasureText(g,vText,badgeFont,new Size(160,30),vFlags);
            var vr=new RectangleF(brand.Right+U(8),U(17),vs.Width+U(12),U(18));
            using(var vb=new SolidBrush(theme.AccentSoft)) Art.FillRound(g,vb,vr,vr.Height/2f);
            TextRenderer.DrawText(g,vText,badgeFont,Rectangle.Round(vr),theme.Accent,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);

            // Header hairline vertical dividers (Proximity grouping)
            using(var div=new Pen(theme.Border,1f)) {
                int sx=(int)Math.Round(vr.Right)+U(12);
                g.DrawLine(div,sx,U(20),sx,U(32));
                int tx=U(w-58);
                g.DrawLine(div,tx,U(18),tx,U(34));
                if(!empty) {
                    int gx=U(w-209);
                    g.DrawLine(div,gx,U(18),gx,U(34));
                }
            }

            // Left sidebar external section headers on ShellBg (11.5px Regular, muted slate)
            if(secTitleFont!=null) {
                Color secColor=theme.Dark?Color.FromArgb(132,142,160):Color.FromArgb(100,112,128);
                var sFlags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                if(busy) {
                    float dSz=6f*dpi;
                    using(var db=new SolidBrush(theme.Accent)) {
                        g.FillEllipse(db,U(18),U(52)+(U(15)-dSz)/2f,dSz,dSz);
                    }
                    TextRenderer.DrawText(g,"正在执行",secTitleFont,new Rectangle(U(28),U(52),U(220),U(15)),theme.Accent,sFlags);
                } else {
                    TextRenderer.DrawText(g,"空间概览",secTitleFont,new Rectangle(U(18),U(52),U(240),U(15)),secColor,sFlags);
                }
                TextRenderer.DrawText(g,"保存方式",secTitleFont,new Rectangle(U(18),U(162),U(240),U(15)),secColor,sFlags);
                TextRenderer.DrawText(g,"清理与校验",secTitleFont,new Rectangle(U(18),U(300),U(240),U(15)),secColor,sFlags);
            }

            // Right workspace island container
            var ir=IslandRect();
            Color border=(dragHot && (grid==null || grid.Rows.Count>0))?theme.Accent:theme.Border;
            Art.DrawElevatedCard(g,ir,10f*dpi,theme.CardBg,border,theme.BorderTopHighlight,theme.BorderBottom);
        }

        void InitGrid() {
            grid=new Grid {
                Visible=false,
                AllowDrop=true,
                ScrollBars=ScrollBars.None,
                AllowUserToAddRows=false,
                AllowUserToDeleteRows=false,
                AllowUserToResizeRows=false,
                AllowUserToResizeColumns=false,
                RowHeadersVisible=false,
                AutoGenerateColumns=false,
                MultiSelect=true,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                BackgroundColor=theme.CardBg,
                BorderStyle=BorderStyle.None,
                CellBorderStyle=DataGridViewCellBorderStyle.None,
                GridColor=theme.Divider,
                EmptyMessage="没有符合当前筛选条件的文件",
                EmptyTextColor=theme.TextTertiary,
                EnableHeadersVisualStyles=false,
                ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None
            };
            grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle {
                BackColor=theme.CardBg,ForeColor=theme.TextSecondary,
                SelectionBackColor=theme.CardBg,SelectionForeColor=theme.TextSecondary,
                Alignment=DataGridViewContentAlignment.MiddleLeft
            };
            grid.DefaultCellStyle.BackColor=theme.CardBg;
            grid.DefaultCellStyle.ForeColor=theme.TextPrimary;
            grid.DefaultCellStyle.SelectionBackColor=theme.RowSelected;
            grid.DefaultCellStyle.SelectionForeColor=theme.TextPrimary;
            grid.Columns.Add(new DataGridViewCheckBoxColumn {HeaderText="",Width=U(42),ToolTipText="勾选或取消全部可清理文件"});
            string[] names={"文件名","原始大小","预计减少","瘦身率","状态"};
            for(int i=0;i<names.Length;i++) {
                var c=new DataGridViewTextBoxColumn {
                    HeaderText=names[i],ReadOnly=true,Width=U(100),SortMode=DataGridViewColumnSortMode.NotSortable
                };
                if(i==0) c.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
                grid.Columns.Add(c);
            }
            ScaleGrid(fonts);

            grid.CellPainting+=PaintGridCell;
            grid.Scroll+=(s,e)=>SyncScroll();
            grid.WheelScrolled+=(s,e)=>SyncScroll();
            grid.SizeChanged+=(s,e)=>{ FitColumns(); SyncScroll(); };
            grid.CellMouseEnter+=(s,e)=>{
                if(e.RowIndex==hoverRow) return;
                int prev=hoverRow;
                hoverRow=e.RowIndex;
                if(prev>=0 && prev<grid.Rows.Count) grid.InvalidateRow(prev);
                if(hoverRow>=0 && hoverRow<grid.Rows.Count) grid.InvalidateRow(hoverRow);
                UpdateInfoBar();
            };
            grid.CellMouseLeave+=(s,e)=>{
                if(e.RowIndex==hoverRow && hoverRow>=0) {
                    int prev=hoverRow;
                    hoverRow=-1;
                    if(prev<grid.Rows.Count) grid.InvalidateRow(prev);
                    UpdateInfoBar();
                }
            };
            grid.SelectionChanged+=(s,e)=>UpdateInfoBar();
            grid.CellMouseDown+=(s,e)=>{
                if(e.Button==MouseButtons.Right && e.RowIndex>=0) {
                    if(!grid.Rows[e.RowIndex].Selected) {
                        grid.ClearSelection();
                        grid.Rows[e.RowIndex].Selected=true;
                    }
                    if(grid.Rows[e.RowIndex].Visible) grid.CurrentCell=grid.Rows[e.RowIndex].Cells[1];
                    menu.Show(Cursor.Position);
                } else if(e.Button==MouseButtons.Left && e.RowIndex>=0 && e.ColumnIndex==0 && !busy) {
                    var row=grid.Rows[e.RowIndex];
                    if(!row.Cells[0].ReadOnly) {
                        row.Cells[0].Value=!Selected(row);
                        grid.InvalidateRow(e.RowIndex);
                        grid.InvalidateCell(0,-1);
                        RefreshState();
                    }
                }
            };
            grid.ColumnHeaderMouseClick+=(s,e)=>{
                if(e.ColumnIndex!=0 || busy) return;
                bool flag=grid.Rows.Cast<DataGridViewRow>().Any(r=>r.Visible && !r.Cells[0].ReadOnly && !Selected(r));
                foreach(DataGridViewRow r in grid.Rows) {
                    if(r.Visible && !r.Cells[0].ReadOnly) r.Cells[0].Value=flag;
                }
                grid.Invalidate();
                RefreshState();
            };
            grid.CellDoubleClick+=(s,e)=>{
                if(e.RowIndex<0 || e.ColumnIndex==0 || busy) return;
                RevealItem((Item)grid.Rows[e.RowIndex].Tag);
            };
            grid.KeyDown+=(s,e)=>{
                if(busy) return;
                if(e.KeyCode==Keys.Delete) {
                    e.Handled=true;
                    RemoveSelected();
                } else if(e.KeyCode==Keys.Space) {
                    e.Handled=true;
                    e.SuppressKeyPress=true;
                    ToggleSelectedChecks();
                } else if(e.KeyCode==Keys.Enter) {
                    e.Handled=true;
                    e.SuppressKeyPress=true;
                    RevealCurrent();
                }
            };
            grid.DragEnter+=OnAnyDragEnter;
            grid.DragLeave+=OnAnyDragLeave;
            grid.DragDrop+=OnAnyDragDrop;
            Controls.Add(grid);
            Arrange();
        }

        void UpdateDirDisambiguation() {
            if(grid==null || grid.Rows.Count<=1) { showParentDir=false; return; }
            var dirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool dupName=false;
            foreach(DataGridViewRow r in grid.Rows) {
                var j=r.Tag as Item;
                if(j==null) continue;
                dirs.Add(Path.GetDirectoryName(j.Path)??"");
                if(!names.Add(Path.GetFileName(j.Path))) dupName=true;
            }
            showParentDir=(dirs.Count>1 || dupName);
        }

        bool IsRowReady(Item j) {
            return j!=null && j.Scan!=null && j.Output==null && j.Error==null && j.Scan.Select(scope.HistoryChecked).Saved>0;
        }

        internal void ApplyFilter() {
            if(grid==null) return;
            int all=0, ready=0, done=0, err=0;
            string q=(pivots.Query??"").Trim();
            int f=pivots.FilterIndex;
            bool needClearCurrent=false;
            var matches=new bool[grid.Rows.Count];
            for(int i=0;i<grid.Rows.Count;i++) {
                var j=grid.Rows[i].Tag as Item;
                if(j==null) continue;
                all++;
                bool isReady=IsRowReady(j);
                bool isDone=(j.Output!=null);
                bool isErr=(j.Error!=null);
                if(isReady) ready++;
                if(isDone) done++;
                if(isErr) err++;

                bool tabMatch=(f==0) || (f==1 && isReady) || (f==2 && isDone) || (f==3 && isErr);
                bool qMatch=(q.Length==0) || Path.GetFileName(j.Path).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0;
                matches[i]=tabMatch && qMatch;
                if(!matches[i] && grid.CurrentCell!=null && grid.CurrentCell.RowIndex==i) needClearCurrent=true;
            }
            pivots.SetCounts(all,ready,done,err);
            if(needClearCurrent) grid.CurrentCell=null;
            for(int i=0;i<grid.Rows.Count;i++) {
                if(grid.Rows[i].Visible!=matches[i]) grid.Rows[i].Visible=matches[i];
            }
            SyncScroll();
            grid.Invalidate();
            UpdateInfoBar();
        }

        void PaintGridCell(object sender,DataGridViewCellPaintingEventArgs e) {
            e.Handled=true;
            Graphics g=e.Graphics;
            Rectangle cell=e.CellBounds;
            if(cell.Width<=0 || cell.Height<=0) return;

            if(e.RowIndex==-1) {
                Color hdrBg=theme.Dark?Color.FromArgb(35,39,48):Color.FromArgb(249,251,254);
                using(var hb=new SolidBrush(hdrBg)) g.FillRectangle(hb,cell);
                using(var bp=new Pen(theme.Border,1f)) g.DrawLine(bp,cell.Left,cell.Bottom-1,cell.Right,cell.Bottom-1);
                if(e.ColumnIndex==0) {
                    int eligible=0, checkedCount=0;
                    foreach(DataGridViewRow r in grid.Rows) {
                        if(r.Visible && !r.Cells[0].ReadOnly) {
                            eligible++;
                            if(Selected(r)) checkedCount++;
                        }
                    }
                    int state=eligible==0?0:(checkedCount==0?0:(checkedCount==eligible?1:2));
                    int sz=U(16);
                    var box=new Rectangle(cell.Left+(cell.Width-sz)/2,cell.Top+(cell.Height-sz)/2,sz,sz);
                    Art.DrawCheckBox(g,box,state,eligible==0,false,false,theme,dpi);
                } else {
                    string hText=grid.Columns[e.ColumnIndex].HeaderText;
                    Font hf=grid.ColumnHeadersDefaultCellStyle.Font??Font;
                    TextFormatFlags fl=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
                    Rectangle tr;
                    if(e.ColumnIndex==2) {
                        fl|=TextFormatFlags.Right;
                        tr=new Rectangle(cell.Left,cell.Top,Math.Max(0,cell.Width-U(12)),cell.Height);
                    } else if(e.ColumnIndex==3) {
                        fl|=TextFormatFlags.Right;
                        tr=new Rectangle(cell.Left,cell.Top,Math.Max(0,cell.Width-U(14)),cell.Height);
                    } else if(e.ColumnIndex==4) {
                        fl|=TextFormatFlags.Right;
                        tr=new Rectangle(cell.Left,cell.Top,Math.Max(0,cell.Width-U(16)),cell.Height);
                    } else if(e.ColumnIndex==5) {
                        fl|=TextFormatFlags.Left;
                        tr=new Rectangle(cell.Left+U(12),cell.Top,Math.Max(0,cell.Width-U(12)),cell.Height);
                    } else {
                        fl|=TextFormatFlags.Left;
                        tr=new Rectangle(cell.Left+U(6),cell.Top,Math.Max(0,cell.Width-U(6)),cell.Height);
                    }
                    TextRenderer.DrawText(g,hText,hf,tr,theme.TextSecondary,fl);
                }
                return;
            }

            if(e.RowIndex<0 || e.RowIndex>=grid.Rows.Count) return;
            var row=grid.Rows[e.RowIndex];
            var j=row.Tag as Item;
            if(j==null) return;

            bool isSelected=(e.State & DataGridViewElementStates.Selected)!=0;
            bool isHover=(e.RowIndex==hoverRow);
            Color rowBg=isSelected?theme.RowSelected:(isHover?theme.RowHover:theme.CardBg);
            using(var rb=new SolidBrush(rowBg)) g.FillRectangle(rb,cell);
            using(var lp=new Pen(theme.Divider,1f)) g.DrawLine(lp,cell.Left,cell.Bottom-1,cell.Right,cell.Bottom-1);

            if(e.ColumnIndex==0) {
                // Edge left vertical selection indicator pill
                if(isSelected) {
                    float ih=18f*dpi, iw=3f*dpi;
                    using(var ib=new SolidBrush(theme.Accent)) {
                        Art.FillRound(g,ib,new RectangleF(cell.Left+2.5f*dpi,cell.Top+(cell.Height-ih)/2f,iw,ih),iw/2f);
                    }
                }
                int sz=U(16);
                var box=new Rectangle(cell.Left+(cell.Width-sz)/2,cell.Top+(cell.Height-sz)/2,sz,sz);
                Art.DrawCheckBox(g,box,Selected(row)?1:0,row.Cells[0].ReadOnly,j.Output!=null,isHover && !busy,theme,dpi);
                return;
            }

            if(e.ColumnIndex==1) {
                string name=Path.GetFileName(j.Path);
                bool isPsb=name.EndsWith(".psb",StringComparison.OrdinalIgnoreCase);
                int kw=U(34), kh=U(18);
                var kRect=new RectangleF(cell.Left+U(6),cell.Top+(cell.Height-kh)/2f,kw,kh);
                Color chipFg=isPsb?theme.PsbText:theme.Accent;
                using(var kb=new SolidBrush(isPsb?theme.PsbFill:theme.AccentSoft)) Art.FillRound(g,kb,kRect,4f*dpi);
                using(var kp=new Pen(Color.FromArgb(theme.Dark?55:75,chipFg),1f)) Art.DrawRound(g,kp,kRect,4f*dpi);
                TextRenderer.DrawText(g,isPsb?"PSB":"PSD",kindFont,Rectangle.Round(kRect),chipFg,
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding);

                int left=cell.Left+U(48);
                int avail=cell.Right-left-U(8);
                if(avail<=0) return;
                if(showParentDir) {
                    string parentDir=Path.GetFileName(Path.GetDirectoryName(j.Path));
                    Size ns=TextRenderer.MeasureText(g,name,Font,new Size(int.MaxValue,cell.Height),TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
                    int drawW=Math.Min(ns.Width+U(2),avail);
                    TextRenderer.DrawText(g,name,Font,new Rectangle(left,cell.Top,drawW,cell.Height),theme.TextPrimary,
                        TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                    int remain=avail-drawW-U(6);
                    if(remain>U(40) && !string.IsNullOrEmpty(parentDir)) {
                        TextRenderer.DrawText(g,parentDir,smallFont,new Rectangle(left+drawW+U(6),cell.Top,remain,cell.Height),theme.TextTertiary,
                            TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                    }
                } else {
                    TextRenderer.DrawText(g,name,Font,new Rectangle(left,cell.Top,avail,cell.Height),theme.TextPrimary,
                        TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                }
                return;
            }

            if(e.ColumnIndex>=2 && e.ColumnIndex<=4) {
                string text=Convert.ToString(row.Cells[e.ColumnIndex].Value)??"";
                bool ok=j.Scan!=null;
                bool both=j.Output!=null?j.WithHistory:scope.HistoryChecked;
                long saved=ok?j.Scan.Select(both).Saved:0;
                Font nf=numFont;
                Color fg=ok?theme.TextSecondary:theme.TextTertiary;
                int rightPad=e.ColumnIndex==2?U(12):(e.ColumnIndex==3?U(14):U(16));
                if(e.ColumnIndex==3) {
                    if(ok && saved>0) { fg=theme.Accent; nf=numBoldFont; }
                    else fg=theme.TextTertiary;
                } else if(e.ColumnIndex==4) {
                    fg=(ok && saved>0)?theme.TextPrimary:theme.TextTertiary;
                    if(cell.Width>=U(108) && ok) {
                        double rate=j.Scan.Size>0?(double)saved/j.Scan.Size:0d;
                        double visRate=rate>0d?Math.Min(1d,Math.Pow(rate,0.6)):0d;
                        float barW=30f*dpi, barH=4f*dpi;
                        float bx=cell.Right-rightPad-52f*dpi-barW;
                        float by=cell.Top+(cell.Height-barH)/2f;
                        using(var tb=new SolidBrush(theme.Dark?Color.FromArgb(52,58,72):Color.FromArgb(224,230,240))) Art.FillRound(g,tb,new RectangleF(bx,by,barW,barH),barH/2f);
                        if(visRate>0d) {
                            float fw=Math.Max(4f*dpi,Math.Min(barW,(float)(visRate*barW)));
                            using(var fb=new SolidBrush(theme.AccentFill)) Art.FillRound(g,fb,new RectangleF(bx,by,fw,barH),barH/2f);
                        }
                    }
                }
                var tr=new Rectangle(cell.Left,cell.Top,Math.Max(0,cell.Width-rightPad),cell.Height);
                TextRenderer.DrawText(g,text,nf,tr,fg,
                    TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
                return;
            }

            if(e.ColumnIndex==5) {
                string raw=Convert.ToString(row.Cells[5].Value)??"";
                string badgeText=raw;
                string extra=null;
                int sep=raw.IndexOf(" · ",StringComparison.Ordinal);
                if(sep>0) {
                    badgeText=raw.Substring(0,sep);
                    extra=raw.Substring(sep+3);
                }
                Color bg=theme.WellBg, fg=theme.TextTertiary, dot=theme.TextTertiary;
                bool useCheck=false, useCross=false;
                if(j.Error!=null) {
                    bg=theme.DangerSoft; fg=theme.Danger; dot=theme.Danger; useCross=true;
                } else if(j.Output!=null) {
                    bg=theme.SuccessSoft; fg=theme.Success; dot=theme.Success; useCheck=true;
                } else if(badgeText=="正在处理" || badgeText=="等待扫描" || badgeText=="可清理") {
                    bg=theme.AccentSoft; fg=theme.Accent; dot=theme.Accent;
                } else if(badgeText=="仅有 History") {
                    bg=theme.WarningSoft; fg=theme.Warning; dot=theme.Warning;
                }

                var bFlags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
                Size bs=TextRenderer.MeasureText(g,badgeText,smallFont,new Size(cell.Width,cell.Height),bFlags);
                int bh=U(22);
                int bw=Math.Min((int)Math.Round(18.5f*dpi+bs.Width+9.5f*dpi),Math.Max(0,cell.Width-U(16)));
                var pill=new RectangleF(cell.Left+U(12),cell.Top+(cell.Height-bh)/2f,bw,bh);
                using(var bb=new SolidBrush(bg)) Art.FillRound(g,bb,pill,bh/2f);
                using(var bp=new Pen(Color.FromArgb(theme.Dark?65:85,dot),1f)) Art.DrawRound(g,bp,pill,bh/2f);
                float cx=pill.X+10.5f*dpi, cy=pill.Y+pill.Height/2f;
                if(useCheck) {
                    using(var cp=new Pen(dot,Math.Max(1.3f,1.4f*dpi))) {
                        cp.StartCap=LineCap.Round; cp.EndCap=LineCap.Round; cp.LineJoin=LineJoin.Round;
                        g.DrawLines(cp,new[]{new PointF(cx-3f*dpi,cy+0.2f*dpi),new PointF(cx-0.6f*dpi,cy+2.6f*dpi),new PointF(cx+3.2f*dpi,cy-2.4f*dpi)});
                    }
                } else if(useCross) {
                    using(var xp=new Pen(dot,Math.Max(1.3f,1.4f*dpi))) {
                        xp.StartCap=LineCap.Round; xp.EndCap=LineCap.Round;
                        g.DrawLine(xp,cx-2.4f*dpi,cy-2.4f*dpi,cx+2.4f*dpi,cy+2.4f*dpi);
                        g.DrawLine(xp,cx+2.4f*dpi,cy-2.4f*dpi,cx-2.4f*dpi,cy+2.4f*dpi);
                    }
                } else {
                    float dSz=5.5f*dpi;
                    using(var db=new SolidBrush(dot)) g.FillEllipse(db,cx-dSz/2f,cy-dSz/2f,dSz,dSz);
                }
                int tx=(int)Math.Round(pill.X+18.5f*dpi);
                var tr=new Rectangle(tx,(int)Math.Round(pill.Y),Math.Max(0,(int)Math.Round(pill.Right-9f*dpi)-tx+U(2)),bh);
                TextRenderer.DrawText(g,badgeText,smallFont,tr,fg,
                    bFlags|TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);

                if(extra!=null) {
                    int ex=(int)Math.Round(pill.Right+U(8));
                    int ew=cell.Right-ex-U(4);
                    if(ew>U(18)) {
                        TextRenderer.DrawText(g,extra,smallFont,new Rectangle(ex,cell.Top,ew,cell.Height),theme.TextTertiary,
                            TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                    }
                }
            }
        }

        Item CurrentItem() {
            if(grid==null || grid.Rows.Count==0) return null;
            if(grid.CurrentRow!=null && grid.CurrentRow.Index>=0 && grid.CurrentRow.Index<grid.Rows.Count && grid.CurrentRow.Visible)
                return grid.CurrentRow.Tag as Item;
            foreach(DataGridViewRow r in grid.SelectedRows) if(r.Visible) return r.Tag as Item;
            return null;
        }

        void UpdateInfoBar() {
            if(dragHot) {
                infoBar.Kind=0;
                infoBar.Message="释放鼠标以添加并扫描文件或文件夹";
                infoBar.Invalidate();
                return;
            }
            Item j=null;
            if(grid!=null && hoverRow>=0 && hoverRow<grid.Rows.Count && grid.Rows[hoverRow].Visible)
                j=grid.Rows[hoverRow].Tag as Item;
            else j=CurrentItem();
            if(j==null) {
                if(!string.IsNullOrEmpty(lastWarning)) {
                    infoBar.Kind=2;
                    infoBar.Message=lastWarning;
                } else {
                    infoBar.Kind=0;
                    infoBar.Message=DefaultInfo;
                }
                infoBar.Invalidate();
                return;
            }
            if(j.Error!=null) {
                infoBar.Kind=2;
                infoBar.Message=j.Path+"  ·  错误："+j.Error;
            } else if(j.Output!=null) {
                infoBar.Kind=1;
                string line=j.Path+"  ·  输出 "+j.Output;
                if(j.Backup!=null) line+="  ·  备份 "+j.Backup;
                infoBar.Message=line;
            } else {
                infoBar.Kind=0;
                string line=j.Path;
                if(j.Scan!=null) line+="  ·  "+j.Scan.Details();
                infoBar.Message=line;
            }
            infoBar.Invalidate();
        }

        string LastOutputDir() {
            if(grid==null) return null;
            for(int i=grid.Rows.Count-1;i>=0;i--) {
                var j=grid.Rows[i].Tag as Item;
                if(j!=null && j.Output!=null) {
                    string d=Path.GetDirectoryName(j.Output);
                    if(Directory.Exists(d)) return d;
                }
            }
            return null;
        }

        void OpenExternalUrl(string url) {
            if(string.IsNullOrEmpty(url) || !url.StartsWith("https://",StringComparison.OrdinalIgnoreCase)) return;
            try {
                var proc=Process.Start(new ProcessStartInfo(url) { UseShellExecute=true });
                if(proc!=null) proc.Dispose();
            } catch(Exception ex) {
                lastWarning=ex.Message;
                UpdateInfoBar();
            }
        }

        void RevealItem(Item job) {
            if(job==null) return;
            string path=job.Output??job.Path;
            if(File.Exists(path)) {
                try {
                    var proc=Process.Start("explorer.exe","/select,\""+path+"\"");
                    if(proc!=null) proc.Dispose();
                } catch(Exception ex) { lastWarning=ex.Message; UpdateInfoBar(); }
            }
        }

        void RevealCurrent() { RevealItem(CurrentItem()); }

        void OpenOutputFolder() {
            string dir=LastOutputDir();
            if(dir==null) {
                var cur=CurrentItem();
                if(cur!=null) {
                    string d=Path.GetDirectoryName(cur.Output??cur.Path);
                    if(Directory.Exists(d)) dir=d;
                }
            }
            if(dir!=null && Directory.Exists(dir)) {
                try {
                    var proc=Process.Start("explorer.exe","\""+dir+"\"");
                    if(proc!=null) proc.Dispose();
                } catch(Exception ex) { lastWarning=ex.Message; UpdateInfoBar(); }
            }
        }

        void CopySelectedPaths() {
            if(grid==null || grid.SelectedRows.Count==0) return;
            var lines=grid.SelectedRows.Cast<DataGridViewRow>()
                .Where(r=>r.Visible)
                .OrderBy(r=>r.Index)
                .Select(r=>((Item)r.Tag).Path)
                .ToArray();
            if(lines.Length==0) return;
            try {
                Clipboard.SetText(string.Join(Environment.NewLine,lines));
                infoBar.Kind=0;
                infoBar.Message="已复制 "+lines.Length+" 条完整文件路径到剪贴板";
                infoBar.Invalidate();
            } catch(Exception ex) { lastWarning=ex.Message; UpdateInfoBar(); }
        }

        void ToggleSelectedChecks() {
            if(busy || grid==null || grid.SelectedRows.Count==0) return;
            var eligible=grid.SelectedRows.Cast<DataGridViewRow>().Where(r=>r.Visible && !r.Cells[0].ReadOnly).ToList();
            if(eligible.Count==0) return;
            bool next=eligible.Any(r=>!Selected(r));
            foreach(var r in eligible) {
                r.Cells[0].Value=next;
                grid.InvalidateRow(r.Index);
            }
            grid.InvalidateCell(0,-1);
            RefreshState();
        }

        internal void RemoveSelected() {
            if(busy || grid==null) return;
            foreach(var r in grid.SelectedRows.Cast<DataGridViewRow>().Where(x=>x.Visible).ToArray()) {
                seen.Remove(((Item)r.Tag).Path);
                grid.Rows.Remove(r);
            }
            hoverRow=-1;
            UpdateDirDisambiguation();
            ApplyFilter();
            RefreshState();
            UpdateInfoBar();
        }

        void Browse() {
            if(busy) return;
            using(var d=new OpenFileDialog {Filter="Photoshop 文档|*.psd;*.psb",Multiselect=true,Title="选择 PSD 或 PSB 文件"}) {
                if(d.ShowDialog(this)==DialogResult.OK) AddFiles(d.FileNames);
            }
        }

        void ChooseFolder() {
            if(busy) return;
            using(var d=new FolderBrowserDialog {Description="选择项目文件夹（包含子文件夹）",ShowNewFolderButton=false}) {
                if(d.ShowDialog(this)==DialogResult.OK) AddFiles(new[]{d.SelectedPath});
            }
        }

        static string SizeText(long n) {
            if(n<1024) return n+" B";
            string[] units={"KB","MB","GB","TB"};
            double v=n/1024d; int i=0;
            while(v>=1024 && i<3) { i++; v/=1024; }
            return v.ToString("0.##")+" "+units[i];
        }

        static string PctText(long saved,long total) {
            if(total<=0 || saved<=0) return "0%";
            double p=saved*100d/total;
            return p<0.01?"<0.01%":p.ToString("0.##")+"%";
        }

        static bool Selected(DataGridViewRow r) { return true.Equals(r.Cells[0].Value); }

        void RefreshState() {
            bool empty=grid==null || grid.Rows.Count==0;
            if(grid!=null) grid.Visible=!empty;
            pivots.Visible=!empty;
            infoBar.Visible=!empty;
            drop.Visible=empty;
            add.Kind=empty?ButtonKind.Primary:ButtonKind.Subtle;
            folder.Kind=ButtonKind.Subtle;
            folder.Text=empty?"添加文件夹":"文件夹";
            add.Invalidate();
            folder.Invalidate();
            rescan.Visible=!empty;
            clear.Visible=!empty;
            clear.Enabled=!busy && !empty;
            rescan.Enabled=!busy && !empty;
            add.Enabled=folder.Enabled=save.Enabled=scope.Enabled=themeBtn.Enabled=!busy;
            if(grid!=null) grid.Enabled=!busy || processing;

            if(busy) {
                go.Kind=ButtonKind.Danger;
                go.Icon=Glyph.Close;
                go.Text="取消任务";
                go.Enabled=true;
                openDir.Visible=false;
                Arrange();
                return;
            }

            go.Kind=ButtonKind.Primary;
            go.Icon=Glyph.Play;
            go.Text="开始清理";

            int count=0, done=0, errCount=0;
            long saved=0, totalSize=0, shrunk=0, doneSize=0;
            if(!empty) foreach(DataGridViewRow row in grid.Rows) {
                var j=(Item)row.Tag;
                if(j==null) continue;
                if(j.Error!=null) errCount++;
                if(j.Output!=null && j.Scan!=null) {
                    done++; shrunk+=j.Scan.Select(j.WithHistory).Saved; doneSize+=j.Scan.Size;
                } else if(Selected(row) && j.Scan!=null) {
                    count++;
                    saved+=j.Scan.Select(scope.HistoryChecked).Saved;
                    totalSize+=j.Scan.Size;
                }
            }

            go.Enabled=count>0;
            bool showOpen=LastOutputDir()!=null;
            if(openDir.Visible!=showOpen) openDir.Visible=showOpen;
            Arrange();

            telemetry.ProgressPercent=-1;
            if(empty) {
                telemetry.Headline="0 B";
                telemetry.BadgeText="待导入";
                telemetry.BadgeKind=0;
                telemetry.Caption="拖入文件或按 Ctrl+O 导入";
                telemetry.Ratio=0;
                summaryText="等待添加文件";
                statusText="支持拖拽或 Ctrl+O 导入";
            } else if(count==0 && done>0) {
                telemetry.Headline=SizeText(shrunk);
                telemetry.BadgeText=(doneSize>0 && shrunk>0)?("-"+PctText(shrunk,doneSize)):"已完成";
                telemetry.BadgeKind=2;
                telemetry.Caption="已完成 "+done+" 个文件清理";
                telemetry.Ratio=doneSize>0?(double)shrunk/doneSize:0;
                summaryText="已完成 "+done+" 个文件  ·  共缩小 "+SizeText(shrunk);
                statusText="双击文件行定位结果，悬停查看详情";
            } else {
                telemetry.Headline=SizeText(saved);
                string pct=count>0 && totalSize>0?" ("+PctText(saved,totalSize)+")":"";
                telemetry.BadgeText=(count>0 && totalSize>0 && saved>0)?("-"+PctText(saved,totalSize)):("已选 "+count);
                telemetry.BadgeKind=saved>0?1:0;
                telemetry.Caption="已选 "+count+" / "+grid.Rows.Count+" 个文件";
                telemetry.Ratio=totalSize>0?(double)saved/totalSize:0;
                summaryText="已选 "+count+" / "+grid.Rows.Count+"  ·  预计减少 "+SizeText(saved)+pct;
                if(!string.IsNullOrEmpty(lastWarning)) statusText=lastWarning;
                else if(errCount>0) statusText="发现 "+errCount+" 个异常文件";
                else statusText="已就绪";
            }
            telemetry.Invalidate();

            if(grid!=null) {
                grid.InvalidateCell(0,-1);
                ApplyFilter();
            }
            Invalidate();
        }

        void Render(DataGridViewRow r,bool select) {
            var j=(Item)r.Tag;
            bool ok=j.Scan!=null;
            bool both=j.Output!=null?j.WithHistory:scope.HistoryChecked;
            long saved=ok?j.Scan.Select(both).Saved:0;
            bool active=ok && j.Output==null && saved>0;
            r.Cells[0].Value=active && select;
            r.Cells[0].ReadOnly=!active;
            r.Cells[1].Value=Path.GetFileName(j.Path);
            r.Cells[2].Value=ok?SizeText(j.Scan.Size):"—";
            r.Cells[3].Value=ok?SizeText(saved):"—";
            r.Cells[4].Value=ok?PctText(saved,j.Scan.Size):"—";
            string info=j.Status;
            if(ok && j.Error==null && j.Output==null && info!="正在处理") {
                info=active?"可清理":(!both && j.Scan.All.Saved>0?"仅有 History":"无需清理");
            }
            if(ok && j.Scan.Skipped>0) info+=" · 跳过 "+j.Scan.Skipped;
            r.Cells[5].Value=info;
            string details=j.Path+(ok?"\n"+j.Scan.Details():"")+(j.Output!=null?"\n输出  "+j.Output:"")
                +(j.Backup!=null?"\n备份  "+j.Backup:"")+(j.Error!=null?"\n"+j.Error:"");
            r.Cells[1].ToolTipText=r.Cells[5].ToolTipText=details;
            if(grid!=null && r.Index>=0) grid.InvalidateRow(r.Index);
        }

        void UpdatePlans() {
            foreach(DataGridViewRow r in grid.Rows) Render(r,r.Cells[0].ReadOnly||Selected(r));
            RefreshState();
            UpdateInfoBar();
        }

        void Begin(bool write) {
            processing=write;
            busy=true;
            cancel=new CancellationTokenSource();
            percent=0;
            lastWarning=null;
            action=write?"准备清理":"正在扫描";
            telemetry.ProgressPercent=0;
            telemetry.Headline=write?"0%":"扫描中";
            telemetry.BadgeText=write?"清理中":"扫描中";
            telemetry.BadgeKind=1;
            telemetry.Caption=write?"正在处理":"只读扫描，不修改文件";
            RefreshState();
            if(grid!=null) grid.ReadOnly=true;
            clock.Start();
            telemetry.Invalidate();
        }

        void End() {
            clock.Stop();
            if(cancel!=null) { cancel.Dispose(); cancel=null; }
            busy=false;
            processing=false;
            percent=0;
            if(grid!=null) {
                grid.ReadOnly=false;
                for(int k=1;k<grid.Columns.Count;k++) grid.Columns[k].ReadOnly=true;
                foreach(DataGridViewRow row in grid.Rows) {
                    var j=(Item)row.Tag;
                    row.Cells[0].ReadOnly=j.Scan==null || j.Output!=null || j.Scan.Select(scope.HistoryChecked).Saved<=0;
                }
            }
            UpdateDirDisambiguation();
            RefreshState();
            UpdateInfoBar();
            SyncScroll();
        }

        internal async void AddFiles(string[] paths) {
            if(busy || paths==null) return;
            if(grid==null) InitGrid();
            Begin(false);
            var token=cancel.Token;
            int added=0, failed=0;
            string warning=null;
            try {
                var tasks=await Task.Run(()=>Batch.Find(paths,new HashSet<string>(seen,StringComparer.OrdinalIgnoreCase),
                    msg=>{ warning=msg; failed++; },token).ToList(),token);
                for(int i=0;i<tasks.Count;i++) {
                    token.ThrowIfCancellationRequested();
                    var j=tasks[i];
                    percent=(i+1)*100/Math.Max(1,tasks.Count);
                    action="扫描 "+(i+1)+" / "+tasks.Count+"  "+Path.GetFileName(j.Path);
                    try {
                        j.Scan=await Task.Run(()=>Engine.Inspect(j.Path,token),token);
                        j.Status="就绪";
                    } catch(OperationCanceledException) { throw; }
                    catch(Exception ex) { j.Status="扫描失败"; j.Error=ex.Message; failed++; warning=j.Error; }
                    seen.Add(j.Path);
                    var row=grid.Rows[grid.Rows.Add()];
                    row.Tag=j;
                    Render(row,true);
                    if(added++==0) { drop.Visible=false; pivots.Visible=true; grid.Visible=true; infoBar.Visible=true; }
                }
                if(added==0 && failed==0) warning="没有新的 PSD 或 PSB 文件";
            } catch(OperationCanceledException) { warning="扫描已取消"; }
            catch(Exception ex) { warning=ex.Message; }
            finally {
                if(warning!=null) lastWarning=(failed>0?"失败 "+failed+" 项 · ":"")+warning;
                End();
            }
        }

        internal async void Rescan(bool onlySelected) {
            if(busy || grid==null || grid.Rows.Count==0) return;
            List<DataGridViewRow> targets;
            if(onlySelected && grid.SelectedRows.Count>0) {
                targets=grid.SelectedRows.Cast<DataGridViewRow>().OrderBy(r=>r.Index).ToList();
            } else {
                targets=grid.Rows.Cast<DataGridViewRow>().ToList();
            }
            if(targets.Count==0) return;
            Begin(false);
            var token=cancel.Token;
            int failed=0;
            string warning=null;
            try {
                for(int i=0;i<targets.Count;i++) {
                    token.ThrowIfCancellationRequested();
                    var row=targets[i];
                    var j=(Item)row.Tag;
                    percent=(i+1)*100/Math.Max(1,targets.Count);
                    action="重扫 "+(i+1)+" / "+targets.Count+"  "+Path.GetFileName(j.Path);
                    j.Output=null; j.Backup=null; j.Error=null; j.WithHistory=false;
                    try {
                        j.Scan=await Task.Run(()=>Engine.Inspect(j.Path,token),token);
                        j.Status="就绪";
                    } catch(OperationCanceledException) { throw; }
                    catch(Exception ex) {
                        j.Scan=null;
                        j.Status="扫描失败";
                        j.Error=ex.Message;
                        failed++;
                        warning=ex.Message;
                    }
                    Render(row,true);
                }
            } catch(OperationCanceledException) { warning="重扫已取消"; }
            catch(Exception ex) { warning=ex.Message; }
            finally {
                if(warning!=null) lastWarning=(failed>0?"失败 "+failed+" 项 · ":"")+warning;
                End();
            }
        }

        internal async void Clean() {
            if(busy || grid==null) return;
            grid.EndEdit();
            var rows=grid.Rows.Cast<DataGridViewRow>().Where(r=>Selected(r) && !r.Cells[0].ReadOnly).ToList();
            if(rows.Count==0) return;
            var modeValue=(SaveMode)save.SelectedIndex;
            var levelValue=(CheckMode)scope.CheckIndex;
            bool both=scope.HistoryChecked;
            if(modeValue!=SaveMode.Copy) {
                string note=modeValue==SaveMode.Replace?"将直接替换，不保留备份。":"将先备份为 .bak 文件。";
                if(levelValue==CheckMode.Off) note+="\n当前未开启写入后校验。";
                if(MessageBox.Show(this,note+"\n\n确认替换选中的 "+rows.Count+" 个文件？",Product.Caption,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            }
            Begin(true);
            var token=cancel.Token;
            int failed=0, done=0;
            try {
                foreach(var row in rows) {
                    if(token.IsCancellationRequested) break;
                    var j=(Item)row.Tag;
                    percent=0;
                    action="处理 "+(done+failed+1)+" / "+rows.Count+"  "+Path.GetFileName(j.Path);
                    row.Cells[5].Value="正在处理";
                    grid.InvalidateRow(row.Index);
                    j.Error=null;
                    try {
                        bool changed=await Task.Run(()=>Engine.Save(j,both,modeValue,levelValue,token,v=>percent=v),token);
                        if(changed) {
                            j.WithHistory=both; j.Status="已完成"; done++;
                        }
                    } catch(OperationCanceledException) { j.Status="已取消"; }
                    catch(Exception ex) { j.Error=ex.Message; j.Status="清理失败"; failed++; }
                    Render(row,j.Output==null);
                }
            } finally {
                if(failed>0 || token.IsCancellationRequested) {
                    lastWarning=(token.IsCancellationRequested?"已取消 · ":"")+"完成 "+done+" 个，失败 "+failed+" 个";
                }
                End();
            }
        }
    }
}
