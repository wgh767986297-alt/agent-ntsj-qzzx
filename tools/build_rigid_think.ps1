param([string]$SourcePath,[string]$HeadPath,[string]$BackingPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'rigid_think_head.cs')
[RigidThinkHead]::Generate($HeadPath,$BackingPath,$WorkingDirectory)
Copy-Item -LiteralPath (Join-Path $WorkingDirectory 'head_001.png') -Destination (Join-Path $WorkingDirectory 'head_448.png')
$bytes=[IO.File]::ReadAllBytes($SourcePath)
$palette=[Drawing.Bitmap]::new(16,16)
for($i=0;$i -lt 256;$i++){$palette.SetPixel(($i%16),[int][Math]::Floor($i/16),[Drawing.Color]::FromArgb($bytes[13+$i*3],$bytes[14+$i*3],$bytes[15+$i*3]))}
$palettePath=Join-Path $WorkingDirectory 'palette.png'
$palette.Save($palettePath);$palette.Dispose()
$filter='[0:v]fps=50,format=rgb24[base];[1:v]crop=450:374:0:0[head];[base][head]overlay=250:66:format=rgb[composite];[composite][2:v]paletteuse=dither=none[out]'
& $FfmpegPath -hide_banner -loglevel warning -y -ignore_loop 1 -i $SourcePath -framerate 50 -i (Join-Path $WorkingDirectory 'head_%03d.png') -i $palettePath -filter_complex $filter -map '[out]' -t 8.96 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF composition failed.'}
