$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
& "$PSScriptRoot\Build.ps1" -Test
$exe = Get-Item bin\LongShot.exe
$version = $exe.VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+(-beta\.\d+)?$') { throw "Unexpected version $version" }
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") { throw 'Version and tag do not match' }

# Pin a specific official distribution. Refuse to extract or run any other bytes.
$wix = Join-Path $PSScriptRoot 'bin/wix314'
$archive = Join-Path $PSScriptRoot 'bin/wix314.zip'
$expected = '6AC824E1642D6F7277D0ED7EA09411A508F6116BA6FAE0AA5F2C7DAA2FF43D31'
if (!(Test-Path $archive) -or (Get-FileHash $archive).Hash -ne $expected) {
    Invoke-WebRequest 'https://github.com/wixtoolset/wix3/releases/download/wix3141rtm/wix314-binaries.zip' -OutFile $archive -TimeoutSec 180
}
if ((Get-FileHash $archive).Hash -ne $expected) { throw 'WiX checksum mismatch' }
Expand-Archive -LiteralPath $archive -DestinationPath $wix -Force
New-Item -ItemType Directory -Force dist | Out-Null
$stem = "LongShot-F8-v$version-win-x64"
$zip = "$stem-portable.zip"
$msi = "$stem-setup.msi"
# MSI only compares three numeric fields. Keep beta releases below stable.
$numbers = $version.Split('-')[0].Split('.')
$stage = if ($version.Contains('-beta.')) { [int]$version.Split('.')[-1] } else { 99 }
if ($version.Contains('-beta.') -and $stage -ge 99) { throw 'Beta index too large' }
$msiVersion = '{0}.{1}.{2}' -f $numbers[0],$numbers[1],([int]$numbers[2]*100+$stage)
& "$wix\candle.exe" -nologo "-dMsiVersion=$msiVersion" -out bin\Installer.wixobj Installer.wxs
if ($LASTEXITCODE) { throw 'WiX compile failed' }
& "$wix\light.exe" -nologo -spdb -out "dist\$msi" bin\Installer.wixobj
if ($LASTEXITCODE) { throw 'WiX link failed' }

# Administrative extraction verifies the payload without installing it.
$extract = Join-Path $PSScriptRoot ('bin/msi-test-' + [guid]::NewGuid().ToString('N'))
$proc = Start-Process msiexec.exe -ArgumentList "/a ""$PSScriptRoot\dist\$msi"" /qn TARGETDIR=""$extract"" /l*v ""$PSScriptRoot\bin\msi-test.log""" -Wait -PassThru -WindowStyle Hidden
if ($proc.ExitCode) { throw "MSI extraction failed $($proc.ExitCode)" }
$payload = @(Get-ChildItem -LiteralPath $extract -Recurse -File -Filter LongShot.exe)
if ($payload.Count -ne 1 -or (Get-FileHash $payload[0].FullName).Hash -ne (Get-FileHash $exe.FullName).Hash) { throw 'MSI payload mismatch' }
Compress-Archive -LiteralPath $exe.FullName,LICENSE,README.md,README.en.md,CHANGELOG.md,CONTRIBUTING.md,Logo.png,Settings-zh.png,Settings-en.png,Demo.gif -DestinationPath "dist\$zip" -Force
$zipTest = Join-Path $extract 'portable'
Expand-Archive -LiteralPath "dist\$zip" -DestinationPath $zipTest
if ((Get-FileHash "$zipTest\LongShot.exe").Hash -ne (Get-FileHash $exe.FullName).Hash) { throw 'ZIP payload mismatch' }
$lines = foreach ($name in @($msi,$zip)) {
    $sum = (Get-FileHash "dist\$name" -Algorithm SHA256).Hash.ToLowerInvariant()
    "$sum  $name"
}
$lines | Set-Content dist\SHA256SUMS.txt -Encoding ascii
Get-Content dist\SHA256SUMS.txt
