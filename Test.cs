using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
class Test {
 [DllImport("dwmapi.dll")]static extern int DwmFlush();
 static Bitmap Part(Bitmap page,int y){return page.Clone(new Rectangle(0,y,620,450),PixelFormat.Format32bppRgb);}
 public static int Run(){
  string log=Path.Combine(Application.StartupPath,"test.log");
  try{
   using(Bitmap page=new Bitmap(620,2400,PixelFormat.Format32bppRgb))
   using(Joiner j=new Joiner()){
    using(Graphics g=Graphics.FromImage(page)){
     g.Clear(Color.White);
     for(int i=0;i<70;i++)g.DrawString("长截图测试    "+i+"    "+(i*17871)+"   ·   "+(new string('X',i%20)),SystemFonts.MessageBoxFont,Brushes.Black,14,i*35);
    }
    foreach(int y in new int[]{0,0,118,213,464,465,790,1046,1290,1510,1750,1950}){
     int d=j.Push(Part(page,y));if(j.height!=450+y)throw new Exception("offset "+y+" got "+d+" height "+j.height);
    }
    if(j.Push(Part(page,0))!=-1)throw new Exception("reverse");
    using(Bitmap b=j.Result()){
     for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y)!=page.GetPixel(x,y))throw new Exception("pixel");
     if(!new DataObject(b).GetDataPresent(DataFormats.Bitmap))throw new Exception("bitmap format");
    }
    using(Form f=new Form()){
     f.FormBorderStyle=FormBorderStyle.None;f.StartPosition=FormStartPosition.Manual;f.Bounds=new Rectangle(100,100,620,450);f.TopMost=true;f.BackgroundImageLayout=ImageLayout.None;
     using(Bitmap first=Part(page,0))using(Bitmap second=Part(page,165)){
      f.BackgroundImage=first;f.Show();f.Refresh();Application.DoEvents();DwmFlush();
      using(Bitmap a=Shot.Capture(f.Bounds)){
       f.BackgroundImage=second;f.Refresh();Application.DoEvents();DwmFlush();
       using(Bitmap b=Shot.Capture(f.Bounds)){int d=Joiner.Offset(a,b);if(d!=165)throw new Exception("screen "+d);}
      }
      f.BackgroundImage=null;f.Close();
     }
    }
   }
   File.WriteAllText(log,"PASS 620x2400 all pixels, duplicate, reverse, desktop 165px, Bitmap");return 0;
  }catch(Exception ex){File.WriteAllText(log,ex.ToString());return 1;}
 }
}
