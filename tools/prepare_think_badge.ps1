param([string]$SourcePath,[string]$BadgePath,[string]$OutputPath)
Add-Type -AssemblyName System.Drawing
$source=[System.Drawing.Bitmap]::new($SourcePath)
$badge=[System.Drawing.Bitmap]::new($BadgePath)
$bounds=[System.Drawing.Rectangle]::new(195,175,900,870)
$g=[System.Drawing.Graphics]::FromImage($source)
$g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.DrawImage($badge,[System.Drawing.Rectangle]::new(690,528,38,42),$bounds,[System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose();$source.Save($OutputPath,[System.Drawing.Imaging.ImageFormat]::Png)
$source.Dispose();$badge.Dispose()
