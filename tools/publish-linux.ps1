# SPDX-License-Identifier: AGPL-3.0-only
# Copyright (c) 2026 Wissam HANNA

# Publishes the offline CLI for Linux from Windows or a Linux host.
# The .NET 11 SDK must be installed. Docker/Podman can provide the container
# verification environment, but this script itself only uses the local SDK.
param(
    [ValidateSet('linux-x64', 'linux-arm64')]
    [string[]]$Runtime = @('linux-x64'),
    [string]$ArtifactsDir
)
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$out = if ($ArtifactsDir) { $ArtifactsDir } else { Join-Path $PSScriptRoot '..\artifacts' }
foreach ($rid in $Runtime) {
    & (Join-Path $PSScriptRoot '..\publish.ps1') -Runtime $rid -ArtifactsDir (Join-Path $out $rid)
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
