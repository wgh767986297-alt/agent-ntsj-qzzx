using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;

public static class UnifyUniformGifs {
 public static void Inspect(string path){using(var b=new Bitmap(path))foreach(var area in new[]{new Rectangle(390,425,98,62),new Rectangle(548,428,85,55)}){
  int w=area.Width,h=area.Height;var seen=new bool[w*h];for(int p=0;p<w*h;p++){if(seen[p])continue;var q=new Queue<int>();q.Enqueue(p);int count=0,l=w,r=0,t=h,bt=0;while(q.Count>0){int v=q.Dequeue();if(seen[v])continue;seen[v]=true;int x=v%w,y=v/w;var c=b.GetPixel(x+area.X,y+area.Y);if(Math.Min(c.R,Math.Min(c.G,c.B))<140||Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))>60)continue;count++;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);bt=Math.Max(bt,y);if(x>0)q.Enqueue(v-1);if(x<w-1)q.Enqueue(v+1);if(y>0)q.Enqueue(v-w);if(y<h-1)q.Enqueue(v+w);}if(count>7&&count<160&&r-l<22&&bt-t<22)Console.WriteLine("symbol "+(area.X+(l+r)/2f)+","+(area.Y+(t+bt)/2f)+" size "+(r-l+1)+"x"+(bt-t+1));}
 }}
 static Rectangle Plate(Bitmap b,Rectangle area){
  int w=area.Width,h=area.Height;bool[] seen=new bool[w*h];Rectangle best=Rectangle.Empty;int bestCount=0;
  for(int p=0;p<w*h;p++){
   if(seen[p])continue;var q=new Queue<int>();q.Enqueue(p);int count=0,l=w,r=0,t=h,bt=0;
   while(q.Count>0){int v=q.Dequeue();if(seen[v])continue;seen[v]=true;int x=v%w,y=v/w;Color c=b.GetPixel(x+area.X,y+area.Y);if(c.R>65||c.G>70||c.B>85)continue;count++;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);bt=Math.Max(bt,y);if(x>0)q.Enqueue(v-1);if(x<w-1)q.Enqueue(v+1);if(y>0)q.Enqueue(v-w);if(y<h-1)q.Enqueue(v+w);}
   if(count>bestCount){bestCount=count;best=new Rectangle(area.X+l,area.Y+t,r-l+1,bt-t+1);}
  }
  return best;
 }
 static GraphicsPath Round(RectangleF r,float radius){var p=new GraphicsPath();float d=2*radius;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 static void Rank(Graphics g,PointF outer,PointF inner,float half,double angle){
  var state=g.Save();if(angle!=0){g.TranslateTransform(477,455);g.RotateTransform((float)angle);g.TranslateTransform(-477,-455);}
  float dx=inner.X-outer.X,dy=inner.Y-outer.Y,len=(float)Math.Sqrt(dx*dx+dy*dy);
  g.TranslateTransform(outer.X,outer.Y);g.RotateTransform((float)(Math.Atan2(dy,dx)*180/Math.PI));
  using(var path=Round(new RectangleF(-5,-half-1,len+8,half*2+2),2.2f))using(var navy=new LinearGradientBrush(new PointF(0,-half),new PointF(0,half),Color.FromArgb(45,56,85),Color.FromArgb(66,80,115)))g.FillPath(navy,path);
  using(var bar=new LinearGradientBrush(new PointF(0,-half),new PointF(0,half),Color.White,Color.FromArgb(192,205,226)))g.FillRectangle(bar,0,-half+1.5f,4.4f,2*half-3);
  foreach(float t in new[]{.48f,.78f}){
   float x=len*t,r=3.25f;
   using(var dot=new LinearGradientBrush(new PointF(x,-r),new PointF(x,r),Color.White,Color.FromArgb(179,195,219)))using(var rim=new Pen(Color.FromArgb(159,176,204),.6f)){
    g.FillEllipse(dot,x-r,-r,2*r,2*r);g.DrawEllipse(rim,x-r,-r,2*r,2*r);
   }
  }
  g.Restore(state);
 }
 static Rectangle BadgeBounds(Bitmap badge){int l=badge.Width,t=badge.Height,r=0,b=0;for(int y=0;y<badge.Height;y++)for(int x=0;x<badge.Width;x++)if(badge.GetPixel(x,y).A>100){l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);}return Rectangle.FromLTRB(l,t,r+1,b+1);}
 static Bitmap Details(Bitmap first,Bitmap badge,Rectangle bb,Rectangle plate,int style){
  var b=new Bitmap(1024,1024,PixelFormat.Format24bppRgb);using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(first,0,0);
  float cx=plate.X+plate.Width/2f;int numberTop=plate.Y;
  int oldTop=style==0?476:style==1?457:style==2?481:475;
  int top=Math.Min(numberTop-30,oldTop-1),left=(int)cx-18,right=(int)cx+18;
  for(int y=top;y<numberTop;y++)for(int x=left;x<=right;x++){
   var a=first.GetPixel(left-2,y);var z=first.GetPixel(right+2,y);float t=(x-left)/(float)(right-left);
   b.SetPixel(x,y,Color.FromArgb((int)(a.R*(1-t)+z.R*t),(int)(a.G*(1-t)+z.G*t),(int)(a.B*(1-t)+z.B*t)));
  }
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(badge,new RectangleF(cx-11,numberTop-28,22,23),bb,GraphicsUnit.Pixel);
   var box=new RectangleF(cx-28,plate.Y+plate.Height/2f-11,56,22);
   using(var path=Round(box,2.0f))using(var fill=new SolidBrush(Color.FromArgb(29,33,40)))using(var rim=new Pen(Color.FromArgb(119,136,160),.8f)){g.FillPath(fill,path);g.DrawPath(rim,path);}
   g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
   using(var font=new Font("Arial",14,FontStyle.Bold,GraphicsUnit.Pixel))using(var format=new StringFormat(StringFormat.GenericTypographic)){
    format.Alignment=StringAlignment.Center;format.LineAlignment=StringAlignment.Center;g.DrawString("060110",font,Brushes.White,new RectangleF(box.X,box.Y-.2f,box.Width,box.Height),format);
   }
  }
  return b;
 }
 static void Palette(Bitmap first,byte[] raw,string path){
  var colors=new Color[256];var counts=new int[256];var map=new Dictionary<int,int>();
  for(int i=0;i<256;i++){colors[i]=Color.FromArgb(raw[13+3*i],raw[14+3*i],raw[15+3*i]);map[colors[i].ToArgb()]=i;}
  for(int y=0;y<1024;y+=3)for(int x=0;x<1024;x+=3){int index;if(map.TryGetValue(first.GetPixel(x,y).ToArgb(),out index))counts[index]++;}
  int[] extra={0xFFD82D,0xF2BE27,0xDCA21C,0xB97A18,0xFFEA77,0xFFF4B7,0xFFDF52,0xEFC039,0xDC1914,0xB50810,0xF2271B,0x981018,0xFF4A2D,0xD93723,0xE34C21,0xFFCB35,0x2D3855,0x425073,0xE6EBF4,0xC8D3E4,0xB3C3DB,0x9FB0CC,0x1D2128,0x7788A0};
  bool[] removed=new bool[256],protect=new bool[256];
  foreach(int rgb in extra){
   double cost=double.MaxValue;int best=-1,neighbor=-1;
   for(int i=0;i<256;i++)if(!removed[i]&&!protect[i]&&colors[i].R+colors[i].G+colors[i].B<690&&colors[i].R+colors[i].G+colors[i].B>80){
    for(int j=0;j<256;j++)if(i!=j&&!removed[j]){
     int dr=colors[i].R-colors[j].R,dg=colors[i].G-colors[j].G,db=colors[i].B-colors[j].B;double c=(dr*dr+dg*dg+db*db)*(1+Math.Sqrt(counts[i]));if(c<cost){cost=c;best=i;neighbor=j;}
    }
   }
   removed[best]=true;protect[neighbor]=true;colors[best]=Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
  }
  using(var b=new Bitmap(16,16)){for(int i=0;i<256;i++)b.SetPixel(i%16,i/16,colors[i]);b.Save(path,ImageFormat.Png);}
 }
 public static void Process(string gifPath,string badgePath,string directory,int style){
  Directory.CreateDirectory(directory);
  using(var gif=new Bitmap(gifPath))using(var badge=new Bitmap(badgePath)){
   var searches=new[]{new Rectangle(542,497,65,29),new Rectangle(540,482,67,31),new Rectangle(530,491,68,33),new Rectangle(555,490,65,32)};
   Rectangle plate=Plate(gif,searches[style]);if(style==1)plate=new Rectangle(547,490,54,20);Console.WriteLine("plate="+plate);
   using(var detail=Details(gif,badge,BadgeBounds(badge),plate,style)){
    Rectangle detailArea=Rectangle.FromLTRB((int)(plate.X+plate.Width/2f)-30,Math.Min(plate.Y-31,style==2?480:plate.Y-31),(int)(plate.X+plate.Width/2f)+30,plate.Bottom+2);
    int n=gif.GetFrameCount(FrameDimension.Time);var delay=gif.GetPropertyItem(0x5100).Value;
    Palette(gif,File.ReadAllBytes(gifPath),Path.Combine(directory,"palette.png"));
    for(int i=0;i<n;i++){
     gif.SelectActiveFrame(FrameDimension.Time,i);
     using(var b=new Bitmap(1024,1024,PixelFormat.Format24bppRgb))using(var g=Graphics.FromImage(b)){
      g.DrawImageUnscaled(gif,0,0);g.SmoothingMode=SmoothingMode.AntiAlias;
      g.DrawImage(detail,detailArea,detailArea,GraphicsUnit.Pixel);
      if(style==0){double lift=i<8?0:i<14?(i-8)/6.0:i<30?1:i<36?1-(i-30)/6.0:0;double angle=6*lift*lift*(3-2*lift);Rank(g,new PointF(420.5f,463),new PointF(470,450),7.5f,angle);Rank(g,new PointF(611,465),new PointF(562,451),7.5f,0);}
      if(style==1){Rank(g,new PointF(402.5f,448.5f),new PointF(459,434),7.5f,0);Rank(g,new PointF(619,451.5f),new PointF(563,436),7.5f,0);}
      if(style==2){Rank(g,new PointF(419,465),new PointF(457,455),5.9f,0);Rank(g,new PointF(590,466),new PointF(551,456),6.1f,0);}
      if(style==3){Rank(g,new PointF(429,462),new PointF(471,450),6.1f,0);Rank(g,new PointF(600,460),new PointF(567,450),6.1f,0);}
      g.Flush();
      // Preserve the radio where it naturally covers the far shoulder board.
      if(style==3)for(int y=436;y<472;y++)for(int x=586;x<625;x++){Color c=gif.GetPixel(x,y);if(y<=449+.43*(x-586)&&c.R<140&&Math.Abs(c.B-c.R)<9&&Math.Abs(c.B-c.G)<9)b.SetPixel(x,y,c);}
      b.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",i)),ImageFormat.Png);
     }
    }
    File.WriteAllText(Path.Combine(directory,"metadata.txt"),n+"\n"+BitConverter.ToInt32(delay,0)+"\n"+plate);
   }
  }
 }
}
