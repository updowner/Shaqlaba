Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$stream = [IO.File]::Create("$PSScriptRoot\src\KeyboardMess.ico")
$bin = [IO.BinaryWriter]::new($stream)
$sizes = @(16,20,24,32,40,48,64,128,256)
$bin.Write([uint16]0)
$bin.Write([uint16]1)
$bin.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
$images = @()
foreach ($n in $sizes) {
    $bitmap = [Drawing.Bitmap]::new($n,$n)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($n/64.0,$n/64.0)
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc(0,0,28,28,180,90)
    $path.AddArc(36,0,28,28,270,90)
    $path.AddArc(36,36,28,28,0,90)
    $path.AddArc(0,36,28,28,90,90)
    $path.CloseFigure()
    $fill = [Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(0,0),[Drawing.Point]::new(56,64),[Drawing.Color]::FromArgb(37,68,132),[Drawing.Color]::FromArgb(17,20,45))
    $g.FillPath($fill,$path)
    foreach ($color in @([Drawing.Color]::FromArgb(99,255,214),[Drawing.Color]::White)) {
        $pen = [Drawing.Pen]::new($color,6.5)
        $pen.StartCap = 'Round'
        $pen.EndCap = 'Round'
        $pen.LineJoin = 'Round'
        $g.DrawLine($pen,13,21,50,21)
        $g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(41,11),[Drawing.Point]::new(51,21),[Drawing.Point]::new(41,31)))
        $g.TranslateTransform(64,64)
        $g.RotateTransform(180)
        $pen.Dispose()
    }
    $memory = [IO.MemoryStream]::new()
    $bitmap.Save($memory,[Drawing.Imaging.ImageFormat]::Png)
    $bin.Write([byte]($n%256))
    $bin.Write([byte]($n%256))
    $bin.Write([uint16]0)
    $bin.Write([uint16]1)
    $bin.Write([uint16]32)
    $bin.Write([int]$memory.Length)
    $bin.Write([int]$offset)
    $images += ,$memory.ToArray()
    $offset += $memory.Length
    $memory.Dispose()
    $fill.Dispose()
    $path.Dispose()
    $g.Dispose()
    $bitmap.Dispose()
}
foreach ($png in $images) { $bin.Write([byte[]]$png) }
$bin.Dispose()
