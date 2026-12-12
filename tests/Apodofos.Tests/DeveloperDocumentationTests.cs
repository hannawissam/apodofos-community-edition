// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;

namespace Apodofos.Tests;

/// <summary>Keeps docs/developer/reference in step with the source: run <c>python tools/make-documentation.py</c> when this fails.</summary>
public sealed class DeveloperDocumentationTests
{
    private static readonly Regex Declaration = new(
        @"^[ \t]*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|file)\s+)*(?:record\s+struct|record\s+class|record|class|interface|enum|struct)\s+([A-Z]\w*)",
        RegexOptions.Multiline);

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Apodofos.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    // raw strings and comments are removed first: fixtures and examples inside them are not declarations
    private static string Code(string text) =>
        Regex.Replace(text, "\"\"\".*?\"\"\"|/\\*.*?\\*/", "", RegexOptions.Singleline);

    [Fact]
    public void Class_reference_lists_every_type_and_nothing_that_is_gone()
    {
        var root = Root();
        var reference = Path.Combine(root, "docs", "developer", "reference");
        var problems = new List<string>();
        foreach (var project in new[] { "src", "tests" }.SelectMany(p => Directory.GetDirectories(Path.Combine(root, p))))
        {
            var name = Path.GetFileName(project);
            var sources = Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
                .Where(f => !Path.GetRelativePath(project, f).Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj"));
            var declared = sources.SelectMany(f => Declaration.Matches(Code(File.ReadAllText(f))).Select(m => m.Groups[1].Value)).ToHashSet();
            if (declared.Count == 0) continue;
            var page = Path.Combine(reference, name + ".md");
            var listed = File.Exists(page)
                ? Regex.Matches(File.ReadAllText(page), @"^## (\w+)\r?$", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToHashSet()
                : [];
            problems.AddRange(declared.Except(listed).Select(t => $"{name}: {t} is missing from the reference"));
            problems.AddRange(listed.Except(declared).Select(t => $"{name}: {t} no longer exists"));
        }
        Assert.True(problems.Count == 0,
            "Run: python tools/make-documentation.py\n" + string.Join("\n", problems.Order(StringComparer.Ordinal)));
    }
}
