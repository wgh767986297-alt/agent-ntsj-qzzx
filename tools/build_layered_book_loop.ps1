param([string]$ReferencePath,[string]$CorePath,[string]$BlinkPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath,[switch]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'layered_book_loop.cs')
[LayeredBookLoop]::Render($ReferencePath,$CorePath,$BlinkPath,$WorkingDirectory,$(if($Preview){5}else{1}))
if($Preview){return}
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 (Join-Path $WorkingDirectory 'palette.png')
if($LASTEXITCODE -ne 0){throw 'Palette generation failed.'}
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 330 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF encoding failed.'}
