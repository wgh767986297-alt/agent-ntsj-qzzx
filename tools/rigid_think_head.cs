using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class RigidThinkHead {
 static double Ease(double t) { t=Math.Max(0,Math.Min(1,t)); return t*t*t*(t*(6*t-15)+10); }
 static void Iris(Graphics g, Bitmap original, RectangleF r, float dx,float dy) {
  using(var layer=new Bitmap(original.Width,500)) {
   using(var p=Graphics.FromImage(layer)) using(var mask=new GraphicsPath()) {
    mask.AddEllipse(r);p.SetClip(mask);p.DrawImageUnscaled(original,0,0);
   }
   g.DrawImage(layer,dx,dy);
  }
 }
 public static void Generate(string originalPath,string backingPath,string directory) {
  Directory.CreateDirectory(directory);
  using(var original=new Bitmap(originalPath)) using(var backing=new Bitmap(backingPath)) {
   for(int i=0;i<448;i++) {
    double time=i/50.0;
    double head= time<2.56 ? 0 : time<4.16 ? Ease((time-2.56)/1.6) : time<7.68 ? 1 : 1-Ease((time-7.68)/1.28);
    double smile=Ease((time-5.12)/1.12)*(1-Ease((time-6.72)/0.96));
    using(var face=new Bitmap(1254,505)) using(var fg=Graphics.FromImage(face)) {
     fg.SmoothingMode=SmoothingMode.AntiAlias;
     fg.DrawImageUnscaled(original,0,0);
     // Only the facial feature backing is reused; clothing and head outlines remain original.
     foreach(var r in new[]{new Rectangle(530,333,120,47),new Rectangle(683,328,95,47),new Rectangle(552,392,82,43),new Rectangle(692,390,51,43),new Rectangle(638,454,44,24)}) {
      fg.SetClip(r);fg.DrawImageUnscaled(backing,0,0);fg.ResetClip();
     }
     Iris(fg,original,new RectangleF(585,397,46,37),(float)(3*head),(float)(-8*head));
     Iris(fg,original,new RectangleF(695,396,40,37),(float)(3*head),(float)(-8*head));
     using(var brow=new Pen(Color.FromArgb(48,39,35),13)) {
      brow.StartCap=brow.EndCap=LineCap.Round;
      fg.DrawBezier(brow,550,349,573,348-(float)(5*head),610,366-(float)(11*head),632,363-(float)(10*head));
      fg.DrawBezier(brow,695,361-(float)(8*head),711,359-(float)(7*head),734,344,747,343+(float)(4*head));
     }
     using(var mouth=new Pen(Color.FromArgb(105,48,31),2.6f)) {
      mouth.StartCap=mouth.EndCap=LineCap.Round;
      float half=(float)(12+5*smile),bend=(float)(-5*(1-head)+1.5*head+9*smile);
      fg.DrawBezier(mouth,660-half,469,653,469+bend,667,469+bend,660+half,468);
     }
     using(var output=new Bitmap(450,374,PixelFormat.Format24bppRgb)) using(var g=Graphics.FromImage(output)) {
      g.Clear(Color.White);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
      g.TranslateTransform(47-250,0);g.ScaleTransform(930f/1254,930f/1254);
      using(var uniform=new GraphicsPath()) {
       uniform.AddPolygon(new[]{new Point(0,505),new Point(455,502),new Point(562,484),new Point(598,499),new Point(637,513),new Point(682,488),new Point(785,505),new Point(1254,505),new Point(1254,520),new Point(0,520)});
       g.SetClip(uniform);g.DrawImageUnscaled(original,0,0);g.ResetClip();
      }
      using(var neck=new SolidBrush(Color.FromArgb(255,195,156)))g.FillPolygon(neck,new[]{new Point(601,481),new Point(665,481),new Point(654,506),new Point(627,505)});
      g.TranslateTransform(637,495);g.RotateTransform((float)(-11*head));g.TranslateTransform(-637,(float)(-495-10*head));
      using(var clip=new GraphicsPath()) {
       clip.AddPolygon(new[]{new Point(0,0),new Point(1254,0),new Point(1254,465),new Point(740,465),new Point(701,480),new Point(669,490),new Point(638,496),new Point(607,491),new Point(564,476),new Point(0,465)});
       g.SetClip(clip);g.DrawImageUnscaled(face,0,0);
      }
      output.Save(Path.Combine(directory,String.Format("head_{0:D3}.png",i+1)),ImageFormat.Png);
     }
    }
   }
  }
 }
}
