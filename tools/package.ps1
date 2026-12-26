#requires -Version 7.4
# Local inspection only. Never creates tags, remotes or GitHub releases.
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
    $id = "ApexMovement-v$version-local.$($commit.Substring(0,8))"
    $stage = Join-Path $root ("artifacts/packages/" + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($stage)
    $src = Join-Path $stage 'source'
    $zip = Join-Path $stage "$id-source.zip"
    $win = Join-Path $stage "$id-windows.zip"
    $paths = git -c core.quotepath=false ls-tree --name-only -r $commit
    if ($LASTEXITCODE -or !$paths) { throw 'Cannot read source file list' }
    $private = '(^|/)(Recordings|logs|artifacts|node_modules|\.git|bin|obj)/|(^|/)(ApexMovement(\.(bindings|preferences|tap))?\.json|\.env.*)$|\.(log|pdb|exe|dll|pfx|key|zip|bak|tmp)$'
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
    $bin = Join-Path $src 'artifacts/bin'
    $dlls = @('clipper_library.dll','NohBoard.Hooking.dll')
    $info = (Get-Item -LiteralPath "$bin/ApexMovement.exe").VersionInfo
    if ($info.FileVersion -ne "$version.0") { throw 'Executable version mismatch' }
    $docs = @('AUTHORS.md','LICENSE','THIRD_PARTY_NOTICES.md')
    foreach ($file in $docs) {
        if ((Get-FileHash -LiteralPath "$bin/$file").Hash -ne (Get-FileHash -LiteralPath "$src/$file").Hash) {
            throw "Notice differs from source: $file"
        }
    }
    $instructions = @(
        "ApexMovement $version | LOCAL VERIFICATION ONLY | NOT A PUBLIC RELEASE",
        "Source commit $commit",
        "Complete source archive alongside this file's Windows package: $id-source.zip",
        "Build and tests: docs/BUILD.md in the source archive.",
        "Extract the complete Windows folder to a writable location. Run ApexMovement.exe.",
        "Derived from NohBoard v1.3.0 by Eric Bataille and contributors. Independently maintained.",
        "GNU GPL version 2. No warranty. See LICENSE, AUTHORS.md, THIRD_PARTY_NOTICES.md and LICENSES."
    )
    $instructions | Set-Content -LiteralPath "$bin/START.txt" -Encoding utf8
    Copy-Item -LiteralPath "$src/docs/PRIVACY.md" -Destination $bin
    $allowed = @('ApexMovement.exe','START.txt','PRIVACY.md') + $dlls + $docs +
        @($paths | Where-Object { $_ -match '^(LICENSES/[^/]+\.txt|keyboards/.+\.(json|style|png))$' })
    [IO.Compression.ZipFile]::CreateFromDirectory($bin,$win)
    $check = Join-Path $stage 'windows'
    Expand-Archive -LiteralPath $win -DestinationPath $check
    $packaged = Get-ChildItem -LiteralPath $check -File -Recurse -Force | ForEach-Object {
        [IO.Path]::GetRelativePath($check,$_.FullName).Replace('\','/')
    }
    if (Compare-Object $allowed $packaged) { throw 'Unexpected or missing Windows package entries.' }
    foreach ($entry in $packaged) {
        if ((Get-FileHash -LiteralPath "$bin/$entry").Hash -ne (Get-FileHash -LiteralPath "$check/$entry").Hash) {
            throw "Archive round trip differs: $entry"
        }
    }
    Get-FileHash -LiteralPath $zip,$win | ForEach-Object {
        $_.Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($_.Path)
    } | Set-Content -LiteralPath "$stage/SHA256SUMS.txt" -Encoding ascii
    Write-Host "Verified $($paths.Count) source files and $($packaged.Count) Windows files."
    Write-Host "Local review only: $stage"
} finally { Pop-Location }
