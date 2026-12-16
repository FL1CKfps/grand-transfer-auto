using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class QueueWindow {
    sealed class Canvas:Panel { public Canvas(){DoubleBuffered=true;Dock=DockStyle.Fill;} }
    readonly Canvas dash=new Canvas();
    readonly Color mint=Color.FromArgb(110,235,208);
    readonly List<double> history=new List<double>();
    readonly bool[] finished=new bool[99];
    double rate, fraction;
    int count;
    string remaining="Estimating", message="Preparing queue";
    Button verify;
    bool demo;
    void InitDashboard(){
        Controls.Add(dash);
        dash.Visible=false;
        dash.Paint+=DrawDashboard;
        pause=ActionButton("Pause",580,33,144,true);
        pause.Parent=dash;
        pause.Enabled=false;
        pause.Click+=delegate{if(demo){paused=!paused;pause.Text=paused?"Resume":"Pause";dash.Invalidate();}else TogglePause();};
        verify=ActionButton("Verify",580,33,144);
        verify.Parent=dash;
        verify.Visible=false;
        verify.Click+=delegate{
            view.Visible=!view.Visible;
            if(view.Visible)view.BringToFront();
            verify.Text=view.Visible?"Back":"Verify";
        };
        view.Dock=DockStyle.None;view.SetBounds(0,96,760,458);
        view.Visible=false;
        Controls.Add(view);
    }
    void Points(double speed){
        history.Add(speed);
        if(history.Count>80)history.RemoveAt(0);
        dash.Invalidate();
    }
    void Demo(){
        demo=true;setup.Visible=false;dash.Visible=true;
        index=count=2;finished[0]=finished[1]=true;
        received=100*1048576;expected=volume;fraction=.05;
        remaining="3h 26m";rate=11.93;
        for(int i=0;i<80;i++)Points(Math.Max(.2,Math.Min(1,i/15.0)*(11+1.7*Math.Sin(i*.32)+Math.Sin(i*1.7)+.6*Math.Cos(.81*i))));
        pause.Enabled=true;
        message="Preview only    /    No files are being transferred";
    }
    void DrawDashboard(object sender,PaintEventArgs e){
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Action<string,int,int,int,Color> write=(s,x,y,size,color)=>{
            using(var font=Face(size,size>=16 || size==12))
                TextRenderer.DrawText(g,s,font,new Point(x,y),color,TextFormatFlags.NoPadding);
        };
        var white=Color.White;
        var track=Color.FromArgb(52,50,74);
        using(var gradient=new LinearGradientBrush(new Rectangle(0,0,760,96),Color.FromArgb(51,32,91),Color.FromArgb(134,48,97),0f))
            g.FillRectangle(gradient,0,0,760,96);
        write(demo?"D A S H B O A R D    /    P R E V I E W":"G R A N D   T R A N S F E R   A U T O",34,16,12,pink);
        write(count==totalParts?(extracting?"Extracting archives":"Transfer complete"):paused?"Transfer paused":"Downloading part "+(index+1).ToString("00")+" of "+totalParts,34,37,28,white);
        write("DOWNLOAD SPEED",34,119,12,muted);
        write("TIME LEFT",306,119,12,muted);
        write("SAVED PARTS",568,119,12,muted);
        write((paused?0:rate).ToString("F2")+" MiB/s",34,139,26,mint);
        write(paused?"Paused":remaining,306,139,26,white);
        write(count+" / "+totalParts,568,139,26,white);
        using(var grid=new Pen(track)){
            foreach(int y in new[]{195,227,259,291})g.DrawLine(grid,34,y,724,y);
        }
        if(history.Count>1){
            double peak=Math.Max(1,history.Max()*1.1);
            var pts=history.Select((v,i)=>new PointF(34+i*690f/79,291-(float)(v/peak*96))).ToArray();
            using(var fill=new LinearGradientBrush(new Rectangle(34,194,690,99),Color.FromArgb(95,mint),Color.FromArgb(0,mint),90f))
                g.FillPolygon(fill,pts.Concat(new[]{new PointF(pts.Last().X,291),new PointF(34,291)}).ToArray());
            using(var pen=new Pen(mint,2))g.DrawLines(pen,pts);
        }
        write("Current part",34,311,16,white);
        write(String.Format("{0:N0} / {1:N0} MiB",received/1048576,expected/1048576),178,312,15,muted);
        write(fraction.ToString("P1"),650,311,16,pink);
        using(var bg=new SolidBrush(track))
        using(var fg=new SolidBrush(pink))
        using(var ok=new SolidBrush(mint)){
            g.FillRectangle(bg,34,343,690,9);
            g.FillRectangle(fg,34,343,(float)fraction*690,9);
            write("Overall progress",34,380,16,white);
            write(((count+(count==totalParts?0:fraction))/totalParts).ToString("P1"),650,380,16,mint);
            for(int i=0;i<totalParts;i++)g.FillRectangle(finished[i]?ok:i==index?fg:bg,34+i*690f/totalParts,414,690f/totalParts-2,22);
        }
        using(var font=Face(15,false))
            TextRenderer.DrawText(g,paused?"Paused. Your download position is saved.":message,font,new Rectangle(34,462,690,80),muted,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
    }
}
