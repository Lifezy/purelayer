using System;
using System.IO;
using System.Text;

class Fixtures {
    static byte[] Number(long n,int w) {
        var b=new byte[w];
        for(int i=0;i<w;i++) b[w-1-i]=(byte)(n>>(i*8));
        return b;
    }
    static byte[] Cat(params byte[][] parts) {
        int len=0;
        for(int i=0;i<parts.Length;i++) len+=parts[i].Length;
        var outBytes=new byte[len];
        int pos=0;
        for(int i=0;i<parts.Length;i++) {
            Buffer.BlockCopy(parts[i],0,outBytes,pos,parts[i].Length);
            pos+=parts[i].Length;
        }
        return outBytes;
    }
    static byte[] Sized(byte[] b,int w,int p) {
        int pad=(-b.Length)&(p-1);
        return Cat(Number(b.Length,w),b,new byte[pad]);
    }
    static byte[] Ascii(string s) { return Encoding.ASCII.GetBytes(s); }
    static byte[] DoubleBE(double v) {
        byte[] b=BitConverter.GetBytes(v);
        if(BitConverter.IsLittleEndian) Array.Reverse(b);
        return b;
    }
    static byte[] Resource(int k,byte[] b) {
        return Cat(Ascii("8BIM"),Number(k,2),new byte[]{0,0},Sized(b,4,2));
    }
    static byte[] Xml(int mode,bool huge) {
        var sb=new StringBuilder();
        sb.Append('\ufeff');
        sb.Append("<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><r:RDF xmlns:r=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><r:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\" xmlns:mm=\"http://ns.adobe.com/xap/1.0/mm/\" xmlns:t=\"urn:test\"><t:Name>包装📐 &amp; 作品</t:Name>");
        if(mode==0) {
            sb.Append("<ps:DocumentAncestors><r:Bag>");
            int count=huge?1550000:2;
            string item="<r:li>adobe:docid:photoshop:0123456789abcdef</r:li>";
            for(int i=0;i<count;i++) sb.Append(item);
            sb.Append("</r:Bag></ps:DocumentAncestors>");
        }
        sb.Append("<t:History>keep</t:History>\r\n<!-- 保留 -->");
        if(mode<2) sb.Append("<mm:History><r:Seq><r:li>saved</r:li></r:Seq></mm:History>");
        sb.Append("<t:Text><![CDATA[<ps:DocumentAncestors>]]></t:Text></r:Description></r:RDF></x:xmpmeta>");
        return new UTF8Encoding(false).GetBytes(sb.ToString());
    }
    static byte[] Linked(byte[] b,string kind,string fmt) {
        byte[] descriptor=Cat(
            Number(16,4),Number(0,4),Number(0,4),Ascii("null"),
            Number(1,4),Number(0,4),Ascii("UnitUnFl#Pxl"),
            Number(2,4),DoubleBE(1.0),DoubleBE(2.0)
        );
        byte[] options=(kind=="liFD" && fmt=="8BPS")?Cat(new byte[]{1},descriptor):new byte[]{0};
        byte[] body=Cat(
            Ascii(kind),Number(3,4),new byte[]{2,(byte)'i',(byte)'d'},
            Number(2,4),new byte[]{0,(byte)'x',0,0},Ascii(fmt),Ascii("8BIM"),
            Number(b.Length,8),options,b
        );
        return Sized(body,8,4);
    }
    static byte[] Doc(int v,int depth,int mode,bool huge) {
        int w=4*v;
        byte[] header=Cat(Ascii("8BPS"),Number(v,2),new byte[6],Number(3,2),Number(1,4),Number(1,4),Number(8,2),Number(3,2));
        byte[] xmp=Xml(mode,huge);
        byte[] ir=Cat(Resource(1060,xmp),Resource(1034,new byte[]{1}));
        byte[] layers=new byte[0];
        if(depth>0) {
            byte[] data=Cat(
                Linked(Doc(3-v,depth-1,mode,false),"liFD","8BPS"),
                Linked(Ascii("not-an-image"),"liFD","JPEG"),
                Linked(Ascii("opaque"),"liFE","8BPS")
            );
            layers=Cat(Number(0,w),Number(0,4),Ascii("8BIMlnk2"),Sized(data,w,4));
        }
        return Cat(header,Number(0,4),Sized(ir,4,1),Sized(layers,w,1),new byte[]{0,0,0x22,0x44,0x88});
    }
    static int IndexOf(byte[] haystack,byte[] needle) {
        for(int i=0;i<=haystack.Length-needle.Length;i++) {
            bool ok=true;
            for(int j=0;j<needle.Length;j++) {
                if(haystack[i+j]!=needle[j]) { ok=false; break; }
            }
            if(ok) return i;
        }
        return -1;
    }
    static byte[] ReplaceFirst(byte[] src,byte[] from,byte[] to) {
        int at=IndexOf(src,from);
        if(at<0) throw new InvalidOperationException("Marker not found");
        byte[] res=new byte[src.Length-from.Length+to.Length];
        Buffer.BlockCopy(src,0,res,0,at);
        Buffer.BlockCopy(to,0,res,at,to.Length);
        Buffer.BlockCopy(src,at+from.Length,res,at+to.Length,src.Length-at-from.Length);
        return res;
    }
    static void Main(string[] args) {
        if(args.Length<1) throw new ArgumentException("Usage: fixtures.exe <dir> [--stress]");
        string root=Path.GetFullPath(args[0]);
        Directory.CreateDirectory(root);
        File.WriteAllBytes(Path.Combine(root,"test-only.flag"),new byte[0]);
        int[] versions={1,2};
        string[] names={"fixture.psd","fixture.psb"};
        string[] prefixes={"","gold-base-","gold-all-"};
        for(int i=0;i<2;i++) {
            for(int mode=0;mode<3;mode++) {
                File.WriteAllBytes(Path.Combine(root,prefixes[mode]+names[i]),Doc(versions[i],2,mode,false));
            }
        }
        byte[] b=Doc(1,1,0,false);
        byte[] truncated=new byte[b.Length-13];
        Buffer.BlockCopy(b,0,truncated,0,truncated.Length);
        File.WriteAllBytes(Path.Combine(root,"bad-truncated.psd"),truncated);
        File.WriteAllBytes(Path.Combine(root,"bad-xml.psd"),ReplaceFirst(b,Ascii("</ps:"),Ascii("</XX:")));
        byte[] badSize=(byte[])b.Clone();
        for(int i=30;i<34;i++) badSize[i]=0xFF;
        File.WriteAllBytes(Path.Combine(root,"bad-size.psd"),badSize);
        bool stress=false;
        for(int i=1;i<args.Length;i++) if(args[i]=="--stress") stress=true;
        if(stress) File.WriteAllBytes(Path.Combine(root,"stress.psb"),Doc(2,0,0,true));
    }
}
