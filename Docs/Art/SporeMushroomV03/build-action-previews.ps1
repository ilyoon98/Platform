Add-Type -AssemblyName System.Drawing
$generated='C:/Users/imtl/.codex/generated_images/01a0f10f-dd04-7d21-b0e3-5c3f145c529b'
$baseline=[Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'IdleOutlineReview/fullframe/idle_00.png'))
$palette=@(0x260a2b,0x4e265c,0x81518e,0x98639e,0xffdb77,0xffd500,0xffebcf,0xc4a78f)
foreach($action in @('walk','attack')){
 $name=if($action -eq 'walk'){'WalkReview'}else{'AttackReview'}
 $file=if($action -eq 'walk'){'exec-cff988c5-bb66-4397-b9ff-9abf2a808b4f.png'}else{'exec-b4040069-477e-4ded-9650-2d2c5793411f.png'}
 $image=[Drawing.Bitmap]::new((Join-Path $generated $file))
 $shiftY=if($action -eq 'attack'){3}else{2};$shiftX=if($action -eq 'attack'){1}else{0}
 $order=if($action -eq 'walk'){@(0,1,2,3,4,5)}else{@(-1,1,2,3,4,5,-1)}
 $root=Join-Path $PSScriptRoot $name
 New-Item -ItemType Directory -Force $root,(Join-Path $root 'fullframe') | Out-Null
 $sheet=[Drawing.Bitmap]::new(($order.Count*32),32)
 $contact=[Drawing.Bitmap]::new(($order.Count*128),128)
 $data=@(); $bounds=@()
 for($i=0;$i -lt $order.Count;$i++){
  $cell=$order[$i];$frame=[Drawing.Bitmap]::new(32,32)
  $pixels=[System.Collections.Generic.List[int]]::new();$minX=32;$minY=32;$maxX=-1;$maxY=-1
  for($y=0;$y -lt 32;$y++){for($x=0;$x -lt 32;$x++){
   $c=[Drawing.Color]::Transparent
   if($cell -lt 0){$c=$baseline.GetPixel($x,$y)}elseif($y -ge $shiftY -and $x -ge $shiftX){
    $sx=[int][Math]::Floor((($cell%3)+($x-$shiftX+.5)/32)*($image.Width/3))
    $sy=[int][Math]::Floor(([Math]::Floor($cell/3)+($y-$shiftY+.5)/32)*($image.Height/2))
    $c=$image.GetPixel($sx,$sy)
    if($c.G -gt 145 -and $c.B -gt 145 -and $c.R -lt 110){$c=[Drawing.Color]::Transparent}
   }
   if($c.A -lt 128){$c=[Drawing.Color]::Transparent;$rgb=0xffffff;$display=[Drawing.Color]::White}
   else {
    $best=0;$distance=[int]::MaxValue
    foreach($candidate in $palette){$r=[int]$c.R-($candidate -shr 16);$g=[int]$c.G-(($candidate -shr 8)-band 255);$b=[int]$c.B-($candidate-band 255);$d=$r*$r+$g*$g+$b*$b;if($d -lt $distance){$distance=$d;$best=$candidate}}
    $rgb=$best;$c=[Drawing.Color]::FromArgb(255,($best-shr 16),(($best-shr 8)-band 255),($best-band 255));$display=$c
    $minX=[Math]::Min($minX,$x);$maxX=[Math]::Max($maxX,$x);$minY=[Math]::Min($minY,$y);$maxY=[Math]::Max($maxY,$y)
   }
   $pixels.Add($rgb);$frame.SetPixel($x,$y,$c);$sheet.SetPixel($i*32+$x,$y,$c)
   for($dy=0;$dy -lt 4;$dy++){for($dx=0;$dx -lt 4;$dx++){$contact.SetPixel($i*128+$x*4+$dx,$y*4+$dy,$display)}}
  }}
  $frame.Save((Join-Path $root ('fullframe/{0}_{1:00}.png' -f $action,$i)),[Drawing.Imaging.ImageFormat]::Png)
  $data+=,@($pixels.ToArray());$bounds+=,[ordered]@{frame=$i;bounds=@($minX,$minY,$maxX,$maxY)};$frame.Dispose()
 }
 $sheet.Save((Join-Path $root 'spritesheet.png'),[Drawing.Imaging.ImageFormat]::Png)
 $contact.Save((Join-Path $root 'contact-sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
 $data | ConvertTo-Json -Depth 4 -Compress | Set-Content (Join-Path $PSScriptRoot ($action+'-pixels.tmp.json'))
 Write-Output $action; $bounds | ConvertTo-Json -Compress
 $image.Dispose();$sheet.Dispose();$contact.Dispose()
}
$baseline.Dispose()

