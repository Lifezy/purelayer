param([switch]$Stress)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

& (Join-Path $root 'build.ps1')
if ($LASTEXITCODE) { throw 'build.ps1 failed' }

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$reports = Join-Path $root 'artifacts\reports'
$shots = Join-Path $root 'docs\screenshots'
foreach ($d in @($reports, $shots)) {
    if (!(Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

& $csc /nologo /warn:4 /warnaserror+ /codepage:65001 /optimize+ /platform:x64 /out:artifacts\fixtures.exe tests\Fixtures.cs
if ($LASTEXITCODE) { throw 'fixtures compile failed' }

& $csc /nologo /warn:4 /warnaserror+ /codepage:65001 /optimize+ /platform:x64 /win32manifest:src\app.manifest /out:artifacts\check.exe src\Platform.cs src\Xmp.cs src\Reader.cs src\Engine.cs tests\Check.cs tests\EdgeCases.cs
if ($LASTEXITCODE) { throw 'check compile failed' }

& $csc /nologo /warn:4 /warnaserror+ /codepage:65001 /optimize+ /platform:x64 /out:artifacts\uismoke.exe tests\UiSmoke.cs
if ($LASTEXITCODE) { throw 'uismoke compile failed' }

& $csc /nologo /warn:4 /warnaserror+ /codepage:65001 /optimize+ /platform:x64 /win32manifest:src\app.manifest /out:artifacts\probe.exe src\Platform.cs src\Xmp.cs src\Reader.cs tests\Probe.cs
if ($LASTEXITCODE) { throw 'probe compile failed' }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$runDir = Join-Path $root "artifacts\run-$stamp"
$fixArgs = @($runDir)
if ($Stress) { $fixArgs += '--stress' }
& .\artifacts\fixtures.exe @fixArgs
if ($LASTEXITCODE) { throw 'fixtures generation failed' }
Copy-Item -LiteralPath (Join-Path $root 'tests\samples\产品海报.psb') -Destination (Join-Path $runDir 'photoshop.psb')

$checkArgs = @($runDir, 'fixture.psd', 'fixture.psb', 'photoshop.psb')
if ($Stress) { $checkArgs += 'stress.psb' }
$checkOut = & .\artifacts\check.exe @checkArgs
$checkCode = $LASTEXITCODE
[System.IO.File]::WriteAllLines((Join-Path $reports 'check-report.txt'), [string[]]$checkOut, $utf8NoBom)
$checkOut | ForEach-Object { Write-Output $_ }
if ($checkCode -ne 0) { throw "check.exe failed with exit code $checkCode" }

$uiDir = Join-Path $root "artifacts\ui-$stamp"
New-Item -ItemType Directory -Path $uiDir -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $root 'tests\samples') -File | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $uiDir $_.Name)
}
$uiOut = & .\artifacts\uismoke.exe $uiDir
$uiCode = $LASTEXITCODE
[System.IO.File]::WriteAllLines((Join-Path $reports 'ui-report.txt'), [string[]]$uiOut, $utf8NoBom)
$uiOut | ForEach-Object { Write-Output $_ }
if ($uiCode -ne 0) { throw "uismoke.exe failed with exit code $uiCode" }

Get-ChildItem -LiteralPath $uiDir -Filter '*.png' | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $shots $_.Name) -Force
}

# Remove large stress sample and its outputs after test
if ($Stress) {
    foreach ($name in @('stress.psb', 'base-stress.psb', 'all-stress.psb')) {
        $p = Join-Path $runDir $name
        if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force }
    }
}
Write-Output "Run dir: $runDir"
Write-Output "UI dir:  $uiDir"
