# Draws TiaDark.ico: a light half moon on a dark blue tile, 16 to 256 px, PNG frames
Add-Type -AssemblyName System.Drawing
$sizes = 16,24,32,48,64,256; $pngs = @()
foreach ($s in $sizes) {
  $b = New-Object Drawing.Bitmap $s,$s; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $r = [single]($s*0.22); $e = [single]($s-1)
  $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = 2*$r; $p.AddArc(0,0,$d,$d,180,90); $p.AddArc($e-$d,0,$d,$d,270,90); $p.AddArc($e-$d,$e-$d,$d,$d,0,90); $p.AddArc(0,$e-$d,$d,$d,90,90); $p.CloseFigure()
  $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(43,52,82))),$p)
  $q = [single]($s*0.2); $w = [single]($s*0.6); $g.FillEllipse([Drawing.Brushes]::White,$q,$q,$w,$w); $i = [single]($s*0.05); $g.FillPie((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(59,123,234))),$q+$i,$q+$i,$w-2*$i,$w-2*$i,90,180)
  $g.Dispose(); $m = New-Object IO.MemoryStream; $b.Save($m,[Drawing.Imaging.ImageFormat]::Png); $pngs += ,$m.ToArray() }
$o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o; $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6+16*$sizes.Count
for ($k=0; $k -lt $sizes.Count; $k++) { $z = $sizes[$k] % 256; $w.Write([byte]$z); $w.Write([byte]$z); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$k].Length); $w.Write([uint32]$at); $at += $pngs[$k].Length }
foreach ($x in $pngs) { $w.Write([byte[]]$x) }; [IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'TiaDark.ico'), $o.ToArray())
