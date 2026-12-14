# Apodofos.Host

Folder `src/Apodofos.Host`. References: Apodofos.Core. Packages: none.

## DataDirectoryMigration

*class* in `src/Apodofos.Host/DataDirectoryMigration.cs`

One-time, best-effort move of settings from older layouts into the per-product folder %LOCALAPPDATA%\Apodofos\<slug>: the flat 1.0.x layout (%LOCALAPPDATA%\Apodofos holding window.json, recent.json and the WebView2 profile EBWebView) and, before that, the folders of the pre-rename product names. Only the original (Community) product claims them; a new product or edition starts fresh. Nothing here ever throws or deletes user data: an item that cannot be moved is simply left behind.

- `static void Run(string localAppData, ProductInfo product)`

## HostMessageRouter

*class* in `src/Apodofos.Host/HostMessageRouter.cs`

Turns the UI-to-host JSON messages of docs/ui-contract.md into HostSession calls. Unknown or malformed messages are ignored; a failing action is reported to the user instead of crashing the shell.

- `HostMessageRouter(HostSession session, IHostPlatform platform)`
- `async Task HandleAsync(string json, IReadOnlyList<string>? droppedPaths = null)`

## HostSession

*class* in `src/Apodofos.Host/HostSession.cs`

The behaviour every shell shares: one load pipeline for the button, drag and drop, the command line, recent reports and "Not right?" re-analysis; exports; the recent list; the window title. A shell supplies only IHostPlatform. Not thread-safe by design: call it from the shell's UI thread (the heavy parsing runs on a worker thread inside).

- `const string AppTitle` — Default window/dialog title; a shell passes its own product name (ProductInfo.Name).
- `HostSession(IHostPlatform platform, RecentStore recent, string appVersion, Func<string, string?, LoadedReport>? loader = null, Func<string, bool>? fileExists = null, string? appTitle = null)`
- `RecentStore Recent`
- `string? CurrentPath`
- `AnalysisResult? LastAnalysis`
- `string? LastReportHtml`
- `string? LastReportName`
- `bool IsReady`
- `bool IsBusy`
- `string DefaultTitle`
- `async Task OnPageReadyAsync(string? initialFile)` — The page finished loading: push the version and the recent list, then open the pending or command-line file.
- `async Task OpenDialogAsync()`
- `async Task LoadFileAsync(string path, string? forcedProviderId = null)` — One path for the button, drag and drop, the command line, recent reports and "Not right?".
- `async Task ReanalyzeAsync(string providerId)` — "Not right?": re-reads the open file with another provider.
- `async Task RemoveRecentAsync(string path)`
- `async Task ClearRecentAsync()`
- `async Task ExportHtmlAsync()`
- `async Task ExportScriptAsync(string text)`
- `async Task ExportPdfAsync()` — Saves the complete formatted report (the same document Print produces) as a PDF file.
- `Task CopyAsync(string text)`
- `Task PrintAsync()`
- `static bool IsAllowedDocUrl(string? url)` — Only documentation links may leave the app: https, no credentials, on oracle.com (docs.oracle.com and friends). Everything else (file:, javascript:, other hosts, report-supplied junk) is refused.
- `async Task OpenUrlAsync(string url)`
- `async Task PushRecentAsync()`
- `async Task NotifyAsync(string kind, string message)`

## LoadedReport

*record* in `src/Apodofos.Host/HostSession.cs`

Result of loading one file: the outcome plus the dashboard payload JSON (null when nothing loaded).

- `(ReportLoadOutcome Outcome, string? PayloadJson)` — constructor

## FileFilter

*record* in `src/Apodofos.Host/IHostPlatform.cs`

One entry of a file dialog filter, e.g. ("HTML dashboard", ["*.html"]).

- `(string Label, string[] Patterns)` — constructor

## HostMessageKind

*enum* in `src/Apodofos.Host/IHostPlatform.cs`

Severity of a message box the shell shows.

- `Info`
- `Warning`
- `Error`

## IHostPlatform

*interface* in `src/Apodofos.Host/IHostPlatform.cs`

What a shell (WinForms + WebView2 today, a browser-hosted shell on Linux later) must provide to the shared host logic. Everything is async so a shell may marshal to its UI thread. No method may throw for a user cancelling a dialog: return null instead.

- `bool IsClosed` — True once the window is gone; the session then stops pushing results.
- `string DataDirectory` — Per-user folder for settings (created by the host when needed).
- `Task<string?> PickOpenFileAsync(string title, IReadOnlyList<FileFilter> filters)` — Open-file dialog; null when cancelled.
- `Task<string?> PickSaveFileAsync(string title, IReadOnlyList<FileFilter> filters, string suggestedName)` — Save-file dialog; null when cancelled.
- `Task SetClipboardAsync(string text)`
- `Task PrintAsync()`
- `Task<bool> PrintToPdfAsync(string path)` — Renders the page's print layout (the complete report) to a PDF file at path. Returns false when the shell cannot do it (the user is then told to use Print and choose "Save as PDF").
- `Task OpenUrlAsync(string url)` — Opens an already validated https URL in the user's default browser. The app itself never connects.
- `Task ShowMessageAsync(HostMessageKind kind, string text)`
- `void SetWindowTitle(string title)`
- `Task RunScriptAsync(string script)` — Runs a JavaScript statement in the page (the host-to-UI calls of docs/ui-contract.md).
- `void SetBusy(bool on)` — Shows or hides the "Analyzing report..." overlay and the wait cursor.

## RecentItem

*record* in `src/Apodofos.Host/RecentStore.cs`

One entry of the recent files list.

- `(string Path, string Type, string Opened)` — constructor

## RecentStore

*class* in `src/Apodofos.Host/RecentStore.cs`

The recent-reports list (paths only, newest first, at most MaxItems), persisted as recent.json. On first use it imports the list that older versions kept inside window.json, so existing installs lose nothing. Never throws: corrupt or unwritable settings are ignored.

- `const int MaxItems`
- `RecentStore(string dataDirectory, Func<DateTime>? today = null)`
- `IReadOnlyList<RecentItem> Items`
- `void Add(string path, string type)`
- `void Remove(string path)`
- `void Clear()`
