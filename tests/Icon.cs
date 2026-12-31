using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using PureLayer;

class IconMaker {
    static readonly int[] Sizes={16,20,24,32,40,48,64,128,256};
    static readonly int[] ExportSizes={16,24,32,48,128,256};
    static void Main(string[] args) {
        string exportDir=args.Length>1?args[1]:null;
        if(exportDir!=null) Directory.CreateDirectory(exportDir);
        var frames=new byte[Sizes.Length][];
        for(int i=0;i<Sizes.Length;i++) {
            int s=Sizes[i];
            using(var b=new Bitmap(s,s,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(b))
            using(var m=new MemoryStream()) {
                g.Clear(Color.Transparent);
                Art.Mark(g,0,0,s);
                b.Save(m,ImageFormat.Png);
                if(exportDir!=null && Array.IndexOf(ExportSizes,s)>=0) {
                    b.Save(Path.Combine(exportDir,"PureLayer-"+s+".png"),ImageFormat.Png);
                }
                frames[i]=m.ToArray();
            }
        }
        using(var f=new BinaryWriter(File.Create(args[0]))) {
            f.Write((short)0);
            f.Write((short)1);
            f.Write((short)Sizes.Length);
            int offset=6+16*Sizes.Length;
            for(int i=0;i<Sizes.Length;i++) {
                int s=Sizes[i];
                f.Write((byte)(s>=256?0:s));
                f.Write((byte)(s>=256?0:s));
                f.Write((byte)0);
                f.Write((byte)0);
                f.Write((short)1);
                f.Write((short)32);
                f.Write(frames[i].Length);
                f.Write(offset);
                offset+=frames[i].Length;
            }
            for(int i=0;i<Sizes.Length;i++) f.Write(frames[i]);
        }
    }
}
