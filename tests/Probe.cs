using System;
using System.IO;
using System.Threading;
namespace PureLayer {
 class Probe {
    static int Main(string[] args) {
        Platform.EnableLongPaths();
        try {
            foreach(string path in args)
            using(var f=File.OpenRead(path)) {
                var r=Reader.Inspect(f,CancellationToken.None);
                Console.WriteLine("{0} fields={1}/{2}, save={3}/{4}, size={5}",r.Details(),r.Normal.Fields,r.All.Fields,r.Normal.Saved,r.All.Saved,r.Size);
            }
            return 0;
        } catch(Exception e) { Console.WriteLine(e);return 1; }
    }
 }
}
