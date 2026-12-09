using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class BookPoseMorph {
 struct Tri { public int a,b,c; public Tri(int x,int y,int z){a=x;b=y;c=z;} }
 static PointF P(float x,float y){return new PointF(x,y);}
 static PointF[] Points(int pose){
  // Book corners, wrist and finger contacts, and the next volume on the stack.
  float[][] moving={
   new float[]{144,174,246,159,237,208,138,224, 131,204,145,188,94,210,174,224,190,218,177,212, 201,230,301,230,299,255,199,255},
   new float[]{174,180,225,176,200,225,146,241, 141,207,159,199,100,211,166,237,180,232,179,216, 201,230,301,230,299,255,199,255},
   new float[]{140,192,207,190,193,241,129,249, 116,237,130,236,94,219,190,238,195,225,192,211, 201,230,301,230,299,255,199,255},
   new float[]{185,239,304,230,296,256,180,263, 155,244,175,249,122,223,207,200,224,203,184,188, 193,211,303,212,299,239,187,239},
   new float[]{174,180,268,168,255,206,169,215, 146,209,168,213,105,210,175,228,185,220,178,211, 201,230,301,230,299,255,199,255},
   new float[]{151,180,241,153,230,198,143,221, 137,202,153,188,99,210,173,224,187,216,178,210, 201,230,301,230,299,255,199,255},
   new float[]{149,177,246,156,238,203,140,221, 136,201,152,186,99,210,174,224,190,217,178,210, 201,230,301,230,299,255,199,255},
   new float[]{174,180,225,176,200,225,146,241, 141,207,159,199,100,211,166,237,180,232,179,216, 201,230,301,230,299,255,199,255},
   new float[]{140,192,207,190,193,241,129,249, 116,237,130,236,94,219,190,238,195,225,192,211, 201,230,301,230,299,255,199,255},
   new float[]{185,239,304,230,296,256,180,263, 155,244,175,249,122,223,207,200,224,203,184,188, 193,211,303,212,299,239,187,239},
   new float[]{174,180,248,158,239,202,162,218, 146,207,166,193,104,210,185,225,199,216,188,207, 201,230,301,230,299,255,199,255},
   new float[]{157,179,241,158,229,203,145,223, 140,204,154,189,100,210,176,226,190,220,178,211, 201,230,301,230,299,255,199,255}
  };
  var points=new List<PointF>();
  foreach(var p in new[]{P(0,0),P(361,0),P(361,361),P(0,361),P(40,130),P(140,130),P(225,130),P(330,130),P(60,190),P(330,190),P(60,260),P(330,260),P(80,300),P(140,300),P(190,300),P(250,300),P(320,300),P(88,153),P(133,150),P(181,157),P(90,250),P(169,255)})points.Add(p);
  var m=moving[pose%12];for(int i=0;i<m.Length;i+=2)points.Add(P(m[i],m[i+1]));return points.ToArray();
 }
 static float Cross(PointF a,PointF b,PointF c){return (b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);}
 static bool Circle(PointF p,PointF a,PointF b,PointF c){
  double ax=a.X-p.X,ay=a.Y-p.Y,bx=b.X-p.X,by=b.Y-p.Y,cx=c.X-p.X,cy=c.Y-p.Y;
  double d=(ax*ax+ay*ay)*(bx*cy-by*cx)-(bx*bx+by*by)*(ax*cy-ay*cx)+(cx*cx+cy*cy)*(ax*by-ay*bx);
  return Cross(a,b,c)>0?d>0:d<0;
 }
 static List<Tri> Mesh(PointF[] input){
  var ps=new List<PointF>(input);int n=ps.Count;ps.Add(P(-1000,-1000));ps.Add(P(2000,-1000));ps.Add(P(500,2000));var ts=new List<Tri>{new Tri(n,n+1,n+2)};
  for(int i=0;i<n;i++){
   var edges=new Dictionary<long,int>();var bad=new List<Tri>();
   foreach(var t in ts)if(Circle(ps[i],ps[t.a],ps[t.b],ps[t.c])){bad.Add(t);foreach(var e in new[]{new[]{t.a,t.b},new[]{t.b,t.c},new[]{t.c,t.a}}){long k=((long)Math.Min(e[0],e[1])<<32)|(uint)Math.Max(e[0],e[1]);if(!edges.ContainsKey(k))edges[k]=0;edges[k]++;}}
   foreach(var t in bad)ts.Remove(t);foreach(var e in edges)if(e.Value==1)ts.Add(new Tri((int)(e.Key>>32),(int)(e.Key&0xffffffff),i));
  }
  ts.RemoveAll(t=>t.a>=n||t.b>=n||t.c>=n);return ts;
 }
 static byte[] Pixels(Bitmap b){var r=new Rectangle(0,0,362,362);var d=b.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);var p=new byte[d.Stride*362];System.Runtime.InteropServices.Marshal.Copy(d.Scan0,p,0,p.Length);b.UnlockBits(d);return p;}
 static double Sample(byte[] data,float x,float y,int ch){x=Math.Max(0,Math.Min(360.999f,x));y=Math.Max(0,Math.Min(360.999f,y));int ix=(int)x,iy=(int)y;float dx=x-ix,dy=y-iy;int stride=1088,i=iy*stride+ix*3+ch;return data[i]*(1-dx)*(1-dy)+data[i+3]*dx*(1-dy)+data[i+stride]*(1-dx)*dy+data[i+stride+3]*dx*dy;}
 public static void Build(string directory){
  var data=new byte[13][];for(int i=0;i<13;i++)using(var b=new Bitmap(Path.Combine(directory,String.Format("key_{0:000}.png",i+1))))data[i]=Pixels(b);
  for(int segment=0;segment<12;segment++){
   var a=Points(segment);var b=Points(segment+1);var mid=new PointF[a.Length];for(int i=0;i<a.Length;i++)mid[i]=P((a[i].X+b[i].X)/2,(a[i].Y+b[i].Y)/2);var triangles=Mesh(mid);
   for(int frame=0;frame<50;frame++){
    double t=frame/50.0;var p=new PointF[a.Length];for(int i=0;i<a.Length;i++)p[i]=P((float)(a[i].X*(1-t)+b[i].X*t),(float)(a[i].Y*(1-t)+b[i].Y*t));var bytes=new byte[1088*362];for(int i=0;i<bytes.Length;i++)bytes[i]=255;
    foreach(var tr in triangles){var v0=p[tr.a];var v1=p[tr.b];var v2=p[tr.c];float den=Cross(v0,v1,v2);if(Math.Abs(den)<.01)continue;
     int l=Math.Max(0,(int)Math.Floor(Math.Min(v0.X,Math.Min(v1.X,v2.X)))),r=Math.Min(361,(int)Math.Ceiling(Math.Max(v0.X,Math.Max(v1.X,v2.X))));int top=Math.Max(0,(int)Math.Floor(Math.Min(v0.Y,Math.Min(v1.Y,v2.Y)))),bot=Math.Min(361,(int)Math.Ceiling(Math.Max(v0.Y,Math.Max(v1.Y,v2.Y))));
     for(int y=top;y<=bot;y++)for(int x=l;x<=r;x++){var q=P(x,y);float u=Cross(q,v1,v2)/den,v=Cross(v0,q,v2)/den,w=1-u-v;if(u<-.001||v<-.001||w<-.001)continue;
      float ax=a[tr.a].X*u+a[tr.b].X*v+a[tr.c].X*w,ay=a[tr.a].Y*u+a[tr.b].Y*v+a[tr.c].Y*w,bx=b[tr.a].X*u+b[tr.b].X*v+b[tr.c].X*w,by=b[tr.a].Y*u+b[tr.b].Y*v+b[tr.c].Y*w;
      for(int ch=0;ch<3;ch++)bytes[y*1088+x*3+ch]=(byte)Math.Max(0,Math.Min(255,Sample(data[segment],ax,ay,ch)*(1-t)+Sample(data[segment+1],bx,by,ch)*t));
     }
    }
    using(var output=new Bitmap(362,362,PixelFormat.Format24bppRgb)){var d=output.LockBits(new Rectangle(0,0,362,362),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);System.Runtime.InteropServices.Marshal.Copy(bytes,0,d.Scan0,bytes.Length);output.UnlockBits(d);output.Save(Path.Combine(directory,String.Format("dense_{0:0000}.png",1+segment*50+frame)));}
   }
  }
  File.Copy(Path.Combine(directory,"key_001.png"),Path.Combine(directory,"dense_0600.png"),true);
 }
}
