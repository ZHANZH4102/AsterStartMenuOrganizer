Add-Type -AssemblyName System.Drawing
$img=[Drawing.Image]::FromFile((Join-Path $PSScriptRoot ../assets/Aster.png))
$sizes=16,20,24,32,40,48,64,96,128,256
$writer=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot ../assets/Aster.ico)))
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
$blocks=@()
foreach($n in $sizes){
 $bmp=[Drawing.Bitmap]::new($n,$n)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.InterpolationMode='HighQualityBicubic'
 $g.DrawImage($img,0,0,$n,$n)
 $m=[IO.MemoryStream]::new()
 $bmp.Save($m,[Drawing.Imaging.ImageFormat]::Png)
 $blocks+=,$m.ToArray()
 $writer.Write([byte]($n%256));$writer.Write([byte]($n%256));$writer.Write([uint16]0)
 $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([int]$m.Length);$writer.Write([int]$offset)
 $offset+=$m.Length
 $g.Dispose();$bmp.Dispose();$m.Dispose()
}
foreach($b in $blocks){$writer.Write([byte[]]$b)}
$writer.Dispose();$img.Dispose()
