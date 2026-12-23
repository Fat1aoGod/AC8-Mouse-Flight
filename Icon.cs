using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class AppIcon {
    static PointF[] Path(params float[] pts){var a=new PointF[pts.Length/2];for(int i=0;i<a.Length;i++)a[i]=new PointF(pts[i*2],pts[i*2+1]);return a;}
    static void Main() {
        int[] sizes={16,24,32,48,64,128,256};
        using(var stream=File.Create("AC8MouseFlight.ico"))
        using(var w=new BinaryWriter(stream)){
            w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);
            int i=0,offset=6+16*sizes.Length;
            foreach(int size in sizes) {
                using(var im=new Bitmap(size,size))
                using(var g=Graphics.FromImage(im))
                using(var data=new MemoryStream())
                using(var ink=new SolidBrush(Color.FromArgb(18,31,44)))
                using(var glow=new SolidBrush(Color.FromArgb(255,144,69))){
                    g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(size/64f,size/64f);
                    g.FillEllipse(ink,1,1,62,62);
                    g.TranslateTransform(32,32);g.RotateTransform(28);g.TranslateTransform(-32,-32);
                    g.FillPolygon(glow,Path(32,5,36,17,36,24,55,37,55,42,35,36,35,45,41,49,41,53,32,50,23,53,23,49,29,45,29,36,9,42,9,37,28,24,28,17));
                    g.FillPolygon(Brushes.White,Path(32,5,36,17,35,36,32,50,29,36,28,17));
                    im.Save(data,ImageFormat.Png);byte[] b=data.ToArray();
                    stream.Position=6+16*i++;w.Write((byte)size);w.Write((byte)size);
                    w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(b.Length);w.Write(offset);
                    stream.Position=offset;w.Write(b);offset+=b.Length;
                }
            }
        }
    }
}
