param([string]$Encoder="D:\Program Files\JianyingPro\11.9.3.14945\ffmpeg.exe")
$ErrorActionPreference="Continue"
Set-Location -LiteralPath (Join-Path $PSScriptRoot "../..")
$music="shared-assets/Tide/Score"
$out="builds/Tide"
if ((Get-ChildItem "$out/film" -Filter 'Reel*.jpg').Count -ne 720) {throw "Render PostalReel.Render first"}
$graph=@"
[0:v]scale=1728:864:out_range=tv,setsar=1,format=yuv420p,fade=in:d=0.38,fade=out:st=29.15:d=0.85[v0];
[1:v]scale=950:422,pad=1728:864:(ow-iw)/2:(oh-ih)/2:color=0x10243B,setsar=1,format=yuv420p,fade=in:d=0.42,fade=out:st=4.0:d=0.7[v1];
[v0][v1]concat=n=2:v=1:a=0[v];
[2:a]atrim=0:10,afade=t=in:d=0.25,afade=t=out:st=7.9:d=2.1,volume=0.64[m1];
[3:a]adelay=9000|9000,volume=0.97[m2];
[4:a]adelay=1900|1900,volume=0.70[m3];
[5:a]adelay=4700|4700,volume=0.76[m4];
[6:a]adelay=7000|7000,volume=0.74[m5];
[7:a]adelay=8960|8960,volume=0.65[m6];
[8:a]adelay=15100|15100,volume=1.15[m7];
[m1][m2][m3][m4][m5][m6][m7]amix=inputs=7:duration=longest:normalize=0,alimiter=limit=0.93:level=0,aresample=48000[a]
"@
& $Encoder -hide_banner -loglevel error -y -framerate 24 -i "$out/film/Reel%04d.jpg" -loop 1 -framerate 24 -t 4.8 -i "shared-assets/Tide/Print/title.png" -i "$music/watch.wav" -i "$music/return.wav" -i "$music/mio.wav" -i "$music/aoi.wav" -i "$music/fold.wav" -i "$music/punch.wav" -i "$music/shore.wav" -filter_complex $graph -map "[v]" -map "[a]" -c:v h264_nvenc -preset p5 -rc vbr -cq 17 -b:v 9M -maxrate 18M -bufsize 28M -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart -metadata title="Echoes of a Century / The Tide Post Office" -metadata artist="Pasukalu" "$out/Tide-Post.mp4"
if($LASTEXITCODE -ne 0){throw "Encode failed"}
& $Encoder -hide_banner -i "$out/Tide-Post.mp4" -f null - 2>&1 | Out-File "$out/movie-check.log" -Encoding utf8
if($LASTEXITCODE -ne 0){throw "Decode failed"}
Get-Item "$out/Tide-Post.mp4" | Select-Object Name,Length
