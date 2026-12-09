using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class PhysicalBookLoop {
 const int FrameCount=520;
 const double HalfCycle=5.2;
 const double BookWidth=165,BookLength=210,BookThickness=28;
 struct V3 {
  public double x,y,z;
  public V3(double a,double b,double c){x=a;y=b;z=c;}
  public static V3 operator +(V3 a,V3 b){return new V3(a.x+b.x,a.y+b.y,a.z+b.z);}
  public static V3 operator -(V3 a,V3 b){return new V3(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static V3 operator *(V3 a,double s){return new V3(a.x*s,a.y*s,a.z*s);}
 }
 struct Pose {
  public V3 position,rotation;public double opening,hingeYaw;
  public Pose(V3 p,V3 r,double o){position=p;rotation=r;opening=o;hingeYaw=0;}
 }
 class Face {
  public V3[] points;public Color fill;public float edge;public bool mark,cover,spine;public Color outline;
  public double? layerDepth;
  public Face(V3[] p,Color c,float e,bool m){points=p;fill=c;edge=e;mark=m;outline=Color.FromArgb(34,33,44);}
 }
 class HandPart {
  public Bitmap sprite;public PointF wrist,source,u,v;public float angle;public double depth;public bool perspective;
  public Bitmap sleeve;
  public PointF elbow;
  public float sleeveWidth;
  public HandPart(Bitmap b,PointF w,PointF s,float a,double d){sprite=b;wrist=w;source=s;angle=a;depth=d;}
 }
 class RenderPart {
  public Face face;public HandPart hand;public double depth;
  public RenderPart(Face f,HandPart h,double d){face=f;hand=h;depth=d;}
 }
 static double Rad(double angle){return angle*Math.PI/180;}
 static V3 Rotate(V3 v,V3 r){
  double c=Math.Cos(Rad(r.x)),s=Math.Sin(Rad(r.x));v=new V3(v.x,v.y*c-v.z*s,v.y*s+v.z*c);
  c=Math.Cos(Rad(r.y));s=Math.Sin(Rad(r.y));v=new V3(v.x*c+v.z*s,v.y,-v.x*s+v.z*c);
  c=Math.Cos(Rad(r.z));s=Math.Sin(Rad(r.z));return new V3(v.x*c-v.y*s,v.x*s+v.y*c,v.z);
 }
 static PointF Project(V3 p){return P((float)(p.x+.16*p.z),(float)(p.y-.28*p.z));}
 static V3 World(Pose p,V3 local){return Rotate(Left(local,p.hingeYaw),p.rotation)+p.position;}
 static V3 Left(V3 v,double opening){return Rotate(v,new V3(0,opening,0));}
 static Pose ReadPose(){return new Pose(new V3(663.8,640.6,-235),new V3(-40,170,6),155);}
 static Pose ClosedPose(){return new Pose(new V3(648.8,614.6,-235),new V3(5,170,6),0);}
 static Pose StackPose(double lift){return new Pose(new V3(834,740-lift,0),new V3(90,-135,0),0);}
 static V3 Mix3(V3 a,V3 b,double u){return a*(1-u)+b*u;}
 static double Dot(V3 a,V3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
 static V3 Cross(V3 a,V3 b){return new V3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}
 static V3 PartRotate(Pose p,V3 v,bool moving){return Rotate(Left(v,p.hingeYaw+(moving?p.opening:0)),p.rotation);}
 static V3[] Corners(Pose p,bool moving){var a=new List<V3>();foreach(double x in new[]{0,BookWidth})foreach(double y in new[]{-BookLength/2,BookLength/2})foreach(double z in moving?new[]{-BookThickness/2-1,1}:new[]{-1,BookThickness/2+1})a.Add(PartRotate(p,new V3(x,y,z),moving)+p.position);return a.ToArray();}
 static bool Intersect(Pose a,bool movingA,Pose b,bool movingB){
  var aa=new[]{PartRotate(a,new V3(1,0,0),movingA),PartRotate(a,new V3(0,1,0),movingA),PartRotate(a,new V3(0,0,1),movingA)};var bb=new[]{PartRotate(b,new V3(1,0,0),movingB),PartRotate(b,new V3(0,1,0),movingB),PartRotate(b,new V3(0,0,1),movingB)};var axes=new List<V3>(aa);axes.AddRange(bb);foreach(var x in aa)foreach(var y in bb)axes.Add(Cross(x,y));var ac=Corners(a,movingA);var bc=Corners(b,movingB);
  foreach(var axis in axes){double length=Math.Sqrt(Dot(axis,axis));if(length<.0001)continue;V3 n=axis*(1/length);double amin=double.MaxValue,amax=double.MinValue,bmin=double.MaxValue,bmax=double.MinValue;foreach(var p in ac){double v=Dot(p,n);amin=Math.Min(amin,v);amax=Math.Max(amax,v);}foreach(var p in bc){double v=Dot(p,n);bmin=Math.Min(bmin,v);bmax=Math.Max(bmax,v);}if(amax<=bmin+.2||bmax<=amin+.2)return false;}
  return true;
 }
 public static string Audit(){int samples=0,overlaps=0;double first=-1;for(double t=0;t<HalfCycle;t+=.002){Pose a,b;PointF n,f;float na,fa;double r,p;Motion(t,out a,out b,out n,out f,out na,out fa,out r,out p);samples++;bool hit=false;foreach(bool am in new[]{false,true})foreach(bool bm in new[]{false,true})if(Intersect(a,am,b,bm))hit=true;if(hit){overlaps++;if(first<0)first=t;}}if(overlaps>0)throw new InvalidOperationException(String.Format("Book collision at {0:F3}s; {1} samples overlap.",first,overlaps));return String.Format("Open and closed book collision audit passed: {0} samples at 2ms intervals.",samples);}
 static double AngleMix(double a,double b,double u){double delta=(b-a+540)%360-180;return a+delta*u;}
 static Pose BlendPose(Pose a,Pose b,double u,double arc){var p=Mix3(a.position,b.position,u);p.y-=arc*Math.Sin(Math.PI*u);return new Pose(p,new V3(AngleMix(a.rotation.x,b.rotation.x,u),AngleMix(a.rotation.y,b.rotation.y,u),AngleMix(a.rotation.z,b.rotation.z,u)),a.opening*(1-u)+b.opening*u);}
 static double Step(double time,double start,double end){return Ease((time-start)/(end-start));}
 static PointF Curve(PointF a,PointF b,double u,float arc){var p=Mix(a,b,u);p.Y-=arc*(float)Math.Sin(Math.PI*u);return p;}
 static void Motion(double t,out Pose a,out Pose b,out PointF nearGrip,out PointF farGrip,out float nearAngle,out float farAngle,out double reach,out double page){
  Pose read=ReadPose(),closed=ClosedPose(),stack=StackPose(0);
  a=read;b=stack;reach=0;page=-1;
  Pose carry=new Pose(new V3(704,677,-232),stack.rotation,0);
  if(t>=1.42){
   double close=Step(t,1.42,2.02);
   var closing=BlendPose(read,closed,close,5);
   double lowering=Step(t,1.83,2.52);
   a=BlendPose(closing,carry,lowering,0);
   a.opening=closing.opening;
   a.hingeYaw=43*close*(1-lowering);
   a.position.x-=18*close*(1-lowering);
  }
  if(t>=2.12){
   var outward=Step(t,2.21,3.53);
   a.position=Mix3(a.position,stack.position,outward);
   a.position.y+=(stack.position.y-a.position.y)*Step(t,2.15,2.87);
  }
  if(t>=2.36){
   double lift=Step(t,2.36,2.84);
   double draw=Step(t,2.99,4.68);
   b=BlendPose(StackPose(70*lift),carry,draw,13);
   b=BlendPose(b,read,Step(t,4.03,5.20),0);
   b.opening=read.opening*Step(t,4.40,5.20);
   double clearance=Step(t,4.43,4.72)*(1-Step(t,4.86,5.19));
   b.position+=new V3(0,-12*clearance,-39*clearance);
  }
  reach=Step(t,1.75,2.74)*(1-Step(t,3.81,5.14));
  // Small corrections belong to the held volume and both grips, not the book stack.
  double reading=(1-Step(t,1.20,1.49))*Math.Sin(t*3.8);
  a.position+=new V3(3*reading,-7*reading,0);
  a.rotation+=new V3(-3.2*reading,2.4*reading,1.9*reading);
  PointF outerA=CoverGrip(a),spineA=SpineGrip(a),underA=Project(ClosingSupport(a,t)),underB=UnderGrip(b);
  nearGrip=Mix(outerA,spineA,Step(t,1.98,2.40));
  nearAngle=(float)(-3-10*Step(t,1.42,1.87)*(1-Step(t,1.9,2.29))+30*Step(t,2.42,3.54));
  double switchGrip=Step(t,1.94,2.36);
  farGrip=Curve(underA,underB,switchGrip,5);
  farAngle=(float)(8*switchGrip-16*ClosingGripWeight(t));
  if(t>=3.51){
   double join=Step(t,3.51,4.31);
   PointF target=Mix(SpineGrip(b),CoverGrip(b),Step(t,4.42,4.80));
   nearGrip=Curve(spineA,target,join,10);
   nearGrip.X-=(float)(12*Math.Sin(Math.PI*join));
   nearAngle=(float)(27*(1-join)-3*join);
  }
  if(t>=3.48){farGrip=underB;farAngle=(float)(8*(1-Step(t,3.48,4.56)));}
  foreach(double start in PageStarts)
  {
   const double duration=.40;
   if(t<start||t>=start+duration)continue;
   double phase=(t-start)/duration;
   page=Ease(phase);
  }
 }
 static V3 PagePoint(Pose pose,double turn,double width,double height)
 {
  double curl=Math.Sin(Math.PI*turn);
  return Left(new V3(BookWidth*width,height-32*curl*width*width,21*curl*Math.Sin(Math.PI*width)),pose.opening*turn);
 }
 static PointF CoverGrip(Pose p){return Project(World(p,new V3(BookWidth-18,-43,BookThickness/2+2)));}
 static PointF SpineGrip(Pose p){return Project(World(p,new V3(BookWidth-18,80,BookThickness/2+2)));}
 static PointF UnderGrip(Pose p){return Project(World(p,Left(new V3(55,BookLength/2+9,-BookThickness/2-2),p.opening)));}
 static double ClosingGripWeight(double time){return Step(time,1.27,1.60)*(1-Step(time,1.97,2.29));}
 static V3 ClosingSupport(Pose pose,double time)
 {
  double weight=ClosingGripWeight(time);
  double x=55+30*weight;
  double y=BookLength/2+9-12*weight;
  return World(pose,Left(new V3(x,y,-BookThickness/2-2),pose.opening));
 }
 static double Depth(V3 p){return p.z+.28*p.y-.16*p.x;}
 static double HandDepth(Pose p,int kind){V3 v=kind==0?new V3(BookWidth-18,-43,BookThickness/2+2):kind==1?new V3(BookWidth-18,80,BookThickness/2+2):Left(new V3(55,BookLength/2+9,-BookThickness/2-2),p.opening);return Depth(World(p,v))-19;}
 static void HandAxes(Pose p,float angle,out PointF u,out PointF v)
 {
  var origin=Project(World(p,new V3()));
  var edge=Project(World(p,new V3(-1,0,0)));
  double bookAngle=Math.Atan2(edge.Y-origin.Y,Math.Abs(edge.X-origin.X)+.08);
  double a=Rad(angle)+Math.Max(-.52,Math.Min(.52,bookAngle))*.46;
  u=P((float)Math.Cos(a),(float)Math.Sin(a));
  v=P(-u.Y,u.X);
 }
 static void AddFace(List<Face> faces,Pose pose,V3[] local,Color fill,float edge,bool mark,bool cover=false){var points=new V3[local.Length];for(int i=0;i<points.Length;i++)points[i]=World(pose,local[i]);var face=new Face(points,fill,edge,mark);face.cover=cover;faces.Add(face);}
 static V3[] Quad(double x0,double x1,double z,double y0,double y1){return new[]{new V3(x0,y0,z),new V3(x1,y0,z),new V3(x1,y1,z),new V3(x0,y1,z)};}
 static V3[] LeftAll(V3[] points,double opening){var result=new V3[points.Length];for(int i=0;i<points.Length;i++)result[i]=Left(points[i],opening);return result;}
 static Color Shade(Color color,double amount){return Color.FromArgb((int)Math.Max(0,Math.Min(255,color.R*amount)),(int)Math.Max(0,Math.Min(255,color.G*amount)),(int)Math.Max(0,Math.Min(255,color.B*amount)));}
 static void Packet(List<Face> faces,Pose p,bool left){
  double y0=-BookLength/2+2,y1=BookLength/2-2,z0=left?-BookThickness/2+2:0,z1=left?0:BookThickness/2-2;
  var quads=new[]{Quad(2,BookWidth-2,z0,y0,y1),Quad(2,BookWidth-2,z1,y0,y1),new[]{new V3(2,y0,z0),new V3(BookWidth-2,y0,z0),new V3(BookWidth-2,y0,z1),new V3(2,y0,z1)},new[]{new V3(2,y1,z0),new V3(BookWidth-2,y1,z0),new V3(BookWidth-2,y1,z1),new V3(2,y1,z1)},new[]{new V3(BookWidth-2,y0,z0),new V3(BookWidth-2,y1,z0),new V3(BookWidth-2,y1,z1),new V3(BookWidth-2,y0,z1)}};
  for(int i=0;i<quads.Length;i++)AddFace(faces,p,left?LeftAll(quads[i],p.opening):quads[i],i<2?Color.FromArgb(250,239,215):Color.FromArgb(232,214,182),.9f,false);
  for(int i=1;i<5;i++){double z=z0+(z1-z0)*i/5;var line=new[]{new V3(3,y0,z),new V3(BookWidth-3,y0,z)};AddFace(faces,p,left?LeftAll(line,p.opening):line,Color.FromArgb(186,163,126),.65f,false);}
 }
 static void MakeBook(List<Face> faces,Pose p,Color color,double page){
  Packet(faces,p,false);Packet(faces,p,true);
  AddFace(faces,p,Quad(0,BookWidth,BookThickness/2,-BookLength/2,BookLength/2),color,2.6f,false,true);
  AddFace(faces,p,LeftAll(Quad(0,BookWidth,-BookThickness/2,-BookLength/2,BookLength/2),p.opening),Shade(color,1.08),2.6f,true,true);
  V3 rt=new V3(0,-BookLength/2,BookThickness/2),rb=new V3(0,BookLength/2,BookThickness/2),lt=Left(new V3(0,-BookLength/2,-BookThickness/2),p.opening),lb=Left(new V3(0,BookLength/2,-BookThickness/2),p.opening);
  AddFace(faces,p,new[]{rt,lt,lb,rb},Shade(color,.87),2.1f,false);
  faces[faces.Count-1].spine=true;
  if(page<0||p.opening<145)return;
  V3 upperEdge=World(p,new V3(0,-BookLength/2,BookThickness/2));
  double pageLayer=Depth(upperEdge)+180;
  int firstPageFace=faces.Count;
  for(int i=0;i<12;i++){
   double u0=i/12.0,u1=(i+1)/12.0,top=-BookLength/2+3,bottom=BookLength/2-3;
   var q=new[]{PagePoint(p,page,u0,top),PagePoint(p,page,u1,top),PagePoint(p,page,u1,bottom),PagePoint(p,page,u0,bottom)};
   double light=.97+.03*Math.Cos(i/12.0*Math.PI);
   AddFace(faces,p,q,Shade(Color.FromArgb(252,245,226),light),0,false);
   AddFace(faces,p,new[]{q[0],q[1]},Color.FromArgb(164,141,108),.75f,false);AddFace(faces,p,new[]{q[2],q[3]},Color.FromArgb(164,141,108),.75f,false);if(i==0)AddFace(faces,p,new[]{q[0],q[3]},Color.FromArgb(164,141,108),.75f,false);if(i==11)AddFace(faces,p,new[]{q[1],q[2]},Color.FromArgb(164,141,108),.75f,false);
  }
  // Viewed from the outside, the front cover hides the lower part of the turning leaf.
  for(int i=firstPageFace;i<faces.Count;i++)faces[i].layerDepth=pageLayer-(i-firstPageFace)*.001;
 }
 static Bitmap BookTexture(Bitmap source,Rectangle crop,bool wine,bool spine)
 {
  var texture=new Bitmap(crop.Width,crop.Height,PixelFormat.Format32bppArgb);
  for(int y=0;y<crop.Height;y++)for(int x=0;x<crop.Width;x++)
  {
   var c=source.GetPixel(crop.X+x,crop.Y+y);
   if(spine&&!wine&&c.R>c.G+19&&c.R>c.B+18&&c.G-c.B<16)
    c=Color.FromArgb(c.G,Math.Min(255,c.G+8),Math.Min(255,c.G+29));
   else if(!spine&&wine)
    c=Color.FromArgb(Math.Min(255,c.R+61),Math.Max(0,c.G-5),Math.Max(0,c.B-26));
   texture.SetPixel(x,y,c);
  }
  if(spine)texture.RotateFlip(RotateFlipType.Rotate90FlipNone);
  return texture;
 }
 static void DrawBooks(Graphics g,List<Face> faces,Bitmap emblem,Bitmap[] textures,HandPart[] hands){
  var parts=new List<RenderPart>();foreach(var f in faces){double depth=0;foreach(var p in f.points)depth+=Depth(p);parts.Add(new RenderPart(f,null,f.layerDepth??depth/f.points.Length));}foreach(var h in hands)parts.Add(new RenderPart(null,h,h.depth));parts.Sort(delegate(RenderPart a,RenderPart b){return b.depth.CompareTo(a.depth);});
  foreach(var part in parts){if(part.hand!=null){DrawGrip(g,part.hand);continue;}var face=part.face;var q=new PointF[face.points.Length];for(int i=0;i<q.Length;i++)q[i]=Project(face.points[i]);using(var pen=new Pen(face.points.Length==2?face.fill:face.outline,Math.Max(.1f,face.edge))){pen.LineJoin=LineJoin.Round;if(q.Length==2){g.DrawLine(pen,q[0],q[1]);continue;}using(var brush=new SolidBrush(face.fill))g.FillPolygon(brush,q);
   if(face.cover||face.spine)
   {
    Bitmap texture=textures[(face.spine?2:0)+(face.fill.R>face.fill.B?1:0)];
    var corners=new[]{q[0],q[1],q[3]};
    using(var clip=new GraphicsPath())
    {
     clip.AddPolygon(q);
     var state=g.Save();
     g.SetClip(clip);
     if(Math.Abs((q[1].X-q[0].X)*(q[3].Y-q[0].Y)-(q[1].Y-q[0].Y)*(q[3].X-q[0].X))>12)
      g.DrawImage(texture,corners);
     g.Restore(state);
    }
   }
   if(face.edge>0)g.DrawPolygon(pen,q);}
   if(face.mark&&q.Length==4){float area=Math.Abs((q[1].X-q[0].X)*(q[3].Y-q[0].Y)-(q[1].Y-q[0].Y)*(q[3].X-q[0].X));if(area>500){PointF a=Mix(Mix(q[0],q[1],.36),Mix(q[3],q[2],.36),.31),b=Mix(Mix(q[0],q[1],.68),Mix(q[3],q[2],.68),.31),c=Mix(Mix(q[0],q[1],.36),Mix(q[3],q[2],.36),.67);g.DrawImage(emblem,new[]{a,b,c},new Rectangle(0,0,emblem.Width,emblem.Height),GraphicsUnit.Pixel);}}
  }
 }
 static PointF P(float x,float y){return new PointF(x,y);}
 static void DrawGrip(Graphics graphics,HandPart grip)
 {
  if(grip.sleeve!=null)
   DrawForearm(graphics,grip.sleeve,grip.elbow,grip.wrist,grip.sleeveWidth,true);
  if(!grip.perspective)
  {
   Hand(graphics,grip.sprite,grip.wrist,grip.source,grip.angle);
   return;
  }
  var top=P(grip.wrist.X-grip.u.X*grip.source.X-grip.v.X*grip.source.Y,
            grip.wrist.Y-grip.u.Y*grip.source.X-grip.v.Y*grip.source.Y);
  graphics.DrawImage(grip.sprite,new[]{top,
   Add(top,grip.u.X*grip.sprite.Width,grip.u.Y*grip.sprite.Width),
   Add(top,grip.v.X*grip.sprite.Height,grip.v.Y*grip.sprite.Height)});
 }
 static PointF Add(PointF p,float x,float y){return P(p.X+x,p.Y+y);}
 static PointF Mix(PointF a,PointF b,double t){return P((float)(a.X*(1-t)+b.X*t),(float)(a.Y*(1-t)+b.Y*t));}
 static PointF[] Mix(PointF[] a,PointF[] b,double t){var q=new PointF[a.Length];for(int i=0;i<q.Length;i++)q[i]=Mix(a[i],b[i],t);return q;}
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*t*(t*(t*6-15)+10);}
 static Bitmap Cutout(Bitmap source){
  int w=source.Width,h=source.Height;var b=new Bitmap(w,h,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(source,0,0);var seen=new bool[w*h];var queue=new Queue<int>();queue.Enqueue(0);
  while(queue.Count>0){int p=queue.Dequeue();if(seen[p])continue;seen[p]=true;int x=p%w,y=p/w;var c=source.GetPixel(x,y);if(c.R<230||c.G<230||c.B<230)continue;b.SetPixel(x,y,Color.Transparent);if(x>0)queue.Enqueue(p-1);if(x<w-1)queue.Enqueue(p+1);if(y>0)queue.Enqueue(p-w);if(y<h-1)queue.Enqueue(p+w);}
  for(int pass=0;pass<2;pass++)using(var old=(Bitmap)b.Clone())for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){var c=old.GetPixel(x,y);if(c.A>0&&Math.Min(c.R,Math.Min(c.G,c.B))>150&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<55&&(old.GetPixel(x-1,y).A==0||old.GetPixel(x+1,y).A==0||old.GetPixel(x,y-1).A==0||old.GetPixel(x,y+1).A==0))b.SetPixel(x,y,Color.Transparent);}
  return b;
 }
 static Bitmap PolygonCut(Bitmap b,PointF[] points){var output=new Bitmap(1254,1254,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(output))using(var path=new GraphicsPath()){path.AddPolygon(points);g.SetClip(path);g.DrawImageUnscaled(b,0,0);}return output;}
 static Bitmap HandCut(Bitmap source,Rectangle r){
  var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb);var mask=new bool[r.Width*r.Height];
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){var c=source.GetPixel(x+r.X,y+r.Y);if(c.R>155&&c.G>90&&c.R-c.G>22&&c.G-c.B>10&&c.G-c.B<1.7*(c.R-c.G))mask[y*r.Width+x]=true;}
  for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){bool inside=false;for(int dy=-3;dy<=3&&!inside;dy++)for(int dx=-3;dx<=3;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&xx<r.Width&&yy>=0&&yy<r.Height&&mask[yy*r.Width+xx]&&dx*dx+dy*dy<=9){inside=true;break;}}if(inside)b.SetPixel(x,y,source.GetPixel(x+r.X,y+r.Y));}
  return b;
 }
 static PointF Turn(PointF p,double reach){double angle=Rad(6*reach),dx=p.X-490,dy=p.Y-750;return P((float)(490+dx*Math.Cos(angle)-dy*Math.Sin(angle)+18*reach),(float)(750+dx*Math.Sin(angle)+dy*Math.Cos(angle)+9*reach));}
 static void BodyTransform(Graphics g,double reach){g.TranslateTransform((float)(18*reach),(float)(9*reach));g.TranslateTransform(490,750);g.RotateTransform((float)(6*reach));g.TranslateTransform(-490,-750);}
 static PointF Elbow(PointF s,PointF w,double reach,bool near){
  if(!near)return Add(Mix(s,w,.53),(float)(17+19*reach),38);
  double a=130,b=125,dx=w.X-s.X,dy=w.Y-s.Y,d=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
  double total=a+b,soft=total+18*Math.Log(1+Math.Exp((d+16-total)/18)),scale=soft/total;
  a*=scale;
  b*=scale;
  double along=(a*a-b*b+d*d)/(2*d);
  double bend=Math.Sqrt(Math.Max(0,a*a-along*along));
  return P((float)(s.X+dx*along/d-dy*bend/d),(float)(s.Y+dy*along/d+dx*bend/d));
 }
 static void Limb(Graphics g,Bitmap sprite,PointF from,PointF to,PointF sourceFrom,PointF sourceTo,float thickness){
  var state=g.Save();double sa=Math.Atan2(sourceTo.Y-sourceFrom.Y,sourceTo.X-sourceFrom.X),ta=Math.Atan2(to.Y-from.Y,to.X-from.X);float sl=(float)Math.Sqrt(Math.Pow(sourceTo.X-sourceFrom.X,2)+Math.Pow(sourceTo.Y-sourceFrom.Y,2)),tl=(float)Math.Sqrt(Math.Pow(to.X-from.X,2)+Math.Pow(to.Y-from.Y,2));g.TranslateTransform(from.X,from.Y);g.RotateTransform((float)(ta*180/Math.PI));g.ScaleTransform(tl/sl,thickness);g.RotateTransform((float)(-sa*180/Math.PI));g.TranslateTransform(-sourceFrom.X,-sourceFrom.Y);g.DrawImage(sprite,new Rectangle(300,530,190,210),new Rectangle(300,530,190,210),GraphicsUnit.Pixel);g.Restore(state);
 }
 static PointF Advance(PointF from,PointF to,float distance)
 {
  double x=to.X-from.X,y=to.Y-from.Y;
  double length=Math.Max(1,Math.Sqrt(x*x+y*y));
  return Add(to,(float)(distance*x/length),(float)(distance*y/length));
 }

 static void DrawForearm(Graphics graphics,Bitmap sleeve,PointF elbow,PointF wrist,float width,bool cuff)
 {
  var end=Advance(elbow,wrist,7);
  var start=Advance(wrist,elbow,8);
  var split=Mix(elbow,wrist,cuff?.60:.65);
  if(cuff)start=split;else end=split;
  var axis=Advance(elbow,wrist,1);
  float dx=axis.X-wrist.X,dy=axis.Y-wrist.Y;
  var limits=new[]{
   Add(start,-dy*95,dx*95),Add(end,-dy*95,dx*95),
   Add(end,dy*95,-dx*95),Add(start,dy*95,-dx*95)
  };
  using(var path=new GraphicsPath())
  {
   path.AddPolygon(limits);
   var state=graphics.Save();
   graphics.SetClip(path,CombineMode.Intersect);
   Limb(graphics,sleeve,elbow,Advance(elbow,wrist,7),P(352,684),P(460,651),width);
   graphics.Restore(state);
  }
 }
 static void Hand(Graphics g,Bitmap sprite,PointF wrist,PointF sourceWrist,float angle)
 {
  var state=g.Save();
  g.TranslateTransform(wrist.X,wrist.Y);
  g.RotateTransform(angle);
  g.DrawImage(sprite,new RectangleF(-sourceWrist.X,-sourceWrist.Y,sprite.Width,sprite.Height));
  g.Restore(state);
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
 static readonly double[] PageStarts={.08,.51,.94};

 static void LookAtBook(Graphics graphics,Bitmap head,Bitmap eyes,double phase,bool firstBook)
 {
  double glance=Step(phase,1.55,2.22)*(1-Step(phase,3.65,4.68));
  double tilt=4.5*glance;
  var state=graphics.Save();
  graphics.TranslateTransform(498,501);
  graphics.RotateTransform((float)tilt);
  graphics.TranslateTransform(-498,-501);
  graphics.DrawImage(head,new RectangleF(250,70,head.Width,head.Height));
  Blink(graphics,eyes,phase-(firstBook?.14:.36));
  graphics.Restore(state);
 }
 static readonly double[] QuickTimes={0,1.09,1.49,1.76,2.07,2.54,2.65,3.31,3.8};
 static readonly double[] OriginalTimes={0,1.42,2.02,2.44,2.90,3.54,3.68,4.56,5.2};

 static double QuickPhase(double elapsed)
 {
  int segment=0;
  while(segment<QuickTimes.Length-2&&elapsed>QuickTimes[segment+1])segment++;
  double span=QuickTimes[segment+1]-QuickTimes[segment];
  double t=(elapsed-QuickTimes[segment])/span;
  double rate=(OriginalTimes[segment+1]-OriginalTimes[segment])/span;
  double startRate=segment==0?rate:(rate+(OriginalTimes[segment]-OriginalTimes[segment-1])/(QuickTimes[segment]-QuickTimes[segment-1]))*.5;
  double endRate=segment==QuickTimes.Length-2?rate:(rate+(OriginalTimes[segment+2]-OriginalTimes[segment+1])/(QuickTimes[segment+2]-QuickTimes[segment+1]))*.5;
  double t2=t*t,t3=t2*t;
  return OriginalTimes[segment]*(2*t3-3*t2+1)+OriginalTimes[segment+1]*(-2*t3+3*t2)
   +span*(startRate*(t3-2*t2+t)+endRate*(t3-t2));
 }

 static void RemoveHiddenSleeveBadge(Bitmap body)
 {
  for(int y=551;y<645;y++)
  for(int x=337;x<418;x++)
  {
   var original=body.GetPixel(x,y);
   if(original.A==0)continue;
   double distance=Math.Sqrt(Math.Pow((x-377)/39.0,2)+Math.Pow((y-597)/45.0,2));
   double mix=Math.Max(0,Math.Min(1,(1-distance)*5));
   if(mix==0)continue;
   double shade=Math.Max(0,Math.Min(1,(x-337)/80.0));
   body.SetPixel(x,y,Color.FromArgb(original.A,
    (int)(original.R*(1-mix)+(106+25*shade)*mix),
    (int)(original.G*(1-mix)+(145+26*shade)*mix),
    (int)(original.B*(1-mix)+(224+22*shade)*mix)));
  }
 }

 static Bitmap ShoulderOverlay(Bitmap body)
 {
  var overlay=new Bitmap(330,104,PixelFormat.Format32bppArgb);
  for(int y=0;y<overlay.Height;y++)
  for(int x=0;x<overlay.Width;x++)
  {
   var color=body.GetPixel(x+315,y+479);
   if(color.A==0)continue;
   double bottom=1-Ease((y-66)/34.0);
   double side=Ease(x/19.0)*Ease((overlay.Width-1-x)/15.0);
   overlay.SetPixel(x,y,Color.FromArgb((int)(color.A*bottom*side),color));
  }
  return overlay;
 }

 public static void Render(string referencePath,string corePath,string blinkPath,string directory,int step,int firstFrame=0,int lastFrame=-1,int fps=50,int side=1024,bool quick=false){
  Directory.CreateDirectory(directory);using(var raw=new Bitmap(referencePath))using(var original=Cutout(raw))using(var generated=new Bitmap(corePath))using(var core=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))
  using(var nearHand=HandCut(raw,new Rectangle(448,588,104,91)))using(var farHand=HandCut(raw,new Rectangle(589,691,112,82)))
  using(var nearUpper=PolygonCut(original,new[]{P(364,535),P(410,552),P(421,591),P(411,636),P(391,682),P(365,707),P(338,710),P(317,685),P(309,650),P(311,593),P(329,558)}))
  using(var forearm=PolygonCut(original,new[]{P(331,657),P(359,648),P(431,623),P(457,624),P(478,665),P(421,701),P(378,722),P(346,718),P(324,701)}))
  using(var farUpper=(Bitmap)nearUpper.Clone())using(var emblem=new Bitmap(60,76,PixelFormat.Format32bppArgb))using(var head=Head(original))using(var blink=new Bitmap(blinkPath))using(var blinkOverlay=EyeOverlay(blink,original))
  using(var blueCover=BookTexture(raw,new Rectangle(523,645,84,54),false,false))
  using(var redCover=BookTexture(raw,new Rectangle(523,645,84,54),true,false))
  using(var blueSpine=BookTexture(raw,new Rectangle(665,778,248,42),false,true))
  using(var redSpine=BookTexture(raw,new Rectangle(665,778,248,42),true,true)){
   Bitmap[] bookTextures={blueCover,redCover,blueSpine,redSpine};
   using(var g=Graphics.FromImage(core)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(generated,new RectangleF(-12,-3,generated.Width*.904f,generated.Height*.904f));}
   using(var g=Graphics.FromImage(core)){g.CompositingMode=CompositingMode.SourceCopy;g.FillRectangle(Brushes.Transparent,0,0,1254,480);}
   for(int y=480;y<515;y++)for(int x=400;x<640;x++)if(Skin(core.GetPixel(x,y)))core.SetPixel(x,y,Color.Transparent);
   if(!quick)using(var g=Graphics.FromImage(core))g.DrawImageUnscaled(head,250,70);
   if(quick)RemoveHiddenSleeveBadge(core);
   for(int y=10;y<nearHand.Height;y++)
   for(int x=86;x<nearHand.Width;x++)
   {
    var color=nearHand.GetPixel(x,y);
    if(color.R>167&&color.G>149&&color.R-color.G<25)nearHand.SetPixel(x,y,Color.Transparent);
   }
   using(var sleeve=(Bitmap)forearm.Clone())for(int y=620;y<727;y++)for(int x=320;x<482;x++){bool oldHand=false;for(int dy=-2;dy<=2&&!oldHand;dy++)for(int dx=-2;dx<=2;dx++)if(Skin(sleeve.GetPixel(x+dx,y+dy))){oldHand=true;break;}if(oldHand)forearm.SetPixel(x,y,Color.Transparent);}
   for(int y=54;y<farHand.Height;y++)for(int x=0;x<18;x++)if(x<16-(y-54)*.35||(x<20&&y>62))farHand.SetPixel(x,y,Color.Transparent);
   for(int y=0;y<farHand.Height;y++)for(int x=0;x<farHand.Width;x++){var c=farHand.GetPixel(x,y);if(c.A>0&&c.R>120&&c.G>90&&c.B<160&&c.G-c.B>1.6*Math.Max(1,c.R-c.G))farHand.SetPixel(x,y,Color.Transparent);}
   using(var g=Graphics.FromImage(farUpper))using(var fill=new LinearGradientBrush(P(323,580),P(380,650),Color.FromArgb(143,179,246),Color.FromArgb(95,137,223)))g.FillEllipse(fill,319,560,83,101);
   for(int y=0;y<76;y++)for(int x=0;x<60;x++){var c=raw.GetPixel(x+719,y+600);if(Math.Pow((x-30)/26.0,2)+Math.Pow((y-38)/34.0,2)<1&&Math.Min(c.R,Math.Min(c.G,c.B))>100&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))<75)emblem.SetPixel(x,y,c);}
   var navy=Color.FromArgb(34,45,78);var red=Color.FromArgb(118,40,59);
   using(var shoulderOverlay=ShoulderOverlay(core)){
   double halfDuration=quick?3.8:HalfCycle;
   int halfFrames=(int)Math.Round(halfDuration*fps);
   int frameCount=quick?2*halfFrames:FrameCount;
   for(int frame=firstFrame;frame<(lastFrame<0?frameCount:Math.Min(frameCount,lastFrame));frame+=step){
    double elapsed=(frame%halfFrames)/(double)fps;
    double p=quick?QuickPhase(elapsed):elapsed;
    bool first=frame<halfFrames;
    Color current=first?navy:red,next=first?red:navy;Pose a,b;PointF nearGrip,farGrip;float nearAngle,farAngle;double reach,page;
    Motion(p,out a,out b,out nearGrip,out farGrip,out nearAngle,out farAngle,out reach,out page);
    PointF handU,handV,nextU,nextV;HandAxes(a,nearAngle,out handU,out handV);HandAxes(b,nearAngle,out nextU,out nextV);double handJoin=Step(p,3.51,4.31);handU=Mix(handU,nextU,handJoin);handV=Mix(handV,nextV,handJoin);double fa=Rad(farAngle);PointF nearWrist=Add(nearGrip,-66*handU.X+30*handV.X,-66*handU.Y+30*handV.Y),farWrist=Add(farGrip,(float)(-55*Math.Cos(fa)-18*Math.Sin(fa)),(float)(-55*Math.Sin(fa)+18*Math.Cos(fa)));PointF nearShoulder=Turn(P(374,563),reach),farShoulder=Turn(P(596,558),reach),nearElbow=Elbow(nearShoulder,nearWrist,reach,true),farElbow=Elbow(farShoulder,farWrist,reach,false);
    using(var canvas=new Bitmap(1254,1254,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(canvas)){
     g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(original,new Rectangle(650,754,270,426),new Rectangle(645,831,337,349),GraphicsUnit.Pixel);
     Limb(g,farUpper,farShoulder,farElbow,P(365,565),P(352,684),.83f);
     
     var bodyState=g.Save();
     BodyTransform(g,reach);
     g.DrawImage(core,new Rectangle(0,0,1254,750),new Rectangle(0,0,1254,750),GraphicsUnit.Pixel);
     if(quick)LookAtBook(g,head,blinkOverlay,p,first);
     else Blink(g,blinkOverlay,p);
     g.Restore(bodyState);
     g.DrawImage(core,new Rectangle(0,750,1254,504),new Rectangle(0,750,1254,504),GraphicsUnit.Pixel);
     DrawForearm(g,forearm,farElbow,farWrist,.83f,false);
     Limb(g,nearUpper,nearShoulder,nearElbow,P(365,565),P(352,684),1);
     var forearmStart=Advance(nearWrist,nearElbow,5);
     Limb(g,forearm,forearmStart,Advance(nearElbow,nearWrist,7),P(352,684),P(460,651),1);
     var shoulders=g.Save();
     BodyTransform(g,reach);
     g.DrawImage(shoulderOverlay,new RectangleF(315,479,shoulderOverlay.Width,shoulderOverlay.Height));
     g.Restore(shoulders);
     double nearDepth=HandDepth(a,0)*(1-Step(p,1.98,2.40))+HandDepth(a,1)*Step(p,1.98,2.40);if(p>=3.51){double target=HandDepth(b,1)*(1-Step(p,4.42,4.80))+HandDepth(b,0)*Step(p,4.42,4.80);nearDepth=nearDepth*(1-handJoin)+target*handJoin;}
     double farDepth=(Depth(ClosingSupport(a,p))-19-63*ClosingGripWeight(p))*(1-Step(p,1.94,2.36))+HandDepth(b,2)*Step(p,1.94,2.36);
     var nearPart=new HandPart(nearHand,nearWrist,P(12,62),nearAngle,nearDepth){
      u=handU,v=handV,perspective=true};
     var farPart=new HandPart(farHand,farWrist,P(7,52),farAngle,farDepth){
      sleeve=forearm,elbow=farElbow,sleeveWidth=.83f};
     var faces=new List<Face>();
     MakeBook(faces,a,current,page);
     MakeBook(faces,b,next,-1);
     DrawBooks(g,faces,emblem,bookTextures,new[]{nearPart,farPart});
     using(var output=new Bitmap(side,side,PixelFormat.Format32bppArgb))using(var og=Graphics.FromImage(output)){og.InterpolationMode=InterpolationMode.HighQualityBicubic;og.DrawImage(canvas,new Rectangle(0,0,side,side));output.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",frame)),ImageFormat.Png);}
    }
   }
   }
  }
 }
}
