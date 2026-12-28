$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$cc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory bin -Force | Out-Null
& $cc /nologo /out:bin\Artwork.exe Artwork.cs
if ($LASTEXITCODE) { throw 'Cannot build artwork tool' }
& .\bin\Artwork.exe
if ($LASTEXITCODE) { throw 'Cannot render icon' }
& $cc /nologo /unsafe /optimize+ /codepage:65001 /resource:Logo.png /main:Showcase /out:bin\Showcase.exe /win32icon:Scroll.ico Showcase.cs Preferences.cs LongShot.cs Joiner.cs Overlay.cs
if ($LASTEXITCODE) { throw 'Cannot compile demo' }
& .\bin\Showcase.exe
if ($LASTEXITCODE) { throw 'Demo failed' }
Copy-Item -LiteralPath bin/zh.png -Destination Settings-zh.png -Force
Copy-Item -LiteralPath bin/en.png -Destination Settings-en.png -Force
& ffmpeg -hide_banner -loglevel error -y -framerate 12 -i 'bin/frames/%03d.png' -filter_complex 'split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle' -loop 0 Demo.gif
if ($LASTEXITCODE) { throw 'Install FFmpeg to render the GIF' }
