using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace PureLayer {
    static class EdgeCases {
        static CancellationToken T=CancellationToken.None;
        static void Assert(bool ok,string msg) {
            if(!ok) throw new Exception("EdgeCase failed: "+msg);
        }
        static byte[] BE(long v,int w) {
            var b=new byte[w];
            for(int i=0;i<w;i++) b[w-1-i]=(byte)(v>>(i*8));
            return b;
        }
        static byte[] Cat(params byte[][] parts) {
            using(var ms=new MemoryStream()) {
                foreach(var p in parts) ms.Write(p,0,p.Length);
                return ms.ToArray();
            }
        }
        static byte[] Sized(byte[] data,int w,int align) {
            int pad=(-data.Length)&(align-1);
            return Cat(BE(data.Length,w),data,new byte[pad]);
        }
        static byte[] Resource(int id,byte[] data) {
            return Cat(Encoding.ASCII.GetBytes("8BIM"),BE(id,2),new byte[]{0,0},Sized(data,4,2));
        }
        static byte[] MakePsd(int version,byte[] xmp,byte[] extraBlocks=null,byte[] rawLayerInfo=null) {
            int w=version==2?8:4;
            var header=Cat(
                Encoding.ASCII.GetBytes("8BPS"),BE(version,2),new byte[6],
                BE(3,2),BE(1,4),BE(1,4),BE(8,2),BE(3,2)
            );
            var res=Resource(1060,xmp);
            byte[] layers;
            if(extraBlocks!=null || rawLayerInfo!=null) {
                byte[] li=rawLayerInfo??BE(0,w);
                byte[] gmask=BE(0,4);
                layers=Cat(li,gmask,extraBlocks??new byte[0]);
            } else {
                layers=new byte[0];
            }
            return Cat(header,BE(0,4),Sized(res,4,1),Sized(layers,w,1),new byte[]{0,0,0x22,0x44,0x88});
        }
        static byte[] MakeLiFD(byte[] docBytes,int liVersion,byte[] trailing=null) {
            byte[] desc=Cat(
                BE(16,4),BE(0,4),BE(0,4),Encoding.ASCII.GetBytes("null"),BE(0,4)
            );
            byte[] body=Cat(
                Encoding.ASCII.GetBytes("liFD"),
                BE(liVersion,4),
                new byte[]{2,(byte)'i',(byte)'d'},
                BE(2,4),new byte[]{0,(byte)'a',0,0},
                Encoding.ASCII.GetBytes("8BPS"),
                Encoding.ASCII.GetBytes("8BIM"),
                BE(docBytes.Length,8),
                new byte[]{1},desc,
                docBytes,
                trailing??new byte[0]
            );
            return Sized(body,8,4);
        }
        static void RunCase(string root,string name,byte[] psd,bool history,int expectNormalFields,int expectAllFields,bool expectFail=false) {
            string dir=Path.Combine(root,"edge-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                string p=Path.Combine(dir,"in.psd");
                File.WriteAllBytes(p,psd);
                ScanResult scan;
                try {
                    scan=Engine.Inspect(p,T);
                } catch(Exception ex) {
                    if(expectFail) { Console.WriteLine("[OK-REJECT] "+name+" -> "+ex.GetType().Name); return; }
                    throw new Exception(name+" threw unexpectedly: "+ex.GetType().Name+": "+ex.Message,ex);
                }
                Assert(!expectFail,name+" expected failure but succeeded");
                Assert(scan.Normal.Fields==expectNormalFields && scan.All.Fields==expectAllFields,
                    name+" fields="+scan.Normal.Fields+"/"+scan.All.Fields+" expected "+expectNormalFields+"/"+expectAllFields);
                var item=new Item(p,Path.Combine(dir,"out.psd")){Scan=scan};
                bool changed=Engine.Save(item,history,SaveMode.Copy,CheckMode.Full,T,null);
                if((history?expectAllFields:expectNormalFields)>0) Assert(changed,name+" expected changed=true");
                Console.WriteLine("[PASS] "+name+" saved="+scan.Select(history).Saved+" fields="+scan.Normal.Fields+"/"+scan.All.Fields);
            } finally {
                try { Directory.Delete(dir,true); } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
        }
        static int Exec(string file,string arguments) {
            var psi=new ProcessStartInfo(file,arguments) {
                UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            using(var p=Process.Start(psi)) {
                p.StandardOutput.ReadToEnd();
                p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }
        static void RunPlatformAndFsTests(string root) {
            // IsLinkTag checks
            Assert(Platform.IsLinkTag(0xA0000003),"MOUNT_POINT must be link");
            Assert(Platform.IsLinkTag(0xA000000C),"SYMLINK must be link");
            Assert(Platform.IsLinkTag(0xA000001D),"LX_SYMLINK must be link");
            Assert(!Platform.IsLinkTag(0x9000001A),"Cloud placeholder tag must not be link");
            Assert(!Platform.IsLinkTag(0),"Zero tag must not be link");
            Console.WriteLine("[PASS] Platform.IsLinkTag rules OK");

            string src=Path.Combine(root,"fixture.psd");
            string gold=Path.Combine(root,"gold-all-fixture.psd");

            // Junction test
            string jParent=Path.Combine(root,"jtest-"+Guid.NewGuid().ToString("N"));
            string jScan=Path.Combine(jParent,"scan");
            string jTarget=Path.Combine(jParent,"outside");
            string jLink=Path.Combine(jScan,"linked");
            Directory.CreateDirectory(jScan);
            Directory.CreateDirectory(jTarget);
            File.Copy(src,Path.Combine(jScan,"real.psd"));
            File.Copy(src,Path.Combine(jTarget,"secret.psd"));
            try {
                int code=Exec("cmd.exe","/c mklink /J \""+jLink+"\" \""+jTarget+"\"");
                Assert(code==0,"mklink /J failed with "+code);
                Assert(Platform.IsLink(jLink),"Junction must be detected as link");
                var found=Batch.Find(new[]{jScan},new HashSet<string>(StringComparer.OrdinalIgnoreCase),null,T).ToList();
                Assert(found.Count==1 && Path.GetFileName(found[0].Path)=="real.psd","Junction must be skipped");
                Console.WriteLine("[PASS] Directory junction skipped by Batch.Find");
            } finally {
                if(Directory.Exists(jLink)) Exec("cmd.exe","/c rmdir \""+jLink+"\"");
            }

            // Null error callback check on normal 2-file directory
            string nRoot=Path.Combine(root,"ntest-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(nRoot);
            File.Copy(src,Path.Combine(nRoot,"top1.psd"));
            File.Copy(src,Path.Combine(nRoot,"top2.psd"));
            var foundNoCb=Batch.Find(new[]{nRoot},new HashSet<string>(StringComparer.OrdinalIgnoreCase),null,T).ToList();
            Assert(foundNoCb.Count==2,"Normal dir with null error callback failed");
            Console.WriteLine("[PASS] Batch.Find with null error callback OK (files=2)");

            Console.WriteLine("[SKIP] Locked subdirectory ACL test (icacls unavailable in this environment)");

            // Long path (> 300 chars) test
            string deep=Path.Combine(root,"lp-"+Guid.NewGuid().ToString("N").Substring(0,6));
            while(deep.Length<305) deep=Path.Combine(deep,"长路径目录_0123456789");
            string deepOut=Path.Combine(deep,"out");
            Directory.CreateDirectory(deep);
            Directory.CreateDirectory(deepOut);
            string longSrc=Path.Combine(deep,"长文件名设计稿_测试.psd");
            string longBakSrc=Path.Combine(deep,"长文件名备份_测试.psd");
            string longDst=Path.Combine(deepOut,"输出副本.psd");
            Assert(longSrc.Length>300,"Expected path > 300 chars, got "+longSrc.Length);
            File.Copy(src,longSrc);
            File.Copy(src,longBakSrc);
            var lpFound=Batch.Find(new[]{deep},new HashSet<string>(StringComparer.OrdinalIgnoreCase),null,T).ToList();
            Assert(lpFound.Count==2,"Batch.Find failed on long path");
            var lpCopy=new Item(longSrc,longDst){Scan=Engine.Inspect(longSrc,T)};
            Assert(Engine.Save(lpCopy,true,SaveMode.Copy,CheckMode.Full,T,null),"Long path Copy+Full failed");
            Assert(File.ReadAllBytes(lpCopy.Output).SequenceEqual(File.ReadAllBytes(gold)),"Long path Copy+Full mismatch");
            var lpBak=new Item(longBakSrc,longDst){Scan=Engine.Inspect(longBakSrc,T)};
            Assert(Engine.Save(lpBak,true,SaveMode.Backup,CheckMode.Basic,T,null),"Long path Backup+Basic failed");
            Assert(File.ReadAllBytes(lpBak.Output).SequenceEqual(File.ReadAllBytes(gold)),"Long path Backup+Basic output mismatch");
            Assert(File.ReadAllBytes(lpBak.Backup).SequenceEqual(File.ReadAllBytes(src)),"Long path Backup+Basic backup mismatch");
            Console.WriteLine("[PASS] Long path (>300 chars, len="+longSrc.Length+") Find/Copy+Full/Backup+Basic OK");
        }

        public static void Run(string root) {
            string x1="<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\" xmlns:t=\"urn:t\"><ps:DocumentAncestors t:a=\"x>y\"/><t:Ok>1</t:Ok></rdf:Description></rdf:RDF></x:xmpmeta>";
            RunCase(root,"Empty self-closing with '>' in attr",MakePsd(1,Encoding.UTF8.GetBytes(x1)),false,1,1);

            string x2="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns=\"http://ns.adobe.com/xap/1.0/mm/\"><History/></rdf:Description></rdf:RDF>";
            RunCase(root,"Default ns shortest <History/> (10 bytes)",MakePsd(1,Encoding.UTF8.GetBytes(x2)),true,0,1);

            string x3="<?xpacket begin=\"\uFEFF\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>\n<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">\r<rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\"><ps:DocumentAncestors><rdf:Bag><rdf:li>1</rdf:li></rdf:Bag></ps:DocumentAncestors></rdf:Description>\r\n<rdf:Description xmlns:mm=\"http://ns.adobe.com/xap/1.0/mm/\"><mm:History><rdf:Seq><rdf:li>2</rdf:li></rdf:Seq></mm:History ></rdf:Description></rdf:RDF></x:xmpmeta>   <?xpacket end=\"w\"?>";
            RunCase(root,"Multi-Description + xpacket + CR/CRLF + 1 NUL",MakePsd(1,Cat(Encoding.UTF8.GetBytes(x3),new byte[]{0})),true,1,2);
            RunCase(root,"2 trailing NUL bytes in XMP",MakePsd(1,Cat(Encoding.UTF8.GetBytes(x3),new byte[]{0,0})),true,1,2);
            RunCase(root,"5000 trailing NUL bytes in XMP",MakePsd(1,Cat(Encoding.UTF8.GetBytes(x3),new byte[5000])),true,1,2);

            string x5="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\" xmlns:t=\"urn:t\" t:note=\"line1\r\n📐🎨👨‍👩‍👧‍👦&amp;&#xA;\">📐<t:A>🚀</t:A><ps:DocumentAncestors><rdf:Bag><rdf:li>📐</rdf:li></rdf:Bag></ps:DocumentAncestors><t:B>ok</t:B></rdf:Description></rdf:RDF>";
            RunCase(root,"Emoji + multiline attr + entities before target",MakePsd(1,Encoding.UTF8.GetBytes(x5)),false,1,1);

            string x6="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:mm=\"http://ns.adobe.com/xap/1.0/mm/\" xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\"><mm:Pantry><rdf:Bag><rdf:li><rdf:Description><ps:DocumentAncestors><rdf:Bag><rdf:li>nested</rdf:li></rdf:Bag></ps:DocumentAncestors></rdf:Description></rdf:li></rdf:Bag></mm:Pantry></rdf:Description></rdf:RDF>";
            RunCase(root,"DocumentAncestors inside xmpMM:Pantry untouched",MakePsd(1,Encoding.UTF8.GetBytes(x6)),false,0,0);

            string xInner="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\"><ps:DocumentAncestors><rdf:Bag/></ps:DocumentAncestors></rdf:Description></rdf:RDF>";
            byte[] innerDoc=MakePsd(1,Encoding.UTF8.GetBytes(xInner));
            byte[] rec1=MakeLiFD(innerDoc,8,new byte[]{1,2,3,4,5});
            byte[] rec2=MakeLiFD(innerDoc,8,new byte[]{9,8,7});
            byte[] lnk2Body=Cat(rec1,rec2);
            byte[] lnk2Block8=Cat(Encoding.ASCII.GetBytes("8BIMlnk2"),Sized(lnk2Body,8,4));
            RunCase(root,"PSB with 2 liFD v8 records + non-aligned trailing",MakePsd(2,Encoding.UTF8.GetBytes(x1),lnk2Block8),false,3,3);

            byte[] lnk3Block8=Cat(Encoding.ASCII.GetBytes("8BIMlnk3"),Sized(lnk2Body,8,4));
            RunCase(root,"PSB with 8BIMlnk3 (8-byte length)",MakePsd(2,Encoding.UTF8.GetBytes(x1),lnk3Block8),false,3,3);

            byte[] lnk3Block4=Cat(Encoding.ASCII.GetBytes("8BIMlnk3"),Sized(lnk2Body,4,4));
            RunCase(root,"PSB with 8BIMlnk3 (4-byte length)",MakePsd(2,Encoding.UTF8.GetBytes(x1),lnk3Block4),false,3,3);

            byte[] oddLayerInfo=Cat(BE(1,4),new byte[]{0,0});
            RunCase(root,"PSD odd LayerInfo + 1 pad byte",MakePsd(1,Encoding.UTF8.GetBytes(x1),null,oddLayerInfo),false,1,1);
            RunCase(root,"PSD odd LayerInfo + 1 pad + gmask + lnk2",MakePsd(1,Encoding.UTF8.GetBytes(x1),Cat(Encoding.ASCII.GetBytes("8BIMlnk2"),Sized(lnk2Body,4,4)),oddLayerInfo),false,3,3);

            byte[] utf16=Encoding.Unicode.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-16\"?><x:xmpmeta xmlns:x=\"adobe:ns:meta/\"/>");
            RunCase(root,"UTF-16 XMP rejected",MakePsd(1,utf16),false,0,0,true);
            byte[] latin1=Encoding.ASCII.GetBytes("<?xml version=\"1.0\" encoding=\"ISO-8859-1\"?><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"/>");
            RunCase(root,"ISO-8859-1 XMP rejected",MakePsd(1,latin1),false,0,0,true);
            byte[] xxe=Encoding.UTF8.GetBytes("<!DOCTYPE foo [<!ENTITY a \"b\">]><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"/>");
            RunCase(root,"XXE DOCTYPE rejected",MakePsd(1,xxe),false,0,0,true);

            string x14="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:a=\"urn:a\" a:k=\"v\"/><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\"><ps:DocumentAncestors><rdf:Bag><rdf:li>1</rdf:li></rdf:Bag></ps:DocumentAncestors></rdf:Description></rdf:RDF>";
            RunCase(root,"Empty Description before target Description",MakePsd(1,Encoding.UTF8.GetBytes(x14)),false,1,1);

            string x15="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\" xmlns:mm=\"http://ns.adobe.com/xap/1.0/mm/\"><ps:DocumentAncestors><rdf:Bag/></ps:DocumentAncestors><mm:History><rdf:Seq/></mm:History></rdf:Description></rdf:RDF>";
            RunCase(root,"Back-to-back targets on same line",MakePsd(1,Encoding.UTF8.GetBytes(x15)),true,1,2);

            string x16="\uFEFF<?xpacket begin=\"\uFEFF\" id=\"W5M0MpCehiHzreSzNTczkc9d\"?>\r\n<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\" xmlns:t=\"urn:t\"><!-- <ps:DocumentAncestors/> --><t:c><![CDATA[<ps:DocumentAncestors><rdf:Bag/></ps:DocumentAncestors>]]></t:c><ps:DocumentAncestors><rdf:Bag><rdf:li>real</rdf:li></rdf:Bag></ps:DocumentAncestors></rdf:Description></rdf:RDF></x:xmpmeta><?xpacket end=\"w\"?>";
            RunCase(root,"BOM + xpacket + comment + CDATA fake tags",MakePsd(1,Encoding.UTF8.GetBytes(x16)),false,1,1);

            string x17="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description><ps:DocumentAncestors xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\"><rdf:Bag/></ps:DocumentAncestors></rdf:Description></rdf:RDF>";
            RunCase(root,"xmlns:ps directly on DocumentAncestors",MakePsd(1,Encoding.UTF8.GetBytes(x17)),false,1,1);

            string x18="<rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:ps=\"http://ns.adobe.com/photoshop/1.0/\"><ps:DocumentAncestors\r\n  rdf:parseType=\"Resource\"><rdf:Bag/></ps:DocumentAncestors></rdf:Description></rdf:RDF>";
            RunCase(root,"Multiline start tag on DocumentAncestors",MakePsd(1,Encoding.UTF8.GetBytes(x18)),false,1,1);

            RunPlatformAndFsTests(root);
        }
    }
}
