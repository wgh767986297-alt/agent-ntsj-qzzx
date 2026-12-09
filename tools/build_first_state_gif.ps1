param(
    [ValidateSet('radio', 'explain', 'salute', 'think')]
    [string]$Mode = 'radio',
    [string]$BodyPath,
    [string]$ArmRestPath,
    [string]$ArmQuarterPath,
    [string]$ArmMidPath,
    [string]$ArmThreeQuarterPath,
    [string]$ArmSalutePath,
    [Parameter(Mandatory = $true)]
    [string]$SourcePath,
    [Parameter(Mandatory = $true)]
    [string]$ClosedMouthPath,
    [Parameter(Mandatory = $true)]
    [string]$HalfMouthPath,
    [Parameter(Mandatory = $true)]
    [string]$RoundMouthPath,
    [Parameter(Mandatory = $true)]
    [string]$WideMouthPath,
    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Runtime.Serialization
if ($Mode -eq 'salute') {
    Add-Type -ReferencedAssemblies 'System.Drawing' -Path (Join-Path $PSScriptRoot 'salute_arm_motion.cs')
}
Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class CleanGifQuantizer
{
    private static Color[] colors;
    private static byte[] lookup;

    private static void InitializePalette(Bitmap source)
    {
        var histogram = new int[32768];
        var redSums = new long[32768];
        var greenSums = new long[32768];
        var blueSums = new long[32768];
        var rectangle = new Rectangle(0, 0, source.Width, source.Height);
        var data = source.LockBits(rectangle, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            var bytes = new byte[stride * source.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            for (int y = 0; y < source.Height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < source.Width; x++)
                {
                    int offset = row + x * 3;
                    int b = bytes[offset];
                    int g = bytes[offset + 1];
                    int r = bytes[offset + 2];
                    int bin = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
                    histogram[bin]++;
                    redSums[bin] += r;
                    greenSums[bin] += g;
                    blueSums[bin] += b;
                }
            }
        }
        finally
        {
            source.UnlockBits(data);
        }

        var bins = new int[32768];
        for (int i = 0; i < bins.Length; i++) bins[i] = i;
        Array.Sort(bins, delegate(int left, int right) {
            return histogram[right].CompareTo(histogram[left]);
        });

        colors = new Color[256];
        for (int i = 0; i < colors.Length; i++)
        {
            int bin = bins[i];
            if (histogram[bin] == 0)
            {
                colors[i] = Color.Black;
                continue;
            }
            colors[i] = Color.FromArgb(
                255,
                (int)(redSums[bin] / histogram[bin]),
                (int)(greenSums[bin] / histogram[bin]),
                (int)(blueSums[bin] / histogram[bin])
            );
        }
        colors[254] = Color.FromArgb(255, 232, 16, 25);
        colors[255] = Color.FromArgb(255, 255, 208, 28);

        lookup = new byte[32768];
        for (int bin = 0; bin < lookup.Length; bin++)
        {
            int r = ((bin >> 10) & 31) * 8 + 4;
            int g = ((bin >> 5) & 31) * 8 + 4;
            int b = (bin & 31) * 8 + 4;
            int bestIndex = 0;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < colors.Length; i++)
            {
                int dr = r - colors[i].R;
                int dg = g - colors[i].G;
                int db = b - colors[i].B;
                int distance = dr * dr * 2 + dg * dg * 3 + db * db;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }
            lookup[bin] = (byte)bestIndex;
        }
    }

    public static Bitmap ToIndexed(Bitmap source)
    {
        if (colors == null) InitializePalette(source);
        var indexed = new Bitmap(source.Width, source.Height, PixelFormat.Format8bppIndexed);
        var palette = indexed.Palette;
        for (int i = 0; i < colors.Length; i++) palette.Entries[i] = colors[i];
        indexed.Palette = palette;

        var rectangle = new Rectangle(0, 0, source.Width, source.Height);
        var sourceData = source.LockBits(rectangle, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var targetData = indexed.LockBits(rectangle, ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
        try
        {
            int sourceStride = Math.Abs(sourceData.Stride);
            int targetStride = Math.Abs(targetData.Stride);
            var sourceBytes = new byte[sourceStride * source.Height];
            var targetBytes = new byte[targetStride * source.Height];
            Marshal.Copy(sourceData.Scan0, sourceBytes, 0, sourceBytes.Length);

            for (int y = 0; y < source.Height; y++)
            {
                int sourceRow = y * sourceStride;
                int targetRow = y * targetStride;
                for (int x = 0; x < source.Width; x++)
                {
                    int offset = sourceRow + x * 3;
                    int b = sourceBytes[offset];
                    int g = sourceBytes[offset + 1];
                    int r = sourceBytes[offset + 2];
                    int bin = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
                    targetBytes[targetRow + x] = lookup[bin];
                }
            }
            Marshal.Copy(targetBytes, 0, targetData.Scan0, targetBytes.Length);
        }
        finally
        {
            source.UnlockBits(sourceData);
            indexed.UnlockBits(targetData);
        }
        return indexed;
    }
}
'@

function New-PropertyItem {
    param([int]$Id, [int16]$Type, [byte[]]$Value)
    $item = [System.Runtime.Serialization.FormatterServices]::GetUninitializedObject(
        [System.Drawing.Imaging.PropertyItem]
    )
    $item.Id = $Id
    $item.Type = $Type
    $item.Len = $Value.Length
    $item.Value = $Value
    return $item
}

function Copy-ToBitmap {
    param([System.Drawing.Image]$Image)
    $bitmap = [System.Drawing.Bitmap]::new(
        $Image.Width,
        $Image.Height,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
    )
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.DrawImageUnscaled($Image, 0, 0)
    $graphics.Dispose()
    return $bitmap
}

$sourceFile = [System.Drawing.Image]::FromFile($SourcePath)
$closedFile = [System.Drawing.Image]::FromFile($ClosedMouthPath)
$halfFile = [System.Drawing.Image]::FromFile($HalfMouthPath)
$roundFile = [System.Drawing.Image]::FromFile($RoundMouthPath)
$wideFile = [System.Drawing.Image]::FromFile($WideMouthPath)
$source = Copy-ToBitmap $sourceFile
$closedMouth = Copy-ToBitmap $closedFile
$halfMouth = Copy-ToBitmap $halfFile
$roundMouth = Copy-ToBitmap $roundFile
$wideMouth = Copy-ToBitmap $wideFile
$sourceFile.Dispose()
$closedFile.Dispose()
$halfFile.Dispose()
$roundFile.Dispose()
$wideFile.Dispose()
$saluteBody = $null
$saluteArms = @()
if ($Mode -eq 'salute') {
    $bodyFile = [System.Drawing.Image]::FromFile($BodyPath)
    $saluteBody = Copy-ToBitmap $bodyFile
    $bodyFile.Dispose()
    foreach ($armPath in @($ArmRestPath, $ArmQuarterPath, $ArmMidPath, $ArmThreeQuarterPath, $ArmSalutePath)) {
        $armFile = [System.Drawing.Image]::FromFile($armPath)
        $saluteArms += Copy-ToBitmap $armFile
        $armFile.Dispose()
    }
}

# Remove the raster broadcast marks before redrawing them sharply on the final canvas.
if ($Mode -eq 'radio') {
    $clearGraphics = [System.Drawing.Graphics]::FromImage($source)
    $clearGraphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
    $clearBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::Transparent)
    $clearGraphics.FillRectangle($clearBrush, 825, 282, 145, 180)
    $clearBrush.Dispose()
    $clearGraphics.Dispose()
}

$canvasSize = 1024
$targetHeight = 930
$scale = $targetHeight / $source.Height
$drawWidth = [int][Math]::Round($source.Width * $scale)
$drawHeight = [int][Math]::Round($source.Height * $scale)
$drawX = [int](($canvasSize - $drawWidth) / 2)
$drawY = $canvasSize - $drawHeight - 28
$drawRect = [System.Drawing.Rectangle]::new($drawX, $drawY, $drawWidth, $drawHeight)
$broadcastPolygons = @(
    [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(667, 335), [System.Drawing.PointF]::new(688, 293),
        [System.Drawing.PointF]::new(708, 307), [System.Drawing.PointF]::new(674, 349)
    ),
    [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(676, 357), [System.Drawing.PointF]::new(714, 329),
        [System.Drawing.PointF]::new(728, 347), [System.Drawing.PointF]::new(681, 365)
    ),
    [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(679, 376), [System.Drawing.PointF]::new(728, 369),
        [System.Drawing.PointF]::new(730, 390), [System.Drawing.PointF]::new(681, 384)
    )
)
$broadcastAnchors = @(
    [System.Drawing.PointF]::new(660, 350),
    [System.Drawing.PointF]::new(670, 360),
    [System.Drawing.PointF]::new(673, 380)
)

# Five-shape speech rhythm with irregular phoneme transitions and a natural pause.
$mouthSequence = @(
    'closed', 'closed', 'closed', 'closed',
    'half', 'half', 'wide', 'wide', 'open', 'open', 'half', 'round', 'round', 'half',
    'closed', 'closed', 'closed',
    'half', 'half', 'wide', 'wide', 'half', 'open', 'open', 'round', 'round', 'half', 'half',
    'closed', 'closed', 'closed', 'closed',
    'half', 'wide', 'wide', 'open', 'wide', 'wide', 'half', 'round', 'round', 'half',
    'closed', 'closed', 'closed', 'closed', 'closed', 'closed'
)
$frames = [System.Collections.Generic.List[System.Drawing.Bitmap]]::new()
$mouthCrop = if ($Mode -eq 'explain') {
    [System.Drawing.Rectangle]::new(575, 420, 100, 75)
} else {
    [System.Drawing.Rectangle]::new(615, 405, 120, 80)
}
$saluteSequence = @(
    @('rest',8), @('quarter',2), @('mid',2), @('threeQuarter',2),
    @('salute',16), @('threeQuarter',2), @('mid',2), @('quarter',2), @('rest',12)
)
$saluteStates = foreach ($segment in $saluteSequence) {
    for ($repeat = 0; $repeat -lt [int]$segment[1]; $repeat++) { [string]$segment[0] }
}

try {
    $frameIndex = 0
    foreach ($mouthState in $mouthSequence) {
        $basePose = $source
        $composite = [System.Drawing.Bitmap]::new(
            $source.Width,
            $source.Height,
            [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
        )
        $compositeGraphics = [System.Drawing.Graphics]::FromImage($composite)
        try {
            $compositeGraphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
            if ($Mode -eq 'salute') {
                $lift = if ($frameIndex -lt 6) { 0.0 } elseif ($frameIndex -lt 18) {
                    ($frameIndex - 6) / 12.0
                } elseif ($frameIndex -lt 30) { 1.0 } elseif ($frameIndex -lt 42) {
                    1.0 - ($frameIndex - 30) / 12.0
                } else { 0.0 }
                $lift = $lift * $lift * (3.0 - 2.0 * $lift)
                $armImage = [SaluteArmMotion]::Render($saluteArms[4], $lift)
                $compositeGraphics.DrawImageUnscaled($armImage, 0, 0)
                $compositeGraphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceOver
                $compositeGraphics.DrawImageUnscaled($saluteBody, 0, 0)
                # Forearm and hand pass in front; the upper-arm attachment stays behind the shirt.
                $foreground = [System.Drawing.Rectangle]::new(0, 0, 480, $source.Height)
                $compositeGraphics.SetClip($foreground)
                $compositeGraphics.DrawImageUnscaled($armImage, 0, 0)
                $compositeGraphics.ResetClip()
                $armImage.Dispose()
                $handImage = [SaluteArmMotion]::RenderHand($saluteArms[4], $lift)
                $compositeGraphics.DrawImageUnscaled($handImage, 0, 0)
                $handImage.Dispose()
            } else {
                $compositeGraphics.DrawImageUnscaled($basePose, 0, 0)
            }
            if ($Mode -eq 'think') {
                $eyeImage = if ($frameIndex -in @(19,20,44)) { $closedMouth } elseif ($frameIndex -in @(18,21,43,45)) { $halfMouth } else { $null }
                if ($eyeImage) {
                    foreach ($eyeRect in @(
                        [System.Drawing.Rectangle]::new(520,338,106,74),
                        [System.Drawing.Rectangle]::new(680,326,85,75)
                    )) {
                        $compositeGraphics.SetClip($eyeRect)
                        $compositeGraphics.DrawImageUnscaled($eyeImage,0,0)
                        $compositeGraphics.ResetClip()
                    }
                }
            } elseif ($Mode -ne 'salute' -and $mouthState -ne 'open') {
                $mouthImage = switch ($mouthState) {
                    'closed' { $closedMouth }
                    'half' { $halfMouth }
                    'round' { $roundMouth }
                    'wide' { $wideMouth }
                }
                $compositeGraphics.SetClip($mouthCrop)
                $compositeGraphics.DrawImageUnscaled($mouthImage, 0, 0)
                $compositeGraphics.ResetClip()
            }
        }
        finally {
            $compositeGraphics.Dispose()
        }

        $frame = [System.Drawing.Bitmap]::new(
            $canvasSize,
            $canvasSize,
            [System.Drawing.Imaging.PixelFormat]::Format24bppRgb
        )
        $graphics = [System.Drawing.Graphics]::FromImage($frame)
        try {
            $graphics.Clear([System.Drawing.Color]::White)
            $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceOver
            $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $graphics.DrawImage($composite, $drawRect)

            if ($Mode -eq 'think') {
                $phase=2.0*[Math]::PI*$frameIndex/48.0
                $questionSize=[single](58+3*[Math]::Sin($phase))
                $font=[System.Drawing.Font]::new('Segoe UI',$questionSize,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
                $brush=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(42,122,233))
                $graphics.DrawString('?', $font, $brush, [single]715, [single](225-3*[Math]::Sin($phase)))
                $font.Dispose();$brush.Dispose()
            }

            if ($Mode -eq 'radio') { for ($signalIndex = 0; $signalIndex -lt $broadcastPolygons.Count; $signalIndex++) {
                $progress = ($frameIndex % 24) / 24.0
                $rise = if ($progress -lt 0.55) { $progress / 0.55 } else { (1.0 - $progress) / 0.45 }
                $eased = $rise * $rise * (3.0 - 2.0 * $rise)
                $signalScale = 0.32 + 0.68 * $eased
                $signalGreen = [int](125 + 50 * $eased)
                $anchor = $broadcastAnchors[$signalIndex]
                $scaledPolygon = [System.Drawing.PointF[]]::new($broadcastPolygons[$signalIndex].Length)
                for ($pointIndex = 0; $pointIndex -lt $scaledPolygon.Length; $pointIndex++) {
                    $point = $broadcastPolygons[$signalIndex][$pointIndex]
                    $scaledPolygon[$pointIndex] = [System.Drawing.PointF]::new(
                        [single]($anchor.X + ($point.X - $anchor.X) * $signalScale),
                        [single]($anchor.Y + ($point.Y - $anchor.Y) * $signalScale)
                    )
                }
                $signalBrush = [System.Drawing.SolidBrush]::new(
                    [System.Drawing.Color]::FromArgb(255, 255, $signalGreen, 0)
                )
                $signalPen = [System.Drawing.Pen]::new(
                    [System.Drawing.Color]::FromArgb(255, 171, 78, 0),
                    2.6
                )
                $signalPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
                try {
                    $graphics.FillPolygon($signalBrush, $scaledPolygon)
                    $graphics.DrawPolygon($signalPen, $scaledPolygon)
                }
                finally {
                    $signalBrush.Dispose()
                    $signalPen.Dispose()
                }
            } }
        }
        finally {
            $graphics.Dispose()
            $composite.Dispose()
        }
        $indexedFrame = [CleanGifQuantizer]::ToIndexed($frame)
        $frame.Dispose()
        $frame = $indexedFrame
        $frames.Add($frame)
        $frameIndex++
    }

    $outputDirectory = Split-Path -Parent $OutputPath
    [System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
    $gifCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() |
        Where-Object MimeType -eq 'image/gif' |
        Select-Object -First 1
    $saveEncoder = [System.Drawing.Imaging.Encoder]::SaveFlag

    $frameDelayBytes = [byte[]]::new($frames.Count * 4)
    for ($index = 0; $index -lt $frames.Count; $index++) {
        [BitConverter]::GetBytes([int]8).CopyTo($frameDelayBytes, $index * 4)
    }
    $frames[0].SetPropertyItem((New-PropertyItem -Id 0x5100 -Type 4 -Value $frameDelayBytes))
    $frames[0].SetPropertyItem((New-PropertyItem -Id 0x5101 -Type 3 -Value ([BitConverter]::GetBytes([int16]0))))

    $parameters = [System.Drawing.Imaging.EncoderParameters]::new(1)
    $parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new(
        $saveEncoder,
        [long][System.Drawing.Imaging.EncoderValue]::MultiFrame
    )
    $frames[0].Save($OutputPath, $gifCodec, $parameters)
    for ($index = 1; $index -lt $frames.Count; $index++) {
        $parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new(
            $saveEncoder,
            [long][System.Drawing.Imaging.EncoderValue]::FrameDimensionTime
        )
        $frames[0].SaveAdd($frames[$index], $parameters)
    }
    $parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new(
        $saveEncoder,
        [long][System.Drawing.Imaging.EncoderValue]::Flush
    )
    $frames[0].SaveAdd($parameters)
    $parameters.Dispose()
}
finally {
    $source.Dispose()
    $closedMouth.Dispose()
    $halfMouth.Dispose()
    $roundMouth.Dispose()
    $wideMouth.Dispose()
    if ($saluteBody) { $saluteBody.Dispose() }
    foreach ($arm in $saluteArms) { $arm.Dispose() }
    foreach ($frame in $frames) { $frame.Dispose() }
}
