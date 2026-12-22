# Linux browser shell

`Apodofos.Local` is the browser-hosted Linux shell for Apodofos Report Analyzer. It is a thin
`IHostPlatform` implementation that reuses `HostSession`, `HostMessageRouter`, `RecentStore`
and the embedded self-contained dashboard from `Apodofos.Core`.

The process listens only on `127.0.0.1` at a random available port and opens the default browser.
The URL contains one randomly generated per-process token. Every page, SSE and API request
requires the token and loopback peer address. A wrong or missing token is rejected.

Reports are supplied by the browser file chooser or drag and drop, limited to 64 MiB, and copied
to a folder of the running shell under `<data>/Apodofos/ReportAnalyzer/uploads/` (`UploadStore`). The copies are deleted
when the shell stops; what a killed shell or a version before 1.3.2 left is deleted at the next start. Linux data storage follows `XDG_DATA_HOME` or
`~/.local/share`. HTML, script and print actions download or print in the browser; PDF is available
through the browser print dialog. Documentation links are opened only by the validated host code.

Security headers prohibit framing and third-party resources. The dashboard keeps its existing
offline CSP, report sanitization and sandbox behavior. The shell makes no report or analysis
network requests.
