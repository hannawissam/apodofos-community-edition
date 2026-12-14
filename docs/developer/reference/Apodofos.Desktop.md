# Apodofos.Desktop

Folder `src/Apodofos.Desktop`. References: Apodofos.Core, Apodofos.Host. Packages: Microsoft.Web.WebView2.

## MainForm

*class* in `src/Apodofos.Desktop/MainForm.cs` — extends or implements Form, IHostPlatform

The Windows shell: window, dialogs, WebView2 wiring, drag and drop and window placement. Everything else (message routing, the load pipeline, exports, the recent list) lives in Apodofos.Host and is shared by every shell.

- `MainForm(string? initialFile)`

## Placement

*record* in `src/Apodofos.Desktop/MainForm.cs`

Saved window size and position.

- `(int X, int Y, int W, int H, bool Max)` — constructor

## Program

*class* in `src/Apodofos.Desktop/Program.cs`

Windows desktop entry point.

## WebView2Network

*class* in `src/Apodofos.Desktop/WebView2Network.cs`

How the shell starts the Microsoft Edge WebView2 Runtime so that it has nothing to fetch: the only page it shows is the embedded one. Without these switches the runtime contacts Microsoft services on its own, although the application asks for nothing: the configuration service and the component updater from its network process, and, once the profile has been used, a Microsoft service from the browser process through the Windows account sign-in library. They apply to this application's own runtime processes only: documentation links open in the user's browser, which is not affected. Measure again before a release, with a used profile as well as a new one (a Chromium network log does not see the sign-in library: watch the connections of the processes too): a newer runtime can behave differently. How: docs/release.md and tools/check-network.ps1. Plain strings on purpose, so that the tests can compile this file on every operating system.

- `static readonly IReadOnlyList<string> Switches`
- `static string BrowserArguments` — The value of CoreWebView2EnvironmentOptions.AdditionalBrowserArguments.
