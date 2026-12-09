param([string]$DownPath,[string]$UpPath,[string]$MidPath,[string]$QuarterPath,[string]$ThreeQuarterPath,[string]$SmilePath,[string]$Page1Path,[string]$Page2Path,[string]$Page3Path,[string]$Page4Path,[string]$Page5Path,[string]$Page6Path,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$helper=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'build_first_state_gif.ps1') -Raw
$start=$helper.IndexOf("Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition")
$definitions=$helper.Substring($start,$helper.IndexOf('$sourceFile =')-$start)
$definitions=$definitions.Replace('colors[254] =',@'
colors[248] = Color.FromArgb(255, 255, 226, 55);
        colors[249] = Color.FromArgb(255, 200, 140, 16);
        colors[250] = Color.FromArgb(255, 255, 247, 215);
        colors[251] = Color.FromArgb(255, 255, 235, 123);
        colors[252] = Color.FromArgb(255, 255, 252, 240);
        colors[253] = Color.FromArgb(255, 42, 122, 233);
        colors[254] =
'@)
Invoke-Expression $definitions
$down=[System.Drawing.Bitmap]::new($DownPath)
$up=[System.Drawing.Bitmap]::new($UpPath)
$mid=[System.Drawing.Bitmap]::new($MidPath)
$quarter=[System.Drawing.Bitmap]::new($QuarterPath)
$threeQuarter=[System.Drawing.Bitmap]::new($ThreeQuarterPath)
$smile=[System.Drawing.Bitmap]::new($SmilePath)
$pages=@($Page1Path,$Page2Path,$Page3Path,$Page4Path,$Page5Path,$Page6Path) | ForEach-Object { [System.Drawing.Bitmap]::new($_) }
$frames=[System.Collections.Generic.List[System.Drawing.Bitmap]]::new()
function Draw-InsightBulb {
 param([System.Drawing.Graphics]$Graphics,[double]$Progress,[int]$Index)
 if($Progress -le 0){return}
 $state=$Graphics.Save()
 $Graphics.TranslateTransform(925,280)
 $size=[single](.92+.08*$Progress);$Graphics.ScaleTransform($size,$size)
 $pulse=.92+.08*[Math]::Sin($Index*.22)
 for($radius=88;$radius -ge 42;$radius-=8){
  $glow=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb([int](8*$Progress*$pulse),255,203,30))
  $Graphics.FillEllipse($glow,-$radius,-$radius,2*$radius,2*$radius);$glow.Dispose()
 }
 $alpha=[int](255*$Progress)
 $fill=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb($alpha,255,226,55))
 $edge=[System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb($alpha,200,140,16),4)
 $Graphics.FillEllipse($fill,-29,-39,58,68);$Graphics.DrawEllipse($edge,-29,-39,58,68)
 $Graphics.FillRectangle($fill,-13,14,26,21)
 $Graphics.DrawLine($edge,-13,23,-13,35);$Graphics.DrawLine($edge,13,23,13,35)
 $Graphics.DrawLine($edge,-12,35,12,35);$Graphics.DrawLine($edge,-10,42,10,42)
 $Graphics.DrawLine($edge,-8,48,8,48)
 $Graphics.DrawLine($edge,-10,-3,0,8);$Graphics.DrawLine($edge,10,-3,0,8);$Graphics.DrawLine($edge,0,8,0,25)
 for($ray=0;$ray -lt 7;$ray++){
  $angle=([Math]::PI*2)*$ray/7-.3
  if([Math]::Sin($angle) -gt .8){continue}
  $Graphics.DrawLine($edge,[single](49*[Math]::Cos($angle)),[single](49*[Math]::Sin($angle)-7),[single](61*[Math]::Cos($angle)),[single](61*[Math]::Sin($angle)-7))
 }
 $fill.Dispose();$edge.Dispose();$Graphics.Restore($state)
}
try {
 for($i=0;$i -lt 112;$i++) {
  $head=if($i -lt 32){0.0}elseif($i -lt 52){($i-32)/20.0}elseif($i -lt 96){1.0}else{1.0-($i-96)/16.0}
  $head=$head*$head*(3-2*$head)
  if($i -ge 110){$head=0.0}
  $smileAmount=[Math]::Max(0,[Math]::Min(1,($i-64)/14.0))
  if($i -ge 84){$smileAmount=[Math]::Max(0,1.0-($i-84)/12.0)}
  $smileAmount=$smileAmount*$smileAmount*(3-2*$smileAmount)
  $canvas=[System.Drawing.Bitmap]::new($down.Width,$down.Height)
  $g=[System.Drawing.Graphics]::FromImage($canvas)
  $g.Clear([System.Drawing.Color]::White)
  $g.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.DrawImageUnscaled($down,0,0)
  if($head -gt 0) {
   $headImage=if($head -lt .13){$down}elseif($head -lt .36){$quarter}elseif($head -lt .63){$mid}elseif($head -lt .87){$threeQuarter}else{$up}
   $headRegion=[System.Drawing.Region]::new([System.Drawing.Rectangle]::new(0,0,$down.Width,480))
   $headRegion.Union([System.Drawing.Rectangle]::new(580,480,110,20))
   $g.SetClip($headRegion,[System.Drawing.Drawing2D.CombineMode]::Replace)
   $g.FillRectangle([System.Drawing.Brushes]::White,0,0,$down.Width,500)
   $g.DrawImageUnscaled($headImage,0,0);$g.ResetClip();$headRegion.Dispose()
  }
  if($smileAmount -gt 0 -and $head -gt .87){
   $attributes=[System.Drawing.Imaging.ImageAttributes]::new();$matrix=[System.Drawing.Imaging.ColorMatrix]::new()
   $matrix.Matrix33=[single]$smileAmount;$attributes.SetColorMatrix($matrix)
   $g.SetClip([System.Drawing.Rectangle]::new(642,393,85,52))
   $g.DrawImage($smile,[System.Drawing.Rectangle]::new(0,0,$smile.Width,$smile.Height),0,0,$smile.Width,$smile.Height,[System.Drawing.GraphicsUnit]::Pixel,$attributes)
   $g.ResetClip();$attributes.Dispose()
  }
  if($i -ge 14 -and $i -lt 26) {
   $pageIndex=[Math]::Min(5,[int][Math]::Floor(($i-14)/2.0))
   $region=[System.Drawing.Region]::new([System.Drawing.Rectangle]::new(385,535,515,245))
   $region.Exclude([System.Drawing.Rectangle]::new(685,525,55,45))
   $g.SetClip($region,[System.Drawing.Drawing2D.CombineMode]::Replace)
   $g.FillRectangle([System.Drawing.Brushes]::White,385,535,515,245)
   $g.DrawImageUnscaled($pages[$pageIndex],0,0);$g.ResetClip();$region.Dispose()
  }
  if($head -gt .87 -and $smileAmount -lt 1 -and $i -lt 78){
   $font=[System.Drawing.Font]::new('Segoe UI',70,[System.Drawing.FontStyle]::Bold)
   $brush=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb([int](255*(1-$smileAmount)),45,119,228))
   $g.DrawString('?',$font,$brush,875,220);$font.Dispose();$brush.Dispose()
  }
  $lamp=if($i -lt 78){$smileAmount}elseif($i -lt 92){1.0}else{[Math]::Max(0,1.0-($i-92)/8.0)}
  Draw-InsightBulb -Graphics $g -Progress $lamp -Index $i
  $g.Dispose()
  $frame=[System.Drawing.Bitmap]::new(1024,1024,[System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $fg=[System.Drawing.Graphics]::FromImage($frame);$fg.Clear([System.Drawing.Color]::White)
  $fg.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $fg.DrawImage($canvas,47,66,930,930);$fg.Dispose();$canvas.Dispose()
  $frames.Add([CleanGifQuantizer]::ToIndexed($frame));$frame.Dispose()
 }
 $delays=[byte[]]::new(112*4);for($i=0;$i -lt 112;$i++){[BitConverter]::GetBytes([int]8).CopyTo($delays,$i*4)}
 $frames[0].SetPropertyItem((New-PropertyItem -Id 0x5100 -Type 4 -Value $delays))
 $frames[0].SetPropertyItem((New-PropertyItem -Id 0x5101 -Type 3 -Value ([BitConverter]::GetBytes([int16]0))))
 $codec=[System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|Where-Object MimeType -eq 'image/gif'|Select-Object -First 1
 $ep=[System.Drawing.Imaging.EncoderParameters]::new(1);$flag=[System.Drawing.Imaging.Encoder]::SaveFlag
 $ep.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::MultiFrame)
 $frames[0].Save($OutputPath,$codec,$ep)
 for($i=1;$i -lt 112;$i++){$ep.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::FrameDimensionTime);$frames[0].SaveAdd($frames[$i],$ep)}
 $ep.Param[0]=[System.Drawing.Imaging.EncoderParameter]::new($flag,[long][System.Drawing.Imaging.EncoderValue]::Flush)
 $frames[0].SaveAdd($ep);$ep.Dispose()
} finally {$down.Dispose();$up.Dispose();$mid.Dispose();$quarter.Dispose();$threeQuarter.Dispose();$smile.Dispose();foreach($page in $pages){$page.Dispose()};foreach($frame in $frames){$frame.Dispose()}}
