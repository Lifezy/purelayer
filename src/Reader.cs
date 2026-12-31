using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace PureLayer {
    sealed class Change {
        public long Offset, Remove;
        public byte[] Insert;
    }
    sealed class Plan {
        public readonly List<Change> Edits=new List<Change>();
        public long Saved;
        public int Fields;
        public void Cut(long at,long count) {
            Edits.Add(new Change {Offset=at,Remove=count,Insert=new byte[0]});
            Saved+=count; Fields++;
        }
        // Called inside out. Saved-before includes all changes to children,
        // including their padding, but never the parent's own padding.
        public void Resize(long before,long at,int width,long start,long original,int align) {
            long size=original-(Saved-before);
            if(size==original) return;
            if(size<0 || (width==4 && size>uint.MaxValue)) throw new InvalidDataException("区段长度溢出");
            var bytes=new byte[width];
            for(int i=0;i<width;i++) bytes[width-1-i]=(byte)(size>>(i*8));
            Edits.Add(new Change {Offset=at,Remove=width,Insert=bytes});
            int oldPad=(int)((-original)&(align-1)),newPad=(int)((-size)&(align-1));
            if(oldPad!=newPad) {
                Edits.Add(new Change {Offset=start+original,Remove=oldPad,Insert=new byte[newPad]});
                Saved+=oldPad-newPad;
            }
        }
        public void Finish(long size) {
            Edits.Sort((a,b)=>a.Offset!=b.Offset ? a.Offset.CompareTo(b.Offset) : a.Remove.CompareTo(b.Remove));
            long pos=0;
            foreach(Change e in Edits) {
                if(e.Offset<pos || e.Remove>size-e.Offset) throw new InvalidDataException("修改范围冲突");
                pos=e.Offset+e.Remove;
            }
        }
    }
    sealed class ScanResult {
        public readonly Plan Normal=new Plan(), All=new Plan();
        public long Size;
        public DateTime Modified { get; set; }
        public int Documents, Packets, Skipped;
        public readonly Dictionary<string,int> Reasons=new Dictionary<string,int>();
        public void Skip(string reason) {
            int n; Reasons.TryGetValue(reason,out n); Reasons[reason]=n+1; Skipped++;
        }
        public string Details() {
            var b=new StringBuilder("文档 "+Documents+" · XMP "+Packets);
            foreach(var kv in Reasons) b.Append(" · "+kv.Key+" "+kv.Value);
            return b.ToString();
        }
        public Plan Select(bool history) { return history?All:Normal; }
    }
    sealed class Reader {
        readonly Stream f;
        readonly CancellationToken token;
        readonly ScanResult result=new ScanResult();
        long limit;
        readonly byte[] tag=new byte[4];
        const string LongKeys="|LMsk|Lr16|Lr32|Layr|Mt16|Mt32|Mtrn|Alph|FMsk|lnk2|FEid|FXid|PxSD|";
        Reader(Stream f,CancellationToken t) { this.f=f; token=t; limit=f.Length; }
        public static ScanResult Inspect(Stream f,CancellationToken t) {
            var r=new Reader(f,t);
            f.Position=0;
            r.result.Size=f.Length;
            r.Document(0);
            foreach(var plan in new[]{r.result.Normal,r.result.All}) plan.Finish(f.Length);
            return r.result;
        }
        long P { get{return f.Position;} set{f.Position=value;} }
        void Require(bool ok,string msg) {
            if(!ok) throw new InvalidDataException(msg+" @"+P);
        }
        long End(long size) {
            Require(size>=0 && size<=limit-P,"数据越界");
            return P+size;
        }
        void Skip(long n) { P=End(n); }
        long Num(int n) {
            End(n);
            long v=0;
            for(int i=0;i<n;i++) {
                int b=f.ReadByte();
                if(b<0) throw new EndOfStreamException();
                Require(v<=(long.MaxValue>>8),"不支持的 64 位长度");
                v=(v<<8)|((uint)b);
            }
            return v;
        }
        string Key() {
            End(4);
            if(f.Read(tag,0,4)!=4) throw new EndOfStreamException();
            return Encoding.ASCII.GetString(tag);
        }
        long Peek(long pos,int w) {
            if(pos<0 || w>limit-pos) return -1;
            long saved=P;
            try {
                P=pos;
                long v=0;
                for(int i=0;i<w;i++) {
                    int b=f.ReadByte();
                    if(b<0) return -1;
                    if(i==0 && w==8 && b>=0x80) return -1;
                    v=(v<<8)|((uint)b);
                }
                return v;
            } finally { P=saved; }
        }
        bool Lands(long after) {
            if(after<0 || after>limit) return false;
            if(after==limit) return true;
            long saved=P;
            try {
                P=after;
                if(limit-after<12) {
                    while(P<limit) {
                        if(f.ReadByte()!=0) return false;
                    }
                    return true;
                }
                byte[] sig=new byte[4];
                if(f.Read(sig,0,4)!=4) return false;
                string s=Encoding.ASCII.GetString(sig);
                return s=="8BIM" || s=="8B64";
            } finally { P=saved; }
        }
        bool MaskFits(long pos) {
            if(pos<0 || pos>limit-4) return false;
            long g=Peek(pos,4);
            return g>=0 && g<=limit-(pos+4) && Lands(pos+4+g);
        }
        struct Snapshot {
            public long Basic,Both;
            public Snapshot(ScanResult r) { Basic=r.Normal.Saved; Both=r.All.Saved; }
        }
        void Resize(Snapshot old,long at,int width,long start,long size,int align) {
            result.Normal.Resize(old.Basic,at,width,start,size,align);
            result.All.Resize(old.Both,at,width,start,size,align);
        }
        void Document(int depth) {
            token.ThrowIfCancellationRequested();
            Require(++result.Documents<=100000 && depth<=48,"超过嵌套限制");
            Require(Key()=="8BPS","PSD/PSB 标识无效");
            long version=Num(2);
            Require((version==1 || version==2) && Num(6)==0,"文件版本或保留位无效");
            int width=version==2?8:4;
            long channels=Num(2), h=Num(4), w=Num(4),bits=Num(2);
            Require(channels>=1 && channels<=56 && h>0 && w>0 && h<=300000 && w<=300000 &&
                (bits==1 || bits==8 || bits==16 || bits==32),"无效尺寸或位深");
            Skip(2);
            Skip(Num(4));
            Resources();
            long oldLimit=limit, pos=P, len=Num(width), start=P;
            var old=new Snapshot(result);
            limit=End(len);
            if(len!=0) {
                long li=Num(width);
                P=End(li);
                if((li&1)==1 && P<limit && !MaskFits(P) && MaskFits(P+1)) P++;
                if(P<limit) Skip(Num(4));
                Blocks(width,depth);
            }
            Resize(old,pos,width,start,len,1);
            P=limit; limit=oldLimit;
            long compression=Num(2);
            Require(compression<=3 && P<limit,"无效合成图像");
            if(compression==0) End(((w*bits+7)/8)*h*channels);
            if(compression==1) End(h*channels*(version==2?4:2));
            P=limit;
        }
        void Resources() {
            long outer=limit,pos=P,len=Num(4),start=P;
            var before=new Snapshot(result);
            limit=End(len);
            while(P<limit) {
                token.ThrowIfCancellationRequested();
                string sig=Key();
                Require(sig=="8BIM" || sig=="MeSa" || sig=="AgHg" || sig=="DCSR" || sig=="PHUT","未知图像资源签名");
                long id=Num(2), name=Num(1);
                Skip(name+((name+1)&1));
                long at=P,n=Num(4),data=P,after=End(n+(n&1));
                if(id==1060 && sig=="8BIM" && n>0) {
                    var old=new Snapshot(result);
                    result.Packets++;
                    Xmp.Scan(f,data,n,result,token);
                    Resize(old,at,4,data,n,2);
                }
                P=after;
            }
            Resize(before,pos,4,start,len,1);
            limit=outer;
        }
        bool BlockFits(long at,int w) {
            long n=Peek(at,w);
            if(n<0 || n>limit-(at+w)) return false;
            long pad=(-n)&3;
            if(pad>limit-(at+w)-n) return false;
            return Lands(at+w+n+pad);
        }
        void Blocks(int width,int depth) {
            while(P<limit) {
                token.ThrowIfCancellationRequested();
                if(limit-P<12) { while(P<limit) Require(Num(1)==0,"未识别的区段尾部"); break; }
                string sig=Key(), key=Key();
                Require(sig=="8BIM" || sig=="8B64","附加图层签名无效");
                long at=P;
                int bytes;
                if(sig=="8B64" || (width==8 && LongKeys.Contains("|"+key+"|"))) bytes=8;
                else if(width==4) bytes=4;
                else if(BlockFits(at,4)) bytes=4;
                else if(BlockFits(at,8)) bytes=8;
                else bytes=4;
                P=at;
                long n=Num(bytes),data=P,after=End(n+((-n)&3));
                if(key=="lnk2" || key=="lnkD" || key=="lnk3" || key=="lnkE") {
                    var old=new Snapshot(result);
                    long outer=limit;
                    limit=End(n);
                    while(P<limit) {
                        token.ThrowIfCancellationRequested();
                        if(limit-P<8) {while(P<limit) Require(Num(1)==0,"对象尾部异常");break;}
                        Record(depth);
                    }
                    limit=outer;
                    Resize(old,at,bytes,data,n,4);
                }
                P=after;
            }
        }

        sealed class UnknownDescriptor:Exception {}
        void Unicode() { Skip(Num(4)*2); }
        void Id() {long n=Num(4);Skip(n==0?4:n);}
        void Descriptor(int depth) {
            Unicode(); Id();
            Items(depth,true);
        }
        void Items(int depth,bool keys) {
            long count=Num(4);
            Require(depth<64 && count<=1000000,"描述符超出限制");
            while(count-->0) {
                token.ThrowIfCancellationRequested();
                if(keys) Id();
                switch(Key()) {
                    case "Objc":case "GlbO": Descriptor(depth+1);break;
                    case "VlLs": Items(depth+1,false);break;
                    case "TEXT": Unicode();break;
                    case "bool": Skip(1);break;
                    case "long": Skip(4);break;
                    case "doub":case "comp":Skip(8);break;
                    case "UnFl":Skip(4);Skip(Num(4)*8);break;
                    case "UntF": Skip(12);break;
                    case "enum": Id(); Id();break;
                    case "type":case "GlbC": Unicode(); Id();break;
                    case "alis":case "tdta":case "Pth ": Skip(Num(4));break;
                    default: throw new UnknownDescriptor();
                }
            }
        }
        void Record(int depth) {
            long outer=limit,at=P,n=Num(8),body=P;
            if(n==0 && P==limit) return;
            long after=End(n+((-n)&3));
            limit=End(n);
            var old=new Snapshot(result);
            try {
                string kind=Key();
                if(kind!="liFD") {
                    result.Skip(kind=="liFE"?"外部链接":kind=="liFA"?"别名":"未知对象");return;
                }
                long version=Num(4);
                if(version<1 || version>8) {result.Skip("未知对象版本");return;}
                Skip(Num(1)); Unicode();
                string type=Key(); Skip(4);
                long sizeAt=P,size=Num(8);
                if(type!="8BPS" && type!="8BPB" && type!="    " && type!="\0\0\0\0") {
                    result.Skip("非 PSD/PSB");return;
                }
                long flag=Num(1);
                if(flag==1) {
                    if(Num(4)!=16) {result.Skip("未知描述符版本");return;}
                    try {Descriptor(0);} catch(UnknownDescriptor) {result.Skip("不支持的描述符");return;}
                } else if(flag!=0) {result.Skip("未知对象标记");return;}
                long data=P;
                limit=End(size);
                if(size<4 || Key()!="8BPS") {result.Skip("非 PSD/PSB 数据");return;}
                P=data;
                Document(depth+1);
                Resize(old,sizeAt,8,data,size,1);
                Resize(old,at,8,body,n,4);
            } finally {limit=outer; P=after;}
        }
    }
}
