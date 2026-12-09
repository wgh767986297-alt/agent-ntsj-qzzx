param([string]$CurrentPath,[string[]]$PagePaths,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'fix_page_occlusion.cs')
[FixPageOcclusion]::Process($CurrentPath,$PagePaths,$WorkingDirectory)
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 320 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF encoding failed.'}
