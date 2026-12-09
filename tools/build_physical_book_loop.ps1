param([string]$ReferencePath,[string]$CorePath,[string]$BlinkPath,[string]$WorkingDirectory,[string]$FfmpegPath,[string]$OutputPath,[switch]$Preview)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'physical_book_loop.cs')
[PhysicalBookLoop]::Audit()
if($Preview){[PhysicalBookLoop]::Render($ReferencePath,$CorePath,$BlinkPath,$WorkingDirectory,5);return}
$renderJobs=@()
try {
  for($chunkIndex=0;$chunkIndex -lt 4;$chunkIndex++){
    $renderJobs+=Start-Job -ScriptBlock {
      param($sourceFile,$reference,$core,$blink,$directory,$first,$last)
      $ErrorActionPreference='Stop'
      Add-Type -AssemblyName System.Drawing
      Add-Type -ReferencedAssemblies System.Drawing -Path $sourceFile
      [PhysicalBookLoop]::Render($reference,$core,$blink,$directory,1,$first,$last)
    } -ArgumentList (Join-Path $PSScriptRoot 'physical_book_loop.cs'),$ReferencePath,$CorePath,$BlinkPath,$WorkingDirectory,($chunkIndex*130),(($chunkIndex+1)*130)
  }
  $renderJobs | Wait-Job | Out-Null
  $renderJobs | Receive-Job -ErrorAction Stop
  if($renderJobs | Where-Object State -ne 'Completed'){throw 'Frame rendering failed.'}
} finally {
  $renderJobs | Remove-Job -Force
}
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -vf 'palettegen=stats_mode=full' -frames:v 1 -update 1 (Join-Path $WorkingDirectory 'palette.png')
if($LASTEXITCODE -ne 0){throw 'Palette generation failed.'}
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i (Join-Path $WorkingDirectory 'palette.png') -filter_complex '[0:v][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 520 -gifflags +offsetting+transdiff -loop 0 $OutputPath
if($LASTEXITCODE -ne 0){throw 'GIF encoding failed.'}
$previewPalette=Join-Path $WorkingDirectory 'palette-640.png'
$previewOutput=Join-Path (Split-Path $OutputPath) ([IO.Path]::GetFileNameWithoutExtension($OutputPath)+'-preview.gif')
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -vf 'scale=640:640:flags=lanczos,palettegen=stats_mode=full' -frames:v 1 -update 1 $previewPalette
if($LASTEXITCODE -ne 0){throw 'Preview palette generation failed.'}
& $FfmpegPath -hide_banner -loglevel warning -y -framerate 50 -i (Join-Path $WorkingDirectory 'frame_%04d.png') -i $previewPalette -filter_complex '[0:v]scale=640:640:flags=lanczos[s];[s][1:v]paletteuse=dither=none[out]' -map '[out]' -frames:v 520 -gifflags +offsetting+transdiff -loop 0 $previewOutput
if($LASTEXITCODE -ne 0){throw 'Preview GIF encoding failed.'}
