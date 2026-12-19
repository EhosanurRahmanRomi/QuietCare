using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QuietCare;

// Paints only when values/settings change; the compact view has no WPF composition loop.
internal sealed class NativeCompactMonitor : Form
{
    readonly MonitorController controller;
    readonly Settings settings;
    Snapshot latest;
    string signature;
    int action;
    bool initialized,painting;
    bool closing;
    bool boostBusy;
    public NativeCompactMonitor(MonitorController controller,Settings settings)
    {
        this.controller=controller;this.settings=settings;
        Text="QuietCare Monitor";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
        TopMost=settings.Topmost;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
        Size=new Size(100,26);
        var screen=Screen.PrimaryScreen.WorkingArea;
        Location= settings.WidgetX==-1&&settings.WidgetY==-1?new Point(screen.Right-118,screen.Top+36):
            new Point((int)settings.WidgetX,(int)settings.WidgetY);
        var menu=new ContextMenuStrip();
        menu.Items.Add("Customize monitor…",null,(_,_)=>controller.Reveal("Settings"));
        menu.Items.Add("Expand readings",null,(_,_)=>controller.OpenDetails());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Smart RAM Boost",null,(_,_)=>controller.BoostRam());
        menu.Items.Add("Last Boost results",null,(_,_)=>controller.Reveal("Boost results"));
        menu.Items.Add("Open QuietCare",null,(_,_)=>controller.Reveal());
        var rates=new ToolStripMenuItem("Refresh speed");
        foreach(var value in new[]{100,250,500,1000,2000,5000,10000}){int ms=value;rates.DropDownItems.Add(ms+" ms",null,(_,_)=>controller.SetRefresh(ms));}
        menu.Items.Add(rates);
        menu.Items.Add("Return to top right",null,(_,_)=>ResetLocation());
        menu.Items.Add("About meter readings",null,(_,_)=>controller.ShowReadingsInfo());
        menu.Items.Add("Hide monitor",null,(_,_)=>controller.ToggleWidget());
        menu.Items.Add("Exit QuietCare",null,(_,_)=>controller.Exit());
        ContextMenuStrip=menu;
    }
    protected override bool ShowWithoutActivation=>true;
    protected override CreateParams CreateParams {get{var value=base.CreateParams;value.ExStyle|=0x80000|0x80|0x08000000|(settings?.Display?.ClickThrough==true?0x20:0);return value;}}
    protected override void OnShown(EventArgs e){base.OnShown(e);ApplySettings();}
    protected override void OnDpiChanged(DpiChangedEventArgs e){base.OnDpiChanged(e);PaintLayer();}
    protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(Visible)PaintLayer();}
    public void ResetLocation(){
        var area=Screen.PrimaryScreen.WorkingArea;
        Location=new Point(area.Right-Width-18,area.Top+40);
        SavePosition();
    }
    void SavePosition(){settings.WidgetX=Left;settings.WidgetY=Top;settings.Save();}
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
        if(e.Clicks>1)return;
        if(e.X<action){controller.BoostRam();return;}
        if(e.X>=Width-action){controller.OpenDetails();return;}
        if(settings.Display.Locked)return;
        ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);if(e.Button==MouseButtons.Left)controller.OpenDetails();}
    protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0x232){PaintLayer();SavePosition();}}
    protected override void OnFormClosing(FormClosingEventArgs e){if(!closing){e.Cancel=true;controller.ToggleWidget();return;}base.OnFormClosing(e);}
    public void Shutdown(){closing=true;Close();Dispose();}
    public void ApplySettings(){
        TopMost=settings.Topmost;signature=null;
        if(IsHandleCreated){
            long style=Native.GetWindowLongPtr(Handle,-20).ToInt64();
            long next=settings.Display.ClickThrough?style|0x20:style&~0x20L;
            if(style!=next)Native.SetWindowLongPtr(Handle,-20,(IntPtr)next);
        }
        PaintLayer();
    }
    public void Update(Snapshot value)
    {
        latest=value;
        string next=MeterPainter.Signature(settings.Display,value);
        if(next==signature)return;signature=next;if(Visible)PaintLayer();
    }
    public void Feedback(string text){controller.ShowBoostNotice(text);}
    public void SetBusy(bool value){boostBusy=value;PaintLayer();}
    internal static Bitmap Draw(Snapshot value,double opacity,float scale=1,bool busy=false)
        =>MeterPainter.Draw(new MeterProfile(),opacity,value,busy,new Size(1920,1080),out _);
    void PaintLayer()
    {
        if(!IsHandleCreated||IsDisposed||painting||!Visible)return;
        painting=true;
        try{
            var area=Screen.FromRectangle(Bounds).WorkingArea;
            using var bitmap=MeterPainter.Draw(settings.Display,settings.WidgetOpacity,latest,boostBusy,area.Size,out action);
            int x=!initialized&&settings.WidgetX==-1?area.Right-bitmap.Width-18:Left;
            int y=Top;
            if(initialized&&Math.Abs(area.Right-Right)<=22)x=Right-bitmap.Width;
            x=Math.Clamp(x,area.Left,Math.Max(area.Left,area.Right-bitmap.Width));
            y=Math.Clamp(y,area.Top,Math.Max(area.Top,area.Bottom-bitmap.Height));
            initialized=true;
            IntPtr screen=GetDC(IntPtr.Zero),memory=IntPtr.Zero,hBitmap=IntPtr.Zero,old=IntPtr.Zero;
            try
            {
                memory=CreateCompatibleDC(screen);hBitmap=bitmap.GetHbitmap(Color.FromArgb(0));old=SelectObject(memory,hBitmap);
                var destination=new Point(x,y);var source=new Point(0,0);var size=bitmap.Size;var blend=new Blend{SourceConstantAlpha=255,AlphaFormat=1};
                if(!UpdateLayeredWindow(Handle,screen,ref destination,ref size,memory,ref source,0,ref blend,2))throw new System.ComponentModel.Win32Exception();
            }
            finally{if(old!=IntPtr.Zero)SelectObject(memory,old);if(hBitmap!=IntPtr.Zero)DeleteObject(hBitmap);if(memory!=IntPtr.Zero)DeleteDC(memory);if(screen!=IntPtr.Zero)ReleaseDC(IntPtr.Zero,screen);}
        }finally{painting=false;}
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte BlendOp,BlendFlags,SourceConstantAlpha,AlphaFormat;}
    [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dc,ref Point destination,ref Size size,IntPtr memory,ref Point source,uint key,ref Blend blend,uint flags);
    [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr value);
    [DllImport("user32.dll")]static extern bool ReleaseCapture();
    [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr window,uint message,IntPtr wParam,IntPtr lParam);
}
