C01 done: baseline captured under ../baseline-before; 528 passed, 7 skipped, 535 total.
C01 changed: host I/O findings now require at least 10% database User I/O corroboration.
C01 changed: legacy Statspack latch-free and buffer-busy findings lower confidence when latch/block detail is missing.
C01 changed: root-cause summaries add next check, fix first and lead confidence.
C01 test: 530 passed, 7 skipped, 537 total; dotnet build Apodofos.slnx passed with 0 warnings.
C02 done: synthetic 27-case planted/quiet scoreboard; test matrix found every planted category across AWR, ASH and Statspack.
C02 residual: quiet false-positive categories 4 (AWR), 3 (ASH), 4 (Statspack).
C02 test: 531 passed, 7 skipped, 538 total; dotnet build Apodofos.slnx passed with 0 warnings.
C03 done: AWR/ASH/Statspack residual false-positive categories reduced to 0/1/2.
C03 changes: stronger memory-hotspot, PGA/SGA, shared-Pool, ASH object and wait-class evidence thresholds.
C03 test: focused scoreboard passed; full project 531 passed, 7 skipped, 538 total.
C03 build: dotnet build Apodofos.slnx passed with 0 warnings.
C04 done: 8 committed fixtures; text, HTML and JSON outputs regenerated and compared with pre-C01 baseline.
C04 findings: 26 changes (21 related-evidence/root-cause updates, 5 removals); all intended, none unintended.
C04 test: 531 passed, 7 skipped, 538 total; build passed with 0 warnings.
C04 desktop: debug app loaded synthetic AWR fixture. C05 left: not started.
C05 done: proposed 1.2.0 and bumped the release script's version source to 1.2.0.
C05 release: release notes and All features describe the evidence, confidence and synthetic coverage changes.
C05 notices: package references are unchanged; THIRD-PARTY-NOTICES remains accurate, with no new third-party dependency.
C05 test: dotnet build passed with 0 warnings; dotnet test passed 531, skipped 7 (538 total).
C06 done: Linux CLI publishing supports linux-x64 and linux-arm64 in a self-contained non-trimmed directory.
C06 build: publish.ps1 and tools/publish-linux.ps1 preserve provider discovery and all Linux runtime files.
C06 validation: container build/tests and fixture output comparison recorded in docs/linux-build.md.
C06 test: Linux SDK container: 531 passed, 7 skipped; 24 text/HTML/JSON fixture outputs matched Windows.
C06 left: C07 Linux browser shell not started.
C07 done: added `src/Apodofos.Local` loopback Kestrel browser shell, shared host session, one-time token and browser upload/export bridge.
C07 security: wrong-token and loopback-address tests cover rejected requests; strict headers and 64 MiB upload limit are enabled.
C07 test: build passed with 0 warnings; full project 539 passed, 7 skipped (546 total).
C07 Linux: SDK 11 container built and ran the local shell; container full-test project passed 539, skipped 7.
C07 left: C08 Linux packaging not started.
C08 done: added Linux tar.gz packaging for CLI and browser shell, desktop entry, icon, launcher and SHA-256 checksums.
C08 packaging: tools/package-linux.ps1 supports local SDK and Docker/Podman; manual/tag-only GitHub Actions workflow added.
C08 docs: README, release, privacy and third-party notices describe Linux packages and the loopback shell accurately.
C08 test: build 539-pass project with 0 warnings; tests 539 passed, 7 skipped.
C08 package: linux-x64 and linux-arm64 tar.gz archives, desktop entries, icons and SHA-256 checksums verified.
C09 done: proposed 1.3.0 for the combined analysis and Linux release, and bumped Directory.Build.props.
C09 release: release notes and application/docs describe Linux CLI, loopback browser shell and tar.gz packages.
C09 privacy: offline claims remain limited to application processes; Linux shell is loopback-only and makes no report network requests.
C09 notices: third-party notice table now identifies ASP.NET Core/Kestrel in the .NET runtime for the Linux shell.
C09 test: dotnet build passed with 0 warnings; tests passed 539, skipped 7 (546 total).
