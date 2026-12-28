#requires -Version 7.4
# Produce matched release assets locally. This command does not publish them.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Push-Location -LiteralPath $root
try {
    $commit = git rev-parse --verify HEAD
    if ($LASTEXITCODE -or $commit -notmatch '^[0-9a-f]{40}$') { throw 'A Git checkout is required for packaging.' }
    $status = git status --porcelain --untracked-files=all
    if ($LASTEXITCODE -or $status) { throw 'Commit or set aside outstanding changes before packaging.' }
    $versionLine = Get-Content -LiteralPath BuildVersion.cs -Raw
    if ($versionLine -notmatch 'const string Number = "(\d+\.\d+\.\d+)"') { throw 'Invalid BuildVersion.cs' }
    $version = $Matches[1]
    $id = "ApexMovement-v$version"
    $stage = Join-Path $root ("artifacts/packages/" + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($stage)
    $src = Join-Path $stage 'source'
    $zip = Join-Path $stage "$id-source.zip"
    $win = Join-Path $stage "ApexMovement.exe"
    $paths = git -c core.quotepath=false ls-tree --name-only -r $commit
    if ($LASTEXITCODE -or !$paths) { throw 'Cannot read source file list' }
    $private = '(^|/)(Recordings|logs|artifacts|node_modules|\.git|bin|obj)/|(^|/)(ApexMovement(\.(bindings|preferences|tap|profile))?\.json|ApexMovement\.profile\.html|Clip-[^/]+\.(html|json)|\.env.*)$|\.(log|pdb|exe|dll|pfx|key|zip|bak|tmp)$'
    if ($paths -match $private) { throw 'Check source tree for runtime files, keys or binaries.' }
    git archive --format=zip -o $zip $commit
    if ($LASTEXITCODE) { throw 'Source export failed' }
    Expand-Archive -LiteralPath $zip -DestinationPath $src
    $exported = Get-ChildItem -LiteralPath $src -File -Force -Recurse | ForEach-Object {
        [IO.Path]::GetRelativePath($src,$_.FullName).Replace('\','/')
    }
    if (Compare-Object $paths $exported) { throw 'Export does not contain exactly the tracked files.' }
    & "$src/build.ps1"
    & "$src/tests/run.ps1"
    $bin = Join-Path $src 'artifacts/single'
    $published = @(Get-ChildItem -LiteralPath $bin -Force)
    if ($published.Count -ne 1 -or $published[0].Name -cne 'ApexMovement.exe') {
        throw 'Expected a single Windows executable.'
    }
    if ($published[0].VersionInfo.FileVersion -ne "$version.0") { throw 'Executable version mismatch' }
    Copy-Item -LiteralPath $published[0].FullName -Destination $win
    if ((Get-FileHash $published[0].FullName).Hash -ne (Get-FileHash $win).Hash) { throw 'Executable copy failed' }
    Set-Content -LiteralPath "$stage/commit.txt" -Value $commit -Encoding ascii
    Get-FileHash -LiteralPath $zip,$win | ForEach-Object {
        $_.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($_.Path)
    } | Set-Content -LiteralPath "$stage/SHA256SUMS.txt" -Encoding ascii
    Write-Host "Verified $($paths.Count) source files and one Windows executable."
    Write-Host "Verified release assets: $stage"
} finally { Pop-Location }
