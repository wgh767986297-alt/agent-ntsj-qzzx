param([string]$SourcePath,[string]$HeadPath,[string]$SheetPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'pitch_think_head.cs')
[PitchThinkHead]::Prepare($HeadPath,$SheetPath,$WorkingDirectory)
$motion='tpad=start=3:stop=8:start_mode=clone:stop_mode=clone,minterpolate=fps=150:mi_mode=mci:mc_mode=aobmc:me_mode=bidir:me=esa:mb_size=8:search_param=32:vsbmc=1:scd=none,trim=start=0.375:duration=0.5066667,setpts=PTS-STARTPTS'
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 8 -i (Join-Path $WorkingDirectory 'key_%03d.png') -vf $motion -frames:v 76 (Join-Path $WorkingDirectory 'motion_%03d.png')
if($LASTEXITCODE -ne 0){throw 'Pitch interpolation failed.'}
Copy-Item -LiteralPath (Join-Path $WorkingDirectory 'key_001.png') -Destination (Join-Path $WorkingDirectory 'motion_001.png')
Copy-Item -LiteralPath (Join-Path $WorkingDirectory 'key_005.png') -Destination (Join-Path $WorkingDirectory 'motion_076.png')
[PitchThinkHead]::Timeline($HeadPath,$SheetPath,$WorkingDirectory)
$bytes=[IO.File]::ReadAllBytes($SourcePath);$palette=[Drawing.Bitmap]::new(16,16)
for($i=0;$i -lt 256;$i++){$palette.SetPixel(($i%16),[int][Math]::Floor($i/16),[Drawing.Color]::FromArgb($bytes[13+$i*3],$bytes[14+$i*3],$bytes[15+$i*3]))}
$palettePath=Join-Path $WorkingDirectory 'palette.png';$palette.Save($palettePath);$palette.Dispose()
$filter='[0:v]setpts=PTS/1.4,fps=50,format=rgb24[base];[base][1:v]overlay=290:60:format=rgb[composite];[composite][2:v]paletteuse=dither=none[out]'
& $FfmpegPath -hide_banner -loglevel warning -y -ignore_loop 1 -i $SourcePath -framerate 50 -i (Join-Path $WorkingDirectory 'head_%03d.png') -i $palettePath -filter_complex $filter -map '[out]' -t 6.4 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF composition failed.'}
