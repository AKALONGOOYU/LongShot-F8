$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
& "$PSScriptRoot\Build.ps1" -Test
$exe = Get-Item bin\LongShot.exe
$version = $exe.VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+(-beta\.\d+)?$') { throw "Unexpected version $version" }
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") { throw 'Version and tag do not match' }
New-Item -ItemType Directory -Force dist | Out-Null
$name = "LongShot-F8-v$version-win-x64.zip"
Compress-Archive -LiteralPath $exe.FullName,LICENSE,README.md,README.en.md,CHANGELOG.md,docs -DestinationPath "dist\$name" -Force
$sum = (Get-FileHash "dist\$name" -Algorithm SHA256).Hash.ToLowerInvariant()
"$sum  $name" | Set-Content dist\SHA256SUMS.txt -Encoding ascii
Get-Content dist\SHA256SUMS.txt
