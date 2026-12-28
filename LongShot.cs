using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

using Timer=System.Windows.Forms.Timer;
[assembly:System.Reflection.AssemblyTitle("LongShot F8")]
[assembly:System.Reflection.AssemblyInformationalVersion("3.3.0-beta.1")]
[assembly:System.Reflection.AssemblyVersion("3.3.0.0")]

static class Native {
    [DllImport("user32.dll")]public static extern bool RegisterHotKey(IntPtr h,int id,int mod,int vk);
    [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")]public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]public static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")]public static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")]public static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);

    [DllImport("dwmapi.dll")]public static extern int DwmFlush();
    public delegate IntPtr WheelProc(int code,IntPtr msg,IntPtr data);
    [DllImport("user32.dll",SetLastError=true)]public static extern IntPtr SetWindowsHookEx(int kind,WheelProc fn,IntPtr module,int thread);
    [DllImport("user32.dll")]public static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]public static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
    [DllImport("kernel32.dll")]public static extern IntPtr GetModuleHandle(string module);
    public static IntPtr Root(IntPtr target){return GetAncestor(target,2);}
    public static bool Down(int key){return (GetAsyncKeyState(key)&0x8000)!=0;}
    public static IntPtr At(Point p){return Root(WindowFromPoint(p));}
}

class Shot:Form {
    static string Home=Application.StartupPath;
    static string AutoFile {get{return Path.Combine(Home,"keep-png.setting");}}
    readonly NotifyIcon icon=new NotifyIcon();
    readonly Timer tick=new Timer{Interval=17};
    readonly List<Strip> bars=new List<Strip>();
    readonly Joiner join=new Joiner();
    readonly Stopwatch sw=new Stopwatch();
    PanelShot panel;
    Rectangle rect;Point anchor;
    bool active,picking,suspended,bound,space,paused,rapid,step,pending,finishing,recovering,blocked,manual,atLimit;
    IntPtr root,target,hook;
    Native.WheelProc wheel;
    long sentAt,changedAt,readyAt,nextAt,stopAt,runStart;
    int tries,stalls,lastTicks,expected,undo,smallCount,shots,balance,steady;
    double perTick;
    Rows prior;
    string reason;
    long Now{get{return sw.ElapsedMilliseconds;}}
    public new static Bitmap Capture(Rectangle r) {
        var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppRgb);
        try {
            using(var g=Graphics.FromImage(b))g.CopyFromScreen(r.Location,Point.Empty,r.Size);
            return b;
        }catch{b.Dispose();throw;}
    }
    void Tip(string msg){

        icon.ShowBalloonTip(3300,"长截图 F8",msg,ToolTipIcon.Info);
    }
    bool Bind(){return bound=Native.RegisterHotKey(Handle,1,0x4000,119);}
    public bool Init(){
        Text="LongShotController";suspended=!Bind();
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        icon.Text="长截图 F8 · 上下滚动 · F8 完成";
        var menu=new ContextMenuStrip();
        menu.Items.Add("滚轮长截图     F8",null,(s,e)=>Toggle());
        menu.Items.Add("自动向下截取",null,(s,e)=>{if(!active&&!picking)Start(false);});
        ToolStripMenuItem file=new ToolStripMenuItem("复制时另存 PNG 到图片目录"){Checked=File.Exists(AutoFile)};
        file.Click+=(s,e)=>{
            try{if(!file.Checked)File.WriteAllText(AutoFile,"yes");else File.Delete(AutoFile);file.Checked=File.Exists(AutoFile);}
            catch(Exception ex){Tip(ex.Message);}
        };menu.Items.Add(file);
        menu.Items.Add(new ToolStripSeparator());
        var suspend=new ToolStripMenuItem(suspended?"恢复 F8 热键":"暂停 F8 热键");
        suspend.Click+=(s,e)=>{
            if(active||picking)return;
            if(suspended){suspended=!Bind();if(suspended){Tip("F8 正被占用");return;}}
            else{Native.UnregisterHotKey(Handle,1);bound=false;suspended=true;}
            suspend.Text=suspended?"恢复 F8 热键":"暂停 F8 热键";
            icon.Text=suspended?"长截图 · F8 已暂停":"长截图 F8 · 上下滚动 · F8 完成";
        };
        menu.Items.Add(suspend);
        menu.Items.Add("退出长截图",null,(s,e)=>{End(false,"");Application.ExitThread();});
        icon.ContextMenuStrip=menu;icon.DoubleClick+=(s,e)=>Toggle();icon.Visible=true;
        if(suspended){
            icon.Text="长截图 · 双击托盘图标开始";
            Tip("F8 已被占用。双击托盘图标开始，回车完成。");
        }
        tick.Tick+=(s,e)=>{try{Loop();}catch(Exception ex){End(false,"截取中断，"+ex.Message);}};
        wheel=OnWheel;
        return true;
    }
    void Bar(int x,int y,int width,int height){
        var b=new Strip(new Rectangle(x,y,width,height));bars.Add(b);b.Show();
    }

    void Toggle(){if(picking)return;if(active)Finish();else Start(true);}
    void Start(bool single) {
        picking=true;
        try{
            // Select the actual window under the drag, even if F8 started elsewhere.
            using(var p=new Picker()){
                p.Shown+=(s,e)=>Native.SetForegroundWindow(p.Handle);
                if(p.ShowDialog()!=DialogResult.OK)return;
                rect=p.area;
            }
            anchor=new Point(rect.X+rect.Width/2,rect.Y+rect.Height/2);
            target=Native.WindowFromPoint(anchor);root=Native.Root(target);
            if(root==IntPtr.Zero||root==Handle){Tip("请框选一个可滚动的窗口");return;}
            if(Native.GetForegroundWindow()!=root)Native.SetForegroundWindow(root);
            active=true;
            sw.Restart();
            if(!Native.RegisterHotKey(Handle,2,0x4000,27) || !Native.RegisterHotKey(Handle,3,0x4000,13)){
                End(false,"Esc 或回车已被占用");return;
            }
            space=Native.RegisterHotKey(Handle,4,0x4000,32);
            paused=false;manual=single;rapid=step=pending=finishing=blocked=recovering=atLimit=false;
            perTick=0;tries=stalls=steady=balance=expected=smallCount=shots=undo=0;reason=null;
            prior=null;nextAt=0;runStart=Now;
            Bar(rect.Left-2,rect.Top-2,rect.Width+4,2);Bar(rect.Left-2,rect.Bottom,rect.Width+4,2);
            Bar(rect.Left-2,rect.Top,2,rect.Height);Bar(rect.Right,rect.Top,2,rect.Height);
            panel=new PanelShot(join);
            panel.Command=Command;
            if(panel.Place(rect))panel.Show();
            join.allowUp=manual;missAt=-1;idle=0;
            hook=manual?IntPtr.Zero:Native.SetWindowsHookEx(14,wheel,Native.GetModuleHandle(null),0);
            readyAt=Now+95;Display();

            tick.Start();
        }catch(Exception ex){if(active)End(false,ex.Message);else Tip(ex.Message);}
        finally{picking=false;}
    }
    // While capturing, consume only wheel events inside this selection. The
    // physical input sets pace; the controller sends bounded wheel increments.
    IntPtr OnWheel(int code,IntPtr msg,IntPtr data) {
        if(code>=0 && active && msg==(IntPtr)0x20a && Native.GetForegroundWindow()==root){
            var p=new Point(Marshal.ReadInt32(data,0),Marshal.ReadInt32(data,4));
            if(Rectangle.Inflate(rect,14,14).Contains(p) && !Native.Down(17) && !Native.Down(18)){
                int delta=Marshal.ReadInt32(data,8)>>16;
                if(delta!=0&&!manual){Native.PostMessage(Handle,0x8061,(IntPtr)delta,IntPtr.Zero);return (IntPtr)1;}
            }
        }
        return Native.CallNextHookEx(hook,code,msg,data);
    }
    void Command(int id){
        if(!active)return;
        if(id==3){End(false,"");return;}
        if(id==0){Finish();return;}
        if(finishing||atLimit)return;
        if(id==1){
            if(!paused){Pause(null);return;}
            Resume(false);
        }else if(id==2){
            if(manual){
                if(paused)Resume(false);
                if(!blocked)SendTicks(join.up?-1:1);
                pending=false;
            }
            else if(paused){Resume(true);}
            else{rapid=!rapid;Display();}
        }
    }
    void Pause(string why){
        paused=true;step=false;reason=why;
        Display();
    }
    void Resume(bool once) {
        if(atLimit||finishing)return;
        if(manual){if(pump!=null && pump.Stopped){pump.Dispose();pump=new Pump(rect,root);}blocked=false;missAt=-1;}
        if(blocked){
            blocked=false;recovering=true;expected=0;prior=null;undo=2;
            pending=true;sentAt=changedAt=Now;lastTicks=1;smallCount=3;
        }
        panel.endAt=0;paused=false;step=once;reason=null;runStart=Now;stalls=0;nextAt=Now+20;
        Display();
    }
    void Pace(int delta){
        bool up=delta>0;
        if(!active||finishing||atLimit)return;
        if(up){
            if(blocked && paused && !pending){
                recovering=true;undo=2;smallCount=3;
                if(SendTicks(-1)){reason="正在回退一格…";Display();}
            }else if(!paused)Pause(null);
            return;
        }
        if(paused)Resume(false);
        if(!rapid){rapid=true;Display();}
    }
    void Display(){
        if(!active||panel==null)return;
        bool warn=reason!=null;
        string phase=finishing?"正在完成":warn?"已停下":paused?"已暂停":step?"截取一段":recovering?"校准位置":rapid?"快速截取":"自动截取";
        string hint=reason??(paused?"继续自动滚动，或只截下一段":finishing?"正在拼接最后一段":recovering?"正在找回上一段":rapid?"上滚暂停，F8 完成":"下滚加速，上滚暂停");
        if(manual&&!warn&&!paused&&!finishing){
            phase=shots==0?"等待滚动":join.up?"向上加长":"向下加长";
            hint=shots==0?"向上或向下翻 · F8 完成":(join.up?"继续上翻":"继续下滚")+" · F8 完成 · Esc 取消";
        }
        if(manual && pump!=null && pump.pressure && !warn && !finishing && !paused){
            phase="正在拼接";hint="请稍停一下，等待预览跟上";
        }
        panel.manual=manual;
        panel.phase=phase;panel.hint=hint;panel.paused=paused;panel.warning=warn;panel.fast=rapid;
        panel.action=atLimit?"已达上限":manual?"下一段":null;
        panel.Grow(rect);
        panel.Invalidate();
        Color color=warn||paused?PanelShot.Gold:Color.FromArgb(0,177,139);
        foreach(var b in bars)b.BackColor=color;
    }

    bool SameWindow(){
        IntPtr focus=Native.GetForegroundWindow();
        if(!Native.IsWindow(root)||Native.IsIconic(root)||Native.At(anchor)!=root)return false;
        if(focus!=root)return false;
        return true;
    }
    long missAt;
    int idle;
    internal static void Thin(Queue<Bitmap> frames){
        int total=frames.Count;
        for(int i=0;i<total;i++){
            var frame=frames.Dequeue();
            if(i==0||i==total-1||i%2==0)frames.Enqueue(frame);
            else frame.Dispose();
        }
    }
    sealed class Pump:IDisposable {
        readonly Queue<Bitmap> frames=new Queue<Bitmap>();
        readonly System.Threading.Thread thread;
        readonly Rectangle rect;
        readonly IntPtr root;
        readonly int capacity;
        volatile bool terminate;
        public volatile bool failed;
        public volatile bool pressure;
        public Pump(Rectangle r,IntPtr handle){
            rect=r;root=handle;capacity=Math.Max(6,Math.Min(64,36000000/(r.Width*r.Height)));
            thread=new System.Threading.Thread(Run){IsBackground=true};thread.Start();
        }
        public Bitmap Next(){
            lock(frames){
                if(frames.Count<capacity/3)pressure=false;
                return frames.Count==0?null:frames.Dequeue();
            }
        }
        public bool Empty{get{lock(frames)return frames.Count==0;}}
        unsafe bool Different(Bitmap b,byte[] last){
            var data=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            int changes=0,k=0;
            try{
                for(int y=0;y<rect.Height;y+=3){
                    byte* p=(byte*)data.Scan0+y*data.Stride;
                    for(int x=0;x<rect.Width;x+=7){
                        byte val=p[x*4+1];if(Math.Abs(last[k]-val)>18)changes++;
                        last[k++]=val;
                    }
                }
            }finally{b.UnlockBits(data);}
            return changes>=5;
        }
        void Run(){
            try{
                var content=new byte[((rect.Width+6)/7)*((rect.Height+2)/3)];
                int same=0;
                while(!terminate){
                    if(Native.GetForegroundWindow()!=root){System.Threading.Thread.Sleep(10);continue;}
                    long t=Stopwatch.GetTimestamp();
                    var b=Capture(rect);
                    if(Different(b,content)){
                        lock(frames){
                            // Keep the earliest pending overlap. If the consumer falls
                            // behind, thin the interior instead of losing the entire start.
                            if(frames.Count>=capacity) {
                                Thin(frames);
                            }
                            pressure=frames.Count>=capacity*2/3;
                            frames.Enqueue(b);
                        }
                        same=0;
                    }else{b.Dispose();same++;}
                    int delay=(same>50?22:11)-(int)((Stopwatch.GetTimestamp()-t)*1000/Stopwatch.Frequency);
                    if(delay>0)System.Threading.Thread.Sleep(delay);
                }
            }catch{failed=true;}
        }
        public bool Stopped{get{return terminate;}}
        public void Stop(){terminate=true;thread.Join();}
        public void Dispose(){
            Stop();
            lock(frames)while(frames.Count>0)frames.Dequeue().Dispose();
        }
    }
    Pump pump;
    long nextPaint;
    void Follow(){
        if(pump==null||pump.failed){End(false,"采样中断，请重新框选");return;}
        if(finishing&&Now>=stopAt)pump.Stop();
        long sliceStart=Now;
        for(int i=0;i<8 && (i==0||Now-sliceStart<25);i++){
            var b=pump.Next();if(b==null)break;
            if(paused||atLimit){b.Dispose();continue;}
            ProcessFrame(b);
            if(!active)return;
        }
        if(missAt>=0 && Now-missAt>275 && !blocked){
            blocked=true;reason=join.up?"请下滚一点找回重叠处":"请上滚一点找回重叠处";
            Display();
        }
        if(nextPaint!=0&&Now>=nextPaint){Display();nextPaint=0;}
        if(finishing&&Now>=stopAt&&pump.Empty){
            if(missAt>=0 && !atLimit){
                finishing=false;blocked=true;
                Pause("未接上，继续找回或完成前段");
                return;
            }
            End(true,atLimit?"已达上限":"");
        }
    }
    void ProcessFrame(Bitmap frame){
        var rows=new Rows(frame);
        int d=join.Push(frame,rows,0);
        if(d>0){
            shots++;idle=0;missAt=-1;reason=null;blocked=false;

            if(nextPaint==0)nextPaint=Now+65;
        }else if(d==-2){atLimit=true;Pause("已达单图上限，请按 F8");}
        else if(d<0){
            if(missAt<0)missAt=Now;
            if(Now-missAt>270 && !blocked){
                blocked=true;reason=join.up?"请下滚一点找回重叠处":"请上滚一点找回重叠处";
                Display();
            }
        }else{
            if(blocked){reason=null;blocked=false;Display();}
            missAt=-1;idle++;
        }
    }
    void Loop() {
        if(!active||Now<readyAt)return;
        if(!SameWindow()){End(false,"窗口已切换，截图已取消");return;}
        if(join.last==null) {
            Native.DwmFlush();int n=join.Push(Capture(rect));
            if(n<0){End(false,"选区太大");return;}
            if(manual){nextPaint=0;pump=new Pump(rect,root);}
            nextAt=Now+10;Display();
            if(finishing&&!manual)End(true,"");
            return;
        }
        if(manual){Follow();return;}
        if(finishing && (!pending||Now>=stopAt)){End(true,pending?"尾段尚未稳定，已保留上段":"");return;}
        if(pending){Observe();return;}
        if(paused||Now<nextAt)return;

        if(!manual && Now-runStart>60000){Pause("已截取 60 秒，可继续或完成");return;}
        if(Native.Down(17)||Native.Down(16)||Native.Down(18)||Native.Down(1)||Native.Down(2))return;
        int ticks;
        if(perTick<=0)ticks=rect.Height<540?1:2;
        else ticks=Math.Max(1,Math.Min(10,(int)Math.Round(rect.Height*(rapid?0.62:0.48)/perTick)));
        if(stalls>0||smallCount>0)ticks=1;
        if(!SendTicks(ticks))Pause("无法滚动，请检查选区");
    }
    bool SendTicks(int ticks) {
        if(!SameWindow())return false;
        if(!Native.IsWindow(target)||Native.Root(target)!=root)target=Native.WindowFromPoint(anchor);
        int pt=(anchor.X&65535)|((anchor.Y&65535)<<16);
        int wheelData=unchecked((-120*ticks)<<16);
        if(!Native.PostMessage(target,0x20a,(IntPtr)wheelData,(IntPtr)pt))return false;
        balance=ticks>0?ticks:balance+ticks;
        expected=perTick>0 && steady>=1 && balance>0?(int)Math.Round(perTick*balance):0;
        pending=true;prior=null;changedAt=sentAt=Now;
        lastTicks=ticks;

        return true;
    }
    void Observe(){
        long age=Now-sentAt;
        if(age<32)return;
        Bitmap b=Capture(rect);
        var rows=new Rows(b);
        bool quiet=prior!=null&&prior.Still(rows);
        if(!quiet)changedAt=Now;
        prior=rows;
        bool unmoved=join.previous.Still(rows);
        int wait=unmoved?(stalls==0?235:365):(rapid?22:34);
        if(age<650 && ((unmoved && age<wait)||(!unmoved&&(age<64||Now-changedAt<wait)))){b.Dispose();return;}
        int d=join.Push(b,rows,expected);

        if(d==-2){
            atLimit=true;pending=false;Pause("达到图像上限，请完成当前段");return;
        }
        if(d<0 && age<405)return;
        pending=false;prior=null;
        if(d<0){
            if(!finishing && !paused && undo<2 && (lastTicks>1||recovering)){
                int back=lastTicks>1?Math.Max(1,lastTicks/2):1;
                undo++;recovering=true;smallCount=3;Display();
                if(SendTicks(-back))return;
            }
            blocked=true;
            if(finishing){End(true,"末段未接上，已保留前段");return;}
            Pause("未接上，可上滚回退后重试");return;
        }
        if(d>0) {
            if(!recovering&&lastTicks>0&&d>=8){
                double v=(double)d/lastTicks;
                if(perTick<=0)perTick=v;
                else if(Math.Abs(v-perTick)<Math.Max(2,0.09*perTick)){steady++;perTick=perTick*0.5+v*0.5;}
                else if(steady==0 && v>perTick*0.80 && v<perTick*1.5)perTick=v;
            }
            blocked=false;reason=null;recovering=false;stalls=tries=undo=0;shots++;if(smallCount>0)smallCount--;
            nextAt=Now+(manual||rapid?0:40);
            if(finishing){End(true,"");return;}
            if(step){Pause(null);return;}
            Display();return;
        }
        if(finishing){End(true,"");return;}
        if(recovering){
            recovering=false;smallCount=3;
            if(undo>=2 && lastTicks<0){
                blocked=false;undo=0;Pause("已回到上一段，可继续");return;
            }
            if(undo>=2){blocked=false;undo=0;}
            nextAt=Now+100;Display();return;
        }
        if(paused)return;
        stalls++;
        if(shots==0) {
            if(tries++==0 && target!=root){target=root;nextAt=Now+55;return;}
            if(stalls<3){nextAt=Now+110;return;}
            Pause("未滚动，检查选区或点完成");return;
        }
        if(stalls<2){nextAt=Now+110;return;}
        End(true,"");
    }
    void Finish(){
        if(finishing)return;

        if(manual && !paused && !atLimit){finishing=true;stopAt=Now+310;Display();return;}
        if(atLimit||blocked){End(true,atLimit?"已达上限，仅复制当前段":"未接上的末段未包含");return;}
        if(join.last!=null && !pending){End(true,"");return;}
        finishing=true;stopAt=Now+620;Display();
    }
    void End(bool save,string message) {
        if(!active)return;
        active=false;tick.Stop();if(pump!=null){pump.Dispose();pump=null;}
        if(hook!=IntPtr.Zero){Native.UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}
        Native.UnregisterHotKey(Handle,2);Native.UnregisterHotKey(Handle,3);
        if(space)Native.UnregisterHotKey(Handle,4);
        int limit=panel!=null?panel.endAt:0;
        if(panel!=null){panel.Dispose();panel=null;}
        foreach(var b in bars)b.Dispose();bars.Clear();prior=null;

        try{
            if(save&&join.last!=null) {
                int rows=limit>0?Math.Min(limit,join.height):join.height;
                if(rows>60000 || (long)rows*rect.Width>56000000){
                    string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"长截图");

                    Directory.CreateDirectory(folder);
                    string path=Path.Combine(folder,"长截图-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".png");
                    join.SaveTall(path,limit);
                    bool fileCopied=false;
                    try{var list=new System.Collections.Specialized.StringCollection();list.Add(path);Clipboard.SetFileDropList(list);fileCopied=true;}catch{}
                    Tip((fileCopied?"已复制超长 PNG 文件":"超长图已保存")+"\n"+path+"\n"+message);return;
                }
                using(Bitmap image=join.Result(limit)){
                    join.Dispose();
                    string summary=image.Width+" × "+image.Height;
                    bool copied=false;
                    try{Clipboard.SetDataObject(image,true,8,65);copied=true;}catch(ExternalException){}
                    string output="";
                    if(!copied||File.Exists(AutoFile)){
                        try{
                            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"长截图");
                            Directory.CreateDirectory(folder);
                            var path=Path.Combine(folder,"长截图-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".png");
                            image.Save(path,ImageFormat.Png);
                            output="已保存到 "+path;
                        }catch(Exception ex){output="保存失败，"+ex.Message;}
                    }
                    Tip((copied?"已复制 "+summary+"，Ctrl+V 粘贴":"剪贴板忙")+(message==""?"":"\n"+message)+(output==""?"":"\n"+output));
                }
            }else if(message!="")Tip(message);
        }catch(Exception ex){Tip(ex.Message);}finally{join.Dispose();}
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312){
            int id=m.WParam.ToInt32();
            if(id==1)Toggle();
            else if(active){if(id==2)End(false,"");else if(id==3)Finish();else if(id==4)Command(1);}
            return;
        }
        if(m.Msg==0x8061){if(active)Pace(m.WParam.ToInt32());return;}
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            if(active)End(false,"");
            if(bound)Native.UnregisterHotKey(Handle,1);
            tick.Dispose();icon.Visible=false;icon.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread]public static int Main(string[] args){
        if(!Native.SetProcessDpiAwarenessContext((IntPtr)(-4)))Native.SetProcessDPIAware();
        Application.EnableVisualStyles();

        bool first;
        using(var m=new System.Threading.Mutex(true,@"Local\LongShotF8_v1",out first)){
            if(!first){MessageBox.Show("长截图已经在运行。请按 F8，或双击托盘图标。","LongShot F8");return 0;}
            using(var app=new Shot()){
                if(!app.Init())return 2;
                Application.Run();
            }
        }
        return 0;
    }
}
