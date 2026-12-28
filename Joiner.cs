using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// All image work stays in process. Sample the full height at fixed physical X positions.
sealed class Rows {
    public readonly int w,h;
    public readonly byte[] l,edge;
    public readonly int[] detail;
    readonly uint[] silhouette;
    readonly bool[] marked;
    public Rows(Bitmap b) {
        h=b.Height; w=Math.Min(152,Math.Max(48,b.Width-15));
        l=new byte[w*h]; edge=new byte[l.Length]; detail=new int[h];
        silhouette=new uint[h];marked=new bool[h];
        Read(b);
    }
    unsafe void Read(Bitmap b) {
        var data=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
        int[] xs=new int[w];int right=b.Width-11;
        for(int x=0;x<w;x++) xs[x]=4+x*(b.Width-15)/w;
        try {
            for(int y=0,i=0;y<h;y++) {
                byte* p=(byte*)data.Scan0+data.Stride*y;
                uint line=0;int last=0,changes=0;
                for(int u=4;u<right;u++){
                    int q=p[4*u+1];
                    int tone=q<77?0:q<158?1:2;
                    if(tone!=last){line=unchecked(line*16777619u+(uint)(u*3+tone));last=tone;changes++;}
                }
                silhouette[y]=line;marked[y]=changes>=4;
                for(int x=0;x<w;x++,i++) {
                    byte* c=p+4*xs[x];
                    int val=(c[0]+2*c[1]+c[2]+2)>>2;
                    l[i]=(byte)val;
                    if(y>0 && Math.Abs(val-l[i-w])>22)edge[i-w]=edge[i]=1;
                    if(x>0 && Math.Abs(val-l[i-1])>22) {
                        edge[i-1]=edge[i]=1;detail[y]++;
                    }
                }
            }
        } finally { b.UnlockBits(data); }
    }
    public bool Still(Rows other) {
        int different=0,limit=Math.Max(3,l.Length/1800);
        for(int i=0;i<l.Length;i++) if(Math.Abs(l[i]-other.l[i])>26 && ++different>limit)return false;
        return true;
    }
    int Fixed(Rows b,bool bottom) {
        int end=0, moving=0;
        for(int k=0;k<h/4;k++) {
            int y=bottom?h-k-1:k, diff=0;
            for(int i=y*w;i<(y+1)*w;i++) if(Math.Abs(l[i]-b.l[i])>23) diff++;
            if(diff>1) { if(++moving>=3)break; }
            else if(diff==0)end=k+1;
        }
        return end;
    }
    // The coarse search nominates offsets. The second pass checks actual detail
    // on both sides so white areas don't turn a repeated line into a match.
    // Exact whole-row silhouettes distinguish tiny numbers even in a long,
    // highly repetitive list. Background hover changes usually leave the text
    // silhouette intact. Use the slower patch comparison for subpixel redraws.
    int TextMotion(Rows other,int expected,int top,int bot,out int seam) {
        seam=0;
        int n=h-top-bot, max=n-Math.Max(32,n*17/100);
        if(expected>0)max=Math.Min(max,expected+Math.Max(12,expected/6));
        double best=0,second=0;
        int offset=-1;
        for(int d=1;d<=max;d++){
            int match=0,total=0;
            int trim=Math.Max(1,(n-d)/32);
            for(int y=top+trim;y<h-bot-d-trim;y++){
                int i=y+d;
                if(!marked[i]&&!other.marked[y])continue;
                total++;
                if(marked[i]&&other.marked[y]&&silhouette[i]==other.silhouette[y])match++;
            }
            if(match<8 || match*10<total*6)continue;
            double rate=match/(double)total;
            if(rate>best){second=best;best=rate;offset=d;}
            else if(rate>second)second=rate;
        }
        if(offset<1 || best<0.70 || best-second<0.018)return -1;
        seam=Seam(other,top,n,offset);
        return offset;
    }
    // Vote by independent strips of ink, so a stationary scrollbar, pointer or
    // a reflowing button need not match an entire row. Ignore repeated keys.
    int Vote(Rows b,out int seam){
        seam=0;
        int[] votes=new int[2*h+1],bands=new int[2*h+1];
        var rows=new Dictionary<uint,int>(h);
        for(int x=1;x+18<w;x+=19){
            rows.Clear();
            for(int pass=0;pass<2;pass++){
                var r=pass==0?this:b;
                for(int y=1;y<h-1;y++){
                    int first=y*w+x,count=0;
                    uint code=1;
                    for(int i=first;i<first+18;i++){
                        int diff=r.l[i+1]-r.l[i];
                        int value=diff>25?1:diff< -25?2:0;
                        if(value!=0)count++;
                        code=unchecked(code*3+(uint)value);
                    }
                    if(count<5)continue;
                    int old;
                    if(pass==0){rows[code]=rows.ContainsKey(code)?-1:y;continue;}
                    if(rows.TryGetValue(code,out old)&&old>0){
                        int idx=old-y+h;
                        votes[idx]++;bands[idx]|=1<<(y*24/h);
                    }
                }
            }
        }
        int best=h,second=0;
        for(int i=20;i<2*h-20;i++){
            if(i==h)continue;
            if(best==h||votes[i]>votes[best]){if(best!=h)second=votes[best];best=i;}
            else if(votes[i]>second)second=votes[i];
        }
        int d=best-h;
        if(d==0||votes[best]<8||votes[best]<second*2+3||votes[best]*2<votes[h])return 0;
        int bits=bands[best];
        if((bits&(bits-1))==0 && votes[best]<20)return 0;
        int dy=Math.Abs(d);
        seam=d>0?Seam(b,0,h,dy):b.Seam(this,0,h,dy);
        return d;
    }
    public int Direction(Rows b,out int seam){
        seam=0;
        if(Still(b))return 0;
        int n=0,same=0;
        for(int y=h/10;y<h-h/10;y++){
            if(!marked[y]&&!b.marked[y])continue;
            n++;
            if(silhouette[y]==b.silhouette[y])same++;
        }
        if(n>=12 && same*100>n*93)return 0;
        // A moving caret or a spinner inside a stationary conversation
        // can generate exact matches. Measure activity across the viewport
        // before allowing the fast voting path to extend the output.
        int low=h,high=0;
        for(int y=0;y<h;y++){
            int count=0;
            for(int i=y*w;i<(y+1)*w;i++)if(Math.Abs(l[i]-b.l[i])>35)count++;
            if(count>=2){low=Math.Min(low,y);high=y;}
        }
        if(high-low<Math.Max(12,h/6) && n>h/4 && same*100>=n*65)return 0;
        int voted=Vote(b,out seam);
        if(voted!=0){
            // A strong vote still needs to agree with the common area.
            // Tiny overlaps may contain a repeated avatar or toolbar.
            int gap=Math.Abs(voted);
            if(gap<h*3/5)return voted;
            double support=voted>0?Support(b,gap,0,0):b.Support(this,gap,0,0);
            if(support>=0.36)return voted;
        }
        if(high-low<h/4)return 0;
        int top=Fixed(b,false),bot=Fixed(b,true);
        int d=TextMotion(b,0,top,bot,out seam);
        int sy;int u=b.TextMotion(this,0,top,bot,out sy);
        if(u>0 && (d<0||u<d)){seam=sy;return -u;}
        if(d>0)return d;
        int changedBands=0;
        for(int band=0;band<10;band++){
            int cnt=0;
            for(int i=band*l.Length/10;i<(band+1)*l.Length/10;i++)if(Math.Abs(l[i]-b.l[i])>32)cnt++;
            if(cnt>15)changedBands++;
        }
        if(changedBands<3)return 0;
        d=Match(b,0,out seam);u=b.Match(this,0,out sy);
        if(u>0 && d<0){seam=sy;return -u;}
        return d>0&&u<0?d:int.MinValue;
    }
    public int Match(Rows b,int expected,out int seam) {
        seam=0;
        if(Still(b))return 0;
        int top=Fixed(b,false), bot=Fixed(b,true);
        int answer=TextMotion(b,expected,top,bot,out seam);
        if(answer>0)return answer;
        answer=Find(b,expected,top,bot,out seam);
        if(answer<0 && top+bot>0)answer=Find(b,expected,0,0,out seam);
        return answer;
    }
    // Ignore individual changing tiles (late avatars, animated selection, hover).
    // Require many consistent textured patches across several independent rows.
    double Support(Rows b,int d,int top,int bot) {
        int start=top+2,stop=h-bot-d-2;
        int plausible=0,yes=0,rows=0,first=-1,last=-1,texture=0;
        for(int y=start;y+9<stop;y+=12) {
            bool ok=false;
            for(int x=0;x<w;x+=28) {
                int count=0,miss=0;
                for(int u=y;u<Math.Min(stop,y+12);u++){
                    int j=u*w+x,end=u*w+Math.Min(w,x+28);
                    for(int i=j+d*w;j<end;j++,i++) {
                        if((edge[i]|b.edge[j])==0)continue;
                        count++;
                        if(Math.Abs(l[i]-b.l[j])>28)miss++;
                    }
                }
                if(count<12)continue;
                plausible++;
                if(miss*9<count){
                    yes++;ok=true;texture+=count;
                }
            }
            if(ok){rows++;last=y;if(first<0)first=y;}
        }
        if(rows<3||yes<4||texture<175||last-first<Math.Min(80,(stop-start)/4))return 0;
        return yes/(double)plausible;
    }
    int Find(Rows b,int expected,int top,int bot,out int seam) {
        seam=0;
        int available=h-top-bot;
        int max=available-Math.Max(32,available*17/100);
        if(expected>0)max=Math.Min(max,expected+Math.Max(10,expected/6));
        if(max<1)return -1;
        const int slots=14;
        double[] scores=new double[slots];int[] shifts=new int[slots];
        for(int t=0;t<slots;t++)scores[t]=1000;
        int sx=Math.Max(1,w/44);
        for(int d=1;d<=max;d++) {
            int n=available-d, pad=Math.Max(1,n/16), bad=0,info=0;
            int rows=Math.Min(67,n-2*pad);
            for(int k=0;k<rows;k++) {
                int y=top+pad+((k*2+1)*(n-2*pad))/(rows*2);
                int j=y*w+k%sx,stop=(y+1)*w;
                for(int i=j+d*w;j<stop;i+=sx,j+=sx) {
                    int delta=l[i]-b.l[j];
                    if(delta>28||delta< -28)bad++;
                    info+=edge[i]|b.edge[j];
                }
            }
            if(info<3 && bad>5)continue;
            double score=(bad+0.3)/(info+2.0);
            if(expected>0)score+=0.001*Math.Min(1,Math.Abs(d-expected)/(double)Math.Max(1,h/4));
            if(score>=scores[slots-1])continue;
            int at=slots-1;
            while(at>0&&score<scores[at-1]){scores[at]=scores[at-1];shifts[at]=shifts[at-1];at--;}
            scores[at]=score;shifts[at]=d;
        }
        double best=10,runner=10;
        int shift=-1,alt=-1;
        for(int t=0;t<slots && shifts[t]>0;t++) {
            int d=shifts[t],n=available-d, pad=Math.Max(1,n/28), total=0,bad=0,soft=0,goodRows=0;
            int y0=top+pad,y1=h-bot-d-pad;
            for(int y=y0;y<y1;y++) {
                int hits=0,miss=0,j=y*w;
                for(int i=j+d*w;j<(y+1)*w;i++,j++) {
                    int delta=l[i]-b.l[j];
                    if(delta>29||delta< -29) {
                        miss++;
                        if(Math.Abs(l[i-w]-b.l[j])<=20||Math.Abs(l[i+w]-b.l[j])<=20)soft++;
                    } else if((edge[i]&b.edge[j])!=0)hits++;
                }
                if(hits>=2)goodRows++;
                total+=hits+miss;bad+=miss;
            }
            if(total<16 || goodRows<Math.Min(5,Math.Max(2,n/36)))continue;
            double raw=(bad-0.72*soft)/(double)total;
            double cost=raw+0.001*d/h;
            if(expected>0)cost+=0.001*Math.Min(1,Math.Abs(expected-d)/(0.22*h));
            if(cost<best) {runner=best;alt=shift;best=cost;shift=d;}
            else if(cost<runner) {runner=cost;alt=d;}
        }
        if(expected>0 && expected<=max && best>0.123){
            // A repeated line or avatar can match exactly on a tiny overlap.
            // An independently calibrated displacement needs broad support.
            if(Support(b,expected,top,bot)>=0.57) {shift=expected;alt=-1;best=0;}
        }
        if(shift<1||best>0.123){
            int winner=-1;double high=0,second=0;
            for(int k=-1;k<slots;k++){
                int d=k<0?expected:shifts[k];
                if(d<1||d>max||d==winner)continue;
                double support=Support(b,d,top,bot);
                if(support==0)continue;
                bool near=expected>0&&Math.Abs(d-expected)<=2;
                double grade=support+(near?0.19:0);
                if(grade>high){second=high;high=grade;winner=d;}
                else if(grade>second)second=grade;
            }
            if(high<0.55||high-second<0.105)return -1;
            shift=winner;alt=-1;
        }
        if(alt>0 && Math.Abs(alt-shift)>3 && runner-best<0.004 && (expected<=0 || Math.Abs(shift-expected)>3))return -1;
        seam=Seam(b,top,available,shift);
        return shift;
    }
    int Seam(Rows b,int top,int available,int shift) {
        int seam=0;
        // Join in the middle of the common area, preferably between text lines.
        int center=top+(available-shift)/2;
        int radius=Math.Min(64,(available-shift)/5);
        int min=int.MaxValue;
        for(int y=center-radius;y<=center+radius;y++) {
            int penalty=Math.Abs(center-y)+3*(detail[y+shift]+b.detail[y]);
            for(int j=y*w;j<(y+1)*w;j++) if(Math.Abs(l[j+shift*w]-b.l[j])>20)penalty+=15;
            if(penalty<min){min=penalty;seam=y;}
        }
        return seam;
    }
}

sealed class Joiner:IDisposable {
    public int height;
    public Bitmap last;
    public Rows previous;
    int skip;
    public bool allowUp,up;
    readonly List<Bitmap> pieces=new List<Bitmap>();
    public static int Offset(Bitmap a,Bitmap b){int seam;return new Rows(a).Match(new Rows(b),0,out seam);}
    public int Push(Bitmap b){return Push(b,new Rows(b),0);}
    public int Push(Bitmap b,Rows rows,int expected) {
        int seam=0,d=b.Height;
        if(last!=null){
            if(allowUp){
                int signed=previous.Direction(rows,out seam);
                if(signed==int.MinValue)d=-1;
                else if(signed==0)d=0;
                else{
                    if(height==last.Height)up=signed<0;
                    d=up==(signed<0)?Math.Abs(signed):-1;
                }
            }else d=previous.Match(rows,expected,out seam);
        }
        if(d<=0){b.Dispose();return d;}
        if(height+d>180000 || (long)(height+d)*b.Width>180000000){b.Dispose();return -2;}
        if(last!=null) {
            if(up){
                int end=last.Height-skip;
                int boundary=Math.Min(end,seam);
                if(end>boundary)pieces.Insert(0,last.Clone(new Rectangle(0,boundary,last.Width,end-boundary),PixelFormat.Format32bppRgb));
                skip=last.Height-boundary-d;last.Dispose();
            }else{
            int cut=Math.Max(skip,d+seam);
            if(cut>skip)pieces.Add(last.Clone(new Rectangle(0,skip,last.Width,cut-skip),PixelFormat.Format32bppRgb));
            skip=cut-d;last.Dispose();}
        }
        last=b;previous=rows;height+=d;return d;
    }
    public void Draw(Graphics g,Rectangle dest,bool preview) {
        int y=0;
        if(up){DrawPart(g,last,0,0,dest,preview);y=last.Height-skip;}
        foreach(Bitmap p in pieces) {
            DrawPart(g,p,y,0,dest,preview);
            y+=p.Height;
        }
        if(!up)DrawPart(g,last,y,skip,dest,preview);
    }
    void DrawPart(Graphics g,Bitmap b,int y,int offset,Rectangle dest,bool preview) {
        int hh=b.Height-offset-((up&&b==last)?skip:0);
        if(!preview) {
            g.DrawImage(b,new Rectangle(0,y,b.Width,hh),0,offset,b.Width,hh,GraphicsUnit.Pixel);
            return;
        }
        int y0=(int)((long)y*dest.Height/height),y1=(int)((long)(y+hh)*dest.Height/height);
        if(y1>y0)g.DrawImage(b,new Rectangle(dest.X,dest.Y+y0,dest.Width,y1-y0),0,offset,b.Width,hh,GraphicsUnit.Pixel);
    }
    // Both exporters use the same slice. When moving upward the newest
    // material is at the top, so trimming must keep the bottom (start).
    sealed class Slice {
        public Bitmap source;
        public int offset, count;
    }
    IEnumerable<Slice> Visible(int length) {
        int remove=up?height-length:0;
        for(int i=0;i<=pieces.Count && length>0;i++){
            bool live=up?i==0:i==pieces.Count;
            Bitmap image=live?last:pieces[up?i-1:i];
            int size=image.Height-(live?skip:0);
            if(remove>=size){remove-=size;continue;}
            int count=Math.Min(length,size-remove);
            yield return new Slice{source=image,offset=remove+((live&&!up)?skip:0),count=count};
            length-=count;
            remove=0;
        }
    }
    public void SaveTall(string path,int limit){
        int length=limit>0?Math.Min(limit,height):height;
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".part";
        try{
            using(var file=new System.IO.FileStream(tmp,System.IO.FileMode.CreateNew,System.IO.FileAccess.Write))
            using(var output=new TallPng(file,last.Width,length)){
                foreach(var part in Visible(length))
                    output.WriteRows(part.source,part.offset,part.count);
            }
            System.IO.File.Move(tmp,path);
        }finally{if(System.IO.File.Exists(tmp))System.IO.File.Delete(tmp);}
    }
    public Bitmap Result(){return Result(0);}
    public Bitmap Result(int limit) {
        int length=limit>0?Math.Min(height,limit):height;
        Bitmap result=new Bitmap(last.Width,length,PixelFormat.Format32bppRgb);
        try{
            using(Graphics g=Graphics.FromImage(result)){
                int y=0;
                foreach(var part in Visible(length)){
                    g.DrawImage(part.source,new Rectangle(0,y,last.Width,part.count),
                        0,part.offset,last.Width,part.count,GraphicsUnit.Pixel);
                    y+=part.count;
                }
            }
            return result;
        }catch{result.Dispose();throw;}
    }
    public void Dispose(){foreach(Bitmap p in pieces)p.Dispose();pieces.Clear();if(last!=null)last.Dispose();last=null;previous=null;height=skip=0;up=allowUp=false;}
}
// Feed consecutive RGB scanlines into one PNG stream without creating a second
// full-size desktop bitmap or depending on a viewer's clipboard size limit.
sealed class TallPng:IDisposable {
    System.IO.Stream file;
    System.IO.MemoryStream buf=new System.IO.MemoryStream();
    System.IO.Compression.DeflateStream zip;
    uint a=1,b=0;
    int width;
    byte[] row;
    static uint[] table=MakeTable();
    static uint[] MakeTable(){
        var t=new uint[256];
        for(uint i=0;i<256;i++){uint v=i;for(int j=0;j<8;j++)v=(v&1)!=0?0xedb88320u^(v>>1):v>>1;t[i]=v;}
        return t;
    }
    static byte[] Big(uint x){return new byte[]{(byte)(x>>24),(byte)(x>>16),(byte)(x>>8),(byte)x};}
    void Send(byte[] bytes){file.Write(bytes,0,bytes.Length);}
    void Chunk(string name,byte[] bytes){
        var type=System.Text.Encoding.ASCII.GetBytes(name);
        Send(Big((uint)bytes.Length));Send(type);Send(bytes);
        uint crc=0xffffffff;
        foreach(byte c in type)crc=table[(crc^c)&255]^(crc>>8);
        foreach(byte c in bytes)crc=table[(crc^c)&255]^(crc>>8);
        Send(Big(~crc));
    }
    public TallPng(System.IO.Stream f,int w,int h){
        file=f;width=w;row=new byte[1+3*w];
        Send(new byte[]{137,80,78,71,13,10,26,10});
        var hdr=new byte[13];Big((uint)w).CopyTo(hdr,0);Big((uint)h).CopyTo(hdr,4);
        hdr[8]=8;hdr[9]=2;Chunk("IHDR",hdr);
        buf.WriteByte(120);buf.WriteByte(1);
        zip=new System.IO.Compression.DeflateStream(buf,System.IO.Compression.CompressionLevel.Fastest,true);
    }
    public unsafe void WriteRows(Bitmap image,int start,int n){
        var d=image.LockBits(new Rectangle(0,start,width,n),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
        try{
            for(int y=0;y<n;y++){
                byte* p=(byte*)d.Scan0+y*d.Stride;
                for(int x=0,k=1;x<width;x++,p+=4){row[k++]=p[2];row[k++]=p[1];row[k++]=p[0];}
                for(int k=0;k<row.Length;k++){a+=row[k];b+=a;if((k&4095)==4095){a%=65521;b%=65521;}}
                a%=65521;b%=65521;
                zip.Write(row,0,row.Length);
                if(buf.Length>524288){Chunk("IDAT",buf.ToArray());buf.SetLength(0);buf.Position=0;}
            }
        }finally{image.UnlockBits(d);}
    }
    public void Dispose(){
        zip.Dispose();byte[] end=Big((b<<16)|a);buf.Write(end,0,4);
        Chunk("IDAT",buf.ToArray());Chunk("IEND",new byte[0]);buf.Dispose();
    }
}
