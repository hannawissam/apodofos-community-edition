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

## UploadStore

*class* in `src/Apodofos.Local/UploadStore.cs` — extends or implements IDisposable

The copies of the reports that the browser page sends. Each running shell has its own folder under uploads, held by a lock file, and deletes it when it stops. What a killed shell or a version before 1.3.2 left behind is deleted at the next start; the folder of a shell that is still running is left alone. Deleting never throws.

- `UploadStore(string dataDirectory)`
- `string Root`
- `string NewFile(string safeName)` — Path for a new copy; creates the folder of this shell on first use, readable by the current user only.
- `bool Contains(string path)`
- `void Dispose()`
