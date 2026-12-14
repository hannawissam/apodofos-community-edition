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

    [Fact]
    public void No_member_signature_in_the_class_reference_is_cut_off()
    {
        var cut = Directory.GetFiles(Path.Combine(Root(), "docs", "developer", "reference"), "*.md")
            .SelectMany(f => File.ReadAllLines(f).Where(l => l.StartsWith("- `", StringComparison.Ordinal))
                .Select(l => l.Split('`')[1]).Where(s => s.Count(c => c == '(') != s.Count(c => c == ')'))
                .Select(s => $"{Path.GetFileName(f)}: {s}"))
            .ToList();
        Assert.True(cut.Count == 0, "Cut-off signatures:\n" + string.Join("\n", cut));
    }

    private static readonly Regex OtherEdition = new(@"professional\s*(edition|product|build)|TheProfessional|\bPro edition\b|Apodofos\.Pro\b|Analyzer Professional", RegexOptions.IgnoreCase);

    [Fact]
    public void The_developer_documentation_is_about_the_Community_Edition_only()
    {
        var folder = Path.Combine(Root(), "docs", "developer");
        var problems = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .SelectMany(f => File.ReadAllLines(f).Select((line, i) => (f, line, i)))
            .Where(x => OtherEdition.IsMatch(x.line))
            .Select(x => $"{Path.GetRelativePath(folder, x.f)} line {x.i + 1}: {x.line.Trim()}")
            .ToList();
        Assert.True(problems.Count == 0, "This public documentation describes the Community Edition only:\n" + string.Join("\n", problems));
    }

    private static readonly Regex ScriptFunction = new(
        @"^\s{0,4}(?:(?:async\s+)?function\s+(?<n>[\w$]+)|(?<n>(?:[\w$]+\.)+[\w$]+)\s*=\s*function|(?<n>render): function)\s*\(");

    [Fact]
    public void Every_user_interface_function_is_described_and_listed()
    {
        var root = Root();
        var web = Path.Combine(root, "src", "Apodofos.Core", "Web");
        var reference = File.ReadAllText(Path.Combine(root, "docs", "developer", "reference", "user-interface.md"));
        var problems = new List<string>();
        foreach (var file in Directory.GetFiles(web, "*.js"))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var match = ScriptFunction.Match(lines[i]);
                if (!match.Success) continue;
                var name = match.Groups["n"].Value;
                var above = i > 0 ? lines[i - 1].Trim() : "";
                var described = (above.StartsWith("//", StringComparison.Ordinal) || above.EndsWith("*/", StringComparison.Ordinal))
                    && !above.Contains("===") && !above.Contains("---");
                if (!described) problems.Add($"{Path.GetFileName(file)}: {name} (line {i + 1}) has no comment above it");
                if (!reference.Contains($"| `{name}(", StringComparison.Ordinal)) problems.Add($"{Path.GetFileName(file)}: {name} is missing from the reference");
            }
        }
        Assert.True(problems.Count == 0,
            "Describe each function, then run: python tools/make-documentation.py\n" + string.Join("\n", problems));
    }
}
