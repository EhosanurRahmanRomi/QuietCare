using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace QuietCare;

// HWiNFO's user-selected gadget channels. The index follows the user's layout, not sensor identity.
internal sealed class ChipReader
{
    const string Path=@"Software\HWiNFO64\VSB";
    [DllImport("advapi32.dll",EntryPoint="RegQueryInfoKeyW")]
    static extern int RegQueryInfoKey(SafeRegistryHandle key,IntPtr a,IntPtr b,IntPtr c,IntPtr d,
        IntPtr e,IntPtr f,IntPtr g,IntPtr h,IntPtr i,IntPtr j,out long written);
    [StructLayout(LayoutKind.Sequential)]
    struct Power { public byte AC,Flags,Percent,Saver;public uint Remaining,Full; }
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Power state);
    static readonly IntPtr Z=IntPtr.Zero;
    static long Timestamp(RegistryKey k)=>k!=null&&RegQueryInfoKey(k.Handle,Z,Z,Z,Z,Z,Z,Z,Z,Z,Z,out var t)==0?t:0;
    public static bool Fresh(long stamp,long now)=>stamp>0&&stamp<=now&&now-stamp<=TimeSpan.TicksPerSecond*15;
    public static bool HasBridge()
    {
        try{using var k=Registry.CurrentUser.OpenSubKey(Path);return k?.GetValue("Label0")!=null;}
        catch(Exception){return false;}
    }
    long next,stamp;
    Dictionary<string,double> cache=new();
    public void Refresh(Snapshot s)
    {
        if(GetSystemPowerStatus(out var power)){
            if(power.Percent<=100&&(power.Flags&128)==0)s.Sensors["battery"]=power.Percent;
            if(power.AC<=1)s.Sensors["ac"]=power.AC;
        }
        var now=DateTime.UtcNow.ToFileTimeUtc();
        if(Environment.TickCount64>=next){
            next=Environment.TickCount64+850;
            try{
                using var k=Registry.CurrentUser.OpenSubKey(Path);
                var written=Timestamp(k);
                if(written!=stamp&&Fresh(written,now)){
                    var values=new Dictionary<string,double>();
                    foreach(string name in k.GetValueNames()){
                        if(!name.StartsWith("Sensor",StringComparison.Ordinal)||!int.TryParse(name.AsSpan(6),out var n)||n<0||n>1024)continue;
                        var device=k.GetValue(name) as string;
                        var label=k.GetValue("Label"+n) as string;
                        var raw=k.GetValue("ValueRaw"+n) as string;
                        var formatted=k.GetValue("Value"+n) as string;
                        if(device==null||label==null||formatted==null||!double.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out var value))continue;
                        var key=Identify(device,label,formatted,value);
                        if(key!=null)values.TryAdd(key,value);
                    }
                    if(written==Timestamp(k)){cache=values;stamp=written;}
                }
                if(!Fresh(written,now)){stamp=0;cache.Clear();}
            }catch(Exception){stamp=0;cache.Clear();}
        }
        if(Fresh(stamp,now))foreach(var item in cache)s.Sensors[item.Key]=item.Value;
    }
    internal static string Identify(string device,string label,string formatted,double v)
    {
        if(!double.IsFinite(v))return null;
        bool Unit(string u)=>formatted.TrimEnd().EndsWith(" "+u,StringComparison.OrdinalIgnoreCase);
        bool Temp()=>Unit("°C")&&v>0&&v<=130;
        if(device.StartsWith("CPU [",StringComparison.OrdinalIgnoreCase)){
            if((label=="CPU Package Power"||label=="i5-13450HX"&&device.Contains("i5-13450HX"))&&Unit("W")&&v>=0&&v<=1000)return "cpuW";
            if((label=="CPU Package"&&device.EndsWith(": DTS")||label=="CPU (Tctl/Tdie)")&&Temp())return "cpuT";
            if(label=="Average Effective Clock"&&Unit("MHz")&&v>=0&&v<=12000)return "cpuMHz";
        }
        if((device.StartsWith("dGPU [")||device.StartsWith("GPU ["))&&!device.Contains("Intel",StringComparison.OrdinalIgnoreCase)){
            if((label=="GPU Power"||label=="RTX 4050"&&device.Contains("RTX 4050"))&&Unit("W")&&v>=0&&v<=1500)return "gpuW";
            if(label=="GPU Temperature"&&Temp())return "gpuT";
            if(label=="GPU Memory Junction Temperature"&&Temp())return "vramT";
            if(label=="GPU Clock"&&Unit("MHz")&&v>=0&&v<=12000)return "gpuMHz";
            if(label=="GPU Memory Allocated"&&Unit("MB")&&v>=0&&v<=1048576)return "vram";
            if(Unit("%")&&v>=0&&v<=100)return label switch {
                "GPU Core Load"=>"gpu","GPU Video Encode 0 Usage"=>"encode","GPU Video Decode 0 Usage"=>"decode",_=>null};
        }
        if(device.StartsWith("Battery:")){
            if(label=="Charge Rate"&&Unit("W")&&Math.Abs(v)<=500)return "charge";
            if(label=="Wear Level"&&Unit("%")&&v>=0&&v<=100)return "wear";
        }
        if(device.StartsWith("S.M.A.R.T.")&&label=="Drive Temperature"&&Temp())return "ssdT";
        if(Unit("RPM")&&v>=0&&v<=25000)return label switch{"CPU Fan"=>"fan1","GPU Fan"=>"fan2",_=>null};
        return null;
    }
}
