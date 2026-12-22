// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Apodofos.Core;
using Apodofos.Core.Export;
using Apodofos.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Apodofos.Local;

/// <summary>Loopback-only web server that serves the dashboard in the user's browser, protected by a random token.</summary>
public sealed class LocalShell
{
    public const long MaxUploadBytes = 64 * 1024 * 1024;

    private readonly LocalHostPlatform _platform;
    private readonly HostSession _session;
    private readonly UploadStore _uploads;
    private readonly HostMessageRouter _router;
    private readonly string _initialFile;
    private readonly string _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    private WebApplication? _app;
    private readonly TaskCompletionSource _shutdown = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public LocalShell(string? initialFile = null)
    {
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
            baseDir = string.IsNullOrWhiteSpace(xdg)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share")
                : xdg;
        }
        var dataDir = Path.Combine(baseDir, "Apodofos", ProductInfo.Current.Slug);
        Directory.CreateDirectory(dataDir);
        _initialFile = initialFile ?? "";
        _platform = new LocalHostPlatform(dataDir);
        _uploads = new UploadStore(dataDir);
        var recent = new RecentStore(dataDir);
        ForgetDeletedCopies(recent);
        _session = new HostSession(_platform, recent, ReadAppVersion(), appTitle: ProductInfo.Current.Name);
        _router = new HostMessageRouter(_session, _platform);
    }

    public static bool IsLoopbackAddress(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        if (address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.Any)) return false;
        return false;
    }

    public static bool TokenMatches(HttpRequest request, string token)
    {
        if (!request.Query.TryGetValue("token", out var supplied)) return false;
        var value = supplied.ToString();
        return value.Length == token.Length &&
               CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(value), Encoding.UTF8.GetBytes(token));
    }

    public async Task<string> StartAsync(int requestedPort = 0)
    {
        var port = requestedPort > 0 ? requestedPort : FindFreePort();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(o =>
        {
            o.Listen(IPAddress.Loopback, port);
            o.Limits.MaxRequestBodySize = MaxUploadBytes;
        });
        // the page keeps an event stream open: do not wait long for it when the shell stops
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(2));
        builder.Services.Configure<FormOptions>(o =>
        {
            o.MultipartBodyLengthLimit = MaxUploadBytes;
            o.MemoryBufferThreshold = 1024 * 1024;
        });

        _app = builder.Build();
        _app.Urls.Clear();
        _app.Urls.Add("http://127.0.0.1:" + port);
        _app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["X-Frame-Options"] = "DENY";
            context.Response.Headers["Frame-Options"] = "DENY";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";
            context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["Content-Security-Policy"] =
                "default-src 'none'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; " +
                "img-src 'self' data:; connect-src 'self'; frame-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
            await next();
        });

        _app.MapGet("/", async context =>
        {
            if (!TokenMatches(context.Request, _token)) { context.Response.StatusCode = 403; return; }
            if (!IsLoopbackAddress(context.Connection.RemoteIpAddress ?? IPAddress.Loopback))
            { context.Response.StatusCode = 403; return; }
            context.Response.ContentType = "text/html; charset=utf-8";
            var html = DashboardBuilder.Build(null, null, DashboardMode.Desktop);
            html = html.Replace("</head>", BridgeScript(port) + "</head>", StringComparison.Ordinal);
            await context.Response.WriteAsync(html, Encoding.UTF8);
        });

        _app.MapGet("/events", async context =>
        {
            if (!TokenMatches(context.Request, _token)) { context.Response.StatusCode = 403; return; }
            if (!IsLoopbackAddress(context.Connection.RemoteIpAddress ?? IPAddress.Loopback))
            { context.Response.StatusCode = 403; return; }
            context.Response.ContentType = "text/event-stream";
            context.Response.Headers["X-Accel-Buffering"] = "no";
            await foreach (var script in _platform.ScriptReader.ReadAllAsync(context.RequestAborted))
            {
                var json = JsonSerializer.Serialize(script);
                await context.Response.WriteAsync("data: " + json + "\n\n", context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
            }
        });

        _app.MapPost("/api/ready", async context =>
        {
            if (!Authorized(context)) { context.Response.StatusCode = 403; return; }
            await _session.OnPageReadyAsync(string.IsNullOrWhiteSpace(_initialFile) ? null : _initialFile);
            context.Response.StatusCode = 204;
        });

        _app.MapPost("/api/message", async context =>
        {
            if (!Authorized(context)) { context.Response.StatusCode = 403; return; }
            using var doc = await JsonDocument.ParseAsync(context.Request.Body);
            await _router.HandleAsync(doc.RootElement.GetRawText());
            context.Response.StatusCode = 204;
        });

        _app.MapPost("/api/upload", async context =>
        {
            if (!Authorized(context) || !context.Request.HasFormContentType)
            { context.Response.StatusCode = 403; return; }
            context.RequestAborted.ThrowIfCancellationRequested();
            var form = await context.Request.ReadFormAsync();
            var file = form.Files.GetFile("file");
            if (file == null || file.Length == 0 || file.Length > MaxUploadBytes)
            { context.Response.StatusCode = 413; return; }
            var safeName = SanitizeFileName(file.FileName);
            var path = _uploads.NewFile(safeName);
            await using (var output = File.Create(path))
                await file.CopyToAsync(output, context.RequestAborted);
            await _session.LoadFileAsync(path);
            context.Response.StatusCode = 204;
        });

        _app.MapGet("/api/export-html", async context =>
        {
            if (!Authorized(context)) { context.Response.StatusCode = 403; return; }
            if (_session.LastAnalysis == null)
            { context.Response.StatusCode = 409; return; }
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(
                DashboardBuilder.Build(_session.LastAnalysis, _session.LastReportHtml, DashboardMode.Export),
                Encoding.UTF8);
        });

        await _app.StartAsync();
        _app.Lifetime.ApplicationStopping.Register(() => _shutdown.TrySetResult()); // SIGTERM: end of the desktop session
        return "http://127.0.0.1:" + port + "/?token=" + _token;
    }

    private bool Authorized(HttpContext context) =>
        IsLoopbackAddress(context.Connection.RemoteIpAddress ?? IPAddress.Loopback) &&
        TokenMatches(context.Request, _token);

    private string BridgeScript(int port)
    {
        var tokenJson = JsonSerializer.Serialize(_token);
        return """
<script>
(function () {
  var token = __TOKEN__;
  var bridge = window.AwrHost = window.AwrHost || {};
  bridge.post = async function (msg) {
    if (msg.type === 'open') {
      var input = document.createElement('input');
      input.type = 'file';
      input.accept = '.html,.htm,.txt,.lst,.log';
      input.style.display = 'none';
      document.body.appendChild(input);
      input.onchange = async function () {
        if (!input.files || !input.files[0]) return;
        var form = new FormData();
        form.append('file', input.files[0], input.files[0].name);
        await fetch('/api/upload?token=' + encodeURIComponent(token), { method: 'POST', body: form, credentials: 'same-origin' });
        input.remove();
      };
      input.click();
      return;
    }
    if (msg.type === 'exportHtml') {
      var r = await fetch('/api/export-html?token=' + encodeURIComponent(token), { credentials: 'same-origin' });
      if (!r.ok) { alert('Open a report first, then export the dashboard.'); return; }
      var blob = await r.blob();
      downloadBlob(blob, 'apodofos-analysis.html');
      return;
    }
    if (msg.type === 'exportScript') { downloadText(msg.text || '', 'apodofos-findings.sql'); return; }
    if (msg.type === 'copy') {
      if (navigator.clipboard) await navigator.clipboard.writeText(msg.text || '');
      return;
    }
    if (msg.type === 'print') { window.print(); return; }
    if (msg.type === 'exportPdf') { alert('Use Print and choose Save as PDF.'); return; }
    if (msg.type === 'openUrl') { window.open(msg.url, '_blank', 'noopener,noreferrer'); return; }
    await fetch('/api/message?token=' + encodeURIComponent(token), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(msg),
      credentials: 'same-origin'
    });
  };
  function downloadBlob(blob, name) {
    var u = URL.createObjectURL(blob), a = document.createElement('a');
    a.href = u; a.download = name; document.body.appendChild(a); a.click(); a.remove();
    setTimeout(function () { URL.revokeObjectURL(u); }, 1000);
  }
  function downloadText(text, name) {
    downloadBlob(new Blob([text], { type: 'text/plain;charset=utf-8' }), name);
  }
  window.addEventListener('load', function () {
    fetch('/api/ready?token=' + encodeURIComponent(token), { method: 'POST', credentials: 'same-origin' });
  });
  window.addEventListener('drop', function (e) {
    var f = e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0];
    if (!f) return;
    var form = new FormData();
    form.append('file', f, f.name);
    fetch('/api/upload?token=' + encodeURIComponent(token), { method: 'POST', body: form, credentials: 'same-origin' });
  }, true);
  var source = new EventSource('/events?token=' + encodeURIComponent(token));
  source.onmessage = function (e) {
    var script = JSON.parse(e.data);
    try { (0, eval)(script); } catch (_) { }
  };
})();
</script>
""".Replace("__TOKEN__", tokenJson, StringComparison.Ordinal);
    }

    public void OpenBrowser(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { Console.Error.WriteLine("Could not open a browser. Open " + url); }
    }

    public async Task WaitForShutdownAsync()
    {
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; _shutdown.TrySetResult(); };
        // closing the terminal window
        using var hangUp = PosixSignalRegistration.Create(PosixSignal.SIGHUP, c => { c.Cancel = true; _shutdown.TrySetResult(); });
        await _shutdown.Task;
        _platform.IsClosed = true;
        _uploads.Dispose();
        ForgetDeletedCopies(_session.Recent);
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    /// <summary>A recent entry of a deleted copy could not be opened any more.</summary>
    private void ForgetDeletedCopies(RecentStore recent)
    {
        foreach (var item in recent.Items.Where(i => _uploads.Contains(i.Path) && !File.Exists(i.Path)).ToList())
            recent.Remove(item.Path);
    }

    private static string ReadAppVersion()
    {
        var asm = typeof(LocalShell).Assembly;
        var v = asm.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion
            ?? asm.GetName().Version?.ToString(3) ?? "";
        var plus = v.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 ? v[..plus] : v;
    }

    private static int FindFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string SanitizeFileName(string name)
    {
        var baseName = Path.GetFileName(name);
        foreach (var c in Path.GetInvalidFileNameChars())
            baseName = baseName.Replace(c, '_');
        baseName = baseName.Trim();
        return string.IsNullOrEmpty(baseName) ? "report.txt" : baseName[..Math.Min(baseName.Length, 200)];
    }
}
