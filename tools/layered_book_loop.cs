using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class LayeredBookLoop {
 static PointF P(float x,float y){return new PointF(x,y);}
 static PointF Add(PointF p,float x,float y){return P(p.X+x,p.Y+y);}
 static PointF Mix(PointF a,PointF b,double t){return P((float)(a.X*(1-t)+b.X*t),(float)(a.Y*(1-t)+b.Y*t));}
 static PointF[] Mix(PointF[] a,PointF[] b,double t){var q=new PointF[a.Length];for(int i=0;i<q.Length;i++)q[i]=Mix(a[i],b[i],t);return q;}
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*t*(t*(t*6-15)+10);}
 static PointF[] Closed(){return new[]{P(558,635),P(714,601),P(704,724),P(550,759)};}
 static PointF[] Flat(float rise){return new[]{P(680,750-rise),P(915,741-rise),P(941,758-rise),P(707,770-rise)};}
 static PointF[] Shift(PointF[] a,float dx,float dy){var q=new PointF[a.Length];for(int i=0;i<a.Length;i++)q[i]=Add(a[i],dx,dy);return q;}
 static PointF[] Hinge(double open){return Mix(Closed(),new[]{P(678,616),P(814,562),P(792,684),P(651,730)},open);}
 static PointF LeftTop(double open){return Mix(P(558,635),P(515,628),open);}
 static PointF LeftBottom(double open){return Mix(P(550,759),P(476,735),open);}
 static PointF Grip(PointF[] q,double flat){return Mix(Add(Mix(q[0],q[3],.28),7,0),Add(q[3],5,27),flat);}
 static PointF ReadGrip(double open){return Add(Mix(LeftTop(open),LeftBottom(open),.14),18,-8);}
 static PointF Support(PointF[] q,double flat){return Mix(Add(Mix(q[3],q[2],.65),5,13),Add(q[3],25,48),flat);}
 static Bitmap Cutout(Bitmap source){
  int w=source.Width,h=source.Height;var b=new Bitmap(w,h,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(source,0,0);var seen=new bool[w*h];var queue=new Queue<int>();queue.Enqueue(0);
  while(queue.Count>0){int p=queue.Dequeue();if(seen[p])continue;seen[p]=true;int x=p%w,y=p/w;var c=source.GetPixel(x,y);if(c.R<230||c.G<230||c.B<230)continue;b.SetPixel(x,y,Color.Transparent);if(x>0)queue.Enqueue(p-1);if(x<w-1)queue.Enqueue(p+1);if(y>0)queue.Enqueue(p-w);if(y<h-1)queue.Enqueue(p+w);}
  for(int pass=0;pass<2;pass++)using(var old=(Bitmap)b.Clone())for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){var c=old.GetPixel(x,y);if(c.A>0&&Math.Min(c.R,Math.Min(c.G,c.B))>150&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<55&&(old.GetPixel(x-1,y).A==0||old.GetPixel(x+1,y).A==0||old.GetPixel(x,y-1).A==0||old.GetPixel(x,y+1).A==0))b.SetPixel(x,y,Color.Transparent);}
  return b;
 }
 static Bitmap PolygonCut(Bitmap b,PointF[] points){var output=new Bitmap(1254,1254,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(output))using(var path=new GraphicsPath()){path.AddPolygon(points);g.SetClip(path);g.DrawImageUnscaled(b,0,0);}return output;}
 static Bitmap HandCut(Bitmap source,Rectangle r){
  var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb);var mask=new bool[r.Width*r.Height];
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){var c=source.GetPixel(x+r.X,y+r.Y);if(c.R>155&&c.G>90&&c.R-c.G>22&&c.G-c.B>10)mask[y*r.Width+x]=true;}
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){bool inside=false;for(int dy=-3;dy<=3&&!inside;dy++)for(int dx=-3;dx<=3;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&xx<r.Width&&yy>=0&&yy<r.Height&&mask[yy*r.Width+xx]&&dx*dx+dy*dy<=9){inside=true;break;}}if(inside)b.SetPixel(x,y,source.GetPixel(x+r.X,y+r.Y));}
  return b;
 }
 static PointF Turn(PointF p,float degrees){double angle=degrees*Math.PI/180,dx=p.X-490,dy=p.Y-835;return P((float)(490+dx*Math.Cos(angle)-dy*Math.Sin(angle)),(float)(835+dx*Math.Sin(angle)+dy*Math.Cos(angle)));}
 static PointF Elbow(PointF s,PointF w,double reach,bool near){
  double a=near?125:120,b=near?115:105,dx=w.X-s.X,dy=w.Y-s.Y,d=Math.Sqrt(dx*dx+dy*dy);if(d>a+b-1){double scale=d/(a+b-1);a*=scale;b*=scale;}double k=(a*a-b*b+d*d)/(2*d),h=Math.Sqrt(Math.Max(0,a*a-k*k)),sign=1;return P((float)(s.X+dx*k/d-sign*dy*h/d),(float)(s.Y+dy*k/d+sign*dx*h/d));
 }
 static void Limb(Graphics g,Bitmap sprite,PointF from,PointF to,PointF sourceFrom,PointF sourceTo,float thickness){
  var state=g.Save();double sa=Math.Atan2(sourceTo.Y-sourceFrom.Y,sourceTo.X-sourceFrom.X),ta=Math.Atan2(to.Y-from.Y,to.X-from.X);float sl=(float)Math.Sqrt(Math.Pow(sourceTo.X-sourceFrom.X,2)+Math.Pow(sourceTo.Y-sourceFrom.Y,2)),tl=(float)Math.Sqrt(Math.Pow(to.X-from.X,2)+Math.Pow(to.Y-from.Y,2));g.TranslateTransform(from.X,from.Y);g.RotateTransform((float)(ta*180/Math.PI));g.ScaleTransform(tl/sl,thickness);g.RotateTransform((float)(-sa*180/Math.PI));g.TranslateTransform(-sourceFrom.X,-sourceFrom.Y);g.DrawImage(sprite,new Rectangle(300,530,190,210),new Rectangle(300,530,190,210),GraphicsUnit.Pixel);g.Restore(state);
 }
 static void Hand(Graphics g,Bitmap sprite,PointF wrist,PointF sourceWrist,float angle){var s=g.Save();g.TranslateTransform(wrist.X,wrist.Y);g.RotateTransform(angle);g.DrawImageUnscaled(sprite,(int)-sourceWrist.X,(int)-sourceWrist.Y);g.Restore(s);}
 static void Polygon(Graphics g,Brush brush,Pen edge,PointF[] q){g.FillPolygon(brush,q);g.DrawPolygon(edge,q);}
 static PointF UV(PointF[] q,double u,double v){return Mix(Mix(q[0],q[1],u),Mix(q[3],q[2],u),v);}
 static void Cover(Graphics g,PointF[] q,Color color,Bitmap emblem,bool mark){
  using(var fill=new LinearGradientBrush(q[0],q[2],Color.FromArgb(Math.Min(255,color.R+18),Math.Min(255,color.G+20),Math.Min(255,color.B+28)),color))using(var edge=new Pen(Color.FromArgb(28,30,42),3.5f)){
   Polygon(g,fill,edge,q);using(var inset=new Pen(Color.FromArgb(55,230,238,255),1.2f))g.DrawPolygon(inset,new[]{UV(q,.025,.025),UV(q,.975,.025),UV(q,.975,.975),UV(q,.025,.975)});
   if(mark)g.DrawImage(emblem,new[]{UV(q,.34,.30),UV(q,.69,.30),UV(q,.34,.72)},new Rectangle(0,0,emblem.Width,emblem.Height),GraphicsUnit.Pixel);
  }
 }
 static void Book(Graphics g,PointF[] q,Color color,Bitmap emblem,double flat){
  var down=Shift(q,(float)(-5*(1-flat)),(float)(8+40*flat));using(var edge=new Pen(Color.FromArgb(33,29,38),3.2f))using(var paper=new SolidBrush(Color.FromArgb(248,229,195)))using(var spine=new SolidBrush(color)){
   Polygon(g,paper,edge,new[]{q[1],q[2],down[2],down[1]});Polygon(g,flat>.35?spine:paper,edge,new[]{q[2],q[3],down[3],down[2]});Polygon(g,spine,edge,new[]{q[0],q[3],down[3],down[0]});
   using(var lines=new Pen(Color.FromArgb(193,161,122),.8f))for(int i=1;i<7;i++){float v=i/7f;g.DrawLine(lines,Mix(q[1],down[1],v),Mix(q[2],down[2],v));}
   if(flat>.35){using(var gold=new Pen(Color.FromArgb(238,200,100),3.8f))foreach(double u in new[]{.07,.10,.89,.92})g.DrawLine(gold,Mix(q[3],q[2],u),Mix(down[3],down[2],u));var spineQ=new[]{q[3],q[2],down[2],down[3]};g.DrawImage(emblem,new[]{UV(spineQ,.46,.17),UV(spineQ,.57,.17),UV(spineQ,.46,.85)},new Rectangle(0,0,emblem.Width,emblem.Height),GraphicsUnit.Pixel);}
  }
  Cover(g,q,color,emblem,true);
 }
 static void OpenBook(Graphics g,double open,Color color,Bitmap emblem,double leaf){
  var right=Hinge(open);var left=new[]{LeftTop(open),right[0],right[3],LeftBottom(open)};if(open>.001)Cover(g,left,color,emblem,false);Book(g,right,color,emblem,0);
  if(open>.001)using(var paper=new SolidBrush(Color.FromArgb(253,240,215)))using(var edge=new Pen(Color.FromArgb(92,76,55),1.8f)){
   PointF lt=Add(left[0],(float)(13*open),(float)(-28*open)),ht=Add(right[0],0,(float)(-12*open)),rt=Add(right[1],-4,(float)(-24*open));
   using(var pages=new GraphicsPath()){
    pages.AddBezier(lt,Add(Mix(lt,ht,.3),0,(float)(-20*open)),Add(Mix(lt,ht,.7),0,(float)(-18*open)),ht);
    pages.AddBezier(ht,Add(Mix(ht,rt,.3),0,(float)(-22*open)),Add(Mix(ht,rt,.7),0,(float)(-25*open)),rt);
    pages.AddLines(new[]{rt,right[1],right[0],left[0],lt});g.FillPath(paper,pages);g.DrawPath(edge,pages);
   }
   using(var line=new Pen(Color.FromArgb(187,163,128),.85f))for(int i=1;i<5;i++){float dy=(float)(i*3*open);g.DrawBezier(line,Add(lt,0,dy),Add(Mix(lt,ht,.3),0,(float)(-20*open)+dy),Add(Mix(lt,ht,.7),0,(float)(-18*open)+dy),Add(ht,0,dy));g.DrawBezier(line,Add(ht,0,dy),Add(Mix(ht,rt,.3),0,(float)(-22*open)+dy),Add(Mix(ht,rt,.7),0,(float)(-25*open)+dy),Add(rt,0,dy));}
   if(leaf>=0){var tip=Mix(rt,lt,leaf);tip=Add(tip,0,(float)(-46*Math.Sin(Math.PI*leaf)*open));using(var path=new GraphicsPath()){path.AddBezier(ht,Add(ht,15,-10),Add(tip,5,12),tip);path.AddBezier(tip,Add(tip,-10,-3),Add(tip,-38,-3),Add(tip,-44,3));path.AddBezier(Add(tip,-44,3),Add(ht,-25,-15),Add(ht,-8,-3),ht);using(var fill=new LinearGradientBrush(Add(tip,-30,0),ht,Color.FromArgb(255,250,233),Color.FromArgb(224,204,169)))g.FillPath(fill,path);g.DrawPath(edge,path);}}
  }
 }
 static bool Skin(Color c){return c.R>150&&c.G>90&&c.R-c.G>20&&c.G-c.B>10;}
 static Bitmap Head(Bitmap original){
  var head=new Bitmap(430,445,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(head))g.DrawImage(original,new Rectangle(0,0,430,445),new Rectangle(250,70,430,445),GraphicsUnit.Pixel);
  for(int y=430;y<445;y++)for(int x=0;x<430;x++){bool keep=false;for(int dy=-2;dy<=2&&!keep;dy++)for(int dx=-2;dx<=2;dx++)if(Skin(original.GetPixel(x+250+dx,y+70+dy))){keep=true;break;}if(!keep)head.SetPixel(x,y,Color.Transparent);}
  return head;
 }
 static Bitmap EyeOverlay(Bitmap blink,Bitmap original){
  var b=new Bitmap(1254,1254,PixelFormat.Format32bppArgb);for(int y=366;y<466;y++)for(int x=425;x<654;x++){
   double d=Math.Min(Math.Sqrt(Math.Pow((x-490)/70.0,2)+Math.Pow((y-420)/48.0,2)),Math.Sqrt(Math.Pow((x-605)/44.0,2)+Math.Pow((y-407)/44.0,2)));double a=Math.Max(0,Math.Min(1,(1-d)*6));if(a>0&&original.GetPixel(x,y).A>0){var c=blink.GetPixel(x,y);if(c.R>240&&c.G>240&&c.B>240)continue;b.SetPixel(x,y,Color.FromArgb((int)(a*255),c.R,c.G,c.B));}
  }return b;
 }
 static void Blink(Graphics g,Bitmap overlay,double phase){
  double close=phase>1.02&&phase<1.18?Math.Sin((phase-1.02)/.16*Math.PI):0;if(close<.01)return;using(var attrs=new ImageAttributes()){var matrix=new ColorMatrix();matrix.Matrix33=(float)close;attrs.SetColorMatrix(matrix);g.DrawImage(overlay,new Rectangle(425,366,229,100),425,366,229,100,GraphicsUnit.Pixel,attrs);}
 }
 public static void Render(string referencePath,string corePath,string blinkPath,string directory,int step){
  Directory.CreateDirectory(directory);using(var raw=new Bitmap(referencePath))using(var original=Cutout(raw))using(var generated=new Bitmap(corePath))using(var core=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))
  using(var nearHand=HandCut(raw,new Rectangle(448,588,104,91)))using(var farHand=HandCut(raw,new Rectangle(589,691,112,82)))
  using(var nearUpper=PolygonCut(original,new[]{P(364,535),P(410,552),P(421,591),P(411,636),P(391,682),P(365,707),P(338,710),P(317,685),P(309,650),P(311,593),P(329,558)}))
  using(var forearm=PolygonCut(original,new[]{P(331,657),P(359,648),P(431,623),P(457,624),P(478,665),P(421,701),P(378,722),P(346,718),P(324,701)}))
  using(var farUpper=(Bitmap)nearUpper.Clone())using(var emblem=new Bitmap(60,76,PixelFormat.Format32bppArgb))using(var head=Head(original))using(var blink=new Bitmap(blinkPath))using(var blinkOverlay=EyeOverlay(blink,original)){
   using(var g=Graphics.FromImage(core)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(generated,new RectangleF(-12,-3,generated.Width*.904f,generated.Height*.904f));}
   using(var g=Graphics.FromImage(core)){g.CompositingMode=CompositingMode.SourceCopy;g.FillRectangle(Brushes.Transparent,0,0,1254,480);}
   for(int y=480;y<515;y++)for(int x=400;x<640;x++)if(Skin(core.GetPixel(x,y)))core.SetPixel(x,y,Color.Transparent);
   using(var g=Graphics.FromImage(core))g.DrawImageUnscaled(head,250,70);
   for(int y=54;y<farHand.Height;y++)for(int x=0;x<18;x++)if(x<16-(y-54)*.35)farHand.SetPixel(x,y,Color.Transparent);
   using(var g=Graphics.FromImage(farUpper))using(var fill=new LinearGradientBrush(P(323,580),P(380,650),Color.FromArgb(143,179,246),Color.FromArgb(95,137,223)))g.FillEllipse(fill,319,560,83,101);
   for(int y=0;y<76;y++)for(int x=0;x<60;x++){var c=raw.GetPixel(x+719,y+600);if(Math.Min(c.R,Math.Min(c.G,c.B))>100&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<75)emblem.SetPixel(x,y,c);}
   var navy=Color.FromArgb(34,45,78);var red=Color.FromArgb(118,40,59);
   for(int frame=0;frame<330;frame+=step){
    double time=frame/50.0,p=time%3.3;bool first=time<3.3;Color current=first?navy:red,next=first?red:navy;double open=1,flat=0,nextFlat=1,reach=0;bool reading=true,nextInHand=false;PointF[] a=Closed(),b=Flat(0);PointF nearGrip=ReadGrip(1),farGrip=Support(Hinge(1),0);float nearAngle=0,farAngle=0;
    if(p<1.2){}
    else if(p<1.55){open=1-Ease((p-1.2)/.35);nearGrip=ReadGrip(open);farGrip=Support(Hinge(open),0);}
    else if(p<1.8){reading=false;double u=Ease((p-1.55)/.25);nearGrip=Mix(ReadGrip(0),Grip(a,0),u);farGrip=Mix(Support(a,0),Support(b,1),u);reach=u*.72;}
    else if(p<2.05){reading=false;double u=Ease((p-1.8)/.25);b=Flat((float)(90*u));nearGrip=Grip(a,0);farGrip=Support(b,1);reach=.72+.28*u;}
    else if(p<2.5){reading=false;double u=Ease((p-2.05)/.45);a=Mix(Closed(),Flat(0),u);flat=u;b=Flat(90);nearGrip=Grip(a,flat);farGrip=Support(b,1);reach=1;nearAngle=(float)(8*u);}
    else if(p<2.95){reading=false;double u=Ease((p-2.5)/.45);a=Flat(0);flat=1;b=Mix(Flat(90),Closed(),u);nextFlat=1-u;nextInHand=true;PointF joinGrip=Mix(Grip(b,nextFlat),ReadGrip(0),Ease((u-.55)/.45));nearGrip=Mix(Grip(a,1),joinGrip,Ease((u-.12)/.55));farGrip=Support(b,nextFlat);reach=1-u;nearAngle=(float)(8*(1-u));}
    else{open=Ease((p-2.95)/.35);nextInHand=true;nearGrip=ReadGrip(open);farGrip=Support(Hinge(open),0);}
    if(p>.10&&p<1.12){double q=(p-.10)/.204;nearGrip=Add(nearGrip,0,(float)(-3*Math.Sin((q-Math.Floor(q))*Math.PI)));}
    double ha=nearAngle*Math.PI/180; PointF nearWrist=Add(nearGrip,(float)(-66*Math.Cos(ha)-30*Math.Sin(ha)),(float)(-66*Math.Sin(ha)+30*Math.Cos(ha))),farWrist=Add(farGrip,-55,18);float tilt=(float)(6*reach);PointF nearShoulder=Turn(P(365,565),tilt),farShoulder=Turn(P(596,558),tilt),nearElbow=Elbow(nearShoulder,nearWrist,reach,true),farElbow=Elbow(farShoulder,farWrist,reach,false);
    using(var canvas=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(canvas)){
     g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(original,new Rectangle(680,814,261,366),new Rectangle(645,831,337,349),GraphicsUnit.Pixel);
     Limb(g,farUpper,farShoulder,farElbow,P(365,565),P(352,684),.83f);Limb(g,forearm,farElbow,farWrist,P(352,684),P(460,651),.83f);
     
     var bodyState=g.Save();g.TranslateTransform(490,835);g.RotateTransform(tilt);g.TranslateTransform(-490,-835);g.DrawImage(core,new Rectangle(0,0,1254,835),new Rectangle(0,0,1254,835),GraphicsUnit.Pixel);Blink(g,blinkOverlay,p);g.Restore(bodyState);g.DrawImage(core,new Rectangle(0,795,1254,459),new Rectangle(0,795,1254,459),GraphicsUnit.Pixel);
     Limb(g,nearUpper,nearShoulder,nearElbow,P(365,565),P(352,684),1);Limb(g,forearm,nearElbow,nearWrist,P(352,684),P(460,651),1);
     var shoulders=g.Save();g.TranslateTransform(490,835);g.RotateTransform(tilt);g.TranslateTransform(-490,-835);g.DrawImage(core,new Rectangle(335,490,300,65),new Rectangle(335,490,300,65),GraphicsUnit.Pixel);g.Restore(shoulders);
     // The next volume stays above the returned one; hands are composited on book edges.
     if(reading){Book(g,Flat(0),nextInHand?current:next,emblem,1);double leaf=-1;if(p<1.12&&p>.10){double q=(p-.10)/.204;leaf=q-Math.Floor(q);}OpenBook(g,open,nextInHand?next:current,emblem,leaf);}
     else{Book(g,a,current,emblem,flat);Book(g,b,next,emblem,nextFlat);}
     Hand(g,nearHand,nearWrist,P(12,62),nearAngle);Hand(g,farHand,farWrist,P(7,52),farAngle);
     using(var output=new Bitmap(1024,1024,PixelFormat.Format32bppArgb))using(var og=Graphics.FromImage(output)){og.InterpolationMode=InterpolationMode.HighQualityBicubic;og.DrawImage(canvas,new Rectangle(0,0,1024,1024));output.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",frame)),ImageFormat.Png);}
    }
   }
  }
 }
}
