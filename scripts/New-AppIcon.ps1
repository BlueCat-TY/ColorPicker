[CmdletBinding()]
param(
    [string]$OutputPath,
    [string]$PreviewPath,
    [int[]]$Sizes = @(16, 24, 32, 48, 64, 128, 256)
)

Add-Type -AssemblyName System.Drawing

function New-PaletteBitmap {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new(
        $Size,
        $Size,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.ScaleTransform($Size / 256.0, $Size / 256.0)

    # 正圆平面调色盘：5 色颜料点（红/橙/蓝/绿/紫）、半径 20、孔洞右下移；外轮廓约 233x231，占 256 画布约 90%，等比缩放不变形
    $bodyRect = [System.Drawing.RectangleF]::new(15, 16, 226, 224)
    $holeRect = [System.Drawing.RectangleF]::new(160, 147, 52, 46)
    $bodyPath = [System.Drawing.Drawing2D.GraphicsPath]::new([System.Drawing.Drawing2D.FillMode]::Alternate)
    $bodyPath.AddEllipse($bodyRect)
    $bodyPath.AddEllipse($holeRect)

    $bodyBrush = [System.Drawing.SolidBrush]::new(
        [System.Drawing.Color]::FromArgb(255, 247, 227, 182))
    $graphics.FillPath($bodyBrush, $bodyPath)
    $bodyBrush.Dispose()

    $outlinePen = [System.Drawing.Pen]::new(
        [System.Drawing.Color]::FromArgb(255, 181, 138, 82), 7)
    $outlinePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $graphics.DrawPath($outlinePen, $bodyPath)
    $outlinePen.Dispose()
    $bodyPath.Dispose()

    $blobs = @(
        @{ X = 53.7;  Y = 112.2; Rgb = @(229, 57, 53) },
        @{ X = 79.1;  Y = 69.8;  Rgb = @(251, 140, 0) },
        @{ X = 125.3; Y = 52.0;  Rgb = @(30, 136, 229) },
        @{ X = 172.7; Y = 66.5;  Rgb = @(67, 160, 71) },
        @{ X = 201.1; Y = 107.0; Rgb = @(142, 36, 170) }
    )

    foreach ($blob in $blobs) {
        $radius = 20
        $rect = [System.Drawing.RectangleF]::new(
            [double]$blob.X - $radius,
            [double]$blob.Y - $radius,
            $radius * 2,
            $radius * 2)
        $fill = [System.Drawing.SolidBrush]::new(
            [System.Drawing.Color]::FromArgb(255, $blob.Rgb[0], $blob.Rgb[1], $blob.Rgb[2]))
        $graphics.FillEllipse($fill, $rect)
        $fill.Dispose()
    }

    $graphics.ResetTransform()
    $graphics.Dispose()
    return $bitmap
}

function New-IcoFile {
    param(
        [string]$Path,
        [int[]]$IconSizes
    )

    $entries = @()
    foreach ($size in $IconSizes) {
        $bitmap = New-PaletteBitmap -Size $size
        $stream = New-Object System.IO.MemoryStream
        $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        $entries += [pscustomobject]@{ Size = $size; Data = $stream.ToArray() }
        $stream.Dispose()
        $bitmap.Dispose()
    }

    $output = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($output)
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$entries.Count)

    $offset = 6 + 16 * $entries.Count
    foreach ($entry in $entries) {
        $dimension = if ($entry.Size -ge 256) { 0 } else { $entry.Size }
        $writer.Write([byte]$dimension)
        $writer.Write([byte]$dimension)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$entry.Data.Length)
        $writer.Write([uint32]$offset)
        $offset += $entry.Data.Length
    }

    foreach ($entry in $entries) {
        $writer.Write($entry.Data)
    }

    $writer.Flush()
    $directory = Split-Path -Parent $Path
    if ($directory) {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }

    [System.IO.File]::WriteAllBytes($Path, $output.ToArray())
    $writer.Dispose()
    $output.Dispose()
}

if ($OutputPath) {
    New-IcoFile -Path $OutputPath -IconSizes $Sizes
    Write-Host "Icon:    $OutputPath"
}

if ($PreviewPath) {
    $preview = New-PaletteBitmap -Size 256
    $previewDirectory = Split-Path -Parent $PreviewPath
    if ($previewDirectory) {
        New-Item -ItemType Directory -Path $previewDirectory -Force | Out-Null
    }

    $preview.Save($PreviewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $preview.Dispose()
    Write-Host "Preview: $PreviewPath"
}