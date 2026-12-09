using System;
using System.Drawing;
using System.Drawing.Imaging;
public static class CheckUniformGifs {
 public static void Check(string original,string edited){
  using(var a=new Bitmap(original))using(var b=new Bitmap(edited)){
   int na=a.GetFrameCount(FrameDimension.Time),nb=b.GetFrameCount(FrameDimension.Time);if(na!=nb||a.Width!=b.Width||a.Height!=b.Height)throw new Exception("Frame or canvas mismatch");
   var da=a.GetPropertyItem(0x5100).Value;var db=b.GetPropertyItem(0x5100).Value;for(int i=0;i<da.Length;i++)if(da[i]!=db[i])throw new Exception("Timing mismatch");
   long total=0,delta=0;int max=0,large=0;
   foreach(int frame in new[]{0,na/4,na/2,na-1}){
    a.SelectActiveFrame(FrameDimension.Time,frame);b.SelectActiveFrame(FrameDimension.Time,frame);
    for(int y=0;y<1024;y+=3)for(int x=0;x<1024;x+=3){
     if(x>=385&&x<635&&y>=425&&y<490||x>=530&&x<630&&y>=455&&y<535)continue;
     var c=a.GetPixel(x,y);var d=b.GetPixel(x,y);int diff=Math.Max(Math.Abs(c.R-d.R),Math.Max(Math.Abs(c.G-d.G),Math.Abs(c.B-d.B)));max=Math.Max(max,diff);delta+=diff;total++;if(diff>20)large++;
    }
   }
   Console.WriteLine(System.IO.Path.GetFileName(edited)+" frames="+nb+" timing=identical outside_mean_delta="+(delta/(double)total).ToString("F4")+" outside_max_delta="+max+" outside_changes_over20="+large);
  }
 }
}
