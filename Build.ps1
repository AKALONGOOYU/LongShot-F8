param([switch]$Test, [switch]$DesktopTest)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Windows x64 and .NET Framework 4.8 are required.' }
New-Item -ItemType Directory -Force bin | Out-Null
$common = @('/nologo','/resource:Logo.png','/platform:x64','/unsafe','/optimize+','/codepage:65001','/warnaserror+')
$source = @('LongShot.cs','Joiner.cs','Overlay.cs','Preferences.cs')
& $compiler @common /target:winexe /win32icon:Scroll.ico /out:bin\LongShot.exe @source
if ($LASTEXITCODE) { throw 'Application build failed' }
if ($Test -or $DesktopTest) {
    & $compiler @common /target:exe /main:Regression /out:bin\Regression.exe @source Checks.cs Test.cs Regression.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    $flags = @()
    if ($DesktopTest) { $flags += '--desktop' }
    & .\bin\Regression.exe @flags
    if ($LASTEXITCODE) { throw 'Regression test failed' }
}
Get-Item bin\LongShot.exe | Select-Object Name, Length, LastWriteTime
