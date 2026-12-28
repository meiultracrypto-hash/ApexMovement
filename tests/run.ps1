#requires -Version 7.4
param([switch]$Desktop, [switch]$Browser)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$bin = Join-Path $root 'artifacts/single'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$work = Join-Path $root ('artifacts/tests/' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($work)
Write-Host "Isolated test directory $work"
Copy-Item -LiteralPath "$bin/ApexMovement.exe" -Destination $work
# Select the legacy writable data location for isolated test fixtures.
[void][IO.Directory]::CreateDirectory("$work/Recordings")
function Build-Test([string]$target, [string[]]$sources) {
    & $csc /nologo /codepage:65001 /platform:x86 /r:ApexMovement.exe "/out:$target.exe" @sources
    if ($LASTEXITCODE) { throw "$target compilation failed" }
}
Push-Location -LiteralPath $work
try {
    Build-Test Bundle @("$PSScriptRoot\Bundle.cs")
    & .\Bundle.exe "$root"
    if ($LASTEXITCODE) { throw 'Single file asset verification failed' }
    # Exercise the English default first. Preserve the original Chinese regression suite.
    Build-Test Demo @("$PSScriptRoot\Demo.cs")
    & .\Demo.exe en
    if ($LASTEXITCODE) { throw 'English demo failed' }
    '{"Language":"zh-CN"}' | Set-Content ApexMovement.preferences.json -Encoding utf8NoBOM
    foreach ($name in 'Rules','Storage','Demo','Archive') {
        Build-Test $name @("$PSScriptRoot\$name.cs")
        & ".\$name.exe"
        if ($LASTEXITCODE) { throw "$name failed" }
    }
    if ($Desktop -or $Browser) {
        @{
            LoadedCategory='joao7yt'; LoadedKeyboard='fps'; LoadedStyle='clean-black_clean-white'
            X=100; Y=100; MouseSensitivity=50; ScrollHold=50; UpdateInterval=33
        } | ConvertTo-Json | Set-Content -LiteralPath ApexMovement.json -Encoding utf8
        Build-Test Test @("$PSScriptRoot\Test.cs","$PSScriptRoot\TrainingTests.cs")
        '{"Language":"en"}' | Set-Content ApexMovement.preferences.json -Encoding utf8NoBOM
        Build-Test GameFixture @("$PSScriptRoot\GameFixture.cs")
        Build-Test Launch @("$PSScriptRoot\Launch.cs")
        & .\Launch.exe
        $code = $LASTEXITCODE
        if (Test-Path -LiteralPath 'test.log') { Get-Content -LiteralPath test.log }
        if ($code -or !(Test-Path -LiteralPath 'test.log') -or (Get-Content -LiteralPath test.log -Tail 1) -ne 'PASS') {
            throw 'Native desktop tests failed'
        }
    }
    if ($Browser) {
        & node "$PSScriptRoot\ui.cjs"
        if ($LASTEXITCODE) { throw 'HTML review tests failed' }
    }
} finally { Pop-Location }
