# Apodofos.Local

Folder `src/Apodofos.Local`. References: Apodofos.Core, Apodofos.Host. Packages: none.

## LocalHostPlatform

*class* in `src/Apodofos.Local/LocalHostPlatform.cs` — extends or implements IHostPlatform

IHostPlatform for the browser shell: host calls are sent to the page as server events.

- `LocalHostPlatform(string dataDirectory)`
- `bool IsClosed`
- `string DataDirectory`
- `ChannelReader<string> ScriptReader`
- `Task<string?> PickOpenFileAsync(string title, IReadOnlyList<FileFilter> filters)`
- `Task<string?> PickSaveFileAsync(string title, IReadOnlyList<FileFilter> filters, string suggestedName)`
- `Task SetClipboardAsync(string text)`
- `Task PrintAsync()`
- `Task<bool> PrintToPdfAsync(string path)`
- `Task OpenUrlAsync(string url)`
- `Task ShowMessageAsync(HostMessageKind kind, string text)`
- `void SetWindowTitle(string title)`
- `Task RunScriptAsync(string script)`
- `void SetBusy(bool on)`

## LocalShell

*class* in `src/Apodofos.Local/LocalShell.cs`

Loopback-only web server that serves the dashboard in the user's browser, protected by a random token.

- `const long MaxUploadBytes`
- `LocalShell(string? initialFile = null)`
- `static bool IsLoopbackAddress(IPAddress address)`
- `static bool TokenMatches(HttpRequest request, string token)`
- `async Task<string> StartAsync(int requestedPort = 0)`
- `void OpenBrowser(string url)`
- `async Task WaitForShutdownAsync()`
