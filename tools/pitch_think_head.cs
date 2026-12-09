using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class PitchThinkHead {
 static readonly int[] MouthX={275,277,276,278,280,284,287,294};
 static readonly int[] MouthY={358,347,338,330,322,312,303,290};
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 static double MoveEase(double t,double bias){t=Math.Pow(Math.Max(0,Math.Min(1,t)),bias);return t*t*t*(t*(6*t-15)+10);}
 static PointF Arc(int index){double t=Math.Min(1,index/3.0);return new PointF((float)(1.3*Math.Sin(Math.PI*t)),(float)(-1.5*Math.Sin(Math.PI*t)));}
 static Bitmap Cell(Bitmap sheet,int i){
  int x=i%4*sheet.Width/4,y=i/4*sheet.Height/2,w=(i%4+1)*sheet.Width/4-x,h=(i/4+1)*sheet.Height/2-y;
  var b=new Bitmap(w,h,PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(b))g.DrawImage(sheet,new Rectangle(0,0,w,h),new Rectangle(x,y,w,h),GraphicsUnit.Pixel);
  bool[] seen=new bool[w*h];var queue=new Queue<int>();
  for(int xx=0;xx<w;xx++){queue.Enqueue(xx);queue.Enqueue((h-1)*w+xx);}
  for(int yy=0;yy<h;yy++){queue.Enqueue(yy*w);queue.Enqueue(yy*w+w-1);}
  while(queue.Count>0){int p=queue.Dequeue();if(seen[p])continue;seen[p]=true;int xx=p%w,yy=p/w;Color c=b.GetPixel(xx,yy);if(c.R<215||c.G<215||c.B<215)continue;b.SetPixel(xx,yy,Color.Transparent);if(xx>0)queue.Enqueue(p-1);if(xx<w-1)queue.Enqueue(p+1);if(yy>0)queue.Enqueue(p-w);if(yy<h-1)queue.Enqueue(p+w);}
  return b;
 }
 static Point Anchor(Bitmap b){
  for(int y=b.Height-1;y>=0;y--){int left=b.Width,right=-1;for(int x=0;x<b.Width;x++){var c=b.GetPixel(x,y);if(c.A>0&&c.R<150&&c.G<150&&c.B<150){left=Math.Min(left,x);right=x;}}if(right>=left)return new Point((left+right)/2,y);}
  throw new InvalidOperationException("Missing neck anchor");
 }
 static void DrawMouth(Graphics g,float cx,float cy,float scale,double head,double smile){
  using(var p=new Pen(Color.FromArgb(108,49,31),2.4f*scale)){
   p.StartCap=p.EndCap=LineCap.Round;g.SmoothingMode=SmoothingMode.AntiAlias;
   float half=(float)(9+5*smile)*scale,depth=(float)(-3*(1-head)+head+9*smile)*scale;
   g.DrawBezier(p,cx-half,cy,cx-6*scale,cy+depth,cx+6*scale,cy+depth-1.5f*scale,cx+half,cy-1.5f*scale);
  }
 }
 static void Mouth(Bitmap b,int index,double smile){
  int cx=MouthX[index],cy=MouthY[index];
  for(int y=cy-15;y<cy+16;y++)for(int x=cx-24;x<cx+25;x++){
   double r=Math.Sqrt(Math.Pow((x-cx)/23.0,2)+Math.Pow((y-cy)/14.0,2));double a=Math.Max(0,Math.Min(1,(1-r)*5));if(a<=0)continue;
   Color l=b.GetPixel(cx-26,y),rr=b.GetPixel(cx+26,y),old=b.GetPixel(x,y);double t=(x-cx+26)/52.0;
   b.SetPixel(x,y,Color.FromArgb(old.A,(int)(old.R*(1-a)+(l.R*(1-t)+rr.R*t)*a),(int)(old.G*(1-a)+(l.G*(1-t)+rr.G*t)*a),(int)(old.B*(1-a)+(l.B*(1-t)+rr.B*t)*a)));
  }
  if(smile>=0)using(var g=Graphics.FromImage(b))DrawMouth(g,cx,cy,1,Math.Min(1,index/3.0),smile);
 }
 static Bitmap Compose(Bitmap original,Bitmap raw,int index,double smile){
  var output=new Bitmap(410,384,PixelFormat.Format24bppRgb);
  using(var cell=(Bitmap)raw.Clone())using(var g=Graphics.FromImage(output)){
   Mouth(cell,index,smile);
   Point anchor=Anchor(cell);
   g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.SmoothingMode=SmoothingMode.AntiAlias;
   var state=g.Save();g.TranslateTransform(47-290,66-60);g.ScaleTransform(930f/1254,930f/1254);
   using(var uniform=new GraphicsPath()){
    uniform.AddPolygon(new[]{new Point(0,505),new Point(455,502),new Point(562,484),new Point(598,499),new Point(637,513),new Point(682,488),new Point(785,505),new Point(1254,505),new Point(1254,520),new Point(0,520)});
    g.SetClip(uniform);g.DrawImageUnscaled(original,0,0);g.ResetClip();
   }
   g.Restore(state);
   PointF arc=Arc(index);
   g.DrawImage(cell,new RectangleF(229-anchor.X*.91f+arc.X,389-anchor.Y*.91f+arc.Y,cell.Width*.91f,cell.Height*.91f));
  }
  return output;
 }
 public static void Prepare(string source,string sheetPath,string directory){
  Directory.CreateDirectory(directory);
  using(var original=new Bitmap(source))using(var sheet=new Bitmap(sheetPath))for(int i=0;i<5;i++)using(var cell=Cell(sheet,i))using(var b=Compose(original,cell,i,-1))b.Save(Path.Combine(directory,String.Format("key_{0:000}.png",i+1)),ImageFormat.Png);
 }
 public static void Timeline(string source,string sheetPath,string directory){
  using(var original=new Bitmap(source))using(var sheet=new Bitmap(sheetPath))using(var first=Cell(sheet,0))using(var last=Cell(sheet,3)){
   var mouths=new PointF[8];
   for(int i=0;i<5;i++)using(var cell=Cell(sheet,i)){var anchor=Anchor(cell);var arc=Arc(i);mouths[i]=new PointF(229+(MouthX[i]-anchor.X)*.91f+arc.X,389+(MouthY[i]-anchor.Y)*.91f+arc.Y);}
   var motion=new Bitmap[76];for(int i=0;i<76;i++)motion[i]=new Bitmap(Path.Combine(directory,String.Format("motion_{0:000}.png",i+1)));
   for(int i=0;i<320;i++){
    double time=i/50.0;
    double pose=time<1.82?0:time<2.44?3.06*MoveEase((time-1.82)/.62,.78):time<2.60?3+.06*(1-Ease((time-2.44)/.16)):time<5.34?3:time<6.10?3*(1-MoveEase((time-5.34)/.76,1.13)):0;
    double smile=Ease((time-3.66)/.8)*(1-Ease((time-4.8)/.5));
    if(i==319)pose=0;
    bool reading=pose<=0,raised=Math.Abs(pose-3)<.000001;
    using(var b=reading?Compose(original,first,0,0):raised?Compose(original,last,3,smile):(Bitmap)motion[(int)Math.Round(75*pose/4)].Clone()){
     if(!reading&&!raised){int k=Math.Min(3,(int)pose);float t=(float)(pose-k);var a=mouths[k];var z=mouths[k+1];using(var g=Graphics.FromImage(b))DrawMouth(g,a.X+(z.X-a.X)*t,a.Y+(z.Y-a.Y)*t,.91f,Math.Min(1,pose/3),smile);}
     b.Save(Path.Combine(directory,String.Format("head_{0:000}.png",i+1)),ImageFormat.Png);
    }
   }
   foreach(var b in motion)b.Dispose();
  }
 }
}
