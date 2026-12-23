// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Reflection;
using System.Text.RegularExpressions;

namespace Apodofos.Tests;

/// <summary>
/// The Community Edition reads report files. It never connects to a database, never collects live data and never connects to the
/// internet. These tests fail as soon as code or a package that could do so is added.
/// </summary>
public class NeverConnectsTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Apodofos.slnx"))) d = d.Parent;
        return d!.FullName;
    }

    private static IEnumerable<string> Sources() => Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.cs", SearchOption.AllDirectories)
        .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]"));

    [Fact]
    public void OnlyTheKnownPackagesAreUsed()
    {
        var packages = Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), "PackageReference Include=\"([^\"]+)\"").Select(m => m.Groups[1].Value)).Distinct().Order();
        Assert.Equal(["HtmlAgilityPack", "Microsoft.Web.WebView2"], packages); // the HTML reader and the window: no database driver, no client for any service
    }

    [Fact]
    public void NoCodeOpensAConnection()
    {
        var forbidden = new Regex(@"\b(HttpClient|HttpWebRequest|WebRequest|WebClient|HtmlWeb|ClientWebSocket|TcpClient|UdpClient|FtpWebRequest|SmtpClient|Dns\.|DbConnection|OracleConnection|OdbcConnection|SqlConnection|System\.Data\b)");
        var hits = Sources().SelectMany(f => File.ReadLines(f).Select((l, i) => (f, l, i)))
            .Where(x => forbidden.IsMatch(x.l) && !x.l.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .Select(x => $"{Path.GetFileName(x.f)}:{x.i + 1}").ToList();
        Assert.Empty(hits);
    }

    [Theory]
    [InlineData("Apodofos.Core")]
    [InlineData("Apodofos.Host")]
    public void TheAnalysisIsBuiltWithoutNetworkOrDatabaseLibraries(string assembly)
    {
        var used = Assembly.Load(assembly).GetReferencedAssemblies().Select(a => a.Name!)
            .Where(n => Regex.IsMatch(n, @"^(System\.Net\.(Http|Requests|WebClient|Sockets|Mail|NameResolution|WebSockets.*|Security)|System\.Data.*|Oracle.*|.*SqlClient.*)$")).ToList();
        Assert.Empty(used);
    }

    [Fact]
    public void TheLocalWindowListensOnThisComputerOnly()
    {
        var local = string.Join("\n", Sources().Where(f => f.Contains("Apodofos.Local", StringComparison.Ordinal)).Select(File.ReadAllText));
        var listens = Regex.Matches(local, @"(?:\.Listen|new TcpListener)\(\s*([\w.]+)").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(listens);
        Assert.All(listens, address => Assert.Equal("IPAddress.Loopback", address));
        Assert.DoesNotMatch(@"ListenAnyIP|UseUrls|http://[+*]", local);
    }
}
