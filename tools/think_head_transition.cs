using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class ThinkHeadTransition {
 public static Bitmap Render(Bitmap down,Bitmap up,double t) {
  int width=down.Width;var output=new Bitmap(width,500,PixelFormat.Format24bppRgb);
  double[] dy={0,45,305,407,491,500},uy={0,35,270,350,470,500};
  int stride=((width*3+3)/4)*4;
  var bytes=new byte[stride*500];
  int[] dl=new int[500],dr=new int[500],ul=new int[500],ur=new int[500];
  for(int row=0;row<500;row++) {
   dl[row]=ul[row]=width;dr[row]=ur[row]=-1;
   for(int col=250;col<950;col++){
    if(down.GetPixel(col,row).A>128){dl[row]=Math.Min(dl[row],col);dr[row]=col;}
    if(up.GetPixel(col,row).A>128){ul[row]=Math.Min(ul[row],col);ur[row]=col;}
   }
  }
  for(int y=0;y<500;y++) {
   int segment=0;while(segment<4&&y>dy[segment+1]*(1-t)+uy[segment+1]*t)segment++;
   double top=dy[segment]*(1-t)+uy[segment]*t;
   double bottom=dy[segment+1]*(1-t)+uy[segment+1]*t;
   double v=(y-top)/(bottom-top);
   int sy1=Math.Max(0,Math.Min(499,(int)(dy[segment]+v*(dy[segment+1]-dy[segment]))));
   int sy2=Math.Max(0,Math.Min(499,(int)(uy[segment]+v*(uy[segment+1]-uy[segment]))));
   for(int x=0;x<width;x++) {
    double left=dl[sy1]*(1-t)+ul[sy2]*t,right=dr[sy1]*(1-t)+ur[sy2]*t;
    double position=(x-left)/Math.Max(1,right-left);
    int ax=Math.Max(0,Math.Min(width-1,(int)(dl[sy1]+position*(dr[sy1]-dl[sy1]))));
    int bx=Math.Max(0,Math.Min(width-1,(int)(ul[sy2]+position*(ur[sy2]-ul[sy2]))));
    Color a=down.GetPixel(ax,sy1),b=up.GetPixel(bx,sy2);
    if(x<left||x>right||dr[sy1]<0||ur[sy2]<0){a=Color.White;b=Color.White;}
    if(t<0.5)b=a;else a=b;
    int offset=y*stride+x*3;
    bytes[offset]=(byte)((a.B*a.A/255.0+255-a.A)*(1-t)+(b.B*b.A/255.0+255-b.A)*t);
    bytes[offset+1]=(byte)((a.G*a.A/255.0+255-a.A)*(1-t)+(b.G*b.A/255.0+255-b.A)*t);
    bytes[offset+2]=(byte)((a.R*a.A/255.0+255-a.A)*(1-t)+(b.R*b.A/255.0+255-b.A)*t);
   }
  }
  var data=output.LockBits(new Rectangle(0,0,width,500),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);
  Marshal.Copy(bytes,0,data.Scan0,bytes.Length);output.UnlockBits(data);return output;
 }
}
