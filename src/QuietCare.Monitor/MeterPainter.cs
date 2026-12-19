using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;

namespace QuietCare;

internal static class MeterPainter
{
    record Block(string Title,string Value,Color Tint,int Caption,int Width);
    public static string Signature(MeterProfile p,Snapshot s)=>string.Join('|',p.Selected.Select(k=>p.Value(s,k)));
    static GraphicsPath Shape(RectangleF rect,float radius)
    {
        var path=new GraphicsPath();
        float d=Math.Min(Math.Min(rect.Width,rect.Height),radius*2);
        if(d<1)path.AddRectangle(rect);
        else{
            path.AddArc(rect.Left,rect.Top,d,d,180,90);path.AddArc(rect.Right-d,rect.Top,d,d,270,90);
            path.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);path.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);
        }
        path.CloseFigure();return path;
    }
    public static Bitmap Draw(MeterProfile p,double opacity,Snapshot s,bool busy,Size limit,out int action)
    {
        using var canvas=new Bitmap(1,1);
        using var measure=Graphics.FromImage(canvas);
        measure.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        bool tiles=p.Style==BarStyle.Tiles,stack=p.Style==BarStyle.Stack,minimal=p.Style==BarStyle.Minimal;
        int px=p.Pixels,gap=p.Gap,pad=p.Pad,alpha=(int)(p.TextAlpha*2.55+.5);
        Color Ink(string hex)=>Color.FromArgb(alpha,ColorTranslator.FromHtml(hex));
        var ink=Ink(p.Ink);
        using var numbers=new Font(p.Font,px,p.Bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        using var caption=new Font(p.Font,Math.Max(9,px*(tiles?.79f:.88f)),FontStyle.Bold,GraphicsUnit.Pixel);
        using var format=(StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags|=StringFormatFlags.NoWrap|StringFormatFlags.MeasureTrailingSpaces;
        format.LineAlignment=StringAlignment.Center;
        int Width(string text,Font font)=>string.IsNullOrEmpty(text)?0:(int)Math.Ceiling(measure.MeasureString(text,font,32767,format).Width)+2;
        int line=(int)Math.Ceiling(Math.Max(numbers.GetHeight(measure),caption.GetHeight(measure)))+2;
        int cap=tiles&&p.Labels?(int)Math.Ceiling(caption.GetHeight(measure))+1:0;
        int rowHeight=line+cap+(tiles?pad:0),rowGap=tiles?gap:Math.Max(1,pad/2);
        int side=p.Actions?Math.Max(20,px+9):0;
        var blocks=new List<Block>();
        foreach(var group in p.Order){
            var fields=group.Channels.Where(c=>p.Selected.Contains(c.Key)).ToArray();
            if(fields.Length==0)continue;
            string title=p.Labels?MeterProfile.Name(group,p.Selected):"";
            string Text(bool reserve)=>string.Join("  ",fields.Select(c=>{
                string part=reserve?c.Reserve:p.Value(s,c.Key);
                if(!reserve&&(c.Key is "cpuT" or "gpuT" or "vramT"))part="("+part+")";
                return c.Short.Length>0?c.Short+" "+part:part;
            }));
            var value=Text(false);
            int label=Width(title,caption)+(title.Length>0&&!tiles?Math.Max(3,px/4):0);
            int width=Math.Max(Width(value,numbers),Width(Text(true),numbers));
            blocks.Add(new(title,value,Ink(p.Colors[group.Abbr]),label,tiles?Math.Max(label,width)+pad*2:label+width));
        }
        int maxLabel=blocks.Max(b=>b.Caption);
        int CellWidth(Block b)=>b.Width+(stack?maxLabel-b.Caption:0);
        int margin=pad+2+side;
        int max=Math.Max(1,limit.Width-2*margin);
        var rows=new List<List<Block>>();var row=new List<Block>();int extent=0,total=0;
        foreach(var b in blocks){
            int width=CellWidth(b);
            if(row.Count>0&&(stack||extent+gap+width>max)){rows.Add(row);row=new();extent=0;}
            if(row.Count>0)extent+=gap;
            row.Add(b);extent+=width;total=Math.Max(total,extent);
        }
        if(row.Count>0)rows.Add(row);
        int w=2*margin+total,h=2*pad+rows.Count*rowHeight+(rows.Count-1)*rowGap;
        float fit=Math.Min(1f,Math.Min((float)limit.Width/w,(float)limit.Height/h));
        action=p.Actions?(int)Math.Ceiling((side+pad*.5f)*fit):0;
        var bmp=new Bitmap(Math.Max(1,(int)Math.Ceiling(w*fit)),Math.Max(1,(int)Math.Ceiling(h*fit)),PixelFormat.Format32bppPArgb);
        using var g=Graphics.FromImage(bmp);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(fit,fit);
        using var shape=Shape(new(.5f,.5f,w-1,h-1),minimal?0:p.Radius);
        var baseColor=ColorTranslator.FromHtml(p.Surface);
        // A barely visible hit surface keeps fully transparent bars draggable.
        using var background=new SolidBrush(Color.FromArgb(Math.Max(1,(int)(Settings.Opacity(opacity)*255)),baseColor));
        using var frame=new Pen(Color.FromArgb(85,168,200,236));
        using var shade=new SolidBrush(Color.FromArgb((int)(alpha*.72),0,3,12));
        using var divider=new Pen(Color.FromArgb(76,196,218,245));
        g.FillPath(background,shape);
        if(p.Outline&&!minimal)g.DrawPath(frame,shape);
        void Write(string text,Font font,Color color,float x,float y,int height){
            if(text.Length==0)return;
            using var brush=new SolidBrush(color);
            if(p.Shadow)g.DrawString(text,font,shade,x+.7f,y+height*.5f+1,format);
            g.DrawString(text,font,brush,x,y+height*.5f,format);
        }
        int y=pad;
        foreach(var items in rows){
            int x=margin;
            foreach(var block in items){
                if(tiles){
                    using var rect=Shape(new(x,y,block.Width,rowHeight),Math.Min(8,p.Radius));
                    using var fill=new SolidBrush(Color.FromArgb((int)(47*opacity),block.Tint));
                    g.FillPath(fill,rect);
                    using var accent=new Pen(block.Tint,2);
                    g.DrawLine(accent,x+1,y+4,x+1,y+rowHeight-4);
                    Write(block.Title,caption,block.Tint,x+pad+1,y+pad*.5f,cap);
                    Write(block.Value,numbers,p.Labels?ink:block.Tint,x+pad+1,y+pad*.5f+cap,line);
                }else{
                    if(!minimal&&x>margin&&gap>=6)g.DrawLine(divider,x-gap/2f-1,y+3,x-gap/2f-1,y+line-3);
                    Write(block.Title,caption,block.Tint,x,y,line);
                    Write(block.Value,numbers,p.Labels?ink:block.Tint,x+(stack?maxLabel:block.Caption),y,line);
                }
                x+=CellWidth(block)+gap;
            }
            y+=rowHeight+rowGap;
        }
        if(p.Actions){
            float cx=(side+pad)*.5f+1,cy=h*.5f,k=px/14f;
            using var lightning=new SolidBrush(Ink(p.Colors["RAM"]));
            if(busy)for(int i=-1;i<=1;i++)g.FillEllipse(lightning,cx+5*i*k-1.5f*k,cy-1.5f*k,3*k,3*k);
            else g.FillPolygon(lightning,new PointF[]{new(cx+2*k,cy-8*k),new(cx-5*k,cy+1*k),new(cx-1*k,cy+1*k),new(cx-3*k,cy+8*k),new(cx+5*k,cy-2*k),new(cx+1*k,cy-2*k)});
            using var pen=new Pen(Ink(p.Colors["CPU"]),Math.Max(1.5f,1.6f*k)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            g.DrawLines(pen,new PointF[]{new(w-cx-2*k,cy-4*k),new(w-cx+2*k,cy),new(w-cx-2*k,cy+4*k)});
        }
        return bmp;
    }
}
