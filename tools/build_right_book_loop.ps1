param([string]$SheetPath,[string]$ReferencePath,[string]$BlinkPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'right_book_loop.cs')
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'book_pose_morph.cs')
[RightBookLoop]::Prepare($SheetPath,$WorkingDirectory)
[BookPoseMorph]::Build($WorkingDirectory)
[RightBookLoop]::Render($ReferencePath,$BlinkPath,$WorkingDirectory)
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 (Join-Path $WorkingDirectory 'palette.png')
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 300 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF encoding failed.'}
