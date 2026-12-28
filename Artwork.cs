// Recreate the multi-resolution tray icon using only System.Drawing.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
class Artwork {
    static byte[] Render(int size){
        using(var b=new Bitmap(size,size,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(b))
        using(var path=new GraphicsPath()){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size/128f,size/128f);
            path.AddArc(2,2,54,54,180,90);path.AddArc(72,2,54,54,270,90);
            path.AddArc(72,72,54,54,0,90);path.AddArc(2,72,54,54,90,90);path.CloseFigure();
            using(var ink=new LinearGradientBrush(new Point(0,0),new Point(128,128),Color.FromArgb(26,54,73),Color.FromArgb(7,18,34)))g.FillPath(ink,path);
            using(var pen=new Pen(Color.FromArgb(46,237,185),11)){
                pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
                g.DrawLines(pen,new[]{new Point(43,26),new Point(25,26),new Point(25,49)});
                g.DrawLines(pen,new[]{new Point(85,102),new Point(103,102),new Point(103,79)});
                g.DrawLine(pen,64,32,64,96);
                pen.Color=Color.White;
                g.DrawLines(pen,new[]{new Point(46,45),new Point(64,27),new Point(82,45)});
                g.DrawLines(pen,new[]{new Point(46,83),new Point(64,101),new Point(82,83)});
            }
            using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);return ms.ToArray();}
        }
    }
    static void Main(){
        File.WriteAllBytes("Logo.png",Render(256));
        int[] sizes={16,20,24,32,40,48,64,128,256};
        using(var file=new BinaryWriter(File.Create("Scroll.ico"))){
            file.Write((short)0);file.Write((short)1);file.Write((short)sizes.Length);
            int at=6+16*sizes.Length;
            var images=new List<byte[]>();
            foreach(int size in sizes){
                var b=Render(size);images.Add(b);
                file.Write((byte)size);file.Write((byte)size);file.Write((short)0);file.Write((short)1);
                file.Write((short)32);file.Write(b.Length);file.Write(at);at+=b.Length;
            }
            foreach(var b in images)file.Write(b);
        }
    }
}
