param([string]$OriginalPath,[string]$CurrentPath,[string]$WorkingDirectory,[int]$Style,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'refine_uniform_ranks.cs')
[RefineUniformRanks]::Process($OriginalPath,$CurrentPath,$WorkingDirectory,$Style)
$meta=Get-Content (Join-Path $WorkingDirectory 'metadata.txt')
& $FfmpegPath -hide_banner -loglevel warning -y -framerate ('100/'+$meta[1]) -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v $meta[0] -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF encoding failed.'}
