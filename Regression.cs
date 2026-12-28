using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Reflection;

class Regression {
    static void Verify(Bitmap page,Bitmap result,int start,int length) {
        if(result.Height!=length||result.Width!=page.Width)throw new Exception("Wrong dimensions");
        for(int y=0;y<length;y+=3)
            for(int x=0;x<page.Width;x+=31)
                if(page.GetPixel(x,y+start)!=result.GetPixel(x,y))
                    throw new Exception("Seam mismatch at "+x+","+y);
    }
    static void Chat(bool up) {
        const int width=1043,viewport=475,total=6850;
        using(var page=new Bitmap(width,total,PixelFormat.Format32bppRgb))
        using(var g=Graphics.FromImage(page))
        using(var font=new Font("Microsoft YaHei UI",13))
        using(var stitch=new Joiner()){
            g.Clear(Color.White);
            for(int i=0;i<175;i++){
                int left=i%8==0?540:38;
                if(i%8==0)g.FillRectangle(Brushes.AliceBlue,left-10,i*40,440,38);
                g.DrawString("消息 "+i+"   "+(i*3779%65513)+"  "+new string('x',i%11*3),font,Brushes.Black,left,i*40);
            }
            stitch.allowUp=true;
            var rng=new Random(162);
            int at=0,count=0;
            while(true){
                int y=up?total-viewport-at:at;
                var box=new Rectangle(0,y,width,viewport);
                int d=stitch.Push(page.Clone(box,PixelFormat.Format32bppRgb));
                if(d<1||stitch.height!=at+viewport)throw new Exception("Lost overlap at "+at);
                if(stitch.Push(page.Clone(box,PixelFormat.Format32bppRgb))!=0)throw new Exception("Repeated frame");
                count++;
                if(at==total-viewport)break;
                at=Math.Min(total-viewport,at+rng.Next(6,230));
            }
            using(var full=stitch.Result())Verify(page,full,0,total);
            foreach(int cap in new[]{180,1853,total-1}){
                int start=up?total-cap:0;
                using(var cut=stitch.Result(cap))Verify(page,cut,start,cap);
                var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".png");
                try{
                    stitch.SaveTall(file,cap);
                    using(var png=new Bitmap(file))Verify(page,png,start,cap);
                }finally{if(File.Exists(file))File.Delete(file);}
            }
            Console.WriteLine("PASS chat "+(up?"up":"down")+" "+count+" frames, 3 crops, streamed PNG");
        }
    }
    static void QueueTest(){
        // Exercise the same overload policy as the live capture thread.
        var q=new System.Collections.Generic.Queue<Bitmap>();
        try{
            var stamps=new System.Collections.Generic.Queue<byte[]>();
            foreach(byte n in new byte[]{0,55,56,57,125,180,225,245}){
                q.Enqueue(new Bitmap(q.Count+1,1));stamps.Enqueue(new byte[]{n});
            }
            Shot.Reduce(q,stamps);
            if(stamps.Count!=7)throw new Exception("Stamp mismatch");
            foreach(int w in new[]{1,2,4,5,6,7,8})using(var b=q.Dequeue())
                if(b.Width!=w)throw new Exception("Queue lost an endpoint");
            if(q.Count!=0)throw new Exception("Unexpected queue length");
            Console.WriteLine("PASS backlog preserves both endpoints");
        }finally{while(q.Count>0)q.Dequeue().Dispose();}
    }
    static void OptionsTest(){
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".ini");
        try{
            var options=new Preferences{English=true,Png=true,Key=Keys.Alt|Keys.Control|Keys.S};
            options.Save(path);
            var p=Preferences.Load(path);
            if(!p.English||!p.Png||Preferences.Format(p.Key)!="Ctrl+Alt+S"||Preferences.Mod(p.Key)!=0x4003)
                throw new Exception("Settings roundtrip");
            p.Key=Keys.F8;p.Save(path);
            if(Preferences.Load(path).Key!=Keys.F8)throw new Exception("Settings update");
            foreach(Keys invalid in new[]{Keys.Enter,Keys.Escape,Keys.Space,Keys.S,Keys.Alt|Keys.F4,Keys.F12})
                if(Preferences.Valid(invalid))throw new Exception("Invalid key accepted");
            File.WriteAllText(path,"key=0");
            if(Preferences.Load(path).Key!=Keys.F8)throw new Exception("Invalid key recovery");
            Console.WriteLine("PASS language, settings, invalid key recovery and modifiers");
        }finally{if(File.Exists(path))File.Delete(path);}
    }
    static void DynamicTest(){
        using(var page=new Bitmap(720,1600,PixelFormat.Format32bppRgb))
        using(var g=Graphics.FromImage(page))
        using(var join=new Joiner()){
            g.Clear(Color.White);join.allowUp=true;
            for(int i=0;i<64;i++)g.DrawString("Message "+i+"  "+(i*25791),SystemFonts.DefaultFont,Brushes.Black,14,i*25);
            var box=new Rectangle(0,0,720,500);
            join.Push(page.Clone(box,PixelFormat.Format32bppRgb));
            var pulse=page.Clone(box,PixelFormat.Format32bppRgb);
            using(var d=Graphics.FromImage(pulse))d.FillEllipse(Brushes.Teal,280,140,24,24);
            if(join.Push(pulse)!=0)throw new Exception("False movement on a spinner");
            foreach(int y in new[]{76,282,582,899,1070}){
                box.Y=y;join.Push(page.Clone(box,PixelFormat.Format32bppRgb));
                if(join.height!=y+500)throw new Exception("Fast scroll at "+y);
            }
            using(var result=join.Result())Verify(page,result,0,1570);
            Console.WriteLine("PASS stationary overlay and variable scroll");
        }
    }
    [STAThread]public static int Main(string[] args){
        try {
            QueueTest();OptionsTest();DynamicTest();Chat(false);Chat(true);
            if(Checks.Main()!=0)return 1;
            if(args.Length>0 && args[0]=="--desktop"){
                Native.SetProcessDpiAwarenessContext((IntPtr)(-4));
                Application.EnableVisualStyles();
                if(Test.Run()!=0)throw new Exception("See bin/test.log for desktop test details");
                Console.WriteLine("PASS desktop");
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
