# draws app.ico: run again only to change the icon
Add-Type -AssemblyName System.Drawing
$sizes=16,24,32,48,64,256; $png=@()
foreach($n in $sizes){
  $b=New-Object Drawing.Bitmap $n,$n; $g=[Drawing.Graphics]::FromImage($b); $k=$n/32.0
  $g.Clear([Drawing.Color]::FromArgb(7,9,12)); $c='#30D678','#30D678','#FFB828','#FF4242'
  for($i=0;$i -lt 4;$i++){ $br=New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($c[$i])); $g.FillRectangle($br,[single](($i*7+3)*$k),[single]((21-$i*5)*$k),[single](5*$k),[single]((7+$i*5)*$k)) }
  $m=New-Object IO.MemoryStream; $b.Save($m,[Drawing.Imaging.ImageFormat]::Png); $png+=,$m.ToArray() }
$f=[IO.File]::Create("$PSScriptRoot\app.ico"); $w=New-Object IO.BinaryWriter $f
$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$sizes.Count); $at=6+16*$sizes.Count
for($i=0;$i -lt $sizes.Count;$i++){ $s=$sizes[$i]%256; $w.Write([byte]$s);$w.Write([byte]$s);$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$png[$i].Length);$w.Write([uint32]$at);$at+=$png[$i].Length }
foreach($p in $png){$w.Write($p)}; $w.Close()
