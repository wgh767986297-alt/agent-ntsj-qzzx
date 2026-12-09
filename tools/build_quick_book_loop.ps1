param(
    [string]$ReferencePath,
    [string]$CorePath,
    [string]$BlinkPath,
    [string]$WorkingDirectory,
    [string]$FfmpegPath,
    [string]$OutputPath,
    [ValidateSet(0, 60, 120)][int]$PreviewFps = 60,
    [ValidateSet(50, 100)][int]$GifFps = 50
)

$ErrorActionPreference = 'Stop'
$renderer = Join-Path $PSScriptRoot 'physical_book_loop.cs'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path $renderer
[PhysicalBookLoop]::Audit()

$jobs = @()
try {
    foreach ($fps in @($GifFps, $PreviewFps) | Where-Object { $_ -gt 0 }) {
        $directory = Join-Path $WorkingDirectory "frames-$fps"
        $halfFrames = [int](3.8 * $fps)
        foreach ($half in 0, 1) {
            $jobs += Start-Job -ScriptBlock {
                param($source, $reference, $core, $blink, $directory, $first, $last, $fps)
                $ErrorActionPreference = 'Stop'
                Add-Type -AssemblyName System.Drawing
                Add-Type -ReferencedAssemblies System.Drawing -Path $source
                [PhysicalBookLoop]::Render($reference, $core, $blink, $directory, 1, $first, $last, $fps, 640, $true)
            } -ArgumentList $renderer,$ReferencePath,$CorePath,$BlinkPath,$directory,($half*$halfFrames),(($half+1)*$halfFrames),$fps
        }
    }
    $jobs | Wait-Job | Out-Null
    $jobs | Receive-Job -ErrorAction Stop
    if ($jobs | Where-Object State -ne 'Completed') { throw 'Frame rendering failed.' }
} finally {
    $jobs | Remove-Job -Force
}

$gifFrames = Join-Path $WorkingDirectory "frames-$GifFps/frame_%04d.png"
$palette = Join-Path $WorkingDirectory 'palette.png'
& $FfmpegPath -v error -y -framerate $GifFps -i $gifFrames -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 $palette
if ($LASTEXITCODE -ne 0) { throw 'Palette generation failed.' }
& $FfmpegPath -v error -y -framerate $GifFps -i $gifFrames -i $palette -lavfi 'paletteuse=dither=none' -gifflags +offsetting+transdiff -loop 0 $OutputPath
if ($LASTEXITCODE -ne 0) { throw 'GIF encoding failed.' }
if ($PreviewFps -eq 0) { return }

$smoothFrames = Join-Path $WorkingDirectory "frames-$PreviewFps/frame_%04d.png"
$png = [IO.Path]::ChangeExtension($OutputPath, '.apng')
& $FfmpegPath -v error -y -framerate $PreviewFps -i $smoothFrames -pred mixed -compression_level 8 -f apng -plays 0 -final_delay "1/$PreviewFps" $png
if ($LASTEXITCODE -ne 0) { throw 'APNG encoding failed.' }
