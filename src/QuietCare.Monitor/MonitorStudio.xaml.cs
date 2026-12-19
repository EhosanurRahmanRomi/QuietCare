using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using Forms=System.Windows.Forms;
using Gdi=System.Drawing;

namespace QuietCare;

internal partial class MonitorStudio:Window
{
    readonly Settings settings;
    MeterProfile P=>settings.Display;
    readonly MonitorController controller;
    readonly FanLink fan;
    readonly Action apply;
    readonly Action<bool> startup;
    readonly XElement original;
    readonly double opacity;
    readonly bool top, browsers;
    readonly int rate;
    readonly string excluded;
    readonly Dictionary<string,TextBlock> readings=new();
    readonly DispatcherTimer saveTimer=new(){Interval=TimeSpan.FromMilliseconds(350)};
    bool launch,dirty;
    int page;
    TextBlock fanStatus;
    Button fanButton;
    DateTime nextPreview;

    public MonitorStudio(Settings settings,MonitorController controller,FanLink fan,bool launch,Action<bool> startup,Action apply)
    {
        this.settings=settings;this.controller=controller;this.fan=fan;this.startup=startup;this.launch=launch;this.apply=apply;
        original=P.Save();opacity=settings.WidgetOpacity;top=settings.Topmost;rate=settings.RefreshMs;
        browsers=settings.BoostBackgroundBrowsers;excluded=settings.BoostExclusions;
        InitializeComponent();
        Width=Math.Min(Width,SystemParameters.WorkArea.Width-34);Height=Math.Min(Height,SystemParameters.WorkArea.Height-38);
        try{using var ico=Gdi.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
            if(ico!=null)Icon=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(ico.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());}catch(Exception){}
        saveTimer.Tick+=(_,_)=>Save();
        Done.Click+=(_,_)=>Close();
        ShowBar.Click+=(_,_)=>controller.ShowMonitor();
        Reset.Click+=(_,_)=>{settings.Display=MeterProfile.Load(null);settings.WidgetOpacity=.48;Changed();Build(page);};
        Undo.ToolTip="Restore the monitor, refresh and Boost preferences from when this window opened. Sign-in and position stay unchanged.";
        Undo.Click+=(_,_)=>{settings.Display=MeterProfile.Load(original);settings.WidgetOpacity=opacity;settings.Topmost=top;
            settings.RefreshMs=rate;settings.BoostBackgroundBrowsers=browsers;settings.BoostExclusions=excluded;Changed();Build(page);};
        controller.SnapshotUpdated+=OnSample;
        Closed+=(_,_)=>{controller.SnapshotUpdated-=OnSample;Save();};
        Build(0);
    }
    void Changed()
    {
        apply();dirty=true;Status.Text="Saving…";saveTimer.Stop();saveTimer.Start();Paint(controller.Latest);
    }
    void Save()
    {
        saveTimer.Stop();if(!dirty)return;
        try{settings.Save();dirty=false;Status.Text=P.ClickThrough?"Click-through on. Use the QuietCare tray icon to customize.":"Saved on this PC";}
        catch(Exception){Status.Text="Could not save preferences. Check the monitor folder.";}
    }
    void OnSample(Snapshot s)
    {
        if(DateTime.UtcNow<nextPreview)return;
        nextPreview=DateTime.UtcNow.AddMilliseconds(450);Paint(s);
    }
    void Paint(Snapshot s)
    {
        foreach(var kv in readings)kv.Value.Text=P.Value(s,kv.Key);
        if(fanStatus!=null)fanStatus.Text=fan.Status;
        if(!dirty&&P.Fans&&!fan.Running)Status.Text="For Lenovo RPM, choose Readings → Cooling → Allow fan readings.";
        if(fanButton!=null)fanButton.Content=fan.Running?"Stop reading fans":"Allow fan readings…";
        using var image=MeterPainter.Draw(P,settings.WidgetOpacity,s,false,Forms.Screen.PrimaryScreen.WorkingArea.Size,out _);
        var rect=new Gdi.Rectangle(0,0,image.Width,image.Height);
        var bits=image.LockBits(rect,Gdi.Imaging.ImageLockMode.ReadOnly,Gdi.Imaging.PixelFormat.Format32bppPArgb);
        try{
            var dpi=VisualTreeHelper.GetDpi(this);
            var source=BitmapSource.Create(image.Width,image.Height,dpi.PixelsPerInchX,dpi.PixelsPerInchY,
                PixelFormats.Pbgra32,null,bits.Scan0,bits.Stride*image.Height,bits.Stride);
            source.Freeze();Preview.Source=source;
        }finally{image.UnlockBits(bits);}
        Dimensions.Text=$"{image.Width} × {image.Height} px    /    {P.Selected.Count} readings";
        Live.Text=s==null?"WAITING FOR READINGS":s.Sensors.ContainsKey("cpuW")?"●   LIVE     /     WINDOWS  +  HWiNFO":"●   LIVE     /     WINDOWS";
    }

    static Brush Hex(string color)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    static TextBlock Label(string text,string color="#DDE9FA",int size=13,bool bold=false)=>new(){
        Text=text,Foreground=Hex(color),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    static Button Btn(string text,Action click,bool active=false)
    {
        var button=new Button{Content=text,Margin=new Thickness(0,0,6,0)};
        if(active){button.Background=Hex("#20424D");button.Foreground=Hex("#82F2D6");button.BorderBrush=Hex("#3E827F");}
        button.Click+=(_,_)=>click();
        return button;
    }
    static CheckBox Switch(string title,bool enabled,Action<bool> change)
    {
        var b=new CheckBox{Content=title,IsChecked=enabled};b.Click+=(_,_)=>change(b.IsChecked==true);return b;
    }
    static ComboBox List(string[] values,string value,Action<string> set,int width=185)
    {
        var b=new ComboBox{ItemsSource=values,SelectedItem=value,Width=width,IsTextSearchEnabled=true,MaxDropDownHeight=250};
        b.SelectionChanged+=(_,_)=>{if(b.SelectedItem is string item)set(item);};
        return b;
    }
    static DockPanel Row(string label,FrameworkElement right,string hint=null)
    {
        var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
        DockPanel.SetDock(right,Dock.Right);right.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(right);
        var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0)};
        info.Children.Add(Label(label));if(hint!=null)info.Children.Add(Label(hint,"#9AAFC9",12));
        row.Children.Add(info);return row;
    }
    static FrameworkElement Box(UIElement child)=>new Border{
        Background=Hex("#151F30"),BorderBrush=Hex("#26354D"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),
        Padding=new Thickness(15,12,15,12),Margin=new Thickness(0,0,0,9),Child=child};
    StackPanel Section(string title)
    {
        var panel=new StackPanel();Body.Children.Add(Box(panel));
        var heading=Label(title,"#80DFD4",14,true);heading.Margin=new Thickness(0,0,0,8);panel.Children.Add(heading);
        return panel;
    }
    void Range(Panel parent,string title,int start,int low,int high,Action<int> set,string suffix=" px")
    {
        var holder=new StackPanel{Orientation=Orientation.Horizontal};
        var slider=new Slider{Minimum=low,Maximum=high,Value=start,IsSnapToTickEnabled=true,TickFrequency=1,Width=235,SmallChange=1};
        var val=Label(start+suffix,"#8AE3CE",13,true);val.Width=68;val.TextAlignment=TextAlignment.Right;
        holder.Children.Add(slider);holder.Children.Add(val);
        slider.ValueChanged+=(_,_)=>{var n=(int)slider.Value;val.Text=n+suffix;set(n);Changed();};
        parent.Children.Add(Row(title,holder));
    }
    internal void Build(int index,bool keep=false)
    {
        double offset=keep?Scroll.VerticalOffset:0;
        page=index;fanStatus=null;fanButton=null;readings.Clear();Tabs.Children.Clear();Body.Children.Clear();
        string[] pages={"Readings","Appearance","Colors","Behavior"};
        for(int i=0;i<pages.Length;i++){int n=i;Tabs.Children.Add(Btn(pages[n],()=>Build(n),page==n));}
        switch(index){case 0:Readings();break;case 1:Appearance();break;case 2:Colors();break;case 3:Behavior();break;}
        Paint(controller.Latest);Scroll.ScrollToVerticalOffset(offset);
    }
    void Readings()
    {
        var strip=new WrapPanel{Margin=new Thickness(0,0,0,12)};
        Body.Children.Add(strip);
        for(int i=0;i<MeterProfile.Profiles.Length;i++){
            int n=i;
            var set=new MeterProfile();set.Preset(i);
            var button=Btn(MeterProfile.Profiles[i],()=>{P.Preset(n);Changed();Build(0);},P.Selected.SetEquals(set.Selected));
            button.Padding=new Thickness(11,6,11,6);strip.Children.Add(button);
        }
        var note=Label("Switch individual readings on or off. Use the arrows to rearrange groups. A dash means no current sample.","#A8BBD6",12);
        note.Margin=new Thickness(2,0,0,11);Body.Children.Add(note);
        foreach(var group in P.Order){
            int index=P.Order.IndexOf(group);
            var panel=new StackPanel();Body.Children.Add(Box(panel));
            var header=new DockPanel{Margin=new Thickness(0,0,0,7)};
            void Move(int direction){
                int dest=index+direction;if(dest<0||dest>=P.Order.Count)return;
                P.Order.RemoveAt(index);P.Order.Insert(dest,group);Changed();Build(0,true);
            }
            foreach(int delta in new[]{1,-1}){
                var move=Btn(delta==1?"↓":"↑",()=>Move(delta));
                move.Padding=new Thickness(7,1,7,1);move.ToolTip=delta==1?"Move group down":"Move group up";
                move.IsEnabled=index+delta>=0&&index+delta<P.Order.Count;
                DockPanel.SetDock(move,Dock.Right);header.Children.Add(move);
            }
            var caption=Label(group.Name,P.Colors[group.Abbr],14,true);
            header.Children.Add(caption);panel.Children.Add(header);
            var grid=new UniformGrid{Columns=2};
            panel.Children.Add(grid);
            foreach(var field in group.Channels){
                var live=Label("",P.Colors[group.Abbr],12,true);
                readings.Add(field.Key,live);
                var row=new DockPanel{Margin=new Thickness(0,0,17,0)};
                DockPanel.SetDock(live,Dock.Right);row.Children.Add(live);
                var box=Switch(field.Title,P.Selected.Contains(field.Key),on=>{
                    if(on)P.Selected.Add(field.Key);
                    else if(P.Selected.Count>1)P.Selected.Remove(field.Key);
                    else{Status.Text="Keep at least one reading on the bar.";Build(0,true);return;}
                    Changed();if(field.Key is "fan1" or "fan2")Build(0,true);
                    else foreach(Button b in strip.Children){b.Background=Hex("#202D43");b.Foreground=Hex("#D3E0F5");b.BorderBrush=Hex("#34435D");}
                });
                row.Children.Add(box);grid.Children.Add(row);
            }
            if(group.Abbr=="FAN"){
                fanButton=Btn("Allow fan readings…",()=>{
                    if(fan.Running){fan.Dispose();Paint(controller.Latest);return;}
                    if(!P.Fans){P.Selected.Add("fan1");P.Selected.Add("fan2");Changed();Build(0,true);}
                    _=fan.Start();Paint(controller.Latest);
                });
                fanStatus=Label(fan.Status,"#A8BBD6",12);
                var bottom=new DockPanel{Margin=new Thickness(0,9,0,0)};
                DockPanel.SetDock(fanButton,Dock.Right);bottom.Children.Add(fanButton);bottom.Children.Add(fanStatus);panel.Children.Add(bottom);
                panel.Children.Add(Label("Lenovo RPM only. Requires administrator approval once per session. No fan settings are changed.","#94A9C6",12));
            }
        }
        Body.Children.Add(Btn("About readings and missing sensors",controller.ShowReadingsInfo));
    }

    void Appearance()
    {
        var panel=Section("Layout");
        var styles=new UniformGrid{Columns=4};
        foreach(var option in Enum.GetValues<BarStyle>()){
            var button=Btn(option.ToString(),()=>{P.Style=option;Changed();Build(1,true);},P.Style==option);
            string[] descriptions={"Single row","Vertical rows","Split cards","No dividers"};
            var caption=new StackPanel();
            var name=Label(option.ToString(),P.Style==option?"#7DF2D2":"#E9F1FC",14,true);name.HorizontalAlignment=HorizontalAlignment.Center;
            var sub=Label(descriptions[(int)option],"#A8BED6",11);sub.HorizontalAlignment=HorizontalAlignment.Center;
            caption.Children.Add(name);caption.Children.Add(sub);button.Content=caption;styles.Children.Add(button);
        }
        panel.Children.Add(styles);
        panel=Section("Type");
        using var installed=new Gdi.Text.InstalledFontCollection();
        var fonts=new List<string>();
        foreach(var family in installed.Families)using(family){
            if(!family.Name.StartsWith("@")&&family.IsStyleAvailable(Gdi.FontStyle.Regular))fonts.Add(family.Name);
        }
        panel.Children.Add(Row("Font family",List(fonts.Order().ToArray(),P.Font,v=>{P.Font=v;Changed();},300),"Type the first letters to find a font."));
        Range(panel,"Text size",P.Pixels,9,40,v=>P.Pixels=v);
        Range(panel,"Text opacity",P.TextAlpha,30,100,v=>P.TextAlpha=v,"%");
        var options=new UniformGrid{Columns=3};panel.Children.Add(options);
        options.Children.Add(Switch("Bold values",P.Bold,v=>{P.Bold=v;Changed();}));
        options.Children.Add(Switch("Text shadow",P.Shadow,v=>{P.Shadow=v;Changed();}));
        options.Children.Add(Switch("Group labels",P.Labels,v=>{P.Labels=v;Changed();}));
        panel=Section("Background and spacing");
        Range(panel,"Background opacity",(int)Math.Round(settings.WidgetOpacity*100),0,100,v=>settings.WidgetOpacity=v*.01,"%");
        Range(panel,"Group spacing",P.Gap,2,32,v=>P.Gap=v);
        Range(panel,"Padding",P.Pad,1,20,v=>P.Pad=v);
        Range(panel,"Corner radius",P.Radius,0,32,v=>P.Radius=v);
        panel.Children.Add(Switch("Thin outline",P.Outline,v=>{P.Outline=v;Changed();}));
        panel.Children.Add(Label("Minimal uses square corners with no outline. Oversized layouts wrap to fit your screen.","#9FB6D1",12));
    }
    void Swatch(Panel panel,string name,string hex,Action<string> set)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        var input=new TextBox{Text=hex,MaxLength=7,VerticalContentAlignment=VerticalAlignment.Center,Width=100};
        Button choose=null;
        choose=Btn("       ",()=>{
            using var dialog=new Forms.ColorDialog{Color=Gdi.ColorTranslator.FromHtml(hex),FullOpen=true};
            if(dialog.ShowDialog()==Forms.DialogResult.OK)input.Text=$"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
        });
        choose.ToolTip="Choose "+name.ToLowerInvariant()+" color";choose.Background=Hex(hex);
        input.TextChanged+=(_,_)=>{
            if(!MeterProfile.IsColor(input.Text)){input.BorderBrush=Hex("#FF967C");return;}
            hex=input.Text.ToUpperInvariant();input.BorderBrush=Hex("#3D526B");choose.Background=Hex(hex);set(hex);Changed();
        };
        input.LostFocus+=(_,_)=>input.Text=hex;
        row.Children.Add(choose);row.Children.Add(input);panel.Children.Add(Row(name,row));
    }
    void Colors()
    {
        var panel=Section("Color presets");
        var palettes=new[]{
            ("Aurora","#080E23","#F5F9FF",MeterProfile.Groups.Select(g=>g.Tint).ToArray()),
            ("Ice","#0A1826","#EEFDFF",new[]{"#8DE8FE","#82ACFF","#CAFCF5"}),
            ("Sunset","#211322","#FFF3E4",new[]{"#FFCA76","#FF96AC","#D3BAFF"}),
            ("Mono","#101116","#FFFFFF",new[]{"#FFFFFF"}),
            ("Paper","#F6F8FF","#13213C",new[]{"#07559B","#6B368F","#03644D"})};
        var items=new WrapPanel();panel.Children.Add(items);
        foreach(var palette in palettes)items.Children.Add(Btn(palette.Item1,()=>{
            P.Surface=palette.Item2;P.Ink=palette.Item3;
            int index=0;foreach(var g in MeterProfile.Groups)P.Colors[g.Abbr]=palette.Item4[index++%palette.Item4.Length];
            P.Shadow=palette.Item1!="Paper";settings.WidgetOpacity=P.Shadow?.48:.94;
            Changed();Build(2,true);
        }));
        panel=Section("Click a color or enter a hex value");
        Swatch(panel,"Background",P.Surface,v=>P.Surface=v);
        Swatch(panel,"Values",P.Ink,v=>P.Ink=v);
        foreach(var group in P.Order)Swatch(panel,group.Name,P.Colors[group.Abbr],v=>P.Colors[group.Abbr]=v);
        panel.Children.Add(Label("Hide group labels to use the group colors on the values themselves.","#A8BBD6",12));
    }
    void Behavior()
    {
        var panel=Section("Desktop");
        panel.Children.Add(Row("Refresh interval",List(new[]{100,250,500,1000,1500,2000,3000,5000,10000,settings.RefreshMs}.Distinct().Order().Select(v=>v+" ms").ToArray(),
            settings.RefreshMs+" ms",v=>{settings.RefreshMs=int.Parse(v.Split(' ')[0]);Changed();}),"Shorter intervals use more CPU. Sensors have their own sampling rates."));
        panel.Children.Add(Switch("Keep above other windows",settings.Topmost,v=>{settings.Topmost=v;Changed();}));
        panel.Children.Add(Switch("Lock position",P.Locked,v=>{P.Locked=v;Changed();}));
        panel.Children.Add(Switch("Show RAM Boost and expand buttons",P.Actions,v=>{P.Actions=v;Changed();}));
        panel.Children.Add(Switch("Click through the monitor",P.ClickThrough,v=>{P.ClickThrough=v;Changed();}));
        panel.Children.Add(Label("When clicks pass through, use the QuietCare tray icon to reopen these settings.","#A9BBD3",12));
        panel.Children.Add(Row("Position",Btn("Move to top right",controller.ResetLocation),"Drag the readings to move the bar."));
        var startupSwitch=Switch("Start the QuietCare monitor when I sign in",launch,v=>{
            try{startup(v);launch=v;Status.Text="Sign-in preference updated.";}
            catch(Exception ex){Status.Text=ex.Message;Build(3,true);}
        });
        panel.Children.Add(startupSwitch);
        panel=Section("Units");
        panel.Children.Add(Switch("Use Fahrenheit",P.Fahrenheit,v=>{P.Fahrenheit=v;Changed();}));
        panel.Children.Add(Switch("One decimal place for watts and memory",P.Decimals,v=>{P.Decimals=v;Changed();}));
        panel=Section("RAM Boost");
        panel.Children.Add(Switch("Include browser processes marked idle by Windows",settings.BoostBackgroundBrowsers,v=>{settings.BoostBackgroundBrowsers=v;Changed();}));
        panel.Children.Add(Label("Protected process names, one per line","#ADC1DE",12));
        var text=new TextBox{Text=settings.BoostExclusions,AcceptsReturn=true,Height=70,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,6,0,0)};
        text.TextChanged+=(_,_)=>{settings.BoostExclusions=text.Text;Changed();};
        panel.Children.Add(text);
    }
}
