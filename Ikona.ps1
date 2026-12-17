$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$frames = foreach($n in 16,20,24,32,40,48,64,96,128,256) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $dc=$visual.RenderOpen()
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($n/64.0,$n/64.0))
    $bg=[Windows.Media.LinearGradientBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#214B70'),[Windows.Media.ColorConverter]::ConvertFromString('#07172F'),65.0)
    $teal=[Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#55F2DE'))
    $dc.DrawRoundedRectangle($bg,$null,[Windows.Rect]::new(0,0,64,64),14,14)
    if($n -le 24) {
        $m='M4,16 H12 L18,28 24,16 H32 V48 H24 V30 L18,40 12,30 V48 H4 Z'
        $f='M36,16 H60 V24 H44 V28 H56 V36 H44 V48 H36 Z'
    } else {
        $dc.DrawRoundedRectangle($null,[Windows.Media.Pen]::new([Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#556CCEEB')),1.3),[Windows.Rect]::new(0.8,0.8,62.4,62.4),13.3,13.3)
        $m='M7,16 H14 L21,28 28,16 H35 V45 H28 V28 L21,39 14,28 V45 H7 Z'
        $f='M39,16 H58 L55,23 H46 V28 H55 V34.5 H46 V45 H39 Z'
        $dc.DrawGeometry($teal,$null,[Windows.Media.Geometry]::Parse('M7,49 H46 L43,52 H7 Z'))
    }
    $dc.DrawGeometry([Windows.Media.Brushes]::White,$null,[Windows.Media.Geometry]::Parse($m))
    $dc.DrawGeometry($teal,$null,[Windows.Media.Geometry]::Parse($f))
    $dc.Pop()
    $dc.Close()
    $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream=[IO.MemoryStream]::new()
    $png.Save($stream)
    [pscustomobject]@{Size=$n;Data=$stream.ToArray()}
    $stream.Dispose()
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot 'Host\MF.ico')))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$frames.Count)
    $offset=6+16*$frames.Count
    foreach($frame in $frames) {
        $writer.Write([byte]($frame.Size%256))
        $writer.Write([byte]($frame.Size%256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$frame.Data.Length)
        $writer.Write([uint32]$offset)
        $offset+=$frame.Data.Length
    }
    foreach($frame in $frames) { $writer.Write([byte[]]$frame.Data) }
} finally { $writer.Dispose() }
