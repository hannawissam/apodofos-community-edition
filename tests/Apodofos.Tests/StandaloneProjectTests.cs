// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;

namespace Apodofos.Tests;

/// <summary>
/// This repository is a project of its own: nothing in the code, the tools, the build or the tests refers to, copies from or
/// passes anything to another product. Only the legal and privacy texts may say that another product exists.
/// </summary>
public class StandaloneProjectTests
{
    private static readonly string[] Folders = ["src", "tests", "tools", ".github"];
    private static readonly string[] Types = [".cs", ".csproj", ".props", ".targets", ".slnx", ".ps1", ".py", ".sh", ".yml", ".yaml", ".js", ".html", ".css", ".json", ".wxs", ".txt"];

    [Fact]
    public void NothingRefersToAnotherProduct()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "Apodofos.slnx"))) root = root.Parent;
        var other = new Regex(@"professional[\s_-]*edition|analyzer[\s_-]*professional|Apodofos\.Pro\b|apodofos-pro\b|git\s+(remote\s+add|submodule|subtree)", RegexOptions.IgnoreCase);
        var files = Folders.Select(f => Path.Combine(root!.FullName, f)).Where(Directory.Exists)
            .SelectMany(f => Directory.EnumerateFiles(f, "*", SearchOption.AllDirectories))
            .Concat(Directory.EnumerateFiles(root!.FullName).Where(f => Types.Contains(Path.GetExtension(f).ToLowerInvariant())))
            .Where(f => Types.Contains(Path.GetExtension(f).ToLowerInvariant()) && !Regex.IsMatch(f, @"[\\/](obj|bin|node_modules)[\\/]"))
            // the tests that look for such references have to name them
            .Where(f => Path.GetFileName(f) is not ("StandaloneProjectTests.cs" or "DeveloperDocumentationTests.cs" or "NoPlaceholderTests.cs"));
        Assert.Empty(files.Where(f => other.IsMatch(File.ReadAllText(f))).Select(f => Path.GetRelativePath(root.FullName, f)));
        Assert.False(File.Exists(Path.Combine(root.FullName, ".gitmodules")), "a submodule would tie this project to another one");
    }
}
