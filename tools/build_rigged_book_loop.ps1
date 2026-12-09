param([string]$ReferencePath,[string]$CorePath,[string]$EyesPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'rigged_book_loop.cs')
[RiggedBookLoop]::Render($ReferencePath,$CorePath,$EyesPath,$WorkingDirectory)
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 (Join-Path $WorkingDirectory 'palette.png')
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 300 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'Book loop encoding failed.'}
