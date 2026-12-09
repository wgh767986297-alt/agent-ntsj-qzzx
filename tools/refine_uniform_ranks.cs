using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class RefineUniformRanks {
 public static void Straighten(string currentPath,string directory,int style){
  Directory.CreateDirectory(directory);
  using(var current=new Bitmap(currentPath)){
   int n=current.GetFrameCount(FrameDimension.Time);
   PointF center=style==2?new PointF(422,464.5f):new PointF(433,461);
   for(int i=0;i<n;i++){
    current.SelectActiveFrame(FrameDimension.Time,i);
    using(var b=new Bitmap(1024,1024,PixelFormat.Format24bppRgb)){
     using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(current,0,0);
     Remove(b,center,5.2f,6.5f);
     Symbol(b,center,true,3.7f,style==2?9.1f:8.8f,-30);
     b.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",i)),ImageFormat.Png);
    }
   }
   byte[] bytes=File.ReadAllBytes(currentPath);using(var palette=new Bitmap(16,16)){for(int j=0;j<256;j++)palette.SetPixel(j%16,j/16,Color.FromArgb(bytes[13+3*j],bytes[14+3*j],bytes[15+3*j]));palette.Save(Path.Combine(directory,"palette.png"));}
   File.WriteAllText(Path.Combine(directory,"metadata.txt"),n+"\n"+BitConverter.ToInt32(current.GetPropertyItem(0x5100).Value,0));
  }
 }
 static PointF Turn(PointF p,double angle){double a=angle*Math.PI/180,dx=p.X-477,dy=p.Y-455;return new PointF((float)(477+dx*Math.Cos(a)-dy*Math.Sin(a)),(float)(455+dx*Math.Sin(a)+dy*Math.Cos(a)));}
 static bool Navy(Color c){return c.R>18&&c.R<95&&c.G>25&&c.G<115&&c.B>c.G+8&&c.B>c.R+15;}
 static void Remove(Bitmap b,PointF p,float rx,float ry){
  var samples=new List<Point>();var colors=new List<Color>();
  for(int y=(int)p.Y-13;y<=(int)p.Y+13;y++)for(int x=(int)p.X-13;x<=(int)p.X+13;x++){
   double r=Math.Pow((x-p.X)/(rx+2),2)+Math.Pow((y-p.Y)/(ry+2),2);Color c=b.GetPixel(x,y);
   if(r>1&&r<3.5&&Navy(c)){samples.Add(new Point(x,y));colors.Add(c);}
  }
  if(samples.Count==0)throw new Exception("Missing original shoulder texture");
  for(int y=(int)(p.Y-ry-1);y<=p.Y+ry+1;y++)for(int x=(int)(p.X-rx-1);x<=p.X+rx+1;x++){
   if(Math.Pow((x-p.X)/rx,2)+Math.Pow((y-p.Y)/ry,2)>1)continue;
   Color old=b.GetPixel(x,y);
   if(Navy(old)||old.R<55&&old.G<65)continue;
   double rr=0,gg=0,bb=0,sum=0;
   for(int i=0;i<samples.Count;i++){double dx=x-samples[i].X,dy=y-samples[i].Y,w=1/(dx*dx+dy*dy+1);sum+=w;rr+=colors[i].R*w;gg+=colors[i].G*w;bb+=colors[i].B*w;}
   b.SetPixel(x,y,Color.FromArgb((int)(rr/sum),(int)(gg/sum),(int)(bb/sum)));
  }
 }
 static void Symbol(Bitmap b,PointF p,bool bar,float width,float height,double angle){
  using(var layer=new Bitmap(120,120,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(layer)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(4,4);g.TranslateTransform(15,15);g.RotateTransform((float)angle);
    using(var fill=new SolidBrush(Color.FromArgb(224,232,241)))using(var edge=new Pen(Color.FromArgb(149,166,190),.65f)){
     if(bar){g.FillRectangle(fill,-width/2,-height/2,width,height);g.DrawLine(edge,width/2,-height/2,width/2,height/2);g.DrawLine(Pens.White,-width/2,-height/2,width/2,-height/2);}
     else{g.FillEllipse(fill,-width/2,-height/2,width,height);g.DrawArc(edge,-width/2,-height/2,width,height,5,165);using(var shine=new SolidBrush(Color.FromArgb(250,252,255)))g.FillEllipse(shine,-width*.25f,-height*.28f,width*.45f,height*.30f);}
    }
   }
   using(var g=Graphics.FromImage(b)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(layer,new RectangleF(p.X-15,p.Y-15,30,30));}
  }
 }
 public static void Process(string originalPath,string currentPath,string directory,int style){
  Directory.CreateDirectory(directory);
  using(var original=new Bitmap(originalPath))using(var current=new Bitmap(currentPath)){
   var plates=new[]{new Rectangle(547,501,52,20),new Rectangle(547,490,54,20),new Rectangle(537,498,50,20),new Rectangle(562,494,45,19)};
   Rectangle plate=plates[style];int center=plate.X+plate.Width/2;
   int n=original.GetFrameCount(FrameDimension.Time);
   for(int i=0;i<n;i++){
    original.SelectActiveFrame(FrameDimension.Time,i);current.SelectActiveFrame(FrameDimension.Time,i);
    using(var b=new Bitmap(1024,1024,PixelFormat.Format24bppRgb)){
     using(var g=Graphics.FromImage(b)){
      g.DrawImageUnscaled(original,0,0);
      foreach(var r in new[]{new Rectangle(center-30,plate.Y-1,60,plate.Height+3),new Rectangle(center-18,plate.Y-31,37,31)})g.DrawImage(current,r,r,GraphicsUnit.Pixel);
     }
     if(style==0){
      double lift=i<8?0:i<14?(i-8)/6.0:i<30?1:i<36?1-(i-30)/6.0:0;double angle=6*lift*lift*(3-2*lift);
      foreach(var p in new[]{new PointF(440,457.5f),new PointF(458,452.5f)}){var q=Turn(p,angle);Remove(b,q,8.6f,6.3f);Symbol(b,q,false,8,6.7f,-15+angle);}
      foreach(var p in new[]{new PointF(576,455),new PointF(594,459.5f)}){Remove(b,p,8.6f,6.3f);Symbol(b,p,false,8,6.7f,15);}
     }
     // The reading pose already has the agreed bar and two native silver dots.
     if(style==2){
      var l=new PointF(422,464.5f);var r=new PointF(584.5f,465);
      Remove(b,l,7.4f,5.5f);Remove(b,r,7.4f,5.5f);Symbol(b,l,true,3.7f,9.1f,-14.5);Symbol(b,r,true,3.7f,9.1f,14.5);
     }
     if(style==3){
      foreach(var p in new[]{new PointF(433,461),new PointF(442.5f,458.5f),new PointF(456,454),new PointF(470,450)})Remove(b,p,7.5f,5.0f);
      Symbol(b,new PointF(433,461),true,3.7f,8.8f,-16);
      Symbol(b,new PointF(449,456.7f),false,7,5.4f,-16);Symbol(b,new PointF(465,452.1f),false,7,5.4f,-16);
     }
     b.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",i)),ImageFormat.Png);
    }
   }
   byte[] bytes=File.ReadAllBytes(currentPath);using(var palette=new Bitmap(16,16)){for(int j=0;j<256;j++)palette.SetPixel(j%16,j/16,Color.FromArgb(bytes[13+3*j],bytes[14+3*j],bytes[15+3*j]));palette.Save(Path.Combine(directory,"palette.png"));}
   File.WriteAllText(Path.Combine(directory,"metadata.txt"),n+"\n"+BitConverter.ToInt32(original.GetPropertyItem(0x5100).Value,0));
  }
 }
}
