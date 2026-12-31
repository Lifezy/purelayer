using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;

namespace PureLayer {
    enum SaveMode { Copy, Backup, Replace }
    enum CheckMode { Off, Basic, Full }
    sealed class Item {
        public string Path { get; set; }
        public string Destination { get; set; }
        public string Output { get; set; }
        public string Backup { get; set; }
        public string Error { get; set; }
        public string Status { get; set; }
        public ScanResult Scan { get; set; }
        public bool WithHistory { get; set; }
        public Item(string path,string destination) {
            Path=path; Destination=destination; Status="等待扫描";
        }
    }
    static class Engine {
        static FileStream Open(string path) {
            return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536);
        }
        public static ScanResult Inspect(string path,CancellationToken token) {
            using(var input=Open(path)) {
                var r=Reader.Inspect(input,token);
                r.Modified=File.GetLastWriteTimeUtc(path);
                return r;
            }
        }
        static void Match(Item job) {
            var f=new FileInfo(job.Path);
            if(!f.Exists || f.LastWriteTimeUtc!=job.Scan.Modified || f.Length!=job.Scan.Size)
                throw new IOException("源文件已变化，请重新扫描");
        }
        // Replay the same edit schedule against a fresh stream for verification.
        // All other bytes, including metadata, must compare equal.
        internal static void Transfer(Stream source,Stream output,Plan plan,bool compare,CancellationToken token,Action<long> report) {
            byte[] a=new byte[524288],b=compare?new byte[a.Length]:null;
            source.Position=0;
            int index=0;
            long sent=0;
            while(true) {
                token.ThrowIfCancellationRequested();
                Change edit=index==plan.Edits.Count?null:plan.Edits[index++];
                long stop=edit==null?source.Length:edit.Offset;
                while(source.Position<stop) {
                    token.ThrowIfCancellationRequested();
                    int n=source.Read(a,0,(int)Math.Min(a.Length,stop-source.Position));
                    if(n==0) throw new EndOfStreamException();
                    Put(output,a,b,n);
                    sent+=n;
                    if(report!=null) report(sent);
                }
                if(edit==null) break;
                source.Position=edit.Offset+edit.Remove;
                Put(output,edit.Insert,b,edit.Insert.Length);
            }
            if(output.Position!=source.Length-plan.Saved || output.Length!=output.Position)
                throw new InvalidDataException("写入长度不符");
        }
        static void Put(Stream output,byte[] a,byte[] b,int n) {
            if(n==0)return;
            if(b==null){output.Write(a,0,n);return;}
            int done=0;
            while(done<n) {
                int got=output.Read(b,done,n-done);
                if(got==0) throw new EndOfStreamException();
                done+=got;
            }
            for(int i=0;i<n;i++) if(a[i]!=b[i]) throw new InvalidDataException("字节比对失败 @"+(output.Position-n+i));
        }
        static string Unique(string dest) {
            string path=dest;
            for(int i=2;File.Exists(path)||Directory.Exists(path);i++) {
                path=Path.Combine(Path.GetDirectoryName(dest),Path.GetFileNameWithoutExtension(dest)+" ("+i+")"+Path.GetExtension(dest));
                if(i>100000) throw new IOException("同名文件过多");
            }
            return path;
        }
        static void Verify(Stream source,string temp,ScanResult r,bool history,CheckMode check,CancellationToken token,Action<long> report) {
            using(var output=Open(temp)) {
                var after=Reader.Inspect(output,token);
                if(after.Documents!=r.Documents || after.Packets!=r.Packets || after.Skipped!=r.Skipped ||
                   after.Select(history).Fields!=0 || (!history && after.All.Fields!=r.All.Fields-r.Normal.Fields))
                    throw new InvalidDataException("结构或字段校验未通过");
                if(check==CheckMode.Full) {
                    output.Position=0;
                    Transfer(source,output,r.Select(history),true,token,report);
                }
            }
        }
        public static bool Save(Item job,bool history,SaveMode mode,CheckMode check,CancellationToken token,Action<int> progress) {
            token.ThrowIfCancellationRequested();
            Match(job);
            var plan=job.Scan.Select(history);
            if(plan.Saved<=0) return false;
            bool copy=mode==SaveMode.Copy;
            if(!copy) {
                var attrs=File.GetAttributes(job.Path);
                if((attrs & FileAttributes.ReadOnly)!=0 || ((attrs & FileAttributes.ReparsePoint)!=0 && Platform.IsLink(job.Path)))
                    throw new IOException("无法替换只读文件或链接");
            }
            string dir=Path.GetDirectoryName(copy?job.Destination:job.Path);
            Directory.CreateDirectory(dir);
            string tmp=Path.Combine(dir,".purelayer-"+Guid.NewGuid().ToString("N")+".tmp");
            long size=job.Scan.Size-plan.Saved;
            bool own=false;
            try {
                using(var source=Open(job.Path)) {
                    Match(job);
                    int cut=check==CheckMode.Full?50:96;
                    using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536)) {
                        own=true;
                        Transfer(source,output,plan,false,token,progress==null?null:(Action<long>)(n=>progress((int)(n*cut/size))));
                        output.Flush(true);
                    }
                    if(check!=CheckMode.Off) Verify(source,tmp,job.Scan,history,check,token,
                        progress==null?null:(Action<long>)(n=>progress(50+(int)(n*49/size))));
                }
                token.ThrowIfCancellationRequested();
                if(copy) {
                    string path=Unique(job.Destination);
                    File.Move(tmp,path);
                    job.Output=path;
                } else {
                    string backup=mode==SaveMode.Backup?Unique(job.Path+".bak"):null;
                    Match(job);
                    File.Replace(tmp,job.Path,backup);
                    job.Output=job.Path; job.Backup=backup;
                }
                own=false;
                return true;
            } finally {
                if(own) {try {File.Delete(tmp);} catch(IOException) {} catch(UnauthorizedAccessException) {}}
            }
        }
    }

    static class Batch {
        static void Report(Action<string> error,string path,Exception e) {
            if(error!=null) error(path+" · "+e.Message);
        }
        public static IEnumerable<Item> Find(string[] paths,HashSet<string> seen,Action<string> error,CancellationToken token) {
            foreach(string arg in paths) {
                token.ThrowIfCancellationRequested();
                string root=Path.GetFullPath(arg);
                if(!Directory.Exists(root)) {
                    if(Supported(root) && seen.Add(root))
                        yield return new Item(root,Path.Combine(Path.GetDirectoryName(root),"瘦身副本",Path.GetFileName(root)));
                    continue;
                }
                var folders=new Stack<string>();
                folders.Push(root);
                string prefix=root.TrimEnd('\\')+"\\";
                string target=Path.Combine(root,"瘦身副本");
                while(folders.Count!=0) {
                    token.ThrowIfCancellationRequested();
                    string folder=folders.Pop();
                    string[] subs;
                    try {
                        subs=Directory.GetDirectories(folder);
                    } catch(Exception e) {
                        if(!(e is IOException || e is UnauthorizedAccessException)) throw;
                        Report(error,folder,e); continue;
                    }
                    foreach(var sub in subs) {
                        token.ThrowIfCancellationRequested();
                        if(Path.GetFileName(sub).Equals("瘦身副本",StringComparison.OrdinalIgnoreCase)) continue;
                        try {
                            var attrs=File.GetAttributes(sub);
                            if((attrs & FileAttributes.ReparsePoint)!=0 && Platform.IsLink(sub)) continue;
                            folders.Push(sub);
                        } catch(Exception e) {
                            if(!(e is IOException || e is UnauthorizedAccessException)) throw;
                            Report(error,sub,e);
                        }
                    }
                    string[] files;
                    try {
                        files=Directory.GetFiles(folder);
                    } catch(Exception e) {
                        if(!(e is IOException || e is UnauthorizedAccessException)) throw;
                        Report(error,folder,e); files=new string[0];
                    }
                    foreach(var file in files) {
                        token.ThrowIfCancellationRequested();
                        if(Supported(file) && seen.Add(file))
                            yield return new Item(file,Path.Combine(target,file.Substring(prefix.Length)));
                    }
                }
            }
        }
        static bool Supported(string s) {
            string x=Path.GetExtension(s);
            return (x.Equals(".psb",StringComparison.OrdinalIgnoreCase)||x.Equals(".psd",StringComparison.OrdinalIgnoreCase));
        }
    }
}
