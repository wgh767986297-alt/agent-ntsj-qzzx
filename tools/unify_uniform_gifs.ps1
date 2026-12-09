param([string]$GifPath,[string]$BadgePath,[string]$WorkingDirectory,[int]$Style,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'unify_uniform_gifs.cs')
[UnifyUniformGifs]::Process($GifPath,$BadgePath,$WorkingDirectory,$Style)
$meta=Get-Content (Join-Path $WorkingDirectory 'metadata.txt')
$rate='100/'+$meta[1]
& $FfmpegPath -hide_banner -loglevel warning -y -framerate $rate -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v $meta[0] -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF encoding failed.'}
