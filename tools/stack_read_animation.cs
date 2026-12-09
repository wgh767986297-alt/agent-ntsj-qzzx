using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class StackReadAnimation {
 static Bitmap Cutout(Bitmap source){
  int w=source.Width,h=source.Height;var result=new Bitmap(w,h,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(result))g.DrawImageUnscaled(source,0,0);
  var seen=new bool[w*h];var queue=new Queue<int>();queue.Enqueue(0);
  while(queue.Count>0){int p=queue.Dequeue();if(seen[p])continue;seen[p]=true;int x=p%w,y=p/w;var c=source.GetPixel(x,y);if(c.R<240||c.G<240||c.B<240)continue;result.SetPixel(x,y,Color.Transparent);if(x>0)queue.Enqueue(p-1);if(x<w-1)queue.Enqueue(p+1);if(y>0)queue.Enqueue(p-w);if(y<h-1)queue.Enqueue(p+w);}
  return result;
 }
 static Bitmap Cell(Bitmap sheet,int columns,int rows,int index){
  int x=index%columns*sheet.Width/columns,y=index/columns*sheet.Height/rows,w=(index%columns+1)*sheet.Width/columns-x,h=(index/columns+1)*sheet.Height/rows-y;
  var b=new Bitmap(444,444,PixelFormat.Format24bppRgb);using(var g=Graphics.FromImage(b)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(sheet,new Rectangle(0,0,444,444),new Rectangle(x,y,w,h),GraphicsUnit.Pixel);}return b;
 }
 static Point Anchor(Bitmap b){
  int left=444,right=0,bottom=0;for(int y=390;y<444;y++)for(int x=200;x<390;x++){var c=b.GetPixel(x,y);if(c.R<90&&c.G<100&&c.B<120){left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Max(bottom,y);}}
  return new Point((left+right)/2,bottom);
 }
 static int HeadTop(Bitmap b){for(int y=0;y<180;y++)for(int x=195;x<400;x++){var c=b.GetPixel(x,y);if(c.R<100&&c.G<115&&c.B<170)return y;}return 15;}
 static void Freeze(Bitmap b,Bitmap canonical){
  using(var before=(Bitmap)b.Clone()){
   using(var g=Graphics.FromImage(b)){
    var r=new Rectangle(0,245,195,199);g.DrawImage(canonical,r,r,GraphicsUnit.Pixel);
   }
   // Hands must stay in front of the stack even where the lower volumes are fixed.
   var skin=new bool[444*444];for(int y=210;y<287;y++)for(int x=115;x<212;x++){var c=before.GetPixel(x,y);if(c.R>120&&c.G>75&&c.R-c.G>22&&c.G-c.B>12)skin[y*444+x]=true;}
   for(int y=210;y<287;y++)for(int x=115;x<212;x++){
    bool restore=false;for(int dy=-2;dy<=2&&!restore;dy++)for(int dx=-2;dx<=2;dx++)if(skin[(y+dy)*444+x+dx]){restore=true;break;}
    if(restore)b.SetPixel(x,y,before.GetPixel(x,y));
   }
  }
 }
 static Rectangle FindPlate(Bitmap b){
  var area=new Rectangle(240,176,95,40);int w=area.Width,h=area.Height;bool[] seen=new bool[w*h];Rectangle best=Rectangle.Empty;int score=0;
  for(int p=0;p<w*h;p++){
   if(seen[p])continue;var q=new Queue<int>();q.Enqueue(p);int count=0,l=w,r=0,t=h,bt=0;
   while(q.Count>0){int v=q.Dequeue();if(seen[v])continue;seen[v]=true;int x=v%w,y=v/w;var c=b.GetPixel(x+area.X,y+area.Y);if(c.R>100||c.G>105||c.B>115||Math.Abs(c.B-c.R)>18)continue;count++;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);bt=Math.Max(bt,y);if(x>0)q.Enqueue(v-1);if(x<w-1)q.Enqueue(v+1);if(y>0)q.Enqueue(v-w);if(y<h-1)q.Enqueue(v+w);}
   int bw=r-l+1,bh=bt-t+1;if(count>score&&bw>=17&&bw<=36&&bh>=3&&bh<=15){score=count;best=new Rectangle(area.X+l,area.Y+t,bw,bh);}
  }
  return best;
 }
 static void Number(Bitmap b,Rectangle plate){
  if(plate.IsEmpty||plate.Height<7)return;
  using(var patch=new Bitmap(plate.Width*4,plate.Height*4)){
   using(var g=Graphics.FromImage(patch)){
    g.Clear(Color.FromArgb(28,32,37));g.ScaleTransform(4,4);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var font=new Font("Arial",6.8f,FontStyle.Bold,GraphicsUnit.Pixel))using(var f=new StringFormat(StringFormat.GenericTypographic)){f.Alignment=StringAlignment.Center;f.LineAlignment=StringAlignment.Center;g.DrawString("060110",font,Brushes.White,new RectangleF(0,-.2f,plate.Width,plate.Height),f);}
   }
   using(var reduced=new Bitmap(plate.Width,plate.Height)){
    using(var g=Graphics.FromImage(reduced)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(patch,new Rectangle(0,0,plate.Width,plate.Height));}
    for(int y=1;y<plate.Height-1;y++)for(int x=1;x<plate.Width-1;x++){
     var c=b.GetPixel(x+plate.X,y+plate.Y);int lo=Math.Min(c.R,Math.Min(c.G,c.B)),hi=Math.Max(c.R,Math.Max(c.G,c.B));
     if(hi-lo<27)b.SetPixel(x+plate.X,y+plate.Y,reduced.GetPixel(x,y));
    }
   }
  }
 }
 public static void Prepare(string sheetPath,string midsPath,string directory){
  Directory.CreateDirectory(directory);
  using(var sheet=new Bitmap(sheetPath))using(var mids=new Bitmap(midsPath))using(var canonical=Cell(sheet,4,2,0)){
   var target=Anchor(canonical);var all=new Bitmap[12];
   for(int i=0;i<12;i++){
    using(var raw=i<8?Cell(sheet,4,2,i):Cell(mids,2,2,i-8)){
     Point a=Anchor(raw);var aligned=new Bitmap(444,444,PixelFormat.Format24bppRgb);using(var g=Graphics.FromImage(aligned)){
      g.Clear(Color.White);
      if(i<8)g.DrawImageUnscaled(raw,target.X-a.X,target.Y-a.Y);
      else{
       var stack=i==8||i==11?all[0]:all[4];var stackArea=new Rectangle(0,175,195,269);g.DrawImage(stack,stackArea,stackArea,GraphicsUnit.Pixel);
       float scale=(target.Y-HeadTop(canonical))/(float)(a.Y-HeadTop(raw));g.InterpolationMode=InterpolationMode.HighQualityBicubic;
       var region=new Rectangle(160,0,284,444);using(var cutout=Cutout(raw))g.DrawImage(cutout,new RectangleF(target.X+(160-a.X)*scale,target.Y-a.Y*scale,284*scale,444*scale),region,GraphicsUnit.Pixel);
      }
     }
     Freeze(aligned,canonical);var plate=FindPlate(aligned);if(plate.IsEmpty&&i==1)plate=new Rectangle(297,196,29,11);Console.WriteLine("pose "+i+" plate="+plate);Number(aligned,plate);all[i]=aligned;
    }
   }
   int[] order={0,1,8,2,9,3,4,5,10,6,11,7,0};
   for(int i=0;i<order.Length;i++)all[order[i]].Save(Path.Combine(directory,String.Format("key_{0:000}.png",i+1)),ImageFormat.Png);
   all[0].Save(Path.Combine(directory,"canonical.png"));foreach(var b in all)b.Dispose();
  }
 }
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 static Rectangle HeadBounds(Bitmap b){int l=444,r=0,t=180,bt=0;for(int y=0;y<169;y++)for(int x=180;x<420;x++){var c=b.GetPixel(x,y);if(c.R<225||c.G<225||c.B<225){l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);bt=Math.Max(bt,y);}}return Rectangle.FromLTRB(l,t,r+1,bt+1);}
 static void Head(Bitmap output,Bitmap a,Bitmap b,double t){
  Rectangle ra=HeadBounds(a),rb=HeadBounds(b);bool first=t<.5;var source=first?a:b;var r=first?ra:rb;
  float width=(float)(ra.Width+(rb.Width-ra.Width)*t),scale=width/r.Width;
  float cx=(float)(ra.X+ra.Width/2.0+(rb.X+rb.Width/2.0-ra.X-ra.Width/2.0)*t),bottom=(float)(ra.Bottom+(rb.Bottom-ra.Bottom)*t);
  using(var cutout=Cutout(source))using(var g=Graphics.FromImage(output)){
   g.FillRectangle(Brushes.White,180,0,244,170);g.SetClip(new Rectangle(180,0,244,170));g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(cutout,new RectangleF(cx-(r.X+r.Width/2f)*scale,bottom-r.Bottom*scale,444*scale,444*scale));g.ResetClip();
  }
 }
 static void Page(Graphics g,double p){
  float sx=307,sy=220;
  float tx=(float)(371-123*p),ty=(float)(195+10*p-28*Math.Sin(Math.PI*p));
  float bend=(float)(13*Math.Sin(Math.PI*p));
  using(var path=new GraphicsPath()){
   path.AddBezier(sx,sy,sx+17,sy-12,tx+7,ty+10,tx,ty);
   path.AddBezier(tx,ty,tx-5-bend,ty-4,tx-17-bend,ty-5,tx-21,ty+1);
   path.AddBezier(tx-21,ty+1,sx-14,sy-15,sx-6,sy-3,sx,sy);path.CloseFigure();
   using(var fill=new LinearGradientBrush(new PointF(tx-20,ty),new PointF(sx,sy),Color.FromArgb(255,249,231),Color.FromArgb(224,207,177)))using(var edge=new Pen(Color.FromArgb(111,91,69),.65f)){g.FillPath(fill,path);g.DrawPath(edge,path);}
   using(var line=new Pen(Color.FromArgb(190,170,141),.35f)){g.DrawBezier(line,sx-1,sy-2,sx+10,sy-14,tx,ty+8,tx-7,ty+1);g.DrawBezier(line,sx-3,sy-3,sx+3,sy-15,tx-7,ty+8,tx-14,ty+1);}
  }
 }
 public static void Render(string directory){
  double[] starts={1.45,1.70,1.96,2.25,2.45,2.65,4.45,4.70,4.96,5.25,5.45,5.65};
  double[] lengths={.25,.26,.29,.20,.20,.35,.25,.26,.29,.20,.20,.35};
  using(var canonical=new Bitmap(Path.Combine(directory,"canonical.png")))using(var readA=new Bitmap(Path.Combine(directory,"key_001.png")))using(var readB=new Bitmap(Path.Combine(directory,"key_007.png"))){
   var keys=new Bitmap[13];for(int k=0;k<13;k++)keys[k]=new Bitmap(Path.Combine(directory,String.Format("key_{0:000}.png",k+1)));
   for(int i=0;i<300;i++){
    double time=i/50.0;bool reading=time<1.45||time>=3&&time<4.45;bool first=time<3;Bitmap work;
    if(reading){work=(Bitmap)(first?readA:readB).Clone();double phase=time-(first?0:3);
     if(phase>.12&&phase<1.24){double q=(phase-.12)/.224;using(var before=(Bitmap)work.Clone())using(var g=Graphics.FromImage(work)){
       g.SmoothingMode=SmoothingMode.AntiAlias;Page(g,q-Math.Floor(q));
       // Restore the gripping fingers on top of the moving pages.
       using(var hand=new GraphicsPath()){hand.AddPolygon(new[]{new Point(233,202),new Point(244,191),new Point(259,193),new Point(271,202),new Point(264,206),new Point(251,203),new Point(240,211)});g.SetClip(hand);g.DrawImageUnscaled(before,0,0);g.ResetClip();}
      }
     }
    }else{
     int segment=0;for(int s=0;s<12;s++)if(time>=starts[s]&&time<starts[s]+lengths[s]+.0001){segment=s;break;}
     double progress=Ease((time-starts[segment])/lengths[segment]);int index=1+(int)Math.Round((segment+progress)*50);index=Math.Min(600,index);
     using(var dense=new Bitmap(Path.Combine(directory,String.Format("dense_{0:0000}.png",index))))work=(Bitmap)dense.Clone();
     Head(work,keys[segment],keys[segment+1],progress);
    }
    using(work){Freeze(work,canonical);using(var output=new Bitmap(1024,1024,PixelFormat.Format24bppRgb))using(var g=Graphics.FromImage(output)){g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(work,new Rectangle(20,20,984,984));output.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",i)),ImageFormat.Png);}}
   }
   foreach(var key in keys)key.Dispose();
  }
 }
}
