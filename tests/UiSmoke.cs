using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;

static class UiSmoke {
    static Form window;
    static string root;
    static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static T Get<T>(string key) { return (T)window.GetType().GetField(key,flags).GetValue(window); }
    static object GetProp(object target,string prop) {
        return target.GetType().GetProperty(prop,flags).GetValue(target,null);
    }
    static void SetProp(string field,string prop,object val) {
        object obj=Get<object>(field);
        obj.GetType().GetProperty(prop,flags).SetValue(obj,val,null);
    }
    static void ClickBtn(string key) {
        object btn=Get<object>(key);
        btn.GetType().GetMethod("PerformClick",flags).Invoke(btn,null);
    }
    static string Summary() { return (string)GetProp(window,"SummaryText"); }
    static string Status() { return (string)GetProp(window,"StatusText"); }
    static void Tick() { Application.DoEvents(); Thread.Sleep(20); }
    static void Wait() {
        var w=Stopwatch.StartNew();
        do { Tick(); if(w.ElapsedMilliseconds>12000) throw new Exception("UI timeout"); } while(Get<bool>("busy"));
        Tick();
    }
    static void Capture(string file) {
        window.Refresh(); Tick();
        using(var b=new Bitmap(window.Width,window.Height)) {
            window.DrawToBitmap(b,new Rectangle(Point.Empty,window.Size));
            b.Save(Path.Combine(root,file+".png"));
        }
        Console.WriteLine(file+" "+Summary()+" / "+Status());
    }
    static void Assert(bool ok,string msg) { if(!ok) throw new Exception("UI assertion failed: "+msg); }
    [STAThread] static int Main(string[] args) {
        Console.OutputEncoding=new UTF8Encoding(false);
        var timer=Stopwatch.StartNew();
        root=Path.GetFullPath(args[0]);
        try {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException+=(s,e)=>{ Console.WriteLine(e.Exception); Environment.Exit(2); };
            Control.CheckForIllegalCrossThreadCalls=true;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var asm=Assembly.LoadFrom(Path.GetFullPath(@"dist\PureLayer.exe"));
            var info=FileVersionInfo.GetVersionInfo(asm.Location);
            Assert(info.ProductName=="PureLayer","ProductName");
            Assert(info.ProductVersion=="0.5.0","ProductVersion="+info.ProductVersion);
            Assert(info.ProductVersion==asm.GetName().Version.ToString(3),"AssemblyVersion");
            Assert(info.FileVersion==info.ProductVersion+".0","FileVersion");
            using(window=(Form)Activator.CreateInstance(asm.GetType("PureLayer.Window"))) {
                window.ShowInTaskbar=false;
                window.StartPosition=FormStartPosition.Manual;
                window.Location=new Point(-20000,-20000);
                window.Shown+=(s,e)=>window.BeginInvoke((Action)delegate {
                    try {
                        // 1. Dark empty state
                        window.GetType().GetMethod("ApplyTheme",flags).Invoke(window,new object[]{true});
                        Tick();
                        Assert(window.Text.StartsWith("PureLayer v"+info.ProductVersion),"window.Text");
                        Assert(Get<Label>("brand").Text=="PureLayer","brand.Text");
                        Assert(!Get<Control>("clear").Visible,"clear hidden when empty");
                        Assert(!Get<Control>("rescan").Visible,"rescan hidden when empty");
                        Assert(Get<object>("add").GetType().GetField("Kind",flags).GetValue(Get<object>("add")).ToString()=="Primary","add is Primary when empty");
                        var footerCtrl=Get<Control>("authorFooter");
                        Assert(footerCtrl.Visible,"authorFooter visible when empty");
                        Assert(!(bool)footerCtrl.GetType().GetField("Compact",flags).GetValue(footerCtrl),"authorFooter full 2-line mode at default height");
                        Assert(footerCtrl.Bottom<=Get<Control>("go").Top,"authorFooter above go button");
                        Console.WriteLine(window.Text);
                        Console.WriteLine("First layout "+timer.ElapsedMilliseconds+"ms; working set "+Process.GetCurrentProcess().WorkingSet64/1048576+" MiB");
                        Capture("empty");

                        // 2. Hover state captures (dark & light, left quick-action tile + GitHub pill hovered)
                        object drop=Get<object>("drop");
                        MethodInfo setHover=drop.GetType().GetMethod("SetHover",flags);
                        MethodInfo setFooterHover=footerCtrl.GetType().GetMethod("SetHoverLink",flags);
                        setHover.Invoke(drop,new object[]{true,0});
                        setFooterHover.Invoke(footerCtrl,new object[]{0});
                        Capture("hover");
                        window.GetType().GetMethod("ApplyTheme",flags).Invoke(window,new object[]{false});
                        Tick();
                        Capture("hover-light");
                        setHover.Invoke(drop,new object[]{false,-1});
                        setFooterHover.Invoke(footerCtrl,new object[]{-1});
                        window.GetType().GetMethod("ApplyTheme",flags).Invoke(window,new object[]{true});
                        Tick();

                        // 3. Add folder -> 2 / 3 selected
                        window.GetType().GetMethod("AddFiles",flags).Invoke(window,new object[]{new[]{root}});
                        Wait();
                        var grid=Get<DataGridView>("grid");
                        Assert(grid.Rows.Count==3,"rows==3");
                        Assert(Summary().Contains("2 / 3"),"summary 2 / 3, got "+Summary());
                        Assert(Get<Control>("go").Enabled,"go enabled");
                        Assert(Get<Control>("clear").Visible && Get<Control>("rescan").Visible,"clear/rescan visible");
                        Assert(Get<object>("add").GetType().GetField("Kind",flags).GetValue(Get<object>("add")).ToString()=="Subtle","add is Subtle with rows");
                        Capture("queue");

                        // 4. Full verify & clean ancestors only -> 已完成 2, openDir visible
                        SetProp("scope","CheckIndex",2);
                        ClickBtn("go"); Wait();
                        Assert(Summary().Contains("已完成 2"),"expected 已完成 2, got "+Summary());
                        Assert(Get<Control>("openDir").Visible,"expected openDir visible");
                        Assert(footerCtrl.Visible && footerCtrl.Bottom<=Get<Control>("openDir").Top,"authorFooter visible above openDir");

                        // 5. History toggle -> 1 / 3, dark expanded & light theme
                        SetProp("scope","HistoryChecked",true);
                        Tick();
                        Assert(Summary().Contains("1 / 3"),"expected 1 / 3, got "+Summary());
                        Capture("expanded");
                        window.GetType().GetMethod("ApplyTheme",flags).Invoke(window,new object[]{false});
                        Tick();
                        Capture("light");
                        window.GetType().GetMethod("ApplyTheme",flags).Invoke(window,new object[]{true});
                        Tick();

                        // 6. Clean remaining -> 已完成 3, 3 output files
                        Assert(Get<Control>("go").Enabled,"go enabled for history");
                        ClickBtn("go"); Wait();
                        Assert(!Get<Control>("go").Enabled,"go disabled after all done");
                        Assert(Summary().Contains("已完成 3"),"expected 已完成 3, got "+Summary());
                        Assert(Directory.GetFiles(Path.Combine(root,"瘦身副本")).Length==3,"3 output files");
                        Capture("result");

                        // 7. Remove row 0 -> 已完成 2
                        grid.ClearSelection();
                        grid.Rows[0].Selected=true;
                        window.GetType().GetMethod("RemoveSelected",flags).Invoke(window,null);
                        Tick();
                        Assert(grid.Rows.Count==2,"rows==2 after remove");
                        Assert(Summary().Contains("已完成 2"),"expected 已完成 2 after remove, got "+Summary());

                        // 8. 150% DPI scale -> go.Height == 57
                        window.GetType().GetMethod("ApplyScale",flags).Invoke(window,new object[]{1.5f});
                        window.ClientSize=new Size((int)Math.Round(1020*1.5f),(int)Math.Round(640*1.5f));
                        Tick();
                        Assert(Get<Control>("go").Height==57,"expected go.Height==57 at 150%, got "+Get<Control>("go").Height);
                        Assert(footerCtrl.Visible && footerCtrl.Bottom<=Get<Control>("openDir").Top,"authorFooter visible above openDir at 150% DPI");
                        Capture("dpi150");
                        window.GetType().GetMethod("ApplyScale",flags).Invoke(window,new object[]{1f});
                        window.ClientSize=new Size(1020,640);
                        Tick();

                        // 9. Min size capture & rescan -> 2 / 2
                        window.Size=window.MinimumSize; Tick();
                        Assert(!footerCtrl.Visible || footerCtrl.Bottom<=Get<Control>("openDir").Top,"no authorFooter overlap at min size");
                        Capture("min");
                        ClickBtn("rescan"); Wait();
                        Assert(Get<Control>("go").Enabled,"go enabled after rescan");
                        Assert(Summary().Contains("2 / 2"),"expected 2 / 2 after rescan, got "+Summary());
                        ClickBtn("clear");
                        Assert(grid.Rows.Count==0,"rows==0 after clear");
                        window.ClientSize=new Size(1020,640);
                        Tick();

                        // 10. Batch 29 files (1 bad + 28 long names) + Pivot filter + Search + SlimScroll
                        string bulk=Directory.CreateDirectory(Path.Combine(root,"batch")).FullName;
                        File.WriteAllText(Path.Combine(bulk,"00_损坏的样本.psd"),"bad");
                        string samplePsb=Path.Combine(root,"产品海报.psb");
                        for(int k=1;k<=28;k++) {
                            File.Copy(samplePsb,Path.Combine(bulk,k.ToString("00")+"_产品海报_多层嵌套的超长文件名-样本.psb"));
                        }
                        window.GetType().GetMethod("AddFiles",flags).Invoke(window,new object[]{new[]{bulk}});
                        Wait();
                        Assert(grid.Rows.Count==29,"rows==29 in batch");
                        Assert(Summary().Contains("28 / 29"),"expected 28 / 29, got "+Summary());
                        Assert((bool)GetProp(Get<object>("vScroll"),"Visible"),"vScroll should be visible for 29 rows");
                        Capture("batch");

                        // Pivot filter: Error tab (index 3) -> 1 visible row
                        SetProp("pivots","FilterIndex",3); Tick();
                        int visErr=grid.Rows.GetRowCount(DataGridViewElementStates.Visible);
                        Assert(visErr==1,"expected 1 visible error row, got "+visErr);
                        SetProp("pivots","FilterIndex",0); Tick();
                        Assert(grid.Rows.GetRowCount(DataGridViewElementStates.Visible)==29,"expected 29 visible rows");

                        // Search query: "28_" -> 1 visible row
                        SetProp("pivots","Query","28_"); Tick();
                        int visSearch=grid.Rows.GetRowCount(DataGridViewElementStates.Visible);
                        Assert(visSearch==1,"expected 1 visible row for '28_', got "+visSearch);
                        SetProp("pivots","Query",""); Tick();
                        Assert(grid.Rows.GetRowCount(DataGridViewElementStates.Visible)==29,"expected 29 rows after clearing search");

                        int vis=Math.Max(1,grid.DisplayedRowCount(false));
                        int bottomFirst=Math.Max(0,grid.RowCount-vis);
                        grid.FirstDisplayedScrollingRowIndex=bottomFirst;
                        window.GetType().GetMethod("SyncScroll",flags).Invoke(window,null);
                        grid.Invalidate(true); grid.Update(); Tick();
                        Assert(grid.Rows[28].Displayed && !grid.Rows[0].Displayed,"expected row 28 displayed and row 0 scrolled out");
                        Capture("scroll");

                        ClickBtn("clear");
                        Assert(grid.Rows.Count==0,"rows==0 after final clear");
                        window.Close();
                    } catch(Exception ex) {
                        Console.WriteLine(ex);
                        Environment.Exit(3);
                    }
                });
                Application.Run(window);
            }
            Console.WriteLine("PASS"); return 0;
        } catch(Exception ex) { Console.WriteLine(ex); return 1; }
    }
}
