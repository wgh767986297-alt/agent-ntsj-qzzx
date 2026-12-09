using System;
using System.Drawing;
using System.Drawing.Drawing2D;
public static class AnimateThinkFace {
 static void Pupil(Graphics g,Bitmap source,RectangleF bounds,float dx,float dy) {
  using(var patch=new Bitmap(source.Width,source.Height)) {
   using(var pg=Graphics.FromImage(patch))using(var path=new GraphicsPath()) {
    pg.SmoothingMode=SmoothingMode.AntiAlias;path.AddEllipse(bounds);pg.SetClip(path);pg.DrawImageUnscaled(source,0,0);
   }
   g.DrawImage(patch,new RectangleF(dx,dy,source.Width,source.Height));
  }
 }
 public static Bitmap Render(Bitmap source,Bitmap whites,double head,double smile) {
  var face=new Bitmap(source.Width,500);
  using(var g=Graphics.FromImage(face)) {
   g.SmoothingMode=SmoothingMode.AntiAlias;g.DrawImageUnscaled(source,0,0);
   foreach(var rect in new[]{new Rectangle(550,320,106,75),new Rectangle(691,300,79,75)}) {
    g.SetClip(rect);g.DrawImageUnscaled(whites,0,0);g.ResetClip();
   }
   float dx=(float)(-5*(1-head)),dy=(float)(12*(1-head));
   Pupil(g,source,new RectangleF(597,327,47,44),dx,dy);
   Pupil(g,source,new RectangleF(706,306,43,45),dx,dy);
  }
  for(int y=395;y<432;y++)for(int x=650;x<720;x++){
   double radius=Math.Sqrt(Math.Pow((x-683)/30.0,2)+Math.Pow((y-413)/17.0,2));
   double blend=Math.Max(0,Math.Min(1,(1-radius)*6));if(blend<=0)continue;
   Color a=source.GetPixel(650,y),b=source.GetPixel(720,y),old=face.GetPixel(x,y);
   double t=(x-650)/70.0;
   face.SetPixel(x,y,Color.FromArgb(old.A,(int)(old.R*(1-blend)+(a.R*(1-t)+b.R*t)*blend),
    (int)(old.G*(1-blend)+(a.G*(1-t)+b.G*t)*blend),(int)(old.B*(1-blend)+(a.B*(1-t)+b.B*t)*blend)));
  }
  using(var g=Graphics.FromImage(face))using(var mouth=new Pen(Color.FromArgb(101,49,32),2.4f)) {
   g.SmoothingMode=SmoothingMode.AntiAlias;mouth.StartCap=mouth.EndCap=LineCap.Round;
   float half=(float)(12+7*smile),depth=(float)(2+8*smile);
   g.DrawBezier(mouth,683-half,411,676,411+depth,690,411+depth,683+half,409);
  }
  var output=new Bitmap(source.Width,500);
  using(var g=Graphics.FromImage(output)) {
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(face,new RectangleF(0,(float)(8*(1-head)),face.Width,face.Height));
  }
  face.Dispose();return output;
 }
}
