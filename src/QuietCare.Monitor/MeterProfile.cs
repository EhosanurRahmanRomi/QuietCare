using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace QuietCare;

internal enum BarStyle { Strip, Stack, Tiles, Minimal }
internal record Channel(string Key,string Title,string Short,string Reserve);
internal record Cluster(string Name,string Abbr,string Tint,params Channel[] Channels);

internal sealed class MeterProfile
{
    public static readonly Cluster[] Groups = {
        new("Processor","CPU","#69DFFF",
            new("cpu","Usage","","88%"), new("cpuW","Package power","","88.8 W"), new("cpuT","Package temperature","","(88°C)"),
            new("cpuMHz","Effective clock","","8888 MHz")),
        new("Graphics","GPU","#C6A1FF",
            new("gpu","Core load","","88%"), new("gpuW","Board power","","88.8 W"), new("gpuT","Core temperature","","(88°C)"),
            new("gpuMHz","Core clock","","8888 MHz")),
        new("Memory","RAM","#64EDBC",
            new("ram","In use","","88%"),new("used","Used memory","","88.8 GB"),new("free","Available","free","88.8 GB")),
        new("Video memory","VRAM","#FFA78B",
            new("vram","Allocated","","8.8 GB"),new("vramT","Junction temperature","","(88°C)")),
        new("Cooling","FAN","#91CDFF",
            new("fan1","CPU fan","cpu","8888 rpm"),new("fan2","GPU fan","gpu","8888 rpm")),
        new("Battery","BAT","#FFD479",
            new("battery","Charge level","","88%"),new("charge","Charge / discharge","","+88.8 W"),
            new("ac","Power source","","plugged"),new("wear","Wear","wear","8.8%")),
        new("Network","NET","#73ECD8",
            new("down","Download","↓","88.8 MB/s"),new("up","Upload","↑","88.8 MB/s")),
        new("Storage","DISK","#FFB87B",
            new("ssdT","Drive temperature","","88°C"),new("read","All disks read","R","88.8 MB/s"),new("write","All disks write","W","88.8 MB/s")),
        new("Video engines","VIDEO","#F3A5D3",
            new("decode","Decoder","dec","88%"),new("encode","Encoder","enc","88%")),
        new("Windows GPU","WDDM","#A8BFFF",new Channel("engine","Busiest engine • all adapters","","88%"))
    };
    public static readonly string[] Profiles={"Essentials","Power & heat","Classic","Editing","Battery"};
    static readonly string[] Sets={"cpu cpuW cpuT gpu gpuW gpuT ram","cpuW cpuT gpuW gpuT","cpu engine ram",
        "cpu cpuT gpu gpuW gpuT ram vram decode encode","cpuW cpuT gpuW gpuT battery charge ac"};
    public BarStyle Style=BarStyle.Strip;
    public string Font="Segoe UI", Ink="#F5F9FF", Surface="#080E23";
    public int Pixels=14, Gap=10, Pad=5, Radius=6, TextAlpha=100;
    public bool Bold=true,Shadow=true,Labels=true,Outline=true,Actions=true,Locked=false,ClickThrough=false,Fahrenheit=false,Decimals=true;
    public List<Cluster> Order=Groups.ToList();
    public Dictionary<string,string> Colors=Groups.ToDictionary(g=>g.Abbr,g=>g.Tint);
    public HashSet<string> Selected=new(Sets[0].Split(' '));
    public void Preset(int n){
        Selected=new(Sets[n].Split(' '));
        Order=Groups.ToList();
        if(n==2){var windows=Order[^1];Order.RemoveAt(Order.Count-1);Order.Insert(1,windows);}
    }
    public bool Fans=>Selected.Contains("fan1")||Selected.Contains("fan2");
    public bool Rates=>Selected.Overlaps(new[]{"read","write","down","up"});
    public static bool IsColor(string s)=>s?.Length==7&&s[0]=='#'&&s.Skip(1).All(Uri.IsHexDigit);
    public XElement Save()=>new("display",new XAttribute("style",Style),new XAttribute("font",Font),
        new XAttribute("ink",Ink),new XAttribute("surface",Surface),new XAttribute("px",Pixels),
        new XAttribute("gap",Gap),new XAttribute("pad",Pad),new XAttribute("radius",Radius),new XAttribute("textAlpha",TextAlpha),
        new XAttribute("bold",Bold),new XAttribute("shadow",Shadow),new XAttribute("labels",Labels),new XAttribute("outline",Outline),
        new XAttribute("actions",Actions),new XAttribute("locked",Locked),new XAttribute("pass",ClickThrough),
        new XAttribute("fahrenheit",Fahrenheit),new XAttribute("tenths",Decimals),
        new XAttribute("fields",string.Join(" ",Selected)),Order.Select(g=>new XElement("group",new XAttribute("id",g.Abbr),new XAttribute("tint",Colors[g.Abbr]))));
    public static MeterProfile Load(XElement x)
    {
        var p=new MeterProfile();
        if(x==null){ if(!ChipReader.HasBridge())p.Preset(2); return p; }
        int N(string key,int fallback,int min,int max)=>int.TryParse((string)x.Attribute(key),out var v)?Math.Clamp(v,min,max):fallback;
        bool B(string key,bool fallback)=>bool.TryParse((string)x.Attribute(key),out var v)?v:fallback;
        if(Enum.TryParse<BarStyle>((string)x.Attribute("style"),out var style)&&Enum.IsDefined(style))p.Style=style;
        var font=(string)x.Attribute("font");
        if(!string.IsNullOrWhiteSpace(font)&&font.Length<=80&&!font.Any(char.IsControl))p.Font=font;
        string Tint(XElement item,string key,string fallback)=>IsColor((string)item.Attribute(key))?(string)item.Attribute(key):fallback;
        p.Ink=Tint(x,"ink",p.Ink);p.Surface=Tint(x,"surface",p.Surface);
        p.Pixels=N("px",14,9,40);p.Gap=N("gap",10,2,32);p.Pad=N("pad",5,1,20);p.Radius=N("radius",6,0,32);p.TextAlpha=N("textAlpha",100,30,100);
        p.Bold=B("bold",true);p.Shadow=B("shadow",true);p.Labels=B("labels",true);p.Outline=B("outline",true);
        p.Actions=B("actions",true);p.Locked=B("locked",false);p.ClickThrough=B("pass",false);
        p.Fahrenheit=B("fahrenheit",false);p.Decimals=B("tenths",true);
        var order=new List<Cluster>();
        foreach(var node in x.Elements("group").Take(Groups.Length)){
            var g=Groups.FirstOrDefault(t=>t.Abbr==(string)node.Attribute("id"));
            if(g==null||order.Contains(g))continue;
            order.Add(g);p.Colors[g.Abbr]=Tint(node,"tint",g.Tint);
        }
        p.Order=order.Concat(Groups).Distinct().ToList();
        var fields=((string)x.Attribute("fields")??"").Split(' ').Intersect(Groups.SelectMany(g=>g.Channels).Select(c=>c.Key)).ToHashSet();
        if(fields.Count>0)p.Selected=fields;
        return p;
    }
    public static string Name(Cluster group,HashSet<string> selected)=>group.Abbr=="WDDM"&&!selected.Any(k=>k.StartsWith("gpu",StringComparison.Ordinal))?"GPU":group.Abbr;
    public string Value(Snapshot s,string key)
    {
        if(s==null)return "—";
        double? value=key switch {
            "cpu"=>s.Cpu,"engine"=>s.Gpu,"ram"=>s.Total>0?s.Ram:null,
            "used"=>s.Total>=s.Available&&s.Total!=0?(s.Total-s.Available)/1073741824d:null,
            "free"=>s.Total>0?s.Available/1073741824d:null,
            "read"=>s.DiskRead,"write"=>s.DiskWrite,"down"=>s.Download,"up"=>s.Upload,
            _=>s.Sensors.TryGetValue(key,out var n)?n:null
        };
        if(value is not double v||!double.IsFinite(v))return "—";
        string N(double n,string pattern="0")=>n.ToString(pattern,CultureInfo.InvariantCulture);
        string precision=Decimals?"0.0":"0";
        return key switch{
            "cpuW" or "gpuW"=>N(v,precision)+" W",
            "charge"=>(v>0?"+":"")+N(v,precision)+" W",
            "cpuT" or "gpuT" or "vramT" or "ssdT"=>Fahrenheit?N(v*1.8+32)+"°F":N(v)+"°C",
            "cpuMHz" or "gpuMHz"=>N(v)+" MHz",
            "used" or "free"=>N(v,precision)+" GB","vram"=>N(v/1024,precision)+" GB",
            "read" or "write" or "down" or "up"=>Format.Rate(v),
            "fan1" or "fan2"=>N(v)+" rpm","ac"=>v==1?"AC":"battery",
            "wear"=>N(v,precision)+"%",_=>N(v)+"%"
        };
    }
}
