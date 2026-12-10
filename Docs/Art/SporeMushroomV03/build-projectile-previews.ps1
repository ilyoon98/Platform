Add-Type -AssemblyName System.Drawing
$gen='C:/Users/imtl/.codex/generated_images/01a0f10f-dd04-7d21-b0e3-5c3f145c529b'
$palette=@(0x260a2b,0x4e265c,0x81518e,0xffdb77,0xffd500,0xffebcf)
foreach($action in @('flight','impact')){
 $size=if($action -eq 'flight'){8}else{16}
 $filename=if($action -eq 'flight'){'exec-5ab46f4f-2b32-4590-a34e-21d2483fc7f3.png'}else{'exec-0b0d6d18-e07b-4a51-939c-4ecd7116690e.png'}
 $src=[Drawing.Bitmap]::new((Join-Path $gen $filename))
 $root=Join-Path $PSScriptRoot ('ProjectileReview/'+$action)
 New-Item -ItemType Directory -Force $root,(Join-Path $root 'frames') | Out-Null
 $sheet=[Drawing.Bitmap]::new(($size*4),$size);$contact=[Drawing.Bitmap]::new(512,128)
 $data=@();$coverage=@()
 for($f=0;$f -lt 4;$f++){
  $frame=[Drawing.Bitmap]::new($size,$size);$pixels=[System.Collections.Generic.List[int]]::new();$count=0
  for($y=0;$y -lt $size;$y++){for($x=0;$x -lt $size;$x++){
   $inset=0;$span=1;if($action -eq 'flight'){$inset=0;$span=1};$sx=[int][Math]::Floor((($f%2)+$inset+$span*($x+.5)/$size)*($src.Width/2));$sy=[int][Math]::Floor(([Math]::Floor($f/2)+$inset+$span*($y+.5)/$size)*($src.Height/2))
   $c=$src.GetPixel($sx,$sy)
   if($c.G -gt 140 -and $c.B -gt 140 -and $c.R -lt 120){$c=[Drawing.Color]::Transparent;$rgb=0xffffff;$show=[Drawing.Color]::White}
   else{
    $count++;$dist=[int]::MaxValue;$best=0
    foreach($p in $palette){$r=[int]$c.R-($p-shr 16);$g=[int]$c.G-(($p-shr 8)-band 255);$b=[int]$c.B-($p-band 255);$d=$r*$r+$g*$g+$b*$b;if($d -lt $dist){$dist=$d;$best=$p}}
    $rgb=$best;$c=[Drawing.Color]::FromArgb(255,($best-shr 16),(($best-shr 8)-band 255),($best-band 255));$show=$c
   }
   $frame.SetPixel($x,$y,$c);$sheet.SetPixel($f*$size+$x,$y,$c);$pixels.Add($rgb)
   $scale=128/$size;for($dy=0;$dy -lt $scale;$dy++){for($dx=0;$dx -lt $scale;$dx++){$contact.SetPixel($f*128+$x*$scale+$dx,$y*$scale+$dy,$show)}}
  }}
  $frame.Save((Join-Path $root ('frames/{0}_{1:00}.png' -f $action,$f)),[Drawing.Imaging.ImageFormat]::Png);$frame.Dispose();$data+=,@($pixels.ToArray());$coverage+=$count
 }
 $sheet.Save((Join-Path $root 'spritesheet.png'),[Drawing.Imaging.ImageFormat]::Png);$contact.Save((Join-Path $root 'contact-sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
 $data | ConvertTo-Json -Depth 4 -Compress | Set-Content (Join-Path $PSScriptRoot ($action+'-pixels.tmp.json'))
 Write-Output "$action $size x $size coverage: $coverage"
 $src.Dispose();$sheet.Dispose();$contact.Dispose()
}


