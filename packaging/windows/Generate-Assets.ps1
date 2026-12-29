$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$output=Join-Path $PSScriptRoot 'Assets'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$images=@{}
$art=[Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'Artwork\mikro-controller-transparent-v2.png'))
try{foreach($size in @(16,24,32,44,48,50,64,128,150,256)){
 $bitmap=New-Object Drawing.Bitmap($size,$size);$graphics=[Drawing.Graphics]::FromImage($bitmap)
 try{
  $graphics.Clear([Drawing.Color]::Transparent)
  $graphics.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
  $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $graphics.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
  $ratio=[Math]::Min($size/$art.Width,$size/$art.Height)
  $width=[single]($art.Width*$ratio);$height=[single]($art.Height*$ratio)
  $graphics.DrawImage($art,[single](($size-$width)/2),[single](($size-$height)/2),$width,$height)
  $memory=New-Object IO.MemoryStream
  try{$bitmap.Save($memory,[Drawing.Imaging.ImageFormat]::Png);$images[$size]=$memory.ToArray()}finally{$memory.Dispose()}
  if($size -in @(44,50,150)){[IO.File]::WriteAllBytes((Join-Path $output "Logo$size.png"),$images[$size])}
 }finally{$graphics.Dispose();$bitmap.Dispose()}
}}finally{$art.Dispose()}
# Standard format conversion of the selected generated artwork, preserving alpha.
$frames=@(16,24,32,48,64,128,256)
$stream=New-Object IO.MemoryStream;$writer=New-Object IO.BinaryWriter($stream)
try{
 $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$frames.Count);$offset=6+16*$frames.Count
 foreach($size in $frames){
  $dimension=if($size -eq 256){0}else{$size};$writer.Write([byte]$dimension);$writer.Write([byte]$dimension);$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$images[$size].Length);$writer.Write([uint32]$offset);$offset+=$images[$size].Length
 }
 foreach($size in $frames){$writer.Write([byte[]]$images[$size])}
 $writer.Flush();[IO.File]::WriteAllBytes((Join-Path $output 'App.ico'),$stream.ToArray())
}finally{$writer.Dispose();$stream.Dispose()}
