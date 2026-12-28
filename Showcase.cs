// Offline illustration. All text and frames are synthetic. No screen or clipboard access.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
class Showcase {
    static void Settings(bool english,float scale,string file){
        var p=new Preferences{English=english,Key=english?Keys.Control|Keys.Alt|Keys.S:Keys.F8,Png=english};
        using(var form=new SettingsWindow(p,x=>null,scale)){
            form.FormBorderStyle=FormBorderStyle.None;
            form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-12000,-12000);
            form.ShowInTaskbar=false;form.Show();form.Refresh();
            using(var image=new Bitmap(form.Width,form.Height)){
                form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
                image.Save(file,ImageFormat.Png);
            }
        }
    }
    static void Text(Graphics g,string t,int x,int y,int size,Color color,bool bold){
        using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(color))g.DrawString(t,f,brush,x,y);
    }
    [STAThread]static void Main(){
        Native.SetProcessDpiAwarenessContext((IntPtr)(-4));
        Application.EnableVisualStyles();
        Directory.CreateDirectory("bin/frames");
        Settings(false,1,"bin/zh.png");Settings(true,1,"bin/en.png");Settings(true,1.5f,"bin/high.png");
        Color ink=Color.FromArgb(16,33,49),mint=Color.FromArgb(44,236,185);
        using(var logo=new Bitmap("Logo.png"))
        using(var page=new Bitmap(520,1120,PixelFormat.Format32bppRgb))
        using(var pg=Graphics.FromImage(page))
        using(var j=new Joiner{allowUp=true}){
            pg.Clear(Color.White);
            string[] lines={"整理本周的产品反馈","Which requests came up most often?","快速滚动时，保留更多重叠画面。","Keep the preview in sync.","还需要测试上下两个方向。","Try a long chat and a five-page PDF.","英文设置页也检查过了吗？","Yes. The shortcut can be changed.","支持保存到本地文件夹吗？","Choose PNG in Settings.","我只想截到上一条消息。","Pause and drag the yellow line.","好，把这一段发给我吧。","Press F8 to copy the result."};
            for(int i=0;i<lines.Length;i++){
                int x=i%2==0?20:57;
                using(var bg=new SolidBrush(i%2==0?Color.FromArgb(234,241,248):Color.FromArgb(208,249,238)))pg.FillRectangle(bg,x,i*80+6,440,68);
                Text(pg,(i+1).ToString("00")+"   "+(i%2==0?"LIN":"JAY"),x+12,i*80+13,12,Color.Teal,true);
                Text(pg,lines[i],x+12,i*80+34,17,ink,false);
            }
            for(int k=0;k<83;k++){
                int at=Math.Min(800,Math.Max(0,k-9)*16);
                j.Push(page.Clone(new Rectangle(0,at,520,320),PixelFormat.Format32bppRgb));
                if(j.height!=at+320)throw new Exception("Demo misalignment "+at);
                using(var b=new Bitmap(1000,508))
                using(var g=Graphics.FromImage(b)){
                    g.Clear(ink);g.DrawImage(logo,new Rectangle(32,24,56,56));
                    Text(g,"LongShot F8",98,26,30,Color.White,true); Text(g,"WINDOWS    /    4.0  BETA",99,65,13,mint,true);
                    Text(g,k<10?"01    框选  /  Select":k<60?"02    滚动  /  Scroll":"03    复制  /  Copy",352,39,20,Color.White,true);
                    g.DrawImage(page,new Rectangle(41,111,520,320),0,at,520,320,GraphicsUnit.Pixel);
                    using(var pen=new Pen(mint,3))g.DrawRectangle(pen,39,109,524,324);
                    Text(g,k<60?"F8     ·     选择正文，向下滚动     /     Scroll inside the frame":"F8     ·     长图已拼接     /     Ready to copy",37,453,16,mint,true);
                    Text(g,"拼接预览   /   Live preview",645,30,18,Color.White,true);
                    int h=j.height/3;
                    var r=new Rectangle(727,73,173,h);
                    j.Draw(g,r,true);
                    using(var pen=new Pen(mint,2))g.DrawRectangle(pen,r.Left-1,r.Bottom-107,r.Width+2,108);
                    Text(g,"520 × "+j.height+" px",746,457,17,mint,true);
                    b.Save("bin/frames/"+k.ToString("D3")+".png",ImageFormat.Png);
                }
            }
        }
    }
}
