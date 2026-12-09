param([string]$GifPath, [string]$BadgePath, [string]$OutputPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public static class BadgePatch {
 public static Bitmap Apply(Bitmap original, Bitmap patch, byte[] gifBytes, int left, int top) {
  var result=new Bitmap(original.Width,original.Height,PixelFormat.Format8bppIndexed);
  var palette=result.Palette;
  for(int i=0;i<256;i++) palette.Entries[i]=Color.FromArgb(255,gifBytes[13+i*3],gifBytes[14+i*3],gifBytes[15+i*3]);
  result.Palette=palette;
  var colors=result.Palette.Entries;
  var data=result.LockBits(new Rectangle(0,0,result.Width,result.Height),ImageLockMode.ReadWrite,PixelFormat.Format8bppIndexed);
  var bytes=new byte[data.Stride*result.Height];
  var indices=new System.Collections.Generic.Dictionary<int,byte>();
  for(int i=0;i<colors.Length;i++) indices[colors[i].ToArgb()]=(byte)i;
  for(int y=0;y<original.Height;y++)for(int x=0;x<original.Width;x++)
   bytes[y*data.Stride+x]=indices[original.GetPixel(x,y).ToArgb()];
  for(int y=0;y<patch.Height;y++) for(int x=0;x<patch.Width;x++) {
   var color=patch.GetPixel(x,y); int best=0, distance=int.MaxValue;
   for(int i=0;i<colors.Length;i++) {
    int r=color.R-colors[i].R,g=color.G-colors[i].G,b=color.B-colors[i].B;
    int d=r*r+g*g+b*b;if(d<distance){distance=d;best=i;}
   }
   bytes[(y+top)*data.Stride+x+left]=(byte)best;
  }
  Marshal.Copy(bytes,0,data.Scan0,bytes.Length);result.UnlockBits(data);return result;
 }
}
'@
$gif = [System.Drawing.Bitmap]::new($GifPath)
$gifBytes = [System.IO.File]::ReadAllBytes($GifPath)
$badge = [System.Drawing.Bitmap]::new($BadgePath)
$minX=$badge.Width; $minY=$badge.Height; $maxX=0; $maxY=0
for($y=0;$y -lt $badge.Height;$y++) { for($x=0;$x -lt $badge.Width;$x++) {
    if($badge.GetPixel($x,$y).A -gt 128) {
        $minX=[Math]::Min($minX,$x); $maxX=[Math]::Max($maxX,$x)
        $minY=[Math]::Min($minY,$y); $maxY=[Math]::Max($maxY,$y)
    }
} }
$dimension=[System.Drawing.Imaging.FrameDimension]::new($gif.FrameDimensionsList[0])
$frames=[System.Collections.Generic.List[System.Drawing.Bitmap]]::new()
try {
 for($i=0;$i -lt $gif.GetFrameCount($dimension);$i++) {
    [void]$gif.SelectActiveFrame($dimension,$i)
    $patch=[System.Drawing.Bitmap]::new(24,23)
    $g=[System.Drawing.Graphics]::FromImage($patch)
    for($row=0;$row -lt 23;$row++) {
        $brush=[System.Drawing.SolidBrush]::new($gif.GetPixel(587,478+$row))
        $g.FillRectangle($brush,0,$row,24,1);$brush.Dispose()
    }
    $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($badge,[System.Drawing.Rectangle]::new(1,0,21,22),$minX,$minY,($maxX-$minX+1),($maxY-$minY+1),[System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()
    $frames.Add([BadgePatch]::Apply($gif,$patch,$gifBytes,562,478));$patch.Dispose()
 }
 foreach($id in @(0x5100,0x5101)) {$frames[0].SetPropertyItem($gif.GetPropertyItem($id))}
 $codec=[System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/gif' | Select-Object -First 1
 $parameters=[System.Drawing.Imaging.EncoderParameters]::new(1)
 $flag=[System.Drawing.Imaging.Encoder]::SaveFlag
 $parameters.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::MultiFrame)
 $frames[0].Save($OutputPath,$codec,$parameters)
 for($i=1;$i -lt $frames.Count;$i++) {
    $parameters.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::FrameDimensionTime)
    $frames[0].SaveAdd($frames[$i],$parameters)
 }
 $parameters.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::Flush)
 $frames[0].SaveAdd($parameters);$parameters.Dispose()
} finally {
 $badge.Dispose();$gif.Dispose();foreach($frame in $frames){$frame.Dispose()}
}
