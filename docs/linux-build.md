# Linux command-line build

The Community CLI is publishable for `linux-x64` and `linux-arm64`. The Linux
publish is a self-contained, non-trimmed single directory, so reflection-based
report-provider discovery remains reliable.

## Publish

Requires the .NET 11 SDK:

```text
pwsh ./tools/publish-linux.ps1
pwsh ./tools/publish-linux.ps1 -Runtime linux-x64,linux-arm64
```

The default artifact root is `artifacts/linux-x64/cli/` for `linux-x64` and
`artifacts/linux-arm64/cli/` for ARM64. The executable is named
`apodofos-report`.

## Container verification

The supported Linux build image is
`mcr.microsoft.com/dotnet/sdk:11.0`. From a Windows checkout:

```powershell
docker run --rm -v "${PWD}:/src" -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet build Apodofos.slnx
docker run --rm -v "${PWD}:/src" -w /src mcr.microsoft.com/dotnet/sdk:11.0 dotnet test tests/Apodofos.Tests/Apodofos.Tests.csproj --nologo
```

No report content leaves the machine. Synthetic fixture verification uses text,
HTML and JSON output only. Text ASH and 12c+ Statspack layouts remain based on
synthetic fixtures and are not claimed as real-corpus validation.

## C06 verified result

- `linux-x64` and `linux-arm64` self-contained CLI directories publish successfully.
- The .NET 11 SDK container builds `Apodofos.slnx` with 0 warnings and 0 errors.
- `dotnet vstest` under Linux ran 538 tests: 531 passed and 7 skipped.
- All eight committed synthetic fixtures produced text, HTML and JSON output.
  Windows and Linux output matched after normalizing line endings and the
  run-time `analyzedAt` metadata field.
