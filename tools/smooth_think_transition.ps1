param([string]$FfmpegPath,[string]$SourcePath,[string]$WorkingDirectory,[string]$KeyframeDirectory,[switch]$NaturalMotion,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
[System.IO.Directory]::CreateDirectory($WorkingDirectory)|Out-Null
$prefix=Join-Path $WorkingDirectory 'motion_%03d.png'
if($NaturalMotion){$prefix=Join-Path $WorkingDirectory 'dense_%03d.png'}
$motionFilter='tpad=stop_mode=clone:stop_duration=3.2,minterpolate=fps=25:mi_mode=mci:mc_mode=aobmc:me_mode=bidir:me=esa:mb_size=8:search_param=32:vsbmc=1:scd=none'
if($KeyframeDirectory){
 $motionFilter="tpad=start=3:stop=6:start_mode=clone:stop_mode=clone,minterpolate=fps=25:mi_mode=mci:mc_mode=aobmc:me_mode=bidir:me=esa:mb_size=8:search_param=32:vsbmc=1:scd=none,trim=start=1.6:duration=1.6,setpts=PTS-STARTPTS"
 $frameCount=40
 if($NaturalMotion){$motionFilter=$motionFilter.Replace('fps=25:','fps=100:');$frameCount=160}
 if($NaturalMotion){
  Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'eased_head_mesh.cs')
  [EasedHeadMesh]::Generate($KeyframeDirectory,$WorkingDirectory)
  $LASTEXITCODE=0
 }else{
  & $FfmpegPath -hide_banner -loglevel warning -y -framerate 1.875 -i (Join-Path $KeyframeDirectory 'key_%03d.png') -vf $motionFilter -frames:v $frameCount $prefix
 }
}else{
 $filter="select='eq(n,32)+eq(n,38)+eq(n,46)+eq(n,52)',crop=400:374:300:66,setpts=N/(1.875*TB),$motionFilter"
 & $FfmpegPath -hide_banner -loglevel warning -y -ignore_loop 1 -i $SourcePath -vf $filter -frames:v 40 $prefix
}
if($LASTEXITCODE -ne 0){throw 'Head interpolation failed.'}
if($NaturalMotion){
 foreach($direction in @('raise','lower')){
  $count=if($direction -eq 'raise'){80}else{64}
  for($i=0;$i -lt $count;$i++){
   $t=$i/($count-1.0)
   if($direction -eq 'lower'){$t=[Math]::Pow($t,1.12)}
   $eased=$t*$t*$t*($t*(6*$t-15)+10)
   $progress=if($direction -eq 'raise'){$eased}else{1-$eased}
   $sample=1+[int][Math]::Round(159*$progress)
   $sourceFrame=Join-Path $WorkingDirectory ('dense_{0:D3}.png' -f $sample)
   $targetFrame=Join-Path $WorkingDirectory ('{0}_{1:D3}.png' -f $direction,($i+1))
   Copy-Item -LiteralPath $sourceFrame -Destination $targetFrame
  }
 }
}
$bytes=[System.IO.File]::ReadAllBytes($SourcePath)
$palette=[System.Drawing.Bitmap]::new(16,16)
for($i=0;$i -lt 256;$i++){
 $palette.SetPixel(($i%16),[int][Math]::Floor($i/16),[System.Drawing.Color]::FromArgb($bytes[13+$i*3],$bytes[14+$i*3],$bytes[15+$i*3]))
}
$palettePath=Join-Path $WorkingDirectory 'palette.png'
$palette.Save($palettePath,[System.Drawing.Imaging.ImageFormat]::Png);$palette.Dispose()
if($NaturalMotion){
 $complex="[0:v]fps=50,format=rgb24[base];[1:v]setpts=PTS+2.56/TB[forward];[2:v]setpts=PTS+7.68/TB[return];[base][forward]overlay=300:66:format=rgb:enable='gte(t,2.56)*lt(t,4.16)'[one];[one][return]overlay=300:66:format=rgb:enable='gte(t,7.68)'[composite];[composite][3:v]paletteuse=dither=none[out]"
 & $FfmpegPath -hide_banner -loglevel warning -y -ignore_loop 1 -i $SourcePath -framerate 50 -i (Join-Path $WorkingDirectory 'raise_%03d.png') -framerate 50 -i (Join-Path $WorkingDirectory 'lower_%03d.png') -i $palettePath -filter_complex $complex -map '[out]' -t 8.96 -gifflags +offsetting+transdiff -loop 0 $OutputPath
}else{
 $complex="[0:v]fps=25,format=rgb24[base];[1:v]split[f][r];[f]setpts=PTS+2.56/TB[forward];[r]reverse,setpts=0.8*PTS+7.68/TB[return];[base][forward]overlay=300:66:format=rgb:enable='gte(t,2.56)*lt(t,4.16)'[one];[one][return]overlay=300:66:format=rgb:enable='gte(t,7.68)'[composite];[composite][2:v]paletteuse=dither=none[out]"
 & $FfmpegPath -hide_banner -loglevel warning -y -ignore_loop 1 -i $SourcePath -framerate 25 -i $prefix -i $palettePath -filter_complex $complex -map '[out]' -t 8.96 -gifflags 0 -loop 0 $OutputPath
}
if($LASTEXITCODE -ne 0){throw 'GIF composition failed.'}
