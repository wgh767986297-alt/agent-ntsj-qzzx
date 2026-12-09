param(
    [string]$AtlasPath,
    [string]$WorkingDirectory,
    [string]$RifePath,
    [string]$FfmpegPath,
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'illustrated_book_loop.cs')
$keys = Join-Path $WorkingDirectory 'keys'
$tweens = Join-Path $WorkingDirectory 'tweens'
$frames = Join-Path $WorkingDirectory 'frames'
New-Item -ItemType Directory -Path $keys,$tweens,$frames -Force | Out-Null
[IllustratedBookLoop]::Prepare($AtlasPath, $keys)

$model = Join-Path (Split-Path $RifePath) 'rife-v4.6'
& $RifePath -i $keys -o $tweens -n 321 -m $model -g 0 -j 1:2:2 -f '%03d.png'
if ($LASTEXITCODE -ne 0) { throw 'Frame interpolation failed.' }

$index = 0
foreach ($offset in @(0, 160)) {
    foreach ($number in ((1..40) + (1..160))) {
        $inputFrame = Join-Path $tweens ('{0:000}.png' -f ($number + $offset))
        $outputFrame = Join-Path $frames ('{0:000}.png' -f $index)
        [IllustratedBookLoop]::Matte($inputFrame, $outputFrame, 768)
        $index++
    }
}

$inputPattern = Join-Path $frames '%03d.png'
$palette = Join-Path $WorkingDirectory 'palette.png'
& $FfmpegPath -v error -y -framerate 50 -i $inputPattern -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 $palette
if ($LASTEXITCODE -ne 0) { throw 'GIF palette generation failed.' }
& $FfmpegPath -v error -y -framerate 50 -i $inputPattern -i $palette -lavfi 'paletteuse=dither=none' -frames:v $index -gifflags +offsetting+transdiff -loop 0 $OutputPath
if ($LASTEXITCODE -ne 0) { throw 'GIF encoding failed.' }
