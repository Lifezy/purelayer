using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Linq;

namespace PureLayer {
    class Check {
        static CancellationToken T=CancellationToken.None;
        static void Assert(bool ok,string s) { if(!ok)throw new Exception(s); }
        static void Equal(string file,string expected) {
            Assert(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(expected)),file+" differs from fixture");
        }
        static int Main(string[] args) {
            Platform.EnableLongPaths();
            Console.OutputEncoding=new UTF8Encoding(false);
            try {
                string root=Path.GetFullPath(args[0]);
                if(!File.Exists(Path.Combine(root,"test-only.flag")))throw new IOException("Fixture directory required");
                foreach(string arg in args.Skip(1)) {
                    string file=Path.Combine(root,Path.GetFileName(arg));
                    if(!File.Exists(file)) throw new IOException("Missing test "+file);
                    var timer=Stopwatch.StartNew();
                    var scan=Engine.Inspect(file,T);
                    Console.WriteLine("{0} size={1} {2} fields={3}/{4} predicted={5}/{6} scan={7}ms",arg,scan.Size,scan.Details(),scan.Normal.Fields,scan.All.Fields,scan.Normal.Saved,scan.All.Saved,timer.ElapsedMilliseconds);
                    foreach(bool all in new[]{false,true}) {
                        var item=new Item(file,Path.Combine(root,(all?"all-":"base-")+arg));
                        item.Scan=scan;
                        bool changed=Engine.Save(item,all,SaveMode.Copy,CheckMode.Full,T,null);
                        Assert(changed==(scan.Select(all).Saved>0),"save");
                        if(!changed) { Console.WriteLine("  No changes, no output");continue; }
                        var again=Engine.Inspect(item.Output,T);
                        long actual=scan.Size-again.Size;
                        Assert(actual==scan.Select(all).Saved && again.Select(all).Saved==0,"roundtrip");
                        if(arg.StartsWith("fixture")) Equal(item.Output,Path.Combine(root,(all?"gold-all-":"gold-base-")+arg));
                        Console.WriteLine("  {0} actual={1}, second pass=0, full byte check OK elapsed={2}ms peak={3} MiB",all?"both":"ancestors",actual,timer.ElapsedMilliseconds,Process.GetCurrentProcess().PeakWorkingSet64/1048576);
                    }
                }
                if(File.Exists(Path.Combine(root,"fixture.psd"))) {
                    BasicTests(root);
                    EdgeCases.Run(root);
                }
                Console.WriteLine("PASS");return 0;
            } catch(Exception e){ Console.WriteLine(e);return 1; }
        }
        static void BasicTests(string root) {
            string src=Path.Combine(root,"fixture.psd");
            string dest=Path.Combine(root,"output.psd");
            foreach(SaveMode mode in Enum.GetValues(typeof(SaveMode)))
            foreach(CheckMode level in Enum.GetValues(typeof(CheckMode))) {
                string copy=Path.Combine(root,mode+"-"+level+".psd");
                File.Copy(src,copy);
                var j=new Item(copy,dest){Scan=Engine.Inspect(copy,T)};
                Assert(Engine.Save(j,true,mode,level,T,null),"save mode");
                Equal(j.Output,Path.Combine(root,"gold-all-fixture.psd"));
                if(mode==SaveMode.Backup) Equal(j.Backup,src);
                if(mode==SaveMode.Copy) Equal(copy,src);
            }
            Console.WriteLine("3 save modes x 3 verification levels, backup and collision handling OK");
            foreach(var bad in Directory.GetFiles(root,"bad*")) {
                bool rejected=false;
                try{Engine.Inspect(bad,T);}catch(Exception e){Console.WriteLine("Rejected {0} ({1})",Path.GetFileName(bad),e.GetType().Name);rejected=true;}
                Assert(rejected,"bad input accepted");
            }
            string changed=Path.Combine(root,"changed.psd");
            File.Copy(src,changed);
            var stale=new Item(changed,dest){Scan=Engine.Inspect(changed,T)};
            File.AppendAllText(changed,"!");
            try {Engine.Save(stale,false,SaveMode.Replace,CheckMode.Off,T,null);throw new Exception("stale");}catch(IOException){}
            string batch=Path.Combine(root,"batch"),sub=Path.Combine(batch,"sub");
            Directory.CreateDirectory(sub);
            File.Copy(src,Path.Combine(batch,"a.psd")); File.Copy(src,Path.Combine(sub,"a.PSD"));
            var jobs=Batch.Find(new[]{batch,sub,Path.Combine(sub,"a.PSD")},new HashSet<string>(StringComparer.OrdinalIgnoreCase),msg=>{throw new Exception(msg);},T).ToArray();
            Assert(jobs.Length==2 && jobs[0].Destination!=jobs[1].Destination,"batch");
            foreach(var job in jobs) {
                job.Scan=Engine.Inspect(job.Path,T);
                Engine.Save(job,false,SaveMode.Copy,CheckMode.Basic,T,null);
                Equal(job.Output,Path.Combine(root,"gold-base-fixture.psd"));
            }
            Assert(Batch.Find(new[]{batch},new HashSet<string>(),null,T).Count()==2,"output folder");
            var cancel=new CancellationTokenSource();
            try {Engine.Save(jobs[0],true,SaveMode.Replace,CheckMode.Full,cancel.Token,n=>cancel.Cancel());throw new Exception("cancel");}catch(OperationCanceledException){}
            Equal(jobs[0].Path,src);
            Assert(Directory.GetFiles(batch,"*.tmp").Length==0,"temp");
            Console.WriteLine("Stale source, recursion, deduplication, cancellation OK");
            Assert(jobs[0].Scan.Documents==3 && jobs[0].Scan.Skipped==4,"embedded objects");
            var locked=new Item(src,dest){Scan=Engine.Inspect(src,T)};
            using(var hold=File.Open(src,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                try {Engine.Save(locked,false,SaveMode.Backup,CheckMode.Full,T,null);throw new Exception("locked replacement");}
                catch(IOException) {}
            }
            Equal(src,Path.Combine(root,"Backup-Full.psd.bak"));
            try {
                Engine.Save(locked,true,SaveMode.Copy,CheckMode.Full,T,n=>{throw new IOException("simulated disk full");});
                throw new Exception("unhandled failure");
            } catch(IOException){}
            Assert(Directory.GetFiles(root,"*.tmp").Length==0,"failed temp cleanup");
            Equal(src,Path.Combine(root,"Backup-Full.psd.bak"));
            Console.WriteLine("Array descriptor, locked file and injected I/O failure OK");
        }
    }
}
