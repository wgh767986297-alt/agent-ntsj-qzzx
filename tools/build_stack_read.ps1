param([string]$SheetPath,[string]$MidsPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'stack_read_animation.cs')
[StackReadAnimation]::Prepare($SheetPath,$MidsPath,$WorkingDirectory)
$motion='tpad=start=3:stop=5:start_mode=clone:stop_mode=clone,minterpolate=fps=100:mi_mode=mci:mc_mode=aobmc:me_mode=bilat:me=umh:mb_size=8:search_param=128:vsbmc=1:scd=none,trim=start=1.5:duration=6,setpts=PTS-STARTPTS'
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 2 -i (Join-Path $WorkingDirectory 'key_%03d.png') -vf $motion -frames:v 600 (Join-Path $WorkingDirectory 'dense_%04d.png')
if($LASTEXITCODE -ne 0){throw 'Book motion interpolation failed.'}
[StackReadAnimation]::Render($WorkingDirectory)
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 (Join-Path $WorkingDirectory 'palette.png')
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 300 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'Stack reading GIF encoding failed.'}
