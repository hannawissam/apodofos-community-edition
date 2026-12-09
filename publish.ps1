# SPDX-License-Identifier: AGPL-3.0-only
# Copyright (c) 2026 Wissam HANNA

# Publishes the desktop app and the CLI as self-contained artifacts into artifacts/ (git-ignored).
# Note: the UI is hosted by the Microsoft Edge WebView2 *Evergreen* runtime, which ships with
# Windows 11 and Microsoft Edge. The application never downloads it; install it manually on
# machines that lack it (e.g. a clean Windows 10).
# License files (LICENSE, NOTICE, THIRD-PARTY-NOTICES.md) and the .NET runtime's own third-party
# notices are copied next to each published executable.
# Executable names (ApodofosReportAnalyzer.exe, apodofos-report.exe) come from Edition.props through the project files.
# -ArtifactsDir redirects the output (default: artifacts next to this script).
param([string]$Runtime = 'win-x64', [string]$ArtifactsDir)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$out = if ($ArtifactsDir) { $ArtifactsDir } else { Join-Path $PSScriptRoot 'artifacts' }
$isLinuxRid = $Runtime.StartsWith('linux-', [System.StringComparison]::OrdinalIgnoreCase)
$isWindowsRid = $Runtime.StartsWith('win-', [System.StringComparison]::OrdinalIgnoreCase)
if (-not $isLinuxRid -and -not $isWindowsRid) { throw "Unsupported runtime '$Runtime'. Use a win-x64, win-arm64, linux-x64 or linux-arm64 RID." }

foreach ($d in 'desktop', 'cli') {
    $p = Join-Path $out $d
    if (Test-Path $p) { Remove-Item -Recurse -Force $p }   # no stale files from earlier publishes
}
New-Item -ItemType Directory -Force $out | Out-Null

if ($isWindowsRid) {
    dotnet publish src/Apodofos.Desktop -c Release -r $Runtime --self-contained true -p:PublishSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o (Join-Path $out 'desktop')
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# Linux stays as a directory: native runtime libraries, host dependencies and all
# legal/diagnostic files remain visible and independently readable. Trimming is not
# enabled because reflection-based provider discovery must remain reliable.
dotnet publish src/Apodofos.Cli -c Release -r $Runtime --self-contained true `
    -p:PublishSingleFile=$([bool]$isWindowsRid) `
    -p:EnableCompressionInSingleFile=$([bool]$isWindowsRid) `
    -p:PublishTrimmed=false `
    -p:DebugType=none -p:DebugSymbols=false -o (Join-Path $out 'cli')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if ($isWindowsRid) {
    Get-ChildItem (Join-Path $out 'desktop') -Filter *.xml -File | Remove-Item -Force   # WebView2 API doc files, not needed at runtime
}

# --- legal files next to each executable ---
$legal = 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.md' | ForEach-Object { Join-Path $PSScriptRoot $_ } | Where-Object { Test-Path $_ }

function Find-RuntimeNotice([string]$publishDir) {
    $hit = Get-ChildItem $publishDir -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^(THIRD[-_ ]?PARTY[-_ ]?NOTICES?|ThirdPartyNotices)\.(txt|md)$' } | Select-Object -First 1
    if ($hit) { return $hit.FullName }
    $pkgRoot = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
    $pack = Join-Path $pkgRoot "microsoft.netcore.app.runtime.$Runtime"
    if (Test-Path $pack) {
        $hit = Get-ChildItem $pack -Recurse -File -Filter 'THIRD-PARTY-NOTICES.TXT' -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    $root = if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $env:ProgramFiles 'dotnet' }
    $hit = Join-Path $root 'ThirdPartyNotices.txt'
    if (Test-Path $hit) { return $hit }
    return $null
}

foreach ($d in @($(if ($isWindowsRid) { 'desktop' }), 'cli')) {
    $dir = Join-Path $out $d
    $rt = Find-RuntimeNotice $dir   # look before copying our own THIRD-PARTY-NOTICES.md, which the pattern would match
    $legal | ForEach-Object { Copy-Item $_ $dir -Force }
    if ($rt) { Copy-Item $rt (Join-Path $dir 'DOTNET-RUNTIME-THIRD-PARTY-NOTICES.txt') -Force }
    else { Write-Warning ".NET runtime third-party notices not found for $d" }
}

[xml]$edition = Get-Content (Join-Path $PSScriptRoot 'Edition.props')
$ed = @{}; foreach ($n in $edition.Project.PropertyGroup.ChildNodes) { if ($n.NodeType -eq 'Element') { $ed[$n.Name] = $n.InnerText.Trim() } }
$expected = if ($isLinuxRid) { "cli/$($ed.ApodofosCliExe)" } else { "desktop/$($ed.ApodofosDesktopExe).exe", "cli/$($ed.ApodofosCliExe).exe" }
foreach ($f in $expected) { if (-not (Test-Path (Join-Path $out $f))) { throw "Expected published file missing: $f" } }

Get-ChildItem $out -Recurse -File | ForEach-Object { '{0,10:N1} MB  {1}' -f ($_.Length / 1MB), $_.FullName.Substring($out.Length + 1) }
Write-Host "Done: $out"

