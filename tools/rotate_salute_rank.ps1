param([string]$GifPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
$helper=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'replace_salute_badge.ps1') -Raw
$definition=$helper.Substring($helper.IndexOf('Add-Type -AssemblyName'),$helper.IndexOf('$gif =')-$helper.IndexOf('Add-Type -AssemblyName'))
Invoke-Expression $definition
$gif=[System.Drawing.Bitmap]::new($GifPath)
$bytes=[System.IO.File]::ReadAllBytes($GifPath)
$dimension=[System.Drawing.Imaging.FrameDimension]::new($gif.FrameDimensionsList[0])
$rank=[System.Drawing.Bitmap]::new(1024,1024)
$rg=[System.Drawing.Graphics]::FromImage($rank)
$path=[System.Drawing.Drawing2D.GraphicsPath]::new()
$path.AddPolygon([System.Drawing.PointF[]]@(
 [System.Drawing.PointF]::new(408,455),[System.Drawing.PointF]::new(460,440),
 [System.Drawing.PointF]::new(478,445),[System.Drawing.PointF]::new(484,461),
 [System.Drawing.PointF]::new(472,470),[System.Drawing.PointF]::new(416,480)
))
$rg.SetClip($path);$rg.DrawImageUnscaled($gif,0,0);$rg.Dispose()
$frames=[System.Collections.Generic.List[System.Drawing.Bitmap]]::new()
try {
 for($i=0;$i -lt $gif.GetFrameCount($dimension);$i++) {
  [void]$gif.SelectActiveFrame($dimension,$i)
  $lift=if($i -lt 8){0.0}elseif($i -lt 14){($i-8)/6.0}elseif($i -lt 30){1.0}elseif($i -lt 36){1.0-($i-30)/6.0}else{0.0}
  $angle=6.0*$lift*$lift*(3.0-2.0*$lift)
  if($angle -eq 0) {
   $patch=[System.Drawing.Bitmap]::new(100,70)
   $g=[System.Drawing.Graphics]::FromImage($patch)
   $g.DrawImage($gif,[System.Drawing.Rectangle]::new(0,0,100,70),395,430,100,70,[System.Drawing.GraphicsUnit]::Pixel)
  } else {
   $canvas=[System.Drawing.Bitmap]::new(1024,1024)
   $cg=[System.Drawing.Graphics]::FromImage($canvas)
   $cg.DrawImageUnscaled($gif,0,0)
   $cg.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
   $cg.FillRectangle([System.Drawing.Brushes]::White,420,437,45,10)
   $texture=[System.Drawing.Bitmap]::new(1024,1024)
   for($repairX=406;$repairX -lt 486;$repairX++) {
    $sampleX=[Math]::Max(425,[Math]::Min(477,$repairX))
    for($repairY=439;$repairY -lt 482;$repairY++) {
     $sampleY=481+[int](($repairY-439)/6)
     $texture.SetPixel($repairX,$repairY,$gif.GetPixel($sampleX,$sampleY))
    }
   }
   $brush=[System.Drawing.TextureBrush]::new($texture)
   $cg.FillPath($brush,$path);$brush.Dispose();$texture.Dispose()
   $cg.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   $cg.TranslateTransform(477,455);$cg.RotateTransform([single]$angle);$cg.TranslateTransform(-477,-455)
   $cg.DrawImageUnscaled($rank,0,0);$cg.Dispose()
   $patch=$canvas.Clone([System.Drawing.Rectangle]::new(395,430,100,70),[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
   $canvas.Dispose();$g=$null
  }
  if($g){$g.Dispose()}
  $frames.Add([BadgePatch]::Apply($gif,$patch,$bytes,395,430));$patch.Dispose()
 }
 foreach($id in @(0x5100,0x5101)){$frames[0].SetPropertyItem($gif.GetPropertyItem($id))}
 $codec=[System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|Where-Object MimeType -eq 'image/gif'|Select-Object -First 1
 $ep=[System.Drawing.Imaging.EncoderParameters]::new(1);$flag=[System.Drawing.Imaging.Encoder]::SaveFlag
 $ep.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::MultiFrame)
 $frames[0].Save($OutputPath,$codec,$ep)
 for($i=1;$i -lt $frames.Count;$i++){
  $ep.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::FrameDimensionTime)
  $frames[0].SaveAdd($frames[$i],$ep)
 }
 $ep.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::Flush)
 $frames[0].SaveAdd($ep);$ep.Dispose()
} finally {
 $rank.Dispose();$path.Dispose();$gif.Dispose();foreach($frame in $frames){$frame.Dispose()}
}
