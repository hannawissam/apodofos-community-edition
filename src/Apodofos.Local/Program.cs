// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using Apodofos.Core;
using Apodofos.Local;

if (args.Length == 1 && (args[0] == "--help" || args[0] == "-h"))
{
    Console.WriteLine("Usage: apodofos-local [--no-browser] [--port <port>] [<report>]");
    Console.WriteLine("Starts the offline Apodofos browser shell on http://127.0.0.1.");
    return 0;
}

if (args.Length == 1 && args[0] == "--version")
{
    Console.WriteLine(ProductInfo.Current.VersionLine(typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "unknown"));
    return 0;
}

var noBrowser = args.Contains("--no-browser", StringComparer.OrdinalIgnoreCase);
var port = 0;
for (var i = 0; i < args.Length; i++)
{
    if (string.Equals(args[i], "--port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        _ = int.TryParse(args[++i], out port);
}
var initialFile = args.FirstOrDefault(a =>
    !a.StartsWith("--", StringComparison.Ordinal) &&
    a != port.ToString(System.Globalization.CultureInfo.InvariantCulture));

var shell = new LocalShell(initialFile);
var url = await shell.StartAsync(port);
Console.WriteLine("Apodofos is running at " + url);
Console.WriteLine("Close this process (Ctrl+C) to stop it.");

if (!noBrowser) shell.OpenBrowser(url);

await shell.WaitForShutdownAsync();
return 0;
