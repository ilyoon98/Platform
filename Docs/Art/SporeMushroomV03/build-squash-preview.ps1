Add-Type -AssemblyName System.Drawing
$root = Join-Path $PSScriptRoot 'IdleSquashReview'
New-Item -ItemType Directory -Force $root,(Join-Path $root 'fullframe'),(Join-Path $root 'keyframe') | Out-Null
$source = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'Review/idle-32.png'))
$gen = 'C:/Users/imtl/.codex/generated_images/01a0f10f-dd04-7d21-b0e3-5c3f145c529b'
$keys = [Drawing.Bitmap]::new((Join-Path $gen 'exec-aeedc63d-18c1-4766-8ab0-a8450fe65f6e.png'))
$between = [Drawing.Bitmap]::new((Join-Path $gen 'exec-ca328e5d-9ad0-4b44-9da3-e74ebe860732.png'))
$ki = @(2,5,8,11)
$bi = @(1,3,4,6,7,9,10,12)
$sheet = [Drawing.Bitmap]::new(448,32)
$contact = [Drawing.Bitmap]::new(896,256)
$g = [Drawing.Graphics]::FromImage($contact)
$g.Clear([Drawing.Color]::White)
$g.Dispose()
$data = @()
$bounds = @()
for($i=0;$i -lt 14;$i++) {
  $frame = [Drawing.Bitmap]::new(32,32,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
  if($i -eq 0 -or $i -eq 13) { $img=$source; $cols=1; $rows=1; $cell=0 }
  elseif($ki -contains $i) { $img=$keys; $cols=2; $rows=2; $cell=[Array]::IndexOf($ki,$i) }
  else { $img=$between; $cols=4; $rows=2; $cell=@(0,1,2,5,7,6,7,0)[[Array]::IndexOf($bi,$i)] }
  $cw=$img.Width/$cols; $ch=$img.Height/$rows
  $pixels = [System.Collections.Generic.List[int]]::new()
  $minX=32; $minY=32; $maxX=-1; $maxY=-1
  for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){
    $sx=[int][Math]::Floor((($cell % $cols)+($x+0.5)/32)*$cw)
    $sampleY=$y; if($bi -contains $i){$sampleY=$y-1}; $sy=[int][Math]::Floor(([Math]::Floor($cell/$cols)+($sampleY+0.5)/32)*$ch)
    $c=[Drawing.Color]::Transparent; if($sampleY -ge 0){$c=$img.GetPixel($sx,$sy)}
    if($c.A -lt 128){$c=[Drawing.Color]::Transparent}
    else {$c=[Drawing.Color]::FromArgb(255,$c.R,$c.G,$c.B); $minX=[Math]::Min($minX,$x); $maxX=[Math]::Max($maxX,$x); $minY=[Math]::Min($minY,$y); $maxY=[Math]::Max($maxY,$y)}
    $frame.SetPixel($x,$y,$c); $sheet.SetPixel($i*32+$x,$y,$c)
    if($c.A -eq 0){$rgb=16777215; $cc=[Drawing.Color]::White}else{$rgb=([int]$c.R -shl 16) -bor ([int]$c.G -shl 8) -bor [int]$c.B; $cc=$c}
    $pixels.Add($rgb)
    for($dy=0;$dy -lt 4;$dy++){for($dx=0;$dx -lt 4;$dx++){$contact.SetPixel(($i%7)*128+$x*4+$dx,[int][Math]::Floor($i/7)*128+$y*4+$dy,$cc)}}
  }}
  $file=Join-Path $root ('fullframe/idle_{0:00}.png' -f $i)
  if($i -eq 0 -or $i -eq 13){Copy-Item (Join-Path $PSScriptRoot 'Review/idle-32.png') $file}else{$frame.Save($file,[Drawing.Imaging.ImageFormat]::Png)}
  if($ki -contains $i){Copy-Item $file (Join-Path $root ('keyframe/idle_{0:00}.png' -f $i))}
  $data+=,@($pixels.ToArray())
  $bounds+=,[ordered]@{frame=$i; bounds=@($minX,$minY,$maxX,$maxY)}
  $frame.Dispose()
}
$sheet.Save((Join-Path $root 'spritesheet.png'),[Drawing.Imaging.ImageFormat]::Png)
$contact.Save((Join-Path $root 'contact-sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
$data | ConvertTo-Json -Depth 4 -Compress | Set-Content (Join-Path $PSScriptRoot 'squash-pixels.tmp.json')
$bounds | ConvertTo-Json -Compress
$source.Dispose(); $keys.Dispose(); $between.Dispose(); $sheet.Dispose(); $contact.Dispose()





