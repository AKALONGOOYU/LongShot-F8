using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.IO;
using Timer=System.Windows.Forms.Timer;

using System.Drawing.Drawing2D;
class Picker:Form {
 Point start; bool dragging,tooSmall;
 public Rectangle area;
 public Picker(){
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  Bounds=SystemInformation.VirtualScreen;Text=Preferences.L("长截图 · 框选滚动区域","LongShot F8 · Select a scroll area");ShowInTaskbar=true;TopMost=true;
  DoubleBuffered=true;Cursor=Cursors.Cross;KeyPreview=true;
  BackgroundImage=Shot.Capture(Bounds);
 }
 protected override void OnPaint(PaintEventArgs e){
  using(Brush shade=new SolidBrush(Color.FromArgb(115,0,0,0)))e.Graphics.FillRectangle(shade,ClientRectangle);
  if(dragging){
   e.Graphics.DrawImage(BackgroundImage,area,area,GraphicsUnit.Pixel);
   e.Graphics.DrawRectangle(Pens.Aquamarine,area);
  }
  string msg=(dragging?area.Width+" × "+area.Height+"   ":"")+Preferences.L("框选滚动正文   ·   ","Select scrolling content   ·   ")+Preferences.Shortcut+Preferences.L(" 完成   ·   Esc 取消"," finish   ·   Esc cancel");
  if(!dragging && tooSmall)msg=Preferences.L("请重新框选，宽至少 80 像素，高至少 120 像素","Select an area at least 80 × 120 pixels");
  Point pt=PointToClient(Cursor.Position);
  Rectangle screen=RectangleToClient(Screen.FromPoint(Cursor.Position).Bounds);
  using(Font font=new Font("Microsoft YaHei UI",12)){
   Size sz=TextRenderer.MeasureText(msg,font);
   Rectangle r=new Rectangle(Math.Max(screen.Left,Math.Min(screen.Right-sz.Width-24,pt.X+14)),pt.Y>screen.Top+75?pt.Y-62:pt.Y+24,sz.Width+24,sz.Height+16);
   using(Brush bg=new SolidBrush(Color.FromArgb(22,39,55)))e.Graphics.FillRectangle(bg,r);
   TextRenderer.DrawText(e.Graphics,msg,font,r,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  }
 }
 protected override void OnMouseDown(MouseEventArgs e){if(e.Button!=MouseButtons.Left){Close();return;} start=e.Location;dragging=true;Capture=true;}
 protected override void OnMouseMove(MouseEventArgs e){if(dragging)area=new Rectangle(Math.Min(e.X,start.X),Math.Min(e.Y,start.Y),Math.Abs(e.X-start.X),Math.Abs(e.Y-start.Y));Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){if(!dragging)return;OnMouseMove(e);dragging=false;Capture=false;if(area.Width<80||area.Height<120){tooSmall=true;Invalidate();return;}area=RectangleToScreen(area);DialogResult=DialogResult.OK;Close();}
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();}
 protected override void Dispose(bool disposing){if(disposing&&BackgroundImage!=null){var b=BackgroundImage;BackgroundImage=null;b.Dispose();}base.Dispose(disposing);}
}
class Strip:Form {
 public Strip(Rectangle r){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Bounds=r;
  Region=new Region(new Rectangle(Point.Empty,r.Size));Opacity=0.97;BackColor=Color.FromArgb(0,183,148);ForeColor=Color.White;
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
 protected override void OnPaint(PaintEventArgs e){if(Text!="")TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);}
}

sealed class PanelShot:Form {
    public static readonly Color Mint=Color.FromArgb(55,226,179),Gold=Color.FromArgb(255,193,92),Night=Color.FromArgb(21,29,43);
    public Action<int> Command;
    public string phase=Preferences.L("准备截取","Ready"),hint=Preferences.L("滚轮向下加速，向上暂停","Down faster · Up pauses");
    public bool paused,warning,fast;
    public string action;
    readonly Joiner join;
    Rectangle stop,hold,add,close,photo,status;
    readonly Font headline=new Font("Microsoft YaHei UI",11,FontStyle.Bold);
    readonly Font small=new Font("Microsoft YaHei UI",9);
    readonly Font text=new Font("Microsoft YaHei UI",10);
    int hover=-1;
    public int endAt;
    Rectangle preview;
    bool trim;
    public bool CanTrim{get{return side && paused && preview.Height>=10 && join.last!=null;}}
    public bool manual;
    bool side;
    int oldHeight;
    public void Grow(Rectangle r){
        if(!side||join.last==null||oldHeight==join.height)return;
        oldHeight=join.height;
        Place(r);
    }
    static int Clamp(int x,int min,int max){return Math.Max(min,Math.Min(x,max));}
    public PanelShot(Joiner j){
        join=j;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;TopMost=true;BackColor=Night;
        Text=Preferences.L("长截图 · 进度","LongShot F8 · Preview");DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
    }
    public bool Place(Rectangle r) {
        var s=Screen.FromRectangle(r).Bounds;
        int w=242,h=Math.Min(s.Height-28,join.last==null?310:Math.Max(310,184+(int)Math.Min(2200L,216L*join.height/r.Width)));
        int gap=10;
        int x=r.Right+gap,y=Clamp(r.Top,s.Top+10,s.Bottom-h-10);
        if(x+w>s.Right-5)x=r.Left-gap-w;
        if(x>=s.Left+5 && h>=280){
            side=true;
            close=new Rectangle(w-39,8,32,32);
            photo=new Rectangle(12,48,w-24,h-174);
            status=new Rectangle(10,h-123,w-20,30);
            hold=new Rectangle(12,h-88,105,35);add=new Rectangle(125,h-88,w-137,35);
            stop=new Rectangle(12,h-46,w-24,36);
        } else {
            w=Math.Min(620,s.Width-12);h=56;
            x=Clamp(r.Left,s.Left+5,s.Right-w-5);
            y=r.Top-s.Top>=h+5?r.Top-h-4:r.Bottom+4;
            if(y+h>s.Bottom||w<453)return false;
            status=new Rectangle(10,0,w-340,h);
            hold=new Rectangle(w-331,9,84,38);add=new Rectangle(w-241,9,82,38);
            stop=new Rectangle(w-153,9,109,38);close=new Rectangle(w-41,9,36,38);
        }
        Bounds=new Rectangle(x,y,w,h);
        using(var path=Round(new Rectangle(0,0,w,h),14))Region=new Region(path);
        return !Bounds.IntersectsWith(r);
    }
    static GraphicsPath Round(Rectangle r,int radius){
        var p=new GraphicsPath();int d=radius*2;
        p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    static void Label(Graphics g,string txt,Font ft,Rectangle r,Color color,bool left) {
        TextRenderer.DrawText(g,txt,ft,r,color,TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(left?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
    }
    void Button(Graphics g,int id,Rectangle r,string caption,Color bg,Color fg){
        using(var p=Round(r,8))using(var br=new SolidBrush(hover==id?ControlPaint.Light(bg,0.20f):bg))g.FillPath(br,p);
        Label(g,caption,id==0?headline:text,r,fg,false);
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
    protected override void WndProc(ref Message m){if(m.Msg==0x21){m.Result=(IntPtr)3;return;}base.WndProc(ref m);}
    int Hit(Point p){return stop.Contains(p)?0:hold.Contains(p)?1:add.Contains(p)?2:close.Contains(p)?3:-1;}
    void SetEnd(int y){
        int pos=Clamp(y-preview.Y,0,preview.Height);
        if(join.up)pos=preview.Height-pos;
        int height=(int)Math.Round(pos*join.height/(double)preview.Height);
        endAt=pos>=preview.Height-1?0:Math.Max(24,height);
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if(CanTrim && photo.Contains(e.Location) && e.Button==MouseButtons.Left){
            trim=true;Capture=true;SetEnd(e.Y);
        }
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(trim){if(CanTrim)SetEnd(e.Y);return;}
        int k=Hit(e.Location);
        Cursor=CanTrim&&photo.Contains(e.Location)?Cursors.SizeNS:k<0?Cursors.Default:Cursors.Hand;
        if(k!=hover){hover=k;Invalidate();}
    }
    protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){
        if(trim){trim=false;Capture=false;if(CanTrim)SetEnd(e.Y);return;}
        int i=Hit(e.Location);
        if(e.Button==MouseButtons.Left && i>=0 && Command!=null){
            if(i==2 && endAt>0){endAt=0;Invalidate();return;}
            Command(i);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        Color accent=warning?Gold:Mint;
        string size=join.height>0?(endAt>0?endAt:join.height).ToString("N0")+" px":"";
        Color button=Color.FromArgb(49,62,81);
        if(side){
            using(var br=new SolidBrush(accent))g.FillEllipse(br,15,20,8,8);
            Label(g,endAt>0?Preferences.L("已选终点","Trimmed"):phase,headline,new Rectangle(31,5,103,38),accent,true);
            Label(g,size,small,new Rectangle(132,5,74,38),Color.Gainsboro,true);
            using(var br=new SolidBrush(Color.FromArgb(9,16,26)))g.FillRectangle(br,photo);
            if(join.last!=null){
                int ww=join.last.Width,hh=join.height;
                double scale=Math.Min((photo.Width-8)/(double)ww,(photo.Height-8)/(double)hh);
                int w=Math.Max(2,(int)(ww*scale)),h=Math.Max(2,(int)(hh*scale));
                Rectangle target=new Rectangle(photo.X+(photo.Width-w)/2,photo.Y+4,w,h);
                g.InterpolationMode=InterpolationMode.Low;
                preview=target;
                join.Draw(g,target,true);
                int view=Math.Max(3,(int)(join.last.Height*scale));
                if(!paused){
                    using(Pen outline=new Pen(Mint,1))g.DrawRectangle(outline,target.X-1,target.Top-1,target.Width+2,target.Height+2);
                    using(Pen p=new Pen(accent,1))g.DrawRectangle(p,target.X-1,join.up?target.Top:target.Bottom-view,target.Width+2,view);
                }else{
                    int retained=endAt<=0?target.Height:(int)Math.Round((double)target.Height*endAt/join.height);
                    int y=join.up?target.Bottom-retained:target.Top+retained;
                    using(Brush shade=new SolidBrush(Color.FromArgb(190,10,17,25)))
                        g.FillRectangle(shade,target.X,join.up?target.Top:y,target.Width,Math.Max(0,target.Height-retained));
                    using(Pen pen=new Pen(Gold,2))g.DrawLine(pen,photo.Left+5,y,photo.Right-5,y);
                    using(Brush knob=new SolidBrush(Gold))g.FillEllipse(knob,photo.Right-13,y-6,12,12);
                }
            }
            Label(g,endAt>0?(join.up?Preferences.L("仅保留黄线下方的内容","Keep below the line"):Preferences.L("仅保留黄线上方的内容","Keep above the line")):paused&&!warning?Preferences.L("拖动预览中的黄线选择终点","Drag yellow line to trim"):hint,small,status,warning?Gold:Color.FromArgb(196,211,225),false);
        } else {
            Label(g,phase+"   "+size,headline,new Rectangle(15,0,status.Width,31),accent,true);
            Label(g,hint,small,new Rectangle(15,26,status.Width,24),Color.Gainsboro,true);
        }
        Button(g,1,hold,paused?Preferences.L("继续","Resume"):Preferences.L("暂停","Pause"),button,Color.White);
        Button(g,2,add,endAt>0?Preferences.L("恢复全长","Restore"):action??(paused?Preferences.L("下一段","Next"):fast?Preferences.L("恢复常速","Normal"):Preferences.L("加速","Faster")),button,Color.White);
        Button(g,0,stop,Preferences.L("完成","Done")+((side||Preferences.Shortcut.Length<5)?"  "+Preferences.Shortcut:""),Mint,Night);
        Button(g,3,close,"✕",Night,Color.LightGray);
    }
    protected override void Dispose(bool disposing){if(disposing){headline.Dispose();small.Dispose();text.Dispose();}base.Dispose(disposing);}
}
