$ErrorActionPreference = 'Stop'
$dir = 'C:\Users\NAVI\Documents\scrcpy-win64-v5.0.1'

# 1) ps1 -> UTF-8 with BOM (so Cyrillic works in Windows PowerShell 5.1)
$ps1 = Join-Path $dir 'phone-wifi.ps1'
$text = [IO.File]::ReadAllText($ps1, [Text.Encoding]::UTF8)
[IO.File]::WriteAllText($ps1, $text, (New-Object Text.UTF8Encoding($true)))

# 2) scrcpy.png -> phone.ico (PNG-compressed ICO, Vista+)
Add-Type -AssemblyName System.Drawing
$png = Join-Path $dir 'scrcpy.png'
$img = [System.Drawing.Image]::FromFile($png)
$bmp = New-Object System.Drawing.Bitmap 256, 256
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = 'HighQualityBicubic'
$g.DrawImage($img, 0, 0, 256, 256)
$g.Dispose()
$img.Dispose()

$ms = New-Object IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
$data = $ms.ToArray()
$ms.Dispose()

$out = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter($out)
$w.Write([UInt16]0)      # reserved
$w.Write([UInt16]1)      # type = icon
$w.Write([UInt16]1)      # count
$w.Write([Byte]0)        # width 256
$w.Write([Byte]0)        # height 256
$w.Write([Byte]0)        # colors
$w.Write([Byte]0)        # reserved
$w.Write([UInt16]1)      # planes
$w.Write([UInt16]32)     # bpp
$w.Write([UInt32]$data.Length)
$w.Write([UInt32]22)     # offset
$w.Write($data)
$w.Flush()
[IO.File]::WriteAllBytes((Join-Path $dir 'phone.ico'), $out.ToArray())
$w.Dispose(); $out.Dispose()

Write-Output ('ico size: ' + (Get-Item (Join-Path $dir 'phone.ico')).Length)
