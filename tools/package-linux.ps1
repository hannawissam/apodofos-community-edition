# SPDX-License-Identifier: AGPL-3.0-only
# Copyright (c) 2026 Wissam HANNA

# Builds Linux tar.gz release packages for the Community edition.
param(
    [ValidateSet('linux-x64', 'linux-arm64')]
    [string[]]$Runtime = @('linux-x64'),
    [string]$ArtifactsDir,
    [switch]$UseContainer
)
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

$out = if ($ArtifactsDir) { $ArtifactsDir } else { Join-Path $PSScriptRoot '..\artifacts\linux-packages' }
New-Item -ItemType Directory -Force $out | Out-Null

[xml]$edition = Get-Content (Join-Path $PSScriptRoot '..\Edition.props')
$ed = @{}
foreach ($n in $edition.Project.PropertyGroup.ChildNodes) {
    if ($n.NodeType -eq 'Element') { $ed[$n.Name] = $n.InnerText.Trim() }
}
[xml]$build = Get-Content (Join-Path $PSScriptRoot '..\Directory.Build.props')
$version = ($build.Project.PropertyGroup.Version | Select-Object -First 1).Trim()

foreach ($rid in $Runtime) {
    $publishRoot = Join-Path $out ("publish-" + $rid)
    foreach ($project in 'cli', 'local') {
        $destination = Join-Path $publishRoot $project
        if (Test-Path $destination) { Remove-Item -Recurse -Force $destination }
    }

    $publishCli = Join-Path $publishRoot 'cli'
    $publishLocal = Join-Path $publishRoot 'local'
    New-Item -ItemType Directory -Force $publishCli, $publishLocal | Out-Null

    if ($UseContainer) {
        $containerName = 'mcr.microsoft.com/dotnet/sdk:11.0'
        $repo = (Get-Location).Path
        $mount = $repo.Replace('\', '/')
        docker run --rm -v "${mount}:/src" -w /src -e DOTNET_CLI_TELEMETRY_OPTOUT=1 `
            -e DOTNET_NOLOGO=1 $containerName dotnet publish src/Apodofos.Cli -c Release -r $rid `
            --self-contained true -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false `
            -o "/src/$($publishCli.Replace('\', '/').Substring($repo.Length).TrimStart('/'))"
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        docker run --rm -v "${mount}:/src" -w /src -e DOTNET_CLI_TELEMETRY_OPTOUT=1 `
            -e DOTNET_NOLOGO=1 $containerName dotnet publish src/Apodofos.Local -c Release -r $rid `
            --self-contained true -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false `
            -o "/src/$($publishLocal.Replace('\', '/').Substring($repo.Length).TrimStart('/'))"
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    else {
        dotnet publish src/Apodofos.Cli -c Release -r $rid --self-contained true `
            -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false -o $publishCli
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        dotnet publish src/Apodofos.Local -c Release -r $rid --self-contained true `
            -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false -o $publishLocal
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    $folderName = "$($ed.ApodofosReleasePrefix)-$version-$rid"
    $packageRoot = Join-Path $out $folderName
    if (Test-Path $packageRoot) { Remove-Item -Recurse -Force $packageRoot }
    New-Item -ItemType Directory -Force (Join-Path $packageRoot 'bin') |
        Out-Null

    Copy-Item (Join-Path $publishCli '*') (Join-Path $packageRoot 'bin') -Recurse -Force
    Copy-Item (Join-Path $publishLocal '*') (Join-Path $packageRoot 'bin') -Recurse -Force

    foreach ($name in 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.md') {
        $source = Join-Path (Get-Location) $name
        if (Test-Path $source) { Copy-Item $source $packageRoot -Force }
    }

    $runtimeNotice = Get-ChildItem $publishCli, $publishLocal -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^(THIRD[-_ ]?PARTY[-_ ]?NOTICES?|ThirdPartyNotices)\.(txt|md)$' } |
        Select-Object -First 1
    if (-not $runtimeNotice) {
        $packageRootCache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
        $runtimePackage = Join-Path $packageRootCache "microsoft.netcore.app.runtime.$rid"
        if (Test-Path $runtimePackage) {
            $runtimeNotice = Get-ChildItem $runtimePackage -Recurse -File -Filter 'THIRD-PARTY-NOTICES.TXT' |
                Sort-Object FullName -Descending | Select-Object -First 1
        }
    }
    if ($runtimeNotice) {
        Copy-Item $runtimeNotice.FullName (Join-Path $packageRoot 'DOTNET-RUNTIME-THIRD-PARTY-NOTICES.txt') -Force
    }

    $applicationDir = Join-Path $packageRoot 'share/applications'
    $iconDir = Join-Path $packageRoot 'share/icons/hicolor/256x256/apps'
    New-Item -ItemType Directory -Force $applicationDir, $iconDir | Out-Null
    Copy-Item (Join-Path (Get-Location) 'assets/apodofos-256.png') `
        (Join-Path $iconDir 'apodofos.png') -Force

    $launcher = @'
#!/usr/bin/env sh
set -eu
SCRIPT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
exec "$SCRIPT_DIR/bin/apodofos-local" "$@"
'@
    [IO.File]::WriteAllText(
        (Join-Path $packageRoot 'apodofos'),
        $launcher.Replace("`r`n", "`n"),
        [Text.UTF8Encoding]::new($false))

    $desktop = @"
[Desktop Entry]
Type=Application
Name=$($ed.ApodofosProductName)
Comment=Analyze Oracle AWR, ASH and Statspack reports offline
Exec=apodofos
Icon=apodofos
Terminal=true
Categories=Utility;Science;
"@
    [IO.File]::WriteAllText(
        (Join-Path $applicationDir 'apodofos.desktop'),
        $desktop.Replace("`r`n", "`n"),
        [Text.UTF8Encoding]::new($false))

    $readme = @"
Apodofos Report Analyzer $version for $rid

Extract this directory, then run:
  ./apodofos

The browser shell listens only on 127.0.0.1 and opens the default browser.
Command line:
  ./bin/$($ed.ApodofosCliExe) --help

Optional desktop integration:
  mkdir -p ~/.local/bin ~/.local/share/applications ~/.local/share/icons/hicolor/256x256/apps
  ln -sf "`$(pwd)/apodofos" ~/.local/bin/apodofos
  cp share/applications/apodofos.desktop ~/.local/share/applications/
  cp share/icons/hicolor/256x256/apps/apodofos.png ~/.local/share/icons/hicolor/256x256/apps/

Verify this archive with SHA256SUMS.txt.
"@
    [IO.File]::WriteAllText(
        (Join-Path $packageRoot 'README-LINUX.txt'),
        $readme.Replace("`r`n", "`n"),
        [Text.UTF8Encoding]::new($false))

    # The archive is written here, not by a tar program: Windows has no execute permission, so a tar made there held programs
    # that could not be started ("permission denied") until the user ran chmod.
    $programs = 'apodofos', "bin/$($ed.ApodofosCliExe)", 'bin/apodofos-local', 'bin/createdump'
    $archive = Join-Path $out "$folderName.tar.gz"
    if (Test-Path $archive) { Remove-Item -Force $archive }
    $file = [IO.File]::Create([IO.Path]::GetFullPath($archive))
    $gzip = [IO.Compression.GZipStream]::new($file, [IO.Compression.CompressionLevel]::SmallestSize)
    $tar = [Formats.Tar.TarWriter]::new($gzip, [Formats.Tar.TarEntryFormat]::Pax, $false)
    try {
        $items = @(Get-Item $packageRoot) + @(Get-ChildItem $packageRoot -Recurse -Force | Sort-Object FullName)
        foreach ($item in $items) {
            $relative = [IO.Path]::GetRelativePath($packageRoot, $item.FullName).Replace('\', '/')
            $name = if ($relative -eq '.') { $folderName } else { "$folderName/$relative" }
            $type = if ($item.PSIsContainer) { [Formats.Tar.TarEntryType]::Directory } else { [Formats.Tar.TarEntryType]::RegularFile }
            $entry = [Formats.Tar.PaxTarEntry]::new($type, $name)
            $entry.ModificationTime = [DateTimeOffset]$item.LastWriteTimeUtc
            $entry.Mode = [IO.UnixFileMode]$(if ($item.PSIsContainer -or $relative -in $programs) { 0x1ED } else { 0x1A4 }) # 0755, 0644
            if (-not $item.PSIsContainer) { $entry.DataStream = [IO.File]::OpenRead($item.FullName) }
            try { $tar.WriteEntry($entry) } finally { if ($entry.DataStream) { $entry.DataStream.Dispose() } }
        }
    }
    finally { $tar.Dispose(); $gzip.Dispose(); $file.Dispose() }
}

$checksumFile = Join-Path $out 'SHA256SUMS.txt'
$archives = Get-ChildItem $out -File -Filter "*.tar.gz" | Sort-Object Name
# LF line endings, also when packaged on Windows: `sha256sum -c` reads a CR as part of the file name
$lines = $archives | ForEach-Object { "{0}  {1}" -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name }
[IO.File]::WriteAllText($checksumFile, (($lines -join "`n") + "`n"), [Text.Encoding]::ASCII)

Write-Host "Linux packages: $out"
