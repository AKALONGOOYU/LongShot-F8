using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;

class Checks {
    static Bitmap Slice(Bitmap p,int y,int height) {return p.Clone(new Rectangle(0,y,p.Width,height),PixelFormat.Format32bppRgb);}
    static void Case(int type,int width,int h,int factor) {
        var rng=new Random(771+type);
        using(var page=new Bitmap(width,7200,PixelFormat.Format32bppRgb))
        using(var j=new Joiner()) {
            using(var g=Graphics.FromImage(page))using(var f=new Font("Microsoft YaHei UI",11)){
                g.Clear(type==4?Color.FromArgb(26,31,40):Color.White);
                for(int i=0;i<200;i++) {
                    int y=6+i*47;
                    if(type==1||type==3){
                        if(i%2==0)g.FillRectangle(Brushes.AliceBlue,0,y-6,width,47);
                        if(i%6==0)g.FillRectangle(Brushes.SlateGray,0,y-6,width,3);
                    }
                    if(type==2||type==4){
                        if(i%2==1)continue;
                        g.FillRectangle(Brushes.Teal,8,y,30,30);
                        g.FillRectangle(Brushes.LightGray,54,y,rng.Next(44,width/2),29);
                        g.DrawString("消息 "+i+" "+rng.Next(50000),f,Brushes.Black,60,y);
                    }else if(type==5){
                        using(var br=new SolidBrush(Color.FromArgb(255,Color.FromArgb(rng.Next(0xffffff)))))g.FillRectangle(br,5,y,width-10,41);
                    }else {
                        g.DrawString("ROW "+i.ToString("D3")+"  第 "+(1+i/20)+" 节   Sample "+(i*7919%12347).ToString("D5")+"     "+new string('A',i%5*4+2),f,Brushes.Black,18,y);
                    }
                }
            }
            int at=0;var sw=Stopwatch.StartNew();int count=0;
            while(true) {
                using(var part=Slice(page,at,h)) {
                    if(type==3){
                        using(var g=Graphics.FromImage(part)) {
                            g.FillRectangle(Brushes.DarkSlateBlue,0,0,width,58);
                            g.DrawString("固定标题  Header",SystemFonts.DefaultFont,Brushes.White,8,15);
                            g.FillRectangle(Brushes.CadetBlue,0,h-44,width,44);
                            g.DrawString("底栏  Controls",SystemFonts.DefaultFont,Brushes.White,8,h-37);
                        }
                    }
                    int res=j.Push((Bitmap)part.Clone());
                    if(at+h!=j.height)throw new Exception("Mismatch type "+type+" at "+at+" got "+res+", height "+j.height+" expected "+(at+h));
                    if(j.Push((Bitmap)part.Clone())!=0)throw new Exception("Duplicate");
                }
                count++;
                if(at==page.Height-h)break;
                at=Math.Min(page.Height-h,at+rng.Next(Math.Max(8,h/6),h*factor/100));
            }
            Console.WriteLine("Pass type "+type+" "+width+"x"+h+" frames="+count+" avg="+(sw.ElapsedMilliseconds/count)+"ms");
            using(var b=j.Result()) {
                for(int x=0;x<width;x+=13)for(int y=type==3?58:0;y<page.Height-(type==3?44:0);y+=4)
                    if(b.GetPixel(x,y)!=page.GetPixel(x,y))throw new Exception("seam "+x+","+y);
            }
        }
    }
    public static int Main() {
        try{
            for(int i=0;i<=5;i++)Case(i,i==4?550:990,i==3?860:745,i==3?56:68);
            Case(1,311,310,55);
            Case(0,1770,1040,70);
            return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
