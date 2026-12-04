Add-Type -AssemblyName System.Drawing

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir
$resourcesDir = Join-Path $rootDir "Resources"
New-Item -ItemType Directory -Force -Path $resourcesDir | Out-Null
$icoPath = Join-Path $resourcesDir "AppIcon.ico"

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Min($r * 2.0, [Math]::Min($w, $h))
    if ($d -le 0.5) {
        $path.AddRectangle((New-Object System.Drawing.RectangleF $x, $y, $w, $h))
        return $path
    }
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-HotEdgesBitmap {
    param([int]$size)

    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $scale = $size / 1024.0
    $g.ScaleTransform($scale, $scale)

    # 1. Rounded tile body (matching macOS squircle design)
    $tilePath = New-RoundedRectPath -x 72 -y 72 -w 880 -h 880 -r 200
    $gradBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF 512, 72),
        (New-Object System.Drawing.PointF 512, 952),
        ([System.Drawing.Color]::FromArgb(255, 43, 71, 133)),
        ([System.Drawing.Color]::FromArgb(255, 20, 28, 59))
    )
    $g.FillPath($gradBrush, $tilePath)

    # Subtle teal radial glow near top center
    $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $glowPath.AddEllipse(160, 40, 704, 620)
    $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
    $pgb.CenterColor = [System.Drawing.Color]::FromArgb(72, 51, 217, 184)
    $pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 51, 217, 184))
    $g.SetClip($tilePath)
    $g.FillPath($pgb, $glowPath)
    $g.ResetClip()

    # Subtle rim stroke
    $rimPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(52, 255, 255, 255)), 5
    $g.DrawPath($rimPen, $tilePath)

    # 2. Inner screen frame
    $screenPath = New-RoundedRectPath -x 198 -y 248 -w 628 -h 508 -r 52
    $screenBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(230, 15, 23, 46))
    $g.FillPath($screenBrush, $screenPath)
    $screenPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(40, 255, 255, 255)), 5
    $g.DrawPath($screenPen, $screenPath)

    # 3. Four corner L-brackets (Sky Blue)
    $cornerPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 107, 184, 255)), 24
    $cornerPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $cornerPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $cornerPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $arm = 76
    $inset = 28
    $minX = 198 + $inset
    $maxX = 198 + 628 - $inset
    $minY = 248 + $inset
    $maxY = 248 + 508 - $inset

    # Top-Left
    $g.DrawLines($cornerPen, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF $minX, ($minY + $arm)),
        (New-Object System.Drawing.PointF $minX, $minY),
        (New-Object System.Drawing.PointF ($minX + $arm), $minY)
    ))
    # Top-Right
    $g.DrawLines($cornerPen, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF ($maxX - $arm), $minY),
        (New-Object System.Drawing.PointF $maxX, $minY),
        (New-Object System.Drawing.PointF $maxX, ($minY + $arm))
    ))
    # Bottom-Left
    $g.DrawLines($cornerPen, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF $minX, ($maxY - $arm)),
        (New-Object System.Drawing.PointF $minX, $maxY),
        (New-Object System.Drawing.PointF ($minX + $arm), $maxY)
    ))
    # Bottom-Right
    $g.DrawLines($cornerPen, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF ($maxX - $arm), $maxY),
        (New-Object System.Drawing.PointF $maxX, $maxY),
        (New-Object System.Drawing.PointF $maxX, ($maxY - $arm))
    ))

    # 4. Four active edge bars (Vibrant Teal/Mint)
    $topEdgeBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 115, 250, 214))
    $edgeBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 56, 235, 191))

    $hLen = 228
    $vLen = 160
    $barThick = 24
    $midX = 198 + 628 / 2.0
    $midY = 248 + 508 / 2.0

    $g.FillPath($topEdgeBrush, (New-RoundedRectPath -x ($midX - $hLen / 2) -y ($minY - $barThick / 2) -w $hLen -h $barThick -r ($barThick / 2)))
    $g.FillPath($edgeBrush, (New-RoundedRectPath -x ($midX - $hLen / 2) -y ($maxY - $barThick / 2) -w $hLen -h $barThick -r ($barThick / 2)))
    $g.FillPath($edgeBrush, (New-RoundedRectPath -x ($minX - $barThick / 2) -y ($midY - $vLen / 2) -w $barThick -h $vLen -r ($barThick / 2)))
    $g.FillPath($edgeBrush, (New-RoundedRectPath -x ($maxX - $barThick / 2) -y ($midY - $vLen / 2) -w $barThick -h $vLen -r ($barThick / 2)))

    # 5. Crisp arrow cursor pointing up at the top edge
    $tipX = 520.0
    $tipY = 306.0
    $cursorPoints = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF $tipX, $tipY),
        (New-Object System.Drawing.PointF $tipX, ($tipY + 258)),
        (New-Object System.Drawing.PointF ($tipX + 60), ($tipY + 200)),
        (New-Object System.Drawing.PointF ($tipX + 104), ($tipY + 292)),
        (New-Object System.Drawing.PointF ($tipX + 144), ($tipY + 272)),
        (New-Object System.Drawing.PointF ($tipX + 100), ($tipY + 180)),
        (New-Object System.Drawing.PointF ($tipX + 182), ($tipY + 178))
    )
    $cursorPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $cursorPath.AddPolygon($cursorPoints)

    $whiteBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $cursorPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(235, 20, 28, 56)), 12
    $cursorPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $g.FillPath($whiteBrush, $cursorPath)
    $g.DrawPath($cursorPen, $cursorPath)

    $g.Dispose()
    return $bmp
}

$sizes = @(16, 32, 48, 256)
$pngBlobs = @()

foreach ($sz in $sizes) {
    $bmp = Render-HotEdgesBitmap -size $sz
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBlobs += ,@{ Size = $sz; Data = $ms.ToArray() }
    $ms.Dispose()
    $bmp.Dispose()
}

# Write multi-icon .ico container with embedded PNG frames
$fs = [System.IO.File]::Open($icoPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
$bw = New-Object System.IO.BinaryWriter($fs)

# ICONDIR header (6 bytes)
$bw.Write([uint16]0)                 # Reserved
$bw.Write([uint16]1)                 # Type 1 = ICO
$bw.Write([uint16]$pngBlobs.Count)   # Image count

$offset = 6 + (16 * $pngBlobs.Count)
foreach ($item in $pngBlobs) {
    $w = if ($item.Size -ge 256) { [byte]0 } else { [byte]$item.Size }
    $h = if ($item.Size -ge 256) { [byte]0 } else { [byte]$item.Size }
    $bw.Write($w)                    # Width
    $bw.Write($h)                    # Height
    $bw.Write([byte]0)               # ColorCount
    $bw.Write([byte]0)               # Reserved
    $bw.Write([uint16]1)             # Planes
    $bw.Write([uint16]32)            # BitCount
    $bw.Write([uint32]$item.Data.Length)
    $bw.Write([uint32]$offset)
    $offset += $item.Data.Length
}

foreach ($item in $pngBlobs) {
    $bw.Write($item.Data)
}

$bw.Close()
$fs.Close()
Write-Output "Generated $icoPath"
