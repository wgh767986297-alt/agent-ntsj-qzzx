using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
public static class FixPageOcclusion {
 static Bitmap NativeNumber(Bitmap source){
  using(var edited=(Bitmap)source.Clone()){
   using(var g=Graphics.FromImage(edited)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var fill=new SolidBrush(Color.FromArgb(31,35,41)))g.FillRectangle(fill,676,573,69,23);
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var font=new Font("Arial",18.8f,FontStyle.Bold,GraphicsUnit.Pixel))using(var format=new StringFormat(StringFormat.GenericTypographic)){
     format.Alignment=StringAlignment.Center;format.LineAlignment=StringAlignment.Center;
     g.DrawString("060110",font,Brushes.White,new RectangleF(675,573,71,24),format);
    }
   }
   var output=new Bitmap(1024,1024,PixelFormat.Format24bppRgb);using(var g=Graphics.FromImage(output)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(edited,new Rectangle(47,66,930,930));}
   using(var foreground=Foreground(source))using(var g=Graphics.FromImage(output))g.DrawImageUnscaled(foreground,0,0);
   for(int y=488;y<=490;y++)for(int x=558;x<590;x++){var c=output.GetPixel(x,y);if(c.R>120&&c.G>70&&c.R-c.B>12)output.SetPixel(x,y,output.GetPixel(600,y));}
   for(int y=488;y<=490;y++){int dark=0;for(int x=558;x<590;x++){var c=output.GetPixel(x,y);if(c.R<85&&c.G<90)dark++;}if(dark>0&&dark<10)for(int x=558;x<590;x++)output.SetPixel(x,y,output.GetPixel(610,y));}
   return output;
  }
 }
 static Bitmap Foreground(Bitmap source){
  var area=new Rectangle(600,530,250,130);int w=area.Width,h=area.Height;var seen=new bool[w*h];var keep=new bool[w*h];
  for(int p=0;p<w*h;p++){
   if(seen[p])continue;var queue=new Queue<int>();var component=new List<int>();bool edge=false;queue.Enqueue(p);
   while(queue.Count>0){int v=queue.Dequeue();if(seen[v])continue;seen[v]=true;int x=v%w,y=v/w;var c=source.GetPixel(x+area.X,y+area.Y);if(c.R<100||c.G<65||c.R-c.B<12||c.G-c.B<3)continue;component.Add(v);if(x==0||x==w-1||y==h-1)edge=true;if(x>0)queue.Enqueue(v-1);if(x<w-1)queue.Enqueue(v+1);if(y>0)queue.Enqueue(v-w);if(y<h-1)queue.Enqueue(v+w);}
   if(edge&&component.Count>50)foreach(int v in component)keep[v]=true;
  }
  var grown=new bool[w*h];for(int p=0;p<keep.Length;p++)if(keep[p]){int x=p%w,y=p/w;for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++)if(dx*dx+dy*dy<=5&&x+dx>=0&&x+dx<w&&y+dy>=0&&y+dy<h)grown[(y+dy)*w+x+dx]=true;}
  var layer=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb);
  for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(grown[y*w+x])layer.SetPixel(x+area.X,y+area.Y,source.GetPixel(x+area.X,y+area.Y));
  var output=new Bitmap(1024,1024,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(output)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(layer,new Rectangle(47,66,930,930));}layer.Dispose();return output;
 }
 public static void Process(string currentPath,string[] pagePaths,string directory){
  Directory.CreateDirectory(directory);var overlays=new Bitmap[6];var native=new Bitmap[7];for(int i=0;i<7;i++)using(var p=new Bitmap(pagePaths[i])){native[i]=NativeNumber(p);if(i<6)overlays[i]=Foreground(p);}
  using(var gif=new Bitmap(currentPath)){
   int count=gif.GetFrameCount(FrameDimension.Time);
   for(int i=0;i<count;i++){
    gif.SelectActiveFrame(FrameDimension.Time,i);int originalFrame=(int)Math.Floor((i+.5)*.35);
    using(var frame=new Bitmap(1024,1024,PixelFormat.Format24bppRgb))using(var g=Graphics.FromImage(frame)){
     g.DrawImageUnscaled(gif,0,0);
     int pose=originalFrame>=14&&originalFrame<26?(originalFrame-14)/2:6;
     var chest=new Rectangle(540,488,70,42);g.DrawImage(native[pose],chest,chest,GraphicsUnit.Pixel);
     if(originalFrame>=14&&originalFrame<26){int page=(originalFrame-14)/2;g.SetClip(new Rectangle(530,455,85,80));g.DrawImageUnscaled(overlays[page],0,0);g.ResetClip();}
     frame.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",i)),ImageFormat.Png);
    }
   }
   byte[] bytes=File.ReadAllBytes(currentPath);using(var palette=new Bitmap(16,16)){for(int j=0;j<256;j++)palette.SetPixel(j%16,j/16,Color.FromArgb(bytes[13+3*j],bytes[14+3*j],bytes[15+3*j]));palette.Save(Path.Combine(directory,"palette.png"));}
  }
  foreach(var overlay in overlays)overlay.Dispose();
  foreach(var layer in native)layer.Dispose();
 }
}
