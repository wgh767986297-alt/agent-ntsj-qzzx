using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class PreparePetGifs {
 public static void Convert(string path,string directory,bool cleanSaluteGaps){
  Directory.CreateDirectory(directory);
  using(var gif=new Bitmap(path)){
   int w=gif.Width,h=gif.Height,n=gif.GetFrameCount(FrameDimension.Time);
   for(int i=0;i<n;i++){
    gif.SelectActiveFrame(FrameDimension.Time,i);
    using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
     using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(gif,0,0);
     var data=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);var bytes=new byte[data.Stride*h];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
     var seen=new bool[w*h];var queue=new int[w*h];int head=0,tail=0;queue[tail++]=0;seen[0]=true;
     while(head<tail){int p=queue[head++],x=p%w,y=p/w,o=y*data.Stride+4*x;if(bytes[o]<245||bytes[o+1]<245||bytes[o+2]<245)continue;bytes[o+3]=0;
      if(x>0&&!seen[p-1]){seen[p-1]=true;queue[tail++]=p-1;}if(x<w-1&&!seen[p+1]){seen[p+1]=true;queue[tail++]=p+1;}if(y>0&&!seen[p-w]){seen[p-w]=true;queue[tail++]=p-w;}if(y<h-1&&!seen[p+w]){seen[p+w]=true;queue[tail++]=p+w;}
     }
     if(cleanSaluteGaps){
      Array.Clear(seen,0,seen.Length);
      for(int seed=0;seed<w*h;seed++){
       int so=seed/w*data.Stride+4*(seed%w);if(seen[seed]||bytes[so+3]==0||bytes[so]<245||bytes[so+1]<245||bytes[so+2]<245)continue;
       head=0;tail=0;queue[tail++]=seed;seen[seed]=true;int left=w,right=0,top=h,bottom=0;
       while(head<tail){int p=queue[head++],x=p%w,y=p/w;left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
        foreach(int next in new[]{x>0?p-1:-1,x<w-1?p+1:-1,y>0?p-w:-1,y<h-1?p+w:-1})if(next>=0&&!seen[next]){seen[next]=true;int no=next/w*data.Stride+4*(next%w);if(bytes[no+3]>0&&bytes[no]>=245&&bytes[no+1]>=245&&bytes[no+2]>=245)queue[tail++]=next;}
       }
       if(tail>80&&right-left>18&&left>330&&right<490&&top>375&&bottom<510)for(int k=0;k<tail;k++){int p=queue[k];bytes[p/w*data.Stride+4*(p%w)+3]=0;}
      }
     }
     if(cleanSaluteGaps)for(int pass=0;pass<2;pass++){
      var alpha=(byte[])bytes.Clone();
      for(int y=376;y<510;y++)for(int x=331;x<490;x++){
       int o=y*data.Stride+4*x,lo=Math.Min(bytes[o],Math.Min(bytes[o+1],bytes[o+2])),hi=Math.Max(bytes[o],Math.Max(bytes[o+1],bytes[o+2]));
       if(bytes[o+3]>0&&lo>160&&hi-lo<45&&(alpha[o-4+3]==0||alpha[o+4+3]==0||alpha[o-data.Stride+3]==0||alpha[o+data.Stride+3]==0))bytes[o+3]=0;
      }
     }
     Marshal.Copy(bytes,0,data.Scan0,bytes.Length);b.UnlockBits(data);b.Save(Path.Combine(directory,String.Format("frame_{0:0000}.png",i)),ImageFormat.Png);
    }
   }
   var raw=File.ReadAllBytes(path);var colors=new Color[256];for(int i=0;i<256;i++)colors[i]=Color.FromArgb(raw[13+3*i],raw[14+3*i],raw[15+3*i]);int remove=0,best=int.MaxValue;
   for(int i=0;i<256;i++)if(colors[i].R+colors[i].G+colors[i].B<690)for(int j=0;j<256;j++)if(i!=j){int r=colors[i].R-colors[j].R,g=colors[i].G-colors[j].G,b=colors[i].B-colors[j].B,d=r*r+g*g+b*b;if(d<best){best=d;remove=i;}}
   colors[remove]=colors[255];colors[255]=Color.Transparent;using(var palette=new Bitmap(16,16,PixelFormat.Format32bppArgb)){for(int i=0;i<256;i++)palette.SetPixel(i%16,i/16,colors[i]);palette.Save(Path.Combine(directory,"palette.png"));}
   File.WriteAllText(Path.Combine(directory,"metadata.txt"),n+"\n"+BitConverter.ToInt32(gif.GetPropertyItem(0x5100).Value,0));
  }
 }
}
