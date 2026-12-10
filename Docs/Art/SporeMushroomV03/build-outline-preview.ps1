Add-Type -AssemblyName System.Drawing
$root = Join-Path $PSScriptRoot 'IdleOutlineReview'
New-Item -ItemType Directory -Force $root,(Join-Path $root 'fullframe'),(Join-Path $root 'keyframe') | Out-Null
$source = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'Review/idle-32.png'))
$gen = 'C:/Users/imtl/.codex/generated_images/01a0f10f-dd04-7d21-b0e3-5c3f145c529b'
$keys = [Drawing.Bitmap]::new((Join-Path $gen 'exec-cbff3e31-775b-4c5c-a7a0-bb841c9c4abc.png'))
$between = [Drawing.Bitmap]::new((Join-Path $gen 'exec-25eb9706-d86e-43c2-bd78-3bda5232a8ef.png'))
$ki = @(0,2,4,6)
$bi = @(1,3,5)
$sheet = [Drawing.Bitmap]::new(256,32)
$contact = [Drawing.Bitmap]::new(1024,128)
$g = [Drawing.Graphics]::FromImage($contact)
$g.Clear([Drawing.Color]::White)
$g.Dispose()
$data = @()
$bounds = @()
for($i=0;$i -lt 8;$i++) {
  $frame = [Drawing.Bitmap]::new(32,32,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
  if($i -eq 7) { $img=$keys; $cols=2; $rows=2; $cell=0 }
  elseif($ki -contains $i) { $img=$keys; $cols=2; $rows=2; $cell=[Array]::IndexOf($ki,$i) }
  else { $img=$between; $cols=2; $rows=2; $cell=[Array]::IndexOf($bi,$i) }
  $cw=$img.Width/$cols; $ch=$img.Height/$rows
  $pixels = [System.Collections.Generic.List[int]]::new()
  $minX=32; $minY=32; $maxX=-1; $maxY=-1
  for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){
    $sampleX=$x; if(($cell % 2) -eq 1){$sampleX=$x-1}; $sx=[int][Math]::Floor((($cell % $cols)+($sampleX+0.5)/32)*$cw)
    $sampleY=$y-2; $sy=[int][Math]::Floor(([Math]::Floor($cell/$cols)+($sampleY+0.5)/32)*$ch)
    $c=[Drawing.Color]::Transparent; if($sampleY -ge 0 -and $sampleX -ge 0){$c=$img.GetPixel($sx,$sy)}
    if($c.A -lt 128){$c=[Drawing.Color]::Transparent}
    else {$c=[Drawing.Color]::FromArgb(255,$c.R,$c.G,$c.B); $minX=[Math]::Min($minX,$x); $maxX=[Math]::Max($maxX,$x); $minY=[Math]::Min($minY,$y); $maxY=[Math]::Max($maxY,$y)}
    $frame.SetPixel($x,$y,$c); $sheet.SetPixel($i*32+$x,$y,$c)
    if($c.A -eq 0){$rgb=16777215; $cc=[Drawing.Color]::White}else{$rgb=([int]$c.R -shl 16) -bor ([int]$c.G -shl 8) -bor [int]$c.B; $cc=$c}
    $pixels.Add($rgb)
    for($dy=0;$dy -lt 4;$dy++){for($dx=0;$dx -lt 4;$dx++){$contact.SetPixel(($i%8)*128+$x*4+$dx,[int][Math]::Floor($i/8)*128+$y*4+$dy,$cc)}}
  }}
  $file=Join-Path $root ('fullframe/idle_{0:00}.png' -f $i)
  $frame.Save($file,[Drawing.Imaging.ImageFormat]::Png)
  if($ki -contains $i){Copy-Item $file (Join-Path $root ('keyframe/idle_{0:00}.png' -f $i))}
  $data+=,@($pixels.ToArray())
  $bounds+=,[ordered]@{frame=$i; bounds=@($minX,$minY,$maxX,$maxY)}
  $frame.Dispose()
}
$sheet.Save((Join-Path $root 'spritesheet.png'),[Drawing.Imaging.ImageFormat]::Png)
$contact.Save((Join-Path $root 'contact-sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
$data | ConvertTo-Json -Depth 4 -Compress | Set-Content (Join-Path $PSScriptRoot 'outline-pixels.tmp.json')
$bounds | ConvertTo-Json -Compress
$source.Dispose(); $keys.Dispose(); $between.Dispose(); $sheet.Dispose(); $contact.Dispose()




