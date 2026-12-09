param([string]$SourcePath,[string]$FirstPosePath,[string]$SecondPosePath,[string]$Directory)
Add-Type -AssemblyName System.Drawing
[System.IO.Directory]::CreateDirectory($Directory)|Out-Null
$gif=[System.Drawing.Bitmap]::new($SourcePath)
$dimension=[System.Drawing.Imaging.FrameDimension]::new($gif.FrameDimensionsList[0])
foreach($key in @(1,4)){
 [void]$gif.SelectActiveFrame($dimension, $(if($key -eq 1){32}else{52}))
 $frame=[System.Drawing.Bitmap]::new(400,374,[System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
 $g=[System.Drawing.Graphics]::FromImage($frame)
 $g.DrawImage($gif,[System.Drawing.Rectangle]::new(0,0,400,374),300,66,400,374,[System.Drawing.GraphicsUnit]::Pixel)
 $frame.Save((Join-Path $Directory ('key_{0:D3}.png' -f $key)),[System.Drawing.Imaging.ImageFormat]::Png)
 $g.Dispose();$frame.Dispose()
}
$gif.Dispose()
$key=2
foreach($posePath in @($FirstPosePath,$SecondPosePath)){
 $pose=[System.Drawing.Image]::FromFile($posePath)
 $canvas=[System.Drawing.Bitmap]::new(1024,1024)
 $g=[System.Drawing.Graphics]::FromImage($canvas);$g.Clear([System.Drawing.Color]::White)
 $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
 $g.DrawImage($pose,47,66,930,930);$g.Dispose();$pose.Dispose()
 $crop=$canvas.Clone([System.Drawing.Rectangle]::new(300,66,400,374),[System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
 $crop.Save((Join-Path $Directory ('key_{0:D3}.png' -f $key)),[System.Drawing.Imaging.ImageFormat]::Png)
 $crop.Dispose();$canvas.Dispose();$key++
}
