// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Diagnostics;
using System.Threading.Channels;
using Apodofos.Host;

namespace Apodofos.Local;

/// <summary>IHostPlatform for the browser shell: host calls are sent to the page as server events.</summary>
internal sealed class LocalHostPlatform : IHostPlatform
{
    private readonly Channel<string> _scripts = Channel.CreateUnbounded<string>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    public LocalHostPlatform(string dataDirectory)
    {
        DataDirectory = dataDirectory;
    }

    public bool IsClosed { get; set; }
    public string DataDirectory { get; }
    public ChannelReader<string> ScriptReader => _scripts.Reader;

    public Task<string?> PickOpenFileAsync(string title, IReadOnlyList<FileFilter> filters) =>
        Task.FromResult<string?>(null);

    public Task<string?> PickSaveFileAsync(string title, IReadOnlyList<FileFilter> filters, string suggestedName) =>
        Task.FromResult<string?>(null);

    public Task SetClipboardAsync(string text) => Task.CompletedTask;
    public Task PrintAsync() => Task.CompletedTask;
    public Task<bool> PrintToPdfAsync(string path) => Task.FromResult(false);

    public Task OpenUrlAsync(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // The browser bridge reports the link; a shell-start failure must not crash the app.
        }
        return Task.CompletedTask;
    }

    public Task ShowMessageAsync(HostMessageKind kind, string text) =>
        RunScriptAsync("window.AwrApp && window.AwrApp.notify(" +
                        System.Text.Json.JsonSerializer.Serialize(new { kind = kind.ToString().ToLowerInvariant(), message = text }) +
                        ")");

    public void SetWindowTitle(string title) =>
        _ = RunScriptAsync("document.title=" + System.Text.Json.JsonSerializer.Serialize(title));

    public Task RunScriptAsync(string script)
    {
        _scripts.Writer.TryWrite(script);
        return Task.CompletedTask;
    }

    public void SetBusy(bool on) =>
        _ = RunScriptAsync("window.AwrApp && window.AwrApp.setBusy(" + (on ? "true" : "false") + ")");
}
