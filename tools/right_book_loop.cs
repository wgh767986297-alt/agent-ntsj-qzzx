using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class RightBookLoop {
 const int W=362;
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 static bool Skin(Color c){return c.A>0&&c.R>160&&c.G>100&&c.B>80&&c.R-c.G>22&&c.G-c.B>10;}
 static Bitmap Cell(Bitmap sheet,int i){int x=i%4*sheet.Width/4,y=i/4*sheet.Height/3,w=(i%4+1)*sheet.Width/4-x,h=(i/4+1)*sheet.Height/3-y;var b=new Bitmap(W,W,PixelFormat.Format24bppRgb);using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(sheet,new Rectangle(0,0,W,W),new Rectangle(x,y,w,h),GraphicsUnit.Pixel);}return b;}
 static Point Foot(Bitmap b){int l=W,r=0,bt=0;for(int y=320;y<W;y++)for(int x=50;x<195;x++){var c=b.GetPixel(x,y);if(c.R<80&&c.G<95&&c.B<110){l=Math.Min(l,x);r=Math.Max(r,x);bt=Math.Max(bt,y);}}return new Point((l+r)/2,bt);}
 static void RestoreHands(Bitmap b,Bitmap original,Rectangle r){
  var mask=new bool[W*W];for(int y=r.Y;y<r.Bottom;y++)for(int x=r.X;x<r.Right;x++)if(Skin(original.GetPixel(x,y)))mask[y*W+x]=true;
  for(int y=r.Y;y<r.Bottom;y++)for(int x=r.X;x<r.Right;x++){bool yes=false;for(int dy=-2;dy<=2&&!yes;dy++)for(int dx=-2;dx<=2;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&yy>=0&&xx<W&&yy<W&&mask[yy*W+xx]){yes=true;break;}}if(yes)b.SetPixel(x,y,original.GetPixel(x,y));}
 }
 static void Stable(Bitmap b,Bitmap canonical){
  using(var before=(Bitmap)b.Clone()){
   using(var g=Graphics.FromImage(b))foreach(var r in new[]{new Rectangle(45,253,146,109),new Rectangle(192,256,125,106),new Rectangle(87,144,48,21),new Rectangle(145,145,45,22)})g.DrawImage(canonical,r,r,GraphicsUnit.Pixel);
   RestoreHands(b,before,new Rectangle(175,227,145,66));
  }
 }
 static void ClearHead(Bitmap b){
  using(var before=(Bitmap)b.Clone()){
   using(var g=Graphics.FromImage(b))g.FillRectangle(Brushes.White,40,0,180,139);
   var skin=new bool[W*W];for(int y=137;y<156;y++)for(int x=68;x<202;x++)if(Skin(before.GetPixel(x,y)))skin[y*W+x]=true;
   for(int y=137;y<157;y++)for(int x=66;x<204;x++){bool yes=false;for(int dy=-2;dy<=2&&!yes;dy++)for(int dx=-2;dx<=2;dx++)if(skin[(y+dy)*W+x+dx]){yes=true;break;}if(yes)b.SetPixel(x,y,Color.White);}
  }
 }
 static Bitmap Matte(Bitmap source,bool gaps){
  int w=source.Width,h=source.Height;var seen=new bool[w*h];var output=new Bitmap(w,h,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(output))g.DrawImageUnscaled(source,0,0);
  for(int seed=0;seed<w*h;seed++){
   if(seen[seed])continue;var q=new Queue<int>();var points=new List<int>();q.Enqueue(seed);int l=w,r=0,t=h,bt=0;bool edge=false;
   while(q.Count>0){int p=q.Dequeue();if(seen[p])continue;seen[p]=true;int x=p%w,y=p/w;var c=source.GetPixel(x,y);if(c.R<242||c.G<242||c.B<242)continue;points.Add(p);l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);bt=Math.Max(bt,y);if(x==0||x==w-1||y==0||y==h-1)edge=true;if(x>0)q.Enqueue(p-1);if(x<w-1)q.Enqueue(p+1);if(y>0)q.Enqueue(p-w);if(y<h-1)q.Enqueue(p+w);}
   bool gap=gaps&&points.Count>35&&r-l>12&&bt-t>7&&t>155&&bt<290&&points.Count/(double)Math.Max(1,(r-l+1)*(bt-t+1))>.42;
   if(edge||gap)foreach(int p in points)output.SetPixel(p%w,p/w,Color.Transparent);
  }
  return output;
 }
 static void Card(Bitmap b,Bitmap canonical){
  var rect=new Rectangle(151,169,35,17);using(var before=(Bitmap)b.Clone()){
   for(int y=rect.Y;y<rect.Bottom;y++)for(int x=rect.X;x<rect.Right;x++){
    double edge=Math.Min(Math.Min(x-rect.X,rect.Right-1-x),Math.Min(y-rect.Y,rect.Bottom-1-y)),a=Math.Min(1,edge/2.0);var c=before.GetPixel(x,y);var d=canonical.GetPixel(x,y);
    bool foreground=false;for(int dy=-1;dy<=1&&!foreground;dy++)for(int dx=-1;dx<=1;dx++){var v=before.GetPixel(x+dx,y+dy);if((v.R<100&&v.G<110&&v.B<160&&v.B-v.R>20)||(v.R>160&&v.G>135&&v.R-v.B>15)){foreground=true;break;}}
    if(!foreground)b.SetPixel(x,y,Color.FromArgb((int)(c.R*(1-a)+d.R*a),(int)(c.G*(1-a)+d.G*a),(int)(c.B*(1-a)+d.B*a)));
   }
  }
 }
 static void WriteNumber(Bitmap canonical){
  using(var patch=new Bitmap(29*4,10*4)){
   using(var g=Graphics.FromImage(patch)){g.Clear(Color.FromArgb(30,34,40));g.ScaleTransform(4,4);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;using(var font=new Font("Arial",6.9f,FontStyle.Bold,GraphicsUnit.Pixel))using(var f=new StringFormat(StringFormat.GenericTypographic)){f.Alignment=StringAlignment.Center;f.LineAlignment=StringAlignment.Center;g.DrawString("060110",font,Brushes.White,new RectangleF(0,-.1f,29,10),f);}}
   using(var g=Graphics.FromImage(canonical)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(patch,new Rectangle(154,172,29,10));}
  }
 }
 public static void Prepare(string sheetPath,string directory){
  Directory.CreateDirectory(directory);using(var sheet=new Bitmap(sheetPath))using(var canonical=Cell(sheet,0)){
   WriteNumber(canonical);Point target=Foot(canonical);
   for(int i=0;i<12;i++)using(var raw=Cell(sheet,i))using(var b=new Bitmap(W,W,PixelFormat.Format24bppRgb)){
    Point a=Foot(raw);using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.DrawImageUnscaled(raw,target.X-a.X,target.Y-a.Y);}
    Stable(b,canonical);Card(b,canonical);ClearHead(b);b.Save(Path.Combine(directory,String.Format("key_{0:000}.png",i+1)),ImageFormat.Png);
   }
   File.Copy(Path.Combine(directory,"key_001.png"),Path.Combine(directory,"key_013.png"),true);canonical.Save(Path.Combine(directory,"canonical.png"));
  }
 }
 static Bitmap Head(Bitmap source){
  using(var alpha=Matte(source,false)){
   var head=new Bitmap(430,445,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(head))g.DrawImage(alpha,new Rectangle(0,0,430,445),new Rectangle(250,70,430,445),GraphicsUnit.Pixel);
   for(int y=430;y<445;y++)for(int x=0;x<430;x++){
    bool skin=false;for(int dy=-3;dy<=3&&!skin;dy++)for(int dx=-3;dx<=3;dx++){int sx=x+250+dx,sy=y+70+dy;if(sx>=0&&sy>=0&&sx<source.Width&&sy<source.Height&&Skin(source.GetPixel(sx,sy))){skin=true;break;}}
    if(!skin)head.SetPixel(x,y,Color.Transparent);
   }
   return head;
  }
 }
 static void Leaf(Graphics g,double p){
  float sx=202,sy=184,px=(float)(245-101*p),py=(float)(159+14*p-20*Math.Sin(Math.PI*p));
  using(var path=new GraphicsPath())using(var edge=new Pen(Color.FromArgb(97,78,55),.65f)){
   path.AddBezier(sx,sy,sx+9,sy-7,px+5,py+8,px,py);path.AddBezier(px,py,px-8,py-3,px-17,py-4,px-22,py+1);path.AddBezier(px-22,py+1,sx-13,sy-11,sx-4,sy-2,sx,sy);path.CloseFigure();
   using(var fill=new LinearGradientBrush(new PointF(px-20,py),new PointF(sx,sy),Color.FromArgb(255,248,231),Color.FromArgb(225,207,177)))g.FillPath(fill,path);g.DrawPath(edge,path);
   using(var line=new Pen(Color.FromArgb(190,168,135),.30f))for(int i=1;i<4;i++)g.DrawBezier(line,sx-i,sy-i*.6f,sx+4-i*2,sy-9,px-i*4,py+5,px-i*4,py+1);
  }
 }
 public static void Render(string referencePath,string blinkPath,string directory){
  double[] starts={1.45,1.60,1.75,2.20,2.55,2.75,4.45,4.60,4.75,5.20,5.55,5.75};double[] durations={.15,.15,.45,.35,.20,.25,.15,.15,.45,.35,.20,.25};
  using(var canonical=new Bitmap(Path.Combine(directory,"canonical.png")))using(var a=new Bitmap(Path.Combine(directory,"key_001.png")))using(var b=new Bitmap(Path.Combine(directory,"key_007.png")))
  using(var reference=new Bitmap(referencePath))using(var blink=new Bitmap(blinkPath))using(var head=Head(reference))using(var blinkHead=Head(blink)){
   for(int frame=0;frame<300;frame++){
    double time=frame/50.0,phase=time%3;bool reading=phase<1.45;Bitmap body;
    if(reading)body=(Bitmap)(time<3?a:b).Clone();else{
     int segment=0;for(int s=0;s<12;s++)if(time>=starts[s]&&time<starts[s]+durations[s]+.00001){segment=s;break;}
     double p=Ease((time-starts[segment])/durations[segment]);int n=Math.Min(600,1+(int)Math.Round((segment+p)*50));using(var dense=new Bitmap(Path.Combine(directory,String.Format("dense_{0:0000}.png",n))))body=(Bitmap)dense.Clone();
    }
    using(body){Stable(body,canonical);Card(body,canonical);ClearHead(body);using(var alpha=Matte(body,true)){
     if(reading&&phase>.14&&phase<1.20){using(var before=(Bitmap)alpha.Clone()){double q=(phase-.14)/.212;using(var g=Graphics.FromImage(alpha)){g.SmoothingMode=SmoothingMode.AntiAlias;Leaf(g,q-Math.Floor(q));}RestoreHands(alpha,before,new Rectangle(125,165,135,87));}}
     using(var output=new Bitmap(1024,1024,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(output)){
      g.Clear(Color.Transparent);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(alpha,new Rectangle(20,20,984,984));
      var state=g.Save();g.TranslateTransform(20,20);g.ScaleTransform(984f/W,984f/W);g.TranslateTransform(142,151);g.RotateTransform((float)(.45*Math.Sin(time*2*Math.PI/3)));g.TranslateTransform(-142,-151);
      g.DrawImage(phase>1.26&&phase<1.38?blinkHead:head,new RectangleF(58.58f,2.22f,146.2f,151.3f));g.Restore(state);
      output.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",frame)),ImageFormat.Png);
     }
    }}
   }
  }
 }
}
