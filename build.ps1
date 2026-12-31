$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
foreach ($dir in @('artifacts','artifacts\brand','dist')) {
    if (!(Test-Path -LiteralPath $dir)) {New-Item -ItemType Directory -Path $dir | Out-Null}
}
& $csc /nologo /codepage:65001 /optimize+ /out:artifacts\icon.exe src\Art.cs tests\Icon.cs
if($LASTEXITCODE){throw 'Icon compiler error'}
& .\artifacts\icon.exe artifacts\app.ico artifacts\brand
if($LASTEXITCODE){throw 'Icon creation failed'}
& $csc /nologo /warn:4 /warnaserror+ /optimize+ /platform:x64 /target:winexe /codepage:65001 /win32icon:artifacts\app.ico /win32manifest:src\app.manifest /out:dist\PureLayer.exe src\*.cs
if($LASTEXITCODE){throw 'Release compiler error'}
Get-Item -LiteralPath .\dist\PureLayer.exe | Select-Object FullName,Length
