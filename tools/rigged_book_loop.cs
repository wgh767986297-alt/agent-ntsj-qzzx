using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class RiggedBookLoop {
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*t*(t*(6*t-15)+10);}
 static PointF P(float x,float y){return new PointF(x,y);}
 static PointF Add(PointF a,float x,float y){return P(a.X+x,a.Y+y);}
 static PointF Mix(PointF a,PointF b,double t){return P((float)(a.X+(b.X-a.X)*t),(float)(a.Y+(b.Y-a.Y)*t));}
 static PointF[] Mix(PointF[] a,PointF[] b,double t){var p=new PointF[a.Length];for(int i=0;i<p.Length;i++)p[i]=Mix(a[i],b[i],t);return p;}
 static PointF UV(PointF[] q,float u,float v){return Mix(Mix(q[0],q[1],u),Mix(q[3],q[2],u),v);}
 static Bitmap Cutout(Bitmap source){
  var b=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(source,0,0);
  int w=b.Width,h=b.Height;var seen=new bool[w*h];var queue=new Queue<int>();queue.Enqueue(0);
  while(queue.Count>0){int p=queue.Dequeue();if(seen[p])continue;seen[p]=true;int x=p%w,y=p/w;var c=source.GetPixel(x,y);if(c.R<240||c.G<240||c.B<240)continue;b.SetPixel(x,y,Color.Transparent);if(x>0)queue.Enqueue(p-1);if(x<w-1)queue.Enqueue(p+1);if(y>0)queue.Enqueue(p-w);if(y<h-1)queue.Enqueue(p+w);}
  return b;
 }
 static Bitmap Skin(Bitmap source,Rectangle r){
  var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb);var mask=new bool[r.Width*r.Height];
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){var c=source.GetPixel(x+r.X,y+r.Y);if(c.R>140&&c.G>75&&c.R-c.G>20&&c.G-c.B>10)mask[y*r.Width+x]=true;}
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){bool yes=false;for(int dy=-3;dy<=3&&!yes;dy++)for(int dx=-3;dx<=3;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&yy>=0&&xx<r.Width&&yy<r.Height&&dx*dx+dy*dy<10&&mask[yy*r.Width+xx]){yes=true;break;}}if(yes)b.SetPixel(x,y,source.GetPixel(x+r.X,y+r.Y));}
  return b;
 }
 static PointF Elbow(PointF s,PointF w,double reach,bool left){
  double l1=(left?155:150)+(left?10:15)*reach,l2=(left?125:130)+(left?50:45)*reach,dx=w.X-s.X,dy=w.Y-s.Y,d=Math.Sqrt(dx*dx+dy*dy);d=Math.Max(1,Math.Min(l1+l2-.1,d));
  double a=(l1*l1-l2*l2+d*d)/(2*d),h=Math.Sqrt(Math.Max(0,l1*l1-a*a)),sign=left?1:-1;
  return P((float)(s.X+dx*a/d-sign*dy*h/d),(float)(s.Y+dy*a/d+sign*dx*h/d));
 }
 static void Arm(Graphics g,PointF s,PointF e,PointF w,bool frontOnly){
  float d1x=e.X-s.X,d1y=e.Y-s.Y,l1=(float)Math.Sqrt(d1x*d1x+d1y*d1y),d2x=w.X-e.X,d2y=w.Y-e.Y,l2=(float)Math.Sqrt(d2x*d2x+d2y*d2y);d1x/=l1;d1y/=l1;d2x/=l2;d2y/=l2;
  float n1x=-d1y,n1y=d1x,n2x=-d2y,n2y=d2x;
  var state=g.Save();if(frontOnly){using(var clip=new GraphicsPath()){clip.AddPolygon(new[]{Add(e,-d2x*25+n2x*50,-d2y*25+n2y*50),Add(w,d2x*20+n2x*50,d2y*20+n2y*50),Add(w,d2x*20-n2x*50,d2y*20-n2y*50),Add(e,-d2x*25-n2x*50,-d2y*25-n2y*50)});g.SetClip(clip);}}
  using(var path=new GraphicsPath())using(var fill=new LinearGradientBrush(Add(s,n1x*28,n1y*28),Add(s,-n1x*28,-n1y*28),Color.FromArgb(153,187,252),Color.FromArgb(95,137,224)))using(var edge=new Pen(Color.FromArgb(29,44,70),57))using(var sleeve=new Pen(fill,49)){
   path.AddLines(new[]{s,e,w});edge.LineJoin=sleeve.LineJoin=LineJoin.Round;edge.StartCap=sleeve.StartCap=LineCap.Round;edge.EndCap=sleeve.EndCap=LineCap.Flat;g.DrawPath(edge,path);g.DrawPath(sleeve,path);
   using(var fold=new Pen(Color.FromArgb(90,115,185),1.8f)){g.DrawLine(fold,Add(e,n2x*16,n2y*16),Add(e,d2x*20-n2x*6,d2y*20-n2y*6));g.DrawLine(fold,Add(w,-d2x*13+n2x*19,-d2y*13+n2y*19),Add(w,-d2x*13-n2x*19,-d2y*13-n2y*19));}
  }
  g.Restore(state);
 }
 static void Hand(Graphics g,Bitmap image,PointF wrist,PointF sourceWrist,float angle){
  var state=g.Save();g.TranslateTransform(wrist.X,wrist.Y);g.RotateTransform(angle);g.DrawImageUnscaled(image,(int)-sourceWrist.X,(int)-sourceWrist.Y);g.Restore(state);
 }
 static PointF[] Closed(){return new[]{P(795,640),P(955,620),P(955,760),P(795,790)};}
 static PointF[] Stack(float bottom){return new[]{P(270,bottom-35),P(250,bottom-55),P(510,bottom-55),P(530,bottom-35)};}
 static PointF RightGrip(PointF[] q,double flat){return Add(Mix(q[2],q[3],flat),25,30);}
 static PointF LeftGrip(PointF[] q,double flat){return Add(q[0],85,(float)(45-27*flat));}
 static void Polygon(Graphics g,Brush brush,Pen edge,PointF[] points){g.FillPolygon(brush,points);g.DrawPolygon(edge,points);}
 static void Cover(Graphics g,PointF[] q,Color color,Bitmap emblem,bool mark){
  using(var fill=new LinearGradientBrush(q[0],q[2],Color.FromArgb(Math.Min(255,color.R+20),Math.Min(255,color.G+20),Math.Min(255,color.B+22)),color))using(var edge=new Pen(Color.FromArgb(24,28,38),4.2f)){
   Polygon(g,fill,edge,q);
   using(var inset=new Pen(Color.FromArgb(85,255,255,255),1.2f))g.DrawPolygon(inset,new[]{UV(q,.04f,.04f),UV(q,.96f,.04f),UV(q,.96f,.96f),UV(q,.04f,.96f)});
   if(mark)g.DrawImage(emblem,new[]{UV(q,.31f,.28f),UV(q,.70f,.28f),UV(q,.31f,.71f)},new Rectangle(0,0,emblem.Width,emblem.Height),GraphicsUnit.Pixel);
  }
 }
 static void Book(Graphics g,PointF[] q,Color color,Bitmap emblem,double flat){
  float tx=(float)(-5*(1-flat)),ty=(float)(6+29*flat);var down=new PointF[4];for(int i=0;i<4;i++)down[i]=Add(q[i],tx,ty);
  using(var edge=new Pen(Color.FromArgb(29,29,36),4.2f))using(var paper=new SolidBrush(Color.FromArgb(249,231,199)))using(var spine=new SolidBrush(color)){
   Polygon(g,paper,edge,new[]{q[1],q[2],down[2],down[1]});Polygon(g,paper,edge,new[]{q[2],q[3],down[3],down[2]});Polygon(g,spine,edge,new[]{q[0],q[3],down[3],down[0]});
   using(var lines=new Pen(Color.FromArgb(195,165,126),1.0f))for(int i=1;i<6;i++){float f=i/6f;g.DrawLine(lines,Mix(q[2],down[2],f),Mix(q[3],down[3],f));}
   using(var gold=new Pen(Color.FromArgb(241,205,111),5.0f))foreach(float f in new[]{.15f,.22f,.81f,.88f})g.DrawLine(gold,Mix(q[0],q[3],f),Mix(down[0],down[3],f));
  }
  Cover(g,q,color,emblem,true);
 }
 static void OpenBook(Graphics g,double open,Color color,Bitmap emblem,double leaf){
  float hx=(float)(795+80*open);var right=new[]{P(hx,640),P(hx+160,(float)(620-25*open)),P(hx+160,(float)(760-25*open)),P(hx,790)};
  var left=new[]{P((float)(hx-160*open),(float)(640-20*open)),P(hx,640),P(hx,790),P((float)(hx-160*open),(float)(790-30*open))};
  if(open>.01)Cover(g,left,color,emblem,false);Book(g,right,color,emblem,0);
  if(open>.01)using(var paper=new SolidBrush(Color.FromArgb(252,240,218)))using(var edge=new Pen(Color.FromArgb(67,58,50),2.0f)){
   var pages=new[]{Add(left[0],2,-9),Add(left[1],0,-8),Add(right[1],-2,-9),right[1],right[0],left[0]};Polygon(g,paper,edge,pages);
   using(var line=new Pen(Color.FromArgb(193,170,137),1.0f)){g.DrawLine(line,Add(left[0],4,-4),Add(left[1],0,-4));g.DrawLine(line,Add(right[0],0,-4),Add(right[1],-4,-4));}
   if(leaf>=0){
    float sx=hx,sy=632,px=(float)(hx+160-320*leaf),py=(float)(595+25*leaf-68*Math.Sin(Math.PI*leaf));
    using(var path=new GraphicsPath()){
     path.AddBezier(sx,sy,sx+18,sy-15,px+15,py+20,px,py);path.AddBezier(px,py,px-15,py-8,px-44,py-6,px-54,py+3);path.AddBezier(px-54,py+3,sx-30,sy-25,sx-12,sy-7,sx,sy);path.CloseFigure();
     using(var shade=new LinearGradientBrush(P(px-40,py),P(sx,sy),Color.FromArgb(255,248,229),Color.FromArgb(226,206,173)))g.FillPath(shade,path);g.DrawPath(edge,path);
     using(var line=new Pen(Color.FromArgb(188,163,130),1.0f))for(int j=1;j<4;j++)g.DrawBezier(line,sx-j*3,sy-j*2,sx+5-j*4,sy-22,px-j*11,py+15,px-j*12,py+3);
    }
   }
  }
 }
 static void Blink(Graphics g){
  using(var skin=new SolidBrush(Color.FromArgb(255,208,171)))using(var lid=new Pen(Color.FromArgb(36,27,26),5.2f)){
   g.FillEllipse(skin,794,429,78,45);g.FillEllipse(skin,907,416,48,47);
   g.DrawBezier(lid,800,448,824,463,847,464,867,448);g.DrawBezier(lid,911,441,925,450,940,449,951,432);
  }
 }
 static void Gaze(Graphics g,Bitmap blank,Bitmap left,Bitmap right,Region leftClip,Region rightClip,double amount){
  if(amount<.015)return;
  foreach(var r in new[]{new Rectangle(794,426,80,48),new Rectangle(906,414,52,48)})g.DrawImage(blank,r,r,GraphicsUnit.Pixel);
  var state=g.Save();g.SetClip(leftClip,CombineMode.Replace);g.DrawImage(left,new RectangleF((float)(-20*amount),0,left.Width,left.Height));g.Restore(state);
  state=g.Save();g.SetClip(rightClip,CombineMode.Replace);g.DrawImage(right,new RectangleF((float)(-6*amount),(float)(2*amount),right.Width,right.Height));g.Restore(state);
 }
 static Region EyeClip(Bitmap blank,Rectangle r){
  var region=new Region();region.MakeEmpty();for(int y=r.Y;y<r.Bottom;y++){int start=-1;for(int x=r.X;x<=r.Right;x++){
   bool white=false;if(x<r.Right){var c=blank.GetPixel(x,y);white=Math.Min(c.R,Math.Min(c.G,c.B))>160&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<38;}
   if(white&&start<0)start=x;if(!white&&start>=0){region.Union(new Rectangle(start,y,x-start,1));start=-1;}
  }}return region;
 }
 public static void Render(string referencePath,string corePath,string eyesPath,string directory){
  Directory.CreateDirectory(directory);
  using(var original=new Bitmap(referencePath))using(var rawCore=new Bitmap(corePath))using(var core=Cutout(rawCore))using(var originalCut=Cutout(original))using(var blank=new Bitmap(eyesPath))
  using(var leftIris=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))using(var rightIris=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))
  using(var leftClip=EyeClip(blank,new Rectangle(794,426,80,48)))using(var rightClip=EyeClip(blank,new Rectangle(906,414,52,48)))
  using(var leftHand=Skin(original,new Rectangle(718,577,125,85)))using(var rightHand=Skin(original,new Rectangle(872,711,100,78)))
  using(var emblem=new Bitmap(75,80,PixelFormat.Format32bppArgb))using(var badge=new Bitmap(66,82,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(leftIris))using(var p=new GraphicsPath()){p.AddEllipse(831,439,35,32);g.SetClip(p);g.DrawImageUnscaled(original,0,0);}
   using(var g=Graphics.FromImage(rightIris))using(var p=new GraphicsPath()){p.AddEllipse(913,428,30,31);g.SetClip(p);g.DrawImageUnscaled(original,0,0);}
   for(int y=0;y<80;y++)for(int x=0;x<75;x++){var c=original.GetPixel(x+955,y+650);if(Math.Pow((x-37)/32.0,2)+Math.Pow((y-37)/33.0,2)<1&&Math.Min(c.R,Math.Min(c.G,c.B))>95&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<65)emblem.SetPixel(x,y,c);}
   using(var bg=Graphics.FromImage(badge))using(var clip=new GraphicsPath()){clip.AddEllipse(1,1,64,80);bg.SetClip(clip);bg.DrawImage(original,new Rectangle(0,0,66,82),new Rectangle(649,578,66,82),GraphicsUnit.Pixel);}
   var navy=Color.FromArgb(36,49,83);var burgundy=Color.FromArgb(117,40,61);
   for(int frame=0;frame<300;frame++){
    double time=frame/50.0,phase=time%3;bool first=time<3;Color current=first?navy:burgundy,next=first?burgundy:navy;
    double open=1,reach=0,flat=0,nextFlat=1;PointF[] qa=Closed(),qb=Stack(760);PointF wl=P(744,640),wr=P(990,765);bool read=true;double leaf=-1;bool nextInHand=false;
    if(phase<1.45){if(phase>.12&&phase<1.24){double q=(phase-.12)/.224;leaf=q-Math.Floor(q);}}
    else if(phase<1.70){open=1-Ease((phase-1.45)/.25);wl=Mix(P(744,640),P(880,685),1-open);wr=Mix(P(990,765),P(980,790),1-open);}
    else if(phase<2.25){read=false;double u=Ease((phase-1.70)/.55);qa=Mix(Closed(),Stack(760),u);flat=u;reach=u;double lift=Ease((u-.60)/.40);qb=Stack((float)(760-55*lift));wl=LeftGrip(qa,flat);wl=Mix(wl,P(355,(float)(743-55*lift)),Ease((u-.30)/.30));wr=RightGrip(qa,flat);}
    else if(phase<2.65){read=false;double u=Ease((phase-2.25)/.40);qa=Stack(760);flat=1;qb=Mix(Stack(705),Closed(),u);nextFlat=1-u;reach=1-u;nextInHand=true;wl=LeftGrip(qb,nextFlat);wr=Mix(P(555,755),RightGrip(qb,nextFlat),Ease(u/.20));}
    else{open=Ease((phase-2.65)/.35);nextInHand=true;wl=Mix(P(880,685),P(744,640),open);wr=Mix(P(980,790),P(990,765),open);}
    float lean=(float)(150*reach);PointF sl=P(704-lean,553),sr=P(962-lean,550),el=Elbow(sl,wl,reach,true),er=Elbow(sr,wr,reach,false);
    using(var canvas=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(canvas)){
     g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(originalCut,new Rectangle(250,760,280,420),new Rectangle(184,713,380,478),GraphicsUnit.Pixel);
     Arm(g,sl,el,wl,false);Arm(g,sr,er,wr,false);
     g.DrawImage(originalCut,new Rectangle(600,855,550,350),new Rectangle(600,855,550,350),GraphicsUnit.Pixel);
     g.DrawImage(core,new[]{P(600-lean,525),P(1150-lean,525),P(600,855)},new Rectangle(600,525,550,330),GraphicsUnit.Pixel);
     Arm(g,sl,el,wl,true);Arm(g,sr,er,wr,true);
     var patchState=g.Save();var patch=Mix(sl,el,.53);g.TranslateTransform(patch.X,patch.Y);g.RotateTransform((float)(Math.Atan2(el.Y-sl.Y,el.X-sl.X)*180/Math.PI-90));g.DrawImage(badge,new RectangleF(-28,-35,56,70));g.Restore(patchState);
     using(var button=new SolidBrush(Color.FromArgb(240,246,255))){foreach(var pair in new[]{new[]{el,wl},new[]{er,wr}}){var p=Mix(pair[0],pair[1],.88);g.FillEllipse(button,p.X-5,p.Y-5,10,10);}}
     var headState=g.Save();g.TranslateTransform(-lean,0);g.TranslateTransform(850,525);g.RotateTransform((float)(-3*reach+.6*Math.Sin(time*Math.PI*2/3)*(1-reach)));g.TranslateTransform(-850,-525);
     g.DrawImage(originalCut,new Rectangle(600,70,550,460),new Rectangle(600,70,550,460),GraphicsUnit.Pixel);
     double gaze=phase<2.30?Ease((phase-1.62)/.40):1-Ease((phase-2.30)/.40);Gaze(g,blank,leftIris,rightIris,leftClip,rightClip,gaze);
     if(phase>1.26&&phase<1.38)Blink(g);g.Restore(headState);
     if(read){Book(g,Stack(760),nextInHand?current:next,emblem,1);OpenBook(g,open,nextInHand?next:current,emblem,leaf);}
     else if(nextInHand){Book(g,qa,current,emblem,flat);Book(g,qb,next,emblem,nextFlat);}
     else{Book(g,qa,current,emblem,flat);Book(g,qb,next,emblem,nextFlat);}
     Hand(g,leftHand,wl,P(23,60),0);Hand(g,rightHand,wr,P(91,50),0);
     using(var output=new Bitmap(1024,1024,PixelFormat.Format32bppArgb))using(var og=Graphics.FromImage(output)){og.Clear(Color.Transparent);og.InterpolationMode=InterpolationMode.HighQualityBicubic;og.DrawImage(canvas,new Rectangle(0,0,1024,1024));output.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",frame)),ImageFormat.Png);}
    }
   }
  }
 }
}
