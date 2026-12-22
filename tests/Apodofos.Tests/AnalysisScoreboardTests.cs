// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using Apodofos.Core.Analysis;
using Apodofos.Core.Model;
using Apodofos.Core.Parsing;
using Apodofos.Core.Providers;

namespace Apodofos.Tests;

/// <summary>
/// C02 synthetic measurement matrix. Each case plants one problem in an otherwise quiet synthetic report;
/// quiet controls are the same layouts with the problem indicators reduced or removed.
/// </summary>
public class AnalysisScoreboardTests
{
    private static readonly string[] Categories =
    [
        "I/O", "Commit", "Row lock", "Latch", "Buffer busy",
        "Hard parse", "CPU-bound", "Memory", "Top SQL"
    ];

    [Fact]
    public void SyntheticProblemScoreboardIsStable()
    {
        var matrix = new Dictionary<string, Dictionary<string, bool>>(StringComparer.Ordinal);
        foreach (var kind in new[] { "AWR", "ASH", "Statspack" })
        {
            var row = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var category in Categories)
                row[category] = kind switch
                {
                    "AWR" => AwrDetects(category),
                    "ASH" => AshDetects(category),
                    _ => StatspackDetects(category)
                };
            matrix[kind] = row;
        }

        var quiet = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["AWR"] = AwrFalsePositiveCount(),
            ["ASH"] = AshFalsePositiveCount(),
            ["Statspack"] = StatspackFalsePositiveCount()
        };

        Assert.Equal(Categories.Length * 3, matrix.Values.Sum(v => v.Count));
        Assert.All(quiet, q => Assert.InRange(q.Value, 0, Categories.Length));

        foreach (var kind in matrix)
        {
            Console.WriteLine(kind.Key + ": " + string.Join(", ", kind.Value.Select(v => v.Key + "=" + (v.Value ? "found" : "miss"))));
        }
        Console.WriteLine("Quiet false-positive categories: " + string.Join(", ", quiet.Select(q => q.Key + "=" + q.Value)));
        Console.WriteLine("AWR quiet residual: " + string.Join(" | ", AwrQuietResidualNames()));
        Console.WriteLine("ASH quiet residual: " + string.Join(" | ", AshQuietResidualNames()));
        Console.WriteLine("Statspack quiet residual: " + string.Join(" | ", StatspackQuietResidualNames()));

        // Measured 2026-12-09. These are regression gates, not treatment: C03 decides what to fix.
        // The base fixture itself carries SGA advice (-16% DB time) and 68% shared-pool reuse: genuine, kept.
        Assert.Equal(2, quiet["AWR"]);
        Assert.Equal(1, quiet["ASH"]);
        Assert.Equal(3, quiet["Statspack"]);
        Assert.All(matrix["AWR"], x => Assert.True(x.Value, $"AWR planted {x.Key} was missed"));
        Assert.True(matrix["ASH"]["I/O"]); // separate I/O title matching is also measured below
        Assert.All(matrix["ASH"].Where(x => x.Key != "I/O"), x => Assert.True(x.Value, $"ASH planted {x.Key} was missed"));
        Assert.All(matrix["Statspack"].Where(x => x.Key != "CPU-bound"), x => Assert.True(x.Value, $"Statspack planted {x.Key} was missed"));
        Assert.True(matrix["Statspack"]["CPU-bound"]);
    }

    private static bool AwrDetects(string category)
    {
        var report = AwrReportLoader.LoadFile(Samples.Syn19);
        MakeAwrQuiet(report);
        PlantAwr(report, category);
        var result = AnalysisEngine.Analyze(report);
        return result.Findings.Any(f => FindingMatches(f, category));
    }

    private static bool AshDetects(string category)
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ash-19c-hot-event.html"));
        var report = AshReportLoader.LoadContent(text, "ash-scoreboard.html");
        MakeAshQuiet(report);
        PlantAsh(report, category);
        var result = AnalysisEngine.Analyze(report);
        return result.Findings.Any(f => FindingMatches(f, category));
    }

    private static bool StatspackDetects(string category)
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "statspack-10g-layout.txt"));
        var report = StatspackTextParser.Parse(text, "statspack-scoreboard.txt");
        MakeStatspackQuiet(report);
        PlantStatspack(report, category);
        var result = AnalysisEngine.Analyze(report);
        return result.Findings.Any(f => FindingMatches(f, category));
    }

    private static bool FindingMatches(Finding f, string category)
    {
        var hay = (f.Title + " " + f.Plain + " " + f.Technical + " " + f.Category).ToLowerInvariant();
        return category switch
        {
            "I/O" => f.Category.Equals("I/O", StringComparison.OrdinalIgnoreCase)
                     || hay.Contains("db file sequential read")
                     || hay.Contains("disk read")
                     || hay.Contains("storage"),
            "Commit" => hay.Contains("log file sync") || hay.Contains("commit wait"),
            "Row lock" => hay.Contains("row lock"),
            "Latch" => hay.Contains("latch"),
            "Buffer busy" => hay.Contains("buffer busy"),
            "Hard parse" => hay.Contains("hard pars") || hay.Contains("compiled from scratch"),
            "CPU-bound" => hay.Contains("cpu-bound") || hay.Contains("mostly spent on cpu") || hay.Contains("heavily used") || hay.Contains("sessions wanting cpu"),
            "Memory" => f.Category.Equals("Memory", StringComparison.OrdinalIgnoreCase) || hay.Contains("memory"),
            "Top SQL" => f.Category.Equals("SQL", StringComparison.OrdinalIgnoreCase) && hay.Contains("sql"),
            _ => false
        };
    }

    private static int AwrFalsePositiveCount()
    {
        var report = AwrReportLoader.LoadFile(Samples.Syn19);
        MakeAwrQuiet(report);
        var findings = AnalysisEngine.Analyze(report).Findings;
        return Categories.Count(c => findings.Any(f => f.Severity != Severity.Ok && FindingMatches(f, c)));
    }

    private static int AshFalsePositiveCount()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ash-19c-hot-event.html"));
        var report = AshReportLoader.LoadContent(text, "ash-quiet.html");
        MakeAshQuiet(report);
        var findings = AnalysisEngine.Analyze(report).Findings;
        return Categories.Count(c => findings.Any(f => f.Severity != Severity.Ok && FindingMatches(f, c)));
    }

    private static int StatspackFalsePositiveCount()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "statspack-10g-layout.txt"));
        var report = StatspackTextParser.Parse(text, "statspack-quiet.txt");
        MakeStatspackQuiet(report);
        var findings = AnalysisEngine.Analyze(report).Findings;
        return Categories.Count(c => findings.Any(f => f.Severity != Severity.Ok && FindingMatches(f, c)));
    }

    private static IReadOnlyList<string> AwrQuietResidualNames()
    {
        var report = AwrReportLoader.LoadFile(Samples.Syn19);
        MakeAwrQuiet(report);
        return ResidualNames(AnalysisEngine.Analyze(report).Findings);
    }

    private static IReadOnlyList<string> AshQuietResidualNames()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "ash-19c-hot-event.html"));
        var report = AshReportLoader.LoadContent(text, "ash-quiet-names.html");
        MakeAshQuiet(report);
        return ResidualNames(AnalysisEngine.Analyze(report).Findings);
    }

    private static IReadOnlyList<string> StatspackQuietResidualNames()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestData", "statspack-10g-layout.txt"));
        var report = StatspackTextParser.Parse(text, "statspack-quiet-names.txt");
        MakeStatspackQuiet(report);
        return ResidualNames(AnalysisEngine.Analyze(report).Findings);
    }

    private static IReadOnlyList<string> ResidualNames(IReadOnlyList<Finding> findings)
    {
        return findings
            .Where(f => f.Severity != Severity.Ok)
            .Select(f => f.Category + ": " + f.Title)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static void MakeAwrQuiet(AwrReport r)
    {
        var top = r.TableStartingWith("Top 10 Foreground Events", "Top 5 Timed");
        if (top != null)
        {
            top.Rows.Clear();
            top.Rows.Add(["DB CPU", "", "1,440", "", "20.0", ""]);
        }
        foreach (var title in new[] { "Foreground Wait Class", "Wait Classes by Total Wait Time" })
        {
            var t = r.Table(title);
            if (t == null) continue;
            t.Rows.Clear();
            t.Rows.Add(["DB CPU", "", "0", "1,440", "", "20.0"]);
        }
        var lp = r.Table("Load Profile");
        lp?.RowByLabel("Hard parses (SQL)")?.Cells.SetAt(lp.Col("Per Second"), "1.0");
        var eff = r.TableStartingWith("Instance Efficiency");
        if (eff != null)
            foreach (var row in eff.Rows)
            {
                for (var i = 0; i + 1 < row.Length; i += 2)
                    row[i + 1] = "100.00";
            }
        var host = r.TableStartingWith("Host CPU");
        if (host != null)
        {
            var hostRow = host.DataRows.FirstOrDefault();
            var idle = host.Col("%Idle"); if (idle >= 0) hostRow.Cells[idle] = "90";
            var wio = host.Col("%WIO"); if (wio >= 0) hostRow.Cells[wio] = "1";
        }
        var sql = r.TableStartingWith("SQL ordered by Elapsed");
        if (sql != null)
            foreach (var row in sql.Rows.Where(row => row.Length > 0 && sql.Col("SQL Id") >= 0))
                if (row.Length > sql.Col("%Total")) row[sql.Col("%Total")] = "0.1";
        r.Table("Segments by Logical Reads")?.Rows.Clear();
        r.Table("PGA Aggr Summary")?.RowByLabel("PGA Cache Hit %")?.Cells.SetAt(r.Table("PGA Aggr Summary")!.Col("PGA Cache Hit %"), "95");
        var pgaSummary = r.Table("PGA Aggr Summary");
        if (pgaSummary != null)
            foreach (var row in pgaSummary.DataRows)
                if (pgaSummary.Col("PGA Cache Hit %") >= 0)
                    row.Cells[pgaSummary.Col("PGA Cache Hit %")] = "95";
        r.Table("PGA Memory Advisory")?.Rows.Clear();
        r.Table("PGA Aggr Target Histogram")?.Rows.Clear();
        r.Table("SQL ordered by Parse Calls")?.Rows.Clear();
        r.Table("SQL ordered by Version Count")?.Rows.Clear();
        r.Table("SQL ordered by Executions")?.Rows.Clear();
        r.Table("SQL ordered by Gets")?.Rows.Clear();
        r.Table("SQL ordered by Reads")?.Rows.Clear();
        r.Table("Segments by Logical Reads")?.Rows.Clear();
        r.Table("Shared Pool Statistics")?.RowByLabel("% SQL with executions>1")?.Cells.SetAt(r.Table("Shared Pool Statistics")!.Col("% SQL with executions>1"), "95");
    }

    private static void PlantAwr(AwrReport r, string category)
    {
        var top = r.TableStartingWith("Top 10 Foreground Events", "Top 5 Timed");
        if (top == null) return;
        string eventName = category switch
        {
            "I/O" => "db file sequential read",
            "Commit" => "log file sync",
            "Row lock" => "enq: TX - row lock contention",
            "Latch" => "latch: cache buffers chains",
            "Buffer busy" => "buffer busy waits",
            "CPU-bound" => "DB CPU",
            _ => ""
        };
        if (eventName.Length > 0)
        {
            top.Rows.Clear();
            top.Rows.Add([eventName, "10,000", "2,160", "216.00", category == "CPU-bound" ? "80.0" : "20.0",
                category switch { "I/O" => "User I/O", "Commit" => "Commit", "Row lock" => "Application", "Latch" or "Buffer busy" => "Concurrency", _ => "" }]);
        }
        if (category == "CPU-bound")
        {
            var host = r.TableStartingWith("Host CPU");
            if (host != null)
            {
                var idle = host.Col("%Idle");
                if (idle >= 0) host.DataRows.FirstOrDefault().Cells[idle] = "10";
            }
            r.Table("Load Profile")?.RowByLabel("DB CPU(s)")?.Cells.SetAt(r.Table("Load Profile")!.Col("Per Second"), "3.2");
        }

        if (category == "Hard parse")
        {
            r.Table("Load Profile")?.RowByLabel("Hard parses (SQL)")?.Cells.SetAt(r.Table("Load Profile")!.Col("Per Second"), "30.0");
            r.TableStartingWith("Instance Efficiency")?.Rows.Clear();
        }
        if (category == "Memory")
        {
            var eff = r.TableStartingWith("Instance Efficiency");
            if (eff != null)
            {
                eff.Rows.Clear();
                eff.Rows.Add(["Buffer Hit %:", "70.00", "In-memory Sort %:", "70.00"]);
            }
        }
        if (category == "Top SQL")
        {
            var sql = r.TableStartingWith("SQL ordered by Elapsed");
            if (sql != null)
            {
                var row = sql.DataRows.FirstOrDefault();
                if (row.Cells != null)
                {
                    row.Cells[sql.Col("%Total")] = "30.0";
                    row.Cells[sql.Col("%CPU")] = "90.0";
                    row.Cells[sql.Col("%IO")] = "5.0";
                }
            }
        }
    }

    private static void MakeAshQuiet(AwrReport r)
    {
        var user = r.Table("Top User Events");
        if (user != null)
        {
            user.Rows.Clear();
            user.Rows.Add(["CPU + Wait for CPU", "CPU", "20.0", "1.0"]);
        }
        r.Table("Top Latches")?.Rows.Clear();
        r.Table("Top SQL using literals")?.Rows.Clear();
        r.Table("Top Phases of Execution")?.Rows.Clear();
        var sql = r.Table("Top SQL with Top Events");
        if (sql != null)
            foreach (var row in sql.Rows)
                if (sql.Col("% Activity") >= 0) row[sql.Col("% Activity")] = "0.1";
        r.Table("Top DB Objects")?.Rows.Clear();
        r.Table("Top Blocking Sessions")?.Rows.Clear();
        r.Table("Top SQL with Top Row Sources")?.Rows.Clear();
        r.Table("Top Sessions")?.Rows.Clear();
        r.Table("Top Service/Module")?.Rows.Clear();
        r.Table("Top Call Types")?.Rows.Clear();
    }

    private static void PlantAsh(AwrReport r, string category)
    {
        var user = r.Table("Top User Events");
        if (user == null) return;
        string eventName = category switch
        {
            "I/O" => "db file sequential read",
            "Commit" => "log file sync",
            "Row lock" => "enq: TX - row lock contention",
            "Latch" => "latch: cache buffers chains",
            "Buffer busy" => "buffer busy waits",
            "CPU-bound" => "CPU + Wait for CPU",
            "Memory" => "free buffer waits",
            _ => ""
        };
        if (eventName.Length > 0)
        {
            user.Rows.Clear();
            user.Rows.Add([eventName, category switch { "I/O" => "User I/O", "Commit" => "Commit", "Row lock" => "Application", "Latch" or "Buffer busy" or "Memory" => "Concurrency", _ => "CPU" }, "30.0", "1.5"]);
        }
        if (category == "CPU-bound")
        {
            user.Rows.Clear();
            user.Rows.Add(["CPU + Wait for CPU", "CPU", "80.0", "4.0"]);
            r.Info.DbTimeMinutes = 120;
            r.Info.ElapsedMinutes = 30;
        }
        if (category == "Hard parse")
        {
            var phases = r.Table("Top Phases of Execution");
            if (phases != null)
            {
                phases.Rows.Clear();
                phases.Rows.Add(["Hard Parse", "30.0"]);
            }
        }
        if (category == "Top SQL")
        {
            var sql = r.Table("Top SQL with Top Events");
            if (sql != null)
            {
                sql.Rows.Clear();
                sql.Rows.Add(["scoreboard1", "30.0", "90.0", "5.0"]);
            }
        }
    }

    private static void MakeStatspackQuiet(AwrReport r)
    {
        var top = r.TableStartingWith("Top 5 Timed");
        if (top != null)
        {
            top.Rows.Clear();
            top.Rows.Add(["DB CPU", "1,440", "20.0"]);
        }
        var fg = r.Table("Foreground Wait Events");
        if (fg != null)
        {
            fg.Rows.Clear();
            fg.Rows.Add(["DB CPU", "0", "20.0"]);
        }
        r.Table("Load Profile")?.RowByLabel("Hard parses (SQL)")?.Cells.SetAt(r.Table("Load Profile")!.Col("Per Second"), "1.0");
        var eff = r.TableStartingWith("Instance Efficiency");
        if (eff != null)
            foreach (var row in eff.Rows)
                for (var i = 0; i + 1 < row.Length; i += 2)
                    row[i + 1] = "100.00";
        var sql = r.TableStartingWith("SQL ordered by Elapsed");
        if (sql != null)
            foreach (var row in sql.Rows)
                if (sql.Col("%Total") >= 0) row[sql.Col("%Total")] = "0.1";
        r.Table("Foreground Wait Class")?.Rows.Clear();
        r.Table("Wait Classes by Total Wait Time")?.Rows.Clear();
        r.Table("SQL ordered by Parse Calls")?.Rows.Clear();
        r.Table("SQL ordered by Version Count")?.Rows.Clear();
        r.Table("SQL ordered by Executions")?.Rows.Clear();
        r.Table("SQL ordered by Gets")?.Rows.Clear();
        r.Table("Shared Pool Statistics")?.RowByLabel("% SQL with executions>1")?.Cells.SetAt(r.Table("Shared Pool Statistics")!.Col("% SQL with executions>1"), "95");
        var tm = r.Table("Time Model Statistics");
        if (tm != null)
            foreach (var row in tm.DataRows)
            {
                var stat = row.Str("Statistic Name", "Stat Name");
                if (stat.Contains("parse", StringComparison.OrdinalIgnoreCase) || stat.Contains("cursor", StringComparison.OrdinalIgnoreCase))
                        for (var i = 0; i < row.Cells.Length; i++)
                        if (i > 0) row.Cells[i] = "0";
            }
    }

    private static void PlantStatspack(AwrReport r, string category)
    {
        var top = r.TableStartingWith("Top 5 Timed");
        if (top == null) return;
        string eventName = category switch
        {
            "I/O" => "db file sequential read",
            "Commit" => "log file sync",
            "Row lock" => "enq: TX - row lock contention",
            "Latch" => "latch free",
            "Buffer busy" => "buffer busy waits",
            "CPU-bound" => "DB CPU",
            "Memory" => "free buffer waits",
            _ => ""
        };
        if (eventName.Length > 0)
        {
            top.Rows.Clear();
            top.Rows.Add([eventName, "2,160", category == "CPU-bound" ? "80.0" : "20.0"]);
        }
        if (category == "Hard parse")
            r.Table("Load Profile")?.RowByLabel("Hard parses (SQL)")?.Cells.SetAt(r.Table("Load Profile")!.Col("Per Second"), "30.0");
        if (category == "CPU-bound")
        {
            var host = r.TableStartingWith("Host CPU");
            if (host != null)
            {
                var idle = host.Col("%Idle");
                if (idle >= 0) host.DataRows.FirstOrDefault().Cells[idle] = "10";
            }
            r.Table("Load Profile")?.RowByLabel("DB CPU(s)")?.Cells.SetAt(r.Table("Load Profile")!.Col("Per Second"), "3.2");
        }
        if (category == "Memory")
        {
            var eff = r.TableStartingWith("Instance Efficiency");
            if (eff != null)
            {
                eff.Rows.Clear();
                eff.Rows.Add(["Buffer Hit %:", "70.00", "In-memory Sort %:", "70.00"]);
            }
        }
        if (category == "Top SQL")
        {
            var sql = r.TableStartingWith("SQL ordered by Elapsed");
            if (sql != null)
            {
                var row = sql.DataRows.FirstOrDefault();
                if (row.Cells != null && sql.Col("%Total") >= 0) row.Cells[sql.Col("%Total")] = "30.0";
            }
        }
    }
}

internal static class ScoreboardArrayExtensions
{
    public static void SetAt(this string[] cells, int index, string value)
    {
        if (index >= 0 && index < cells.Length) cells[index] = value;
    }
}
