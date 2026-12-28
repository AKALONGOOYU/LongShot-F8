using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Globalization;

// Current user's preferences only. No captures, titles or activity log.
sealed class Preferences {
    public bool English=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
    public bool Png;
    public Keys Key=Keys.F8;
    public static readonly string DirectoryPath=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LongShotF8");
    public static readonly string FilePath=Path.Combine(DirectoryPath,"settings-v4.ini");
    public static Preferences Current=new Preferences();
    public static string L(string zh,string en){return Current.English?en:zh;}
    public static string Shortcut {get{return Format(Current.Key);}}
    public static string Format(Keys k){
        var c=k&Keys.KeyCode;
        string label=(c>=Keys.D0&&c<=Keys.D9)?((int)c-48).ToString():c.ToString();
        return ((k&Keys.Control)!=0?"Ctrl+":"")+((k&Keys.Alt)!=0?"Alt+":"")+((k&Keys.Shift)!=0?"Shift+":"")+label;
    }
    public static bool Valid(Keys k){
        var c=k&Keys.KeyCode;
        bool function=c>=Keys.F1&&c<=Keys.F11;
        bool alnum=(c>=Keys.A&&c<=Keys.Z)||(c>=Keys.D0&&c<=Keys.D9);
        if((k&~(Keys.KeyCode|Keys.Shift|Keys.Alt|Keys.Control))!=0)return false;
        if((k&Keys.Alt)!=0 && c==Keys.F4)return false;
        return function||(alnum && (k&(Keys.Control|Keys.Alt))!=0);
    }
    public static int Mod(Keys k){
        return 0x4000|((k&Keys.Alt)!=0?1:0)|((k&Keys.Control)!=0?2:0)|((k&Keys.Shift)!=0?4:0);
    }
    public Preferences Copy(){return (Preferences)MemberwiseClone();}
    public static Preferences Load(string file){
        var p=new Preferences();
        try{
            if(!File.Exists(file)){
                p.Png=File.Exists(Path.Combine(Application.StartupPath,"keep-png.setting"));
                return p;
            }
            foreach(var s in File.ReadAllLines(file)){
                if(s=="lang=en"||s=="lang=zh")p.English=s=="lang=en";
                if(s=="png=1"||s=="png=0")p.Png=s=="png=1";
                int key;
                if(s.StartsWith("key=")&&int.TryParse(s.Substring(4),out key)&&Valid((Keys)key))p.Key=(Keys)key;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return p;
    }
    public void Save(string file){
        if(!Valid(Key))throw new InvalidDataException("Invalid shortcut");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllLines(tmp,new[]{"lang="+(English?"en":"zh"),"png="+(Png?"1":"0"),"key="+(int)Key});
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}

sealed class SettingsWindow:Form{
    readonly Bitmap mark;
    readonly Preferences draft;
    readonly Func<Preferences,string> apply;
    readonly Color ink=Color.FromArgb(16,33,49), muted=Color.FromArgb(68,90,109), teal=Color.FromArgb(24,222,179);
    Label sub,lang,keyTitle,keyHelp,saveTitle,saveHelp,notice;
    Button zh,en,key,save,reset,cancel;
    CheckBox png;
    bool recording;
    float scale;
    string T(string cn,string us){return draft.English?us:cn;}
    int P(int v){return (int)Math.Round(v*scale);}
    Rectangle Box(int x,int y,int w,int h){return new Rectangle(P(x),P(y),P(w),P(h));}
    Font Face(int size,bool bold){return new Font("Microsoft YaHei UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    Label Caption(int x,int y,int w,int h,int size,bool bold){
        var t=new Label{Bounds=Box(x,y,w,h),AutoSize=false,TextAlign=ContentAlignment.MiddleLeft,Font=Face(size,bold),ForeColor=bold?ink:muted,BackColor=Color.Transparent};
        Controls.Add(t);return t;
    }
    Button ActionButton(int x,int y,int w,int h,Action click){
        var b=new Button{Bounds=Box(x,y,w,h),FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=Face(14,true),BackColor=Color.FromArgb(237,242,246),ForeColor=ink};
        b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>click();Controls.Add(b);return b;
    }
    public SettingsWindow(Preferences original,Func<Preferences,string> commit,float dpi){
        scale=Math.Max(.75f,dpi);draft=original.Copy();apply=commit;
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        ClientSize=Box(0,0,570,468).Size;BackColor=Color.White;DoubleBuffered=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using(var data=typeof(SettingsWindow).Assembly.GetManifestResourceStream("Logo.png")){
            if(data!=null)using(var image=new Bitmap(data))mark=new Bitmap(image);
        }
        var brand=Caption(96,12,368,41,26,true);brand.Text="LongShot F8";brand.ForeColor=Color.White;
        sub=Caption(97,52,450,28,13,false);sub.ForeColor=Color.FromArgb(191,213,225);
        var version=Caption(480,22,82,30,13,true);version.ForeColor=teal;version.Text="4.0 Beta";
        lang=Caption(28,111,220,41,16,true);
        zh=ActionButton(310,113,112,37,()=>{draft.English=false;RefreshText();});zh.Text="简体中文";
        en=ActionButton(425,113,115,37,()=>{draft.English=true;RefreshText();});en.Text="English";
        keyTitle=Caption(28,182,240,32,16,true);
        key=ActionButton(292,179,248,40,()=>{recording=true;notice.Text="";key.Text=T("请按新快捷键…","Press new shortcut…");});
        keyHelp=Caption(28,224,512,36,13,false);
        saveTitle=Caption(28,279,382,30,16,true);
        png=new CheckBox{Bounds=Box(420,280,120,30),Checked=draft.Png,Font=Face(14,true),ForeColor=ink,CheckAlign=ContentAlignment.MiddleRight,TextAlign=ContentAlignment.MiddleRight};
        Controls.Add(png);png.CheckedChanged+=(s,e)=>{draft.Png=png.Checked;RefreshText();};
        saveHelp=Caption(28,311,515,42,13,false);
        notice=Caption(28,354,512,36,13,true);notice.ForeColor=Color.FromArgb(168,53,33);
        reset=ActionButton(28,402,145,42,()=>{draft.Key=Keys.F8;RefreshText();});
        cancel=ActionButton(304,402,104,42,Close);
        save=ActionButton(418,402,122,42,()=>{
            string result=apply(draft);
            if(result==null){DialogResult=DialogResult.OK;Close();}else notice.Text=result;
        });
        save.BackColor=teal;CancelButton=cancel;
        RefreshText();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys data){
        if(recording){
            Keys c=data&Keys.KeyCode;
            if(c==Keys.ControlKey||c==Keys.Menu||c==Keys.ShiftKey)return true;
            if(c==Keys.Escape){RefreshText();return true;}
            if(!Preferences.Valid(data)){notice.Text=T("请用 F1–F11，或 Ctrl / Alt 加字母或数字。","Use F1–F11 or Ctrl / Alt with a letter or digit.");return true;}
            draft.Key=data;RefreshText();return true;
        }
        return base.ProcessCmdKey(ref msg,data);
    }
    void RefreshText(){
        recording=false;notice.Text="";
        Text=T("长截图设置","Capture settings")+" · LongShot F8";
        sub.Text=T("本地滚动截图  /  双向拼接","Local capture  /  Scroll in either direction");
        lang.Text=T("界面语言","Language");
        zh.BackColor=draft.English?Color.AliceBlue:ink;zh.ForeColor=draft.English?ink:Color.White;
        en.BackColor=draft.English?ink:Color.AliceBlue;en.ForeColor=draft.English?Color.White:ink;
        keyTitle.Text=T("开始与完成","Start and finish");
        key.Text=Preferences.Format(draft.Key);
        keyHelp.Text=T("点击右侧按键框，然后按 F1–F11 或 Ctrl / Alt 加字母或数字。","Click the key above, then press F1–F11 or Ctrl / Alt with A–Z or 0–9.");
        saveTitle.Text=T("复制时同时保存 PNG","Keep a PNG when copying");
        png.Text=draft.Png?T("开启","On"):T("关闭","Off");
        saveHelp.Text=T("保存到系统图片目录的“长截图”文件夹。超长图片始终保存为文件。","Saves to Pictures / LongShot F8. Very tall captures always use a file.");
        save.Text=T("保存设置","Save");reset.Text=T("恢复默认按键","Reset key");cancel.Text=T("取消","Cancel");
    }
    protected override void Dispose(bool disposing){if(disposing && mark!=null)mark.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        using(var b=new SolidBrush(ink))e.Graphics.FillRectangle(b,Box(0,0,570,94));
        if(mark!=null)e.Graphics.DrawImage(mark,Box(25,18,57,57));else e.Graphics.DrawIcon(Icon,Box(25,18,57,57));
        foreach(int y in new[]{165,268,389})e.Graphics.DrawLine(Pens.Gainsboro,P(28),P(y),P(540),P(y));
    }
}
