using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Xml.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using QuietCare;

static class Program
{
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
    [STAThread] static int Main(string[] args)
    {
        if(args.Length>0&&args[0]=="--fan-reader")return FanLink.Serve(args);
        string output=Path.GetFullPath(args[0]);Directory.CreateDirectory(output);
        State.DirectoryPath=Path.Combine(output,"isolated");Directory.CreateDirectory(State.DirectoryPath);
        Check(!ChipReader.Fresh(10,TimeSpan.TicksPerSecond*18)&&!ChipReader.Fresh(30,20),"Stale and future timestamps are rejected");
        Check(ChipReader.Identify("CPU [#0]: Intel","Total System Power","75 W",75)==null,"No whole-system substitutions");
        Check(ChipReader.Identify("iGPU [#0]: Intel","GPU Power","9 W",9)==null,"Integrated power excluded");
        Check(ChipReader.Identify("dGPU [#1]: NVIDIA","GPU Temperature","49 °C",49)=="gpuT","GPU core temperature identified");
        Check(ChipReader.Identify("dGPU [#1]: NVIDIA","GPU Temperature","149 °C",149)==null,"Invalid temperature rejected");
        Check(ChipReader.Identify("CPU [#0]: Intel","CPU Package Power","46 %",46)==null,"Unit check");
        Check(ChipReader.Identify("dGPU [#1]: NVIDIA","GPU Power","NaN W",double.NaN)==null,"Nonfinite power rejected");
        var invalid=MeterProfile.Load(XElement.Parse("<display px='77' ink='bad' style='9' fields='junk' />"));
        Check(invalid.Pixels==40&&invalid.Selected.Count>0&&invalid.Style==BarStyle.Strip&&invalid.Ink=="#F5F9FF","Broken settings fall back");
        var p=new MeterProfile{Pixels=18,TextAlpha=95,Font="Consolas",Surface="#102030",Style=BarStyle.Tiles,ClickThrough=true};
        p.Order.Reverse();p.Colors["CPU"]="#ABCDFF";p.Selected.Add("fan1");
        var s=new Settings{Display=p,WidgetOpacity=0,RefreshMs=500,BoostExclusions="fixture"};s.Save();
        var loaded=Settings.Load();
        Check(XNode.DeepEquals(loaded.Display.Save(),p.Save())&&loaded.WidgetOpacity==0&&loaded.BoostExclusions=="fixture","Round-trip display, order, zero opacity and exclusions");
        var demo=new Snapshot{Cpu=24,Gpu=11,Ram=62,Total=16UL<<30,Available=6UL<<30,
            Sensors=new(){{"cpuW",17.4},{"cpuT",53},{"gpu",7},{"gpuW",8.2},{"gpuT",44},{"fan1",2800},{"fan2",2900},{"vram",1320},{"charge",-24.7}}};
        Check(p.Value(demo,"charge")=="-24.7 W"&&p.Value(demo,"cpuW")=="17.4 W"&&p.Value(demo,"gpuT")=="44°C"&&p.Value(demo,"ssdT")=="—","Component units and missing readings");
        var classic=new MeterProfile();classic.Preset(2);
        Check(string.Join(" ",classic.Order.Where(g=>g.Channels.Any(c=>classic.Selected.Contains(c.Key))).Select(g=>MeterProfile.Name(g,classic.Selected)))=="CPU GPU RAM","Classic order");
        var area=new Size(1366,728);
        foreach(BarStyle style in Enum.GetValues<BarStyle>()){
            var profile=new MeterProfile{Style=style};
            using var bar=MeterPainter.Draw(profile,.48,demo,false,area,out int action);
            Check(action>0&&bar.Width<600&&bar.Height<152&&bar.GetPixel(3,bar.Height/2).A is >=120 and <=126,style+" compact translucent layer");
            bar.Save(Path.Combine(output,style+".png"),ImageFormat.Png);
            profile.Pixels=23;profile.Font="Consolas";profile.Gap=20;
            using var large=MeterPainter.Draw(profile,.25,demo,false,area,out _);
            Check(large.Height>bar.Height&&large.Width>bar.Width,style+" size controls");
            profile.Pixels=40;profile.Pad=20;profile.Gap=32;profile.Actions=false;
            profile.Selected=MeterProfile.Groups.SelectMany(g=>g.Channels).Select(c=>c.Key).ToHashSet();
            using var huge=MeterPainter.Draw(profile,0,demo,true,area,out int target);
            Check(huge.Width<=area.Width&&huge.Height<=area.Height&&target==0,style+" maximum layout fits");
        }
        using var tel=new Telemetry();tel.Sample();Thread.Sleep(1100);var live=tel.Sample();
        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(live));
        if(args.Contains("--loq")){
            Check(new[]{"cpuW","gpuW","cpuT","gpuT","cpuMHz","gpuMHz","gpu","vram","battery","charge","ac","ssdT","decode","encode","vramT","wear"}.All(live.Sensors.ContainsKey),"LOQ live channels");
            if(args.Contains("--fans")){
                using var fans=new FanLink();var session=fans.Start();
                for(int i=0;i<90&&!session.IsCompleted&&!live.Sensors.ContainsKey("fan1");i++){Thread.Sleep(250);fans.CopyTo(live);}
                Console.WriteLine(fans.Status);
                Check(live.Sensors.TryGetValue("fan1",out double a)&&live.Sensors.ContainsKey("fan2"),"Live CPU and GPU fans");
                Console.WriteLine($"Fan speeds {a} and {live.Sensors["fan2"]} rpm");
                fans.Dispose();Check(session.Wait(5000),"Fan stream closes");
            }
        }
        using(var image=MeterPainter.Draw(new MeterProfile(),.48,live,false,area,out _))image.Save(Path.Combine(output,"desktop.png"),ImageFormat.Png);
        var app=new System.Windows.Application{ShutdownMode=System.Windows.ShutdownMode.OnExplicitShutdown};
        using var manager=new MonitorController(()=>{},()=>{},State.DirectoryPath);
        using(var native=new NativeCompactMonitor(manager,new Settings{Display=new MeterProfile()})){
            native.Show();native.Update(demo);
            Check(native.Visible&&native.TopMost&&native.Width>300&&native.Height<45,"Native window creation and measured bounds");
            native.Shutdown();
        }
        using var fan=new FanLink();
        var window=new MonitorStudio(new Settings{Display=new MeterProfile()},manager,fan,true,_=>{},()=>{}){ShowActivated=false,ShowInTaskbar=false,Left=-4000,Top=-4000,WindowStartupLocation=System.Windows.WindowStartupLocation.Manual};
        window.Show();
        for(int i=0;i<4;i++){
            window.Build(i);
            window.UpdateLayout();app.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
            var render=new RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            render.Render(window);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(render));
            using var file=File.Create(Path.Combine(output,"page-"+i+".png"));encoder.Save(file);
        }
        window.Close();Check(!window.IsVisible,"All four editor tabs open and close");return 0;
    }
}
