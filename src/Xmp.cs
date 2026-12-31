using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Collections.Generic;
using System.Threading;

namespace PureLayer {
    // Restrict the decoder to the XMP resource. Neither pixels nor adjacent resources
    // may be consumed by XmlReader's read-ahead.
    sealed class Packet : Stream {
        readonly Stream input;
        readonly CancellationToken token;
        long left;
        public Packet(Stream stream, long length, CancellationToken token) {
            input=stream; left=length; this.token=token;
        }
        public override int Read(byte[] buffer,int offset,int count) {
            token.ThrowIfCancellationRequested();
            int n=input.Read(buffer,offset,(int)Math.Min(left,count));
            if(n==0 && left!=0 && count!=0) throw new EndOfStreamException();
            left-=n; return n;
        }
        public override bool CanRead {get{return true;}}
        public override bool CanSeek {get{return false;}}
        public override bool CanWrite {get{return false;}}
        public override long Length {get{throw new NotSupportedException();}}
        public override long Position {get{throw new NotSupportedException();} set{throw new NotSupportedException();}}
        public override void Flush(){}
        public override long Seek(long n,SeekOrigin o){throw new NotSupportedException();}
        public override void SetLength(long n){throw new NotSupportedException();}
        public override void Write(byte[] b,int i,int n){throw new NotSupportedException();}
    }

    static class Xmp {
        const string PS="http://ns.adobe.com/photoshop/1.0/";
        const string MM="http://ns.adobe.com/xap/1.0/mm/";
        const string RDF="http://www.w3.org/1999/02/22-rdf-syntax-ns#";
        sealed class Mark {
            public int Row, Column;
            public string Name;
            public bool History, End, Empty;
            public Mark(XmlReader r) {
                var at=(IXmlLineInfo)r;
                End=r.NodeType==XmlNodeType.EndElement;
                Row=at.LineNumber; Column=at.LinePosition-(End?2:1);
                Name=r.Name; History=r.NamespaceURI==MM; Empty=r.IsEmptyElement;
            }
        }
        static long TrimTrailingZeros(Stream f,long start,long end) {
            byte[] tail=new byte[4096];
            while(end>start) {
                int chunk=(int)Math.Min(tail.Length,end-start);
                f.Position=end-chunk;
                int got=0;
                while(got<chunk) {
                    int n=f.Read(tail,got,chunk-got);
                    if(n==0) throw new EndOfStreamException();
                    got+=n;
                }
                int i=chunk-1;
                while(i>=0 && tail[i]==0) i--;
                if(i>=0) { end-=chunk-1-i; break; }
                end-=chunk;
            }
            return end;
        }
        // Decode for semantics only. Use a second sequential byte pass for exact
        // offsets: serializing the XML would alter unrelated fields and whitespace.
        public static void Scan(Stream f,long start,long length,ScanResult result,CancellationToken token) {
            if(length==0) return;
            long end=TrimTrailingZeros(f,start,start+length);
            if(end==start) return;
            f.Position=start;
            if(end-start>=3 && f.ReadByte()==239 && f.ReadByte()==187 && f.ReadByte()==191) start+=3;
            f.Position=start;
            var marks=new List<Mark>();
            var cfg=new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null,
                IgnoreComments=true, IgnoreWhitespace=true, CheckCharacters=true };
            using(var input=new StreamReader(new Packet(f,end-start,token),new UTF8Encoding(false,true),false,16384))
            using(var r=XmlReader.Create(input,cfg)) {
                int target=-1, rdf=-1, desc=-1;
                while(r.Read()) {
                    if(r.Depth>256) throw new InvalidDataException("XMP 嵌套超过限制");
                    if(r.NodeType==XmlNodeType.XmlDeclaration) {
                        string enc=r.GetAttribute("encoding");
                        if(enc!=null && !enc.Equals("utf-8",StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("仅支持 UTF-8 XMP");
                    }
                    if(r.NodeType==XmlNodeType.EndElement) {
                        if(r.Depth==target) { marks.Add(new Mark(r)); target=-1; }
                        if(r.Depth==desc) desc=-1;
                        if(r.Depth==rdf) rdf=-1;
                    } else if(r.NodeType==XmlNodeType.Element && target<0) {
                        if(rdf<0 && r.LocalName=="RDF" && r.NamespaceURI==RDF && !r.IsEmptyElement) rdf=r.Depth;
                        else if(rdf>=0 && r.Depth==rdf+1 && r.LocalName=="Description" && r.NamespaceURI==RDF && !r.IsEmptyElement)
                            desc=r.Depth;
                        else if(desc>=0 && r.Depth==desc+1 &&
                            ((r.LocalName=="DocumentAncestors" && r.NamespaceURI==PS) ||
                             (r.LocalName=="History" && r.NamespaceURI==MM))) {
                            if(marks.Count>65536) throw new InvalidDataException("XMP 字段过多");
                            marks.Add(new Mark(r));
                            if(!r.IsEmptyElement) target=r.Depth;
                        }
                    }
                }
            }
            if(marks.Count==0) return;
            int line=1,col=1,idx=0; bool cr=false;
            long first=-1;
            byte[] buf=new byte[32768];
            f.Position=start;
            for(long p=start;p<end && idx<marks.Count;) {
                token.ThrowIfCancellationRequested();
                int n=f.Read(buf,0,(int)Math.Min(buf.Length,end-p));
                if(n==0) throw new EndOfStreamException();
                for(int i=0;i<n && idx<marks.Count;i++,p++) {
                    int ch=buf[i];
                    Mark m=marks[idx];
                    if(ch==60 && line==m.Row && col==m.Column) {
                        if(!m.End) first=p;
                        if(m.End || m.Empty) {
                            long restore=f.Position;
                            long last=TagEnd(f,p,end,m);
                            f.Position=restore;
                            if(first<start || last<=first) throw new InvalidDataException("XMP 字段范围无效");
                            if(!m.History) result.Normal.Cut(first,last-first);
                            result.All.Cut(first,last-first);
                            first=-1;
                        }
                        idx++;
                    }
                    if(ch==13 || ch==10) {
                        if(ch!=10 || !cr) line++;
                        col=1;
                    } else if((ch&192)!=128) col+=ch>=240?2:1;
                    cr=ch==13;
                }
            }
            if(idx!=marks.Count || first>=0) throw new InvalidDataException("无法精确定位 XMP 字段");
        }
        static long TagEnd(Stream f,long p,long end,Mark m) {
            f.Position=p;
            foreach(byte b in Encoding.UTF8.GetBytes((m.End?"</":"<")+m.Name))
                if(f.ReadByte()!=b) throw new InvalidDataException("XMP 标签不匹配");
            int quote=0,prev=0;
            while(f.Position<end) {
                int x=f.ReadByte();
                if(x<0) break;
                if(quote!=0) { if(x==quote) quote=0; }
                else if(x==34 || x==39) quote=x;
                else if(x==62) {
                    if(m.Empty && prev!=47) break;
                    return f.Position;
                }
                prev=x;
            }
            throw new InvalidDataException("XMP 标签不完整");
        }
    }
}
