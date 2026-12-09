using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class EasedHeadMesh {
 static readonly float[][] X={new float[]{0,100,195,250,285,340,399},new float[]{0,100,210,260,296,340,399},new float[]{0,100,215,267,297,345,399},new float[]{0,100,218,265,300,345,399}};
 static readonly float[][][] Y={
 new float[][]{new float[]{0,0,0,0,0,0,0},new float[]{35,35,35,35,35,35,35},new float[]{175,175,160,160,160,170,170},new float[]{240,240,248,252,245,235,235},new float[]{300,300,307,305,303,292,292},new float[]{328,328,329,330,329,325,325},new float[]{348,348,347,348,345,342,342},new float[]{368,368,365,368,360,349,349},new float[]{373,373,373,373,373,373,373}},
 new float[][]{new float[]{0,0,0,0,0,0,0},new float[]{35,35,35,35,35,35,35},new float[]{175,175,155,155,150,155,155},new float[]{225,225,225,224,213,207,207},new float[]{280,280,274,267,263,260,260},new float[]{310,310,307,303,297,291,291},new float[]{334,334,325,319,315,309,309},new float[]{368,368,350,350,344,333,333},new float[]{373,373,373,373,373,373,373}},
 new float[][]{new float[]{0,0,0,0,0,0,0},new float[]{30,30,30,30,30,30,30},new float[]{175,175,145,140,140,145,145},new float[]{222,222,214,210,204,200,200},new float[]{275,275,262,253,244,242,242},new float[]{303,303,295,289,280,277,277},new float[]{325,325,312,306,299,297,297},new float[]{368,368,340,340,333,324,324},new float[]{373,373,373,373,373,373,373}},
 new float[][]{new float[]{0,0,0,0,0,0,0},new float[]{30,30,30,30,30,30,30},new float[]{175,175,145,145,145,150,150},new float[]{222,222,214,210,203,198,198},new float[]{278,278,262,255,245,243,243},new float[]{310,310,299,290,280,280,280},new float[]{330,330,315,308,304,298,298},new float[]{368,368,345,346,340,328,328},new float[]{373,373,373,373,373,373,373}}
 };
 static PointF Point(int pose,int row,int column){
  float x=X[pose][column];
  if(row<3){float[] capX={0,100,175,new float[]{240,230,226,226}[pose],300,350,399};x=capX[column];}
  return new PointF(x,Y[pose][row][column]);
 }
 static PointF Mix(PointF a,PointF b,double t){return new PointF((float)(a.X+(b.X-a.X)*t),(float)(a.Y+(b.Y-a.Y)*t));}
 static byte[] Read(Bitmap b){var d=b.LockBits(new Rectangle(0,0,400,374),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);var bytes=new byte[d.Stride*374];Marshal.Copy(d.Scan0,bytes,0,bytes.Length);b.UnlockBits(d);return bytes;}
 static double Sample(byte[] b,double x,double y,int channel){x=Math.Max(0,Math.Min(398.999,x));y=Math.Max(0,Math.Min(372.999,y));int ix=(int)x,iy=(int)y;double fx=x-ix,fy=y-iy;int p=(iy*400+ix)*3+channel;return b[p]*(1-fx)*(1-fy)+b[p+3]*fx*(1-fy)+b[p+1200]*(1-fx)*fy+b[p+1203]*fx*fy;}
 static void Triangle(byte[] output,byte[] a,byte[] b,PointF[] pa,PointF[] pb,double t){
  PointF p=Mix(pa[0],pb[0],t),q=Mix(pa[1],pb[1],t),r=Mix(pa[2],pb[2],t);
  double den=(q.Y-r.Y)*(p.X-r.X)+(r.X-q.X)*(p.Y-r.Y);if(Math.Abs(den)<.001)return;
  int minX=Math.Max(0,(int)Math.Floor(Math.Min(p.X,Math.Min(q.X,r.X)))),maxX=Math.Min(399,(int)Math.Ceiling(Math.Max(p.X,Math.Max(q.X,r.X))));
  int minY=Math.Max(0,(int)Math.Floor(Math.Min(p.Y,Math.Min(q.Y,r.Y)))),maxY=Math.Min(373,(int)Math.Ceiling(Math.Max(p.Y,Math.Max(q.Y,r.Y))));
  for(int y=minY;y<=maxY;y++)for(int x=minX;x<=maxX;x++){
   double u=((q.Y-r.Y)*(x-r.X)+(r.X-q.X)*(y-r.Y))/den,v=((r.Y-p.Y)*(x-r.X)+(p.X-r.X)*(y-r.Y))/den,w=1-u-v;if(u<-.001||v<-.001||w<-.001)continue;
   double ax=u*pa[0].X+v*pa[1].X+w*pa[2].X,ay=u*pa[0].Y+v*pa[1].Y+w*pa[2].Y;
   double bx=u*pb[0].X+v*pb[1].X+w*pb[2].X,by=u*pb[0].Y+v*pb[1].Y+w*pb[2].Y;
   for(int k=0;k<3;k++)output[(y*400+x)*3+k]=(byte)Math.Max(0,Math.Min(255,t<.5?Sample(a,ax,ay,k):Sample(b,bx,by,k)));
  }
 }
 public static void Generate(string directory,string outputDirectory){
  byte[][] images=new byte[4][];for(int i=0;i<4;i++)using(var image=new Bitmap(System.IO.Path.Combine(directory,string.Format("key_{0:000}.png",i+1))))images[i]=Read(image);
  for(int frame=0;frame<160;frame++){
   double progress=frame/159.0*3;int pose=Math.Min(2,(int)progress);double t=progress-pose;var bytes=new byte[400*374*3];for(int i=0;i<bytes.Length;i++)bytes[i]=255;
   for(int row=0;row<8;row++)for(int col=0;col<6;col++){
    Triangle(bytes,images[pose],images[pose+1],new[]{Point(pose,row,col),Point(pose,row,col+1),Point(pose,row+1,col)},new[]{Point(pose+1,row,col),Point(pose+1,row,col+1),Point(pose+1,row+1,col)},t);
    Triangle(bytes,images[pose],images[pose+1],new[]{Point(pose,row,col+1),Point(pose,row+1,col+1),Point(pose,row+1,col)},new[]{Point(pose+1,row,col+1),Point(pose+1,row+1,col+1),Point(pose+1,row+1,col)},t);
   }
   using(var bitmap=new Bitmap(400,374,PixelFormat.Format24bppRgb)){
    var data=bitmap.LockBits(new Rectangle(0,0,400,374),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);Marshal.Copy(bytes,0,data.Scan0,bytes.Length);bitmap.UnlockBits(data);
    bitmap.Save(System.IO.Path.Combine(outputDirectory,string.Format("dense_{0:000}.png",frame+1)),ImageFormat.Png);
   }
  }
 }
}
