param([string]$SourcePath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath,[switch]$SaluteGaps)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'prepare_pet_gifs.cs')
[PreparePetGifs]::Convert($SourcePath,$WorkingDirectory,$SaluteGaps.IsPresent)
$meta=Get-Content (Join-Path $WorkingDirectory 'metadata.txt')
& $FfmpegPath -hide_banner -loglevel warning -y -framerate ('100/'+$meta[1]) -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none:alpha_threshold=128[out]' -map '[out]' -frames:v $meta[0] -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'Pet asset encoding failed.'}
