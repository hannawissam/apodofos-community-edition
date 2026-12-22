// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;
using Apodofos.Core.Analysis;
using Apodofos.Core.Model;
using Apodofos.Core.Providers;

namespace Apodofos.Tests;

/// <summary>
/// The application says the truth: every recommendation answers its own finding, and every printed change can be checked and undone.
/// These checks hold for every analysis, whatever the report.
/// </summary>
public sealed partial class TruthRuleTests
{
    [GeneratedRegex(@"\b(?=[0-9a-z]{13}\b)(?=[a-z0-9]*[0-9])(?=[a-z0-9]*[a-z])[0-9a-z]{13}\b")]
    private static partial Regex SqlId();

    public static TheoryData<string> Reports() => [.. Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "TestData")).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Reports))]
    public void Every_step_and_every_recommendation_answers_a_finding(string file)
    {
        var analysis = ReportProviderRegistry.AnalyzeFile(Path.Combine(AppContext.BaseDirectory, "TestData", file)).Analysis;
        Assert.Empty(Violations(analysis));
    }

    [Fact]
    public void The_plan_follows_when_a_finding_changes_or_goes()
    {
        var analysis = ReportProviderRegistry.AnalyzeFile(Path.Combine(AppContext.BaseDirectory, "TestData", "awr-19c-synthetic.html")).Analysis;
        var steps = analysis.ActionPlan.Count;
        var gone = analysis.Findings.First(f => f.Id == analysis.ActionPlan[^1].FindingIds[0]);
        foreach (var id in analysis.ActionPlan[^1].FindingIds) analysis.Findings.RemoveAll(f => f.Id == id);
        var changed = analysis.Findings.First(f => f.Id == analysis.RootCauses.First(g => analysis.ActionPlan[0].Action.StartsWith(g.Title, StringComparison.Ordinal)).LeadFindingId);
        foreach (var id in analysis.ActionPlan[0].FindingIds) analysis.Findings.First(f => f.Id == id).Recommendations = ["Do what this collection really needs."];
        foreach (var id in analysis.ActionPlan[0].FindingIds) analysis.Findings.First(f => f.Id == id).Confidence = Confidence.Low;
        Assert.NotEmpty(Violations(analysis));

        ActionPlanBuilder.Settle(analysis);
        Assert.Equal(Confidence.Low, analysis.ActionPlan[0].Confidence);

        Assert.Empty(Violations(analysis));
        Assert.Equal(steps - 1, analysis.ActionPlan.Count);
        Assert.EndsWith(": Do what this collection really needs.", analysis.ActionPlan[0].Action);
        Assert.Contains("Fix first: Do what this collection really needs.", analysis.ActionPlan[0].Why);
        Assert.DoesNotContain(analysis.ActionPlan, step => step.FindingIds.Contains(gone.Id));
        Assert.NotNull(changed);
    }

    private static AwrTable Table(string title, string[] headers, params string[][] rows) =>
        new() { Id = title, Index = 0, Title = title, Headers = [.. headers], Rows = [.. rows] };

    private static Finding One(string titlePart, params AwrTable[] tables)
    {
        var report = new AwrReport { Kind = ReportKind.Awr };
        report.Info.ElapsedMinutes = 60;
        report.Info.DbTimeMinutes = 600;
        report.Tables.AddRange(tables);
        var analysis = AnalysisEngine.Analyze(report);
        Assert.Empty(Violations(analysis));
        return Assert.Single(analysis.Findings, f => f.Title.Contains(titlePart, StringComparison.OrdinalIgnoreCase));
    }

    private static string Commands(Finding finding) => string.Join('\n', finding.Sql.Select(s => s.Code));

    [Theory]
    [InlineData("0/4", "3000", false, true)]  // full: a longer retention would make it worse
    [InlineData("4/0", "3000", true, true)]   // too old, and the query is longer than the retention
    [InlineData("4/0", "600", false, true)]   // too old although the retention covers the query: only space helps
    public void Undo_advice_never_asks_for_a_longer_retention_that_does_not_help(string failures, string longest, bool raises, bool space)
    {
        var parameters = Table("init.ora Parameters", ["Parameter Name", "Begin value", "End value (if different)"], ["undo_retention", "900", ""]);
        // the query of the first case is shorter than the retention too
        var query = failures == "0/4" ? "600" : longest;
        var finding = One("snapshot too old", parameters, Table("Undo Segment Summary", ["Undo TS#", "Num Undo Blocks (K)", "Max Qry Len (s)", "STO/ OOS"], ["2", "50", query, failures]));

        Assert.Equal(raises, Commands(finding).Contains("SET undo_retention", StringComparison.Ordinal));
        Assert.Equal(raises, finding.Recommendations.Any(r => r.StartsWith("Set UNDO_RETENTION", StringComparison.Ordinal)));
        Assert.Equal(space, Commands(finding).Contains("ADD DATAFILE", StringComparison.Ordinal));
        Assert.DoesNotContain("10G", Commands(finding));
        if (failures == "0/4") Assert.StartsWith("Add undo space first", finding.Recommendations[0]);
    }

    [Fact]
    public void A_memory_increase_is_larger_than_the_present_size()
    {
        var finding = One("work memory (PGA) is undersized", Table("PGA Aggr Summary", ["PGA Cache Hit %", "W/A MB Processed", "Extra W/A MB Read/Written"], ["70.0", "1000", "400"]),
            Table("PGA Memory Advisory", ["PGA Target Est (MB)", "Size Factr", "W/A MB Processed", "Estd Extra W/A MB Read/ Written to Disk", "Estd PGA Cache Hit %", "Estd PGA Overalloc Count"],
                ["512", "0.50", "1000", "900", "50", "9"], ["1,024", "1.00", "1000", "400", "70", "0"], ["2,048", "2.00", "1000", "100", "91", "0"], ["4,096", "4.00", "1000", "80", "92", "0"]));

        Assert.Contains("pga_aggregate_target = 2048M", Commands(finding));
        Assert.Contains("2048M", finding.Recommendations[0]);
    }

    [Fact]
    public void Work_areas_larger_than_their_share_are_named_although_the_advisory_predicts_no_gain()
    {
        // half of the large work areas went to disk at a target of 1,280 MB, and every larger size was predicted to change nothing
        var finding = One("use temporary disk space", Table("PGA Aggr Summary", ["PGA Cache Hit %", "W/A MB Processed", "Extra W/A MB Read/Written"], ["55.4", "290,894", "233,739"]),
            Table("PGA Aggr Target Stats", ["", "PGA Aggr Target(M)", "Global Mem Bound(K)"], ["B", "1,280", "131,070"], ["E", "1,280", "131,070"]),
            Table("PGA Aggr Target Histogram", ["Low Optimal", "High Optimal", "Total Execs", "Optimal Execs", "1-Pass Execs", "M-Pass Execs"], ["32M", "64M", "1,644", "1,644", "0", "0"], ["128M", "256M", "1,644", "0", "1,644", "0"]),
            Table("PGA Memory Advisory", ["PGA Target Est (MB)", "Size Factr", "Estd PGA Cache Hit %", "Estd PGA Overalloc Count"], ["1,280", "1.00", "89.0", "0"], ["2,560", "2.00", "89.0", "0"]));

        Assert.Contains(finding.Recommendations, r => r.Contains("at most 128 MB now", StringComparison.Ordinal) && r.Contains("need 128 MB to 256 MB", StringComparison.Ordinal) && r.Contains("a target of 2,560 MB", StringComparison.Ordinal));
        Assert.DoesNotContain(finding.Recommendations, r => r.StartsWith("Leave", StringComparison.Ordinal) || r.StartsWith("Keep", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("processes", true)]
    [InlineData("parallel_max_servers", false)]
    public void A_limit_is_answered_with_its_own_setting(string resource, bool processes)
    {
        var finding = One("close to their maximum", Table("Resource Limit Stats", ["Resource Name", "Current Utilization", "Maximum Utilization", "Initial Allocation", "Limit"], [resource, "80", "95", "100", "100"]));
        Assert.Equal(processes, Commands(finding).Contains("SET processes", StringComparison.Ordinal));
        Assert.Equal(processes, finding.Recommendations[0].Contains("PROCESSES", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("134", "150", "at least 210", false)]
    [InlineData("150", "150", "at least 230", true)]
    public void The_proposed_number_of_processes_does_not_bring_the_finding_back(string peak, string limit, string expected, bool capped)
    {
        var advice = One("close to their maximum", Table("Resource Limit Stats", ["Resource Name", "Current Utilization", "Maximum Utilization", "Initial Allocation", "Limit"], ["processes", "80", peak, limit, limit])).Recommendations[0];
        Assert.Contains(expected, advice, StringComparison.Ordinal);
        Assert.Equal(capped, advice.Contains("stopped at the limit", StringComparison.Ordinal));
    }

    private const string UndoSearch = "select name from undo$ where file#=:1 and block#=:2 and ts#=:3 and status$ != 1";

    /// <summary>What Oracle runs for itself is never blamed on the application, and a statement of the application never hides behind it.</summary>
    [Fact]
    public void Oracles_own_statements_are_not_blamed_on_the_application()
    {
        string[] headers = ["Executions", "Rows Processed", "Rows per Exec", "SQL Id", "SQL Module", "SQL Text"];
        var runs = Table("SQL ordered by Executions", headers, ["2,577,600", "2,577,600", "1.00", "86708bvah4akq", "", UndoSearch], ["1,440,000", "1,440,000", "1.00", "aaaaaaaaaaaaa", "shop", "select price from items where id = :1"]);

        var own = One("Oracle itself ran 1 of its own", runs);
        Assert.Equal(Severity.Info, own.Severity);
        Assert.Contains("undo", Assert.Single(own.Recommendations), StringComparison.OrdinalIgnoreCase);
        Assert.Empty(own.Sql);
        Assert.Equal("aaaaaaaaaaaaa", Assert.Single(One("run hundreds of times per second, each", runs).Evidence).Label);

        var parses = Table("SQL ordered by Parse Calls", ["Parse Calls", "Executions", "% Total Parses", "SQL Id", "SQL Module", "SQL Text"], ["2,577,600", "2,577,600", "50", "86708bvah4akq", "", UndoSearch], ["1,440,000", "1,440,000", "30", "aaaaaaaaaaaaa", "shop", "select price from items where id = :1"]);
        Assert.Equal("aaaaaaaaaaaaa", Assert.Single(One("re-parsed on every execution", parses).Evidence).Label);
    }

    [Theory]
    [InlineData("select name from undo$ where file#=:1", true)]
    [InlineData("update seq$ set increment$=:2 where obj#=:1", true)]
    [InlineData("select max(maxquerylen) from SYS.WRH$_UNDOSTAT", true)]
    [InlineData("select sid from v$session where user# = :1", false)]
    [InlineData("select * from mlog$_orders", false)]
    [InlineData("select user, col from my_tab", false)]
    public void Only_base_tables_of_the_dictionary_make_a_statement_Oracles_own(string text, bool own) => Assert.Equal(own, OracleOwn.IsStatement(text));

    private static AwrTable BusyWaits(string waits) => Table("Top 10 Foreground Events by Total Wait Time", ["Event", "Waits", "Total Wait Time (sec)", "Wait Avg(ms)", "% DB time", "Wait Class"], ["buffer busy waits", waits, "3,600", "3.50", "10.0", "Concurrency"]);

    /// <summary>93 of 15,803 waits were on a table, the rest on the header of a data file that grew: the table is not the place to start.</summary>
    [Theory]
    [InlineData("93", "file header block", false)]
    [InlineData("93", "data block", true)]
    [InlineData("15,000", "file header block", true)]
    public void A_table_is_named_first_only_when_it_explains_the_waits(string onTable, string blockClass, bool named)
    {
        var finding = One("buffer busy waits", BusyWaits("15,803"),
            Table("Segments by Buffer Busy Waits", ["Owner", "Tablespace Name", "Object Name", "Subobject Name", "Obj. Type", "Buffer Busy Waits", "% of Capture"], ["SHOP", "USERS", "SALES", "", "TABLE", onTable, "100.00"]),
            Table("Buffer Wait Statistics", ["Class", "Waits", "Total Wait Time (s)", "Avg Time (ms)"], [blockClass, "15,000", "3,500", "3"], ["undo block", "100", "70", "1"]));

        Assert.Equal(named, finding.Recommendations[0].Contains("SHOP.SALES", StringComparison.Ordinal));
        if (named) return;
        Assert.StartsWith("file header block (98% of the waiting)", finding.Recommendations[0], StringComparison.Ordinal);
        Assert.Contains(finding.Recommendations, r => r.Contains("less than 1% of these waits", StringComparison.Ordinal));
        Assert.DoesNotContain(finding.Recommendations, r => r.Contains("reverse-key", StringComparison.Ordinal) || r.Contains("removes most of the problem", StringComparison.Ordinal));
        Assert.DoesNotContain(finding.Sql, s => ChangeSafety.IsChange(s.Code));
    }

    [Theory]
    [InlineData("SYS", "SEG$", "90.00")]
    [InlineData("-", "object 4294967295 in container 0", "90.00")]
    [InlineData("SHOP", "SMALL", "1.00")]
    public void The_dictionary_a_nameless_object_and_a_tiny_share_are_no_place_to_start(string owner, string name, string share)
    {
        var finding = One("buffer busy waits", BusyWaits("10,000"), Table("Segments by Buffer Busy Waits", ["Owner", "Tablespace Name", "Object Name", "Subobject Name", "Obj. Type", "Buffer Busy Waits", "% of Capture"], [owner, "T", name, "", "TABLE", "9,000", share]));
        Assert.DoesNotContain(finding.Recommendations, r => r.Contains(name, StringComparison.Ordinal));
        if (owner == "SYS") Assert.DoesNotContain("SEG$", Commands(finding), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_change_in_the_knowledge_base_takes_its_values_from_the_database()
    {
        var snippets = Apodofos.Core.Knowledge.WaitEventKnowledge.All.SelectMany(k => k.Sql).ToList();
        Assert.NotEmpty(snippets);
        foreach (var snippet in snippets.Where(s => ChangeSafety.IsChange(s.Code)))
        {
            Assert.True(ChangeSafety.IsComplete(ChangeSafety.WithSafety(snippet)), snippet.Title);
            Assert.DoesNotMatch(@"SIZE \d+[GM]|'\+\w+'|GROUP \d+", snippet.Code);
        }
    }

    [Fact]
    public void Printed_queries_use_only_columns_and_arguments_that_exist()
    {
        // each of these failed when the printed text was run on a 19c database with Statspack installed (2026-12-22)
        foreach (var file in Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "TestData")))
            foreach (var sql in ReportProviderRegistry.AnalyzeFile(file).Analysis.Findings.SelectMany(f => f.Sql))
            {
                if (sql.Code.Contains("stats$sql_summary ss", StringComparison.OrdinalIgnoreCase)) Assert.DoesNotContain("ss.plan_hash_value", sql.Code, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotMatch(@"(?m)^(?!\s*--)[^\n]*;[ \t]+--", sql.Code); // SQL*Plus does not end a statement before a comment
                Assert.DoesNotMatch(@"(?m)--[^\n]*&\w", sql.Code); // SQL*Plus asks for a value, even in a comment
                Assert.DoesNotContain("p.hash_value", sql.Code, StringComparison.OrdinalIgnoreCase); // STATS$SQL_PLAN has none; STATS$SQL_PLAN_USAGE links the statement
                Assert.DoesNotMatch(@"DISPLAY_AWR\((?!sql_id =>)", sql.Code); // the fifth position is a container number, not the format
            }
    }

    [Fact]
    public void A_printed_script_runs_in_sqlplus_as_it_is()
    {
        // a comment behind the semicolon joins two statements in SQL*Plus (ORA-00922)
        var snippet = new SqlSnippet("t", "ALTER SESSION SET x = TRUE;  -- then compare\nSELECT 'a;--b &c' FROM dual; -- use &name\n-- plain; comment");
        Assert.Equal("ALTER SESSION SET x = TRUE;\n-- then compare\nSELECT 'a;--b &c' FROM dual;\n-- use name\n-- plain; comment", snippet.Code);
        Assert.Equal("SELECT 1 FROM dual;\n-- x", (snippet with { Code = "SELECT 1 FROM dual; -- x" }).Code);
    }

    [Fact]
    public void Only_a_command_that_changes_something_gets_the_checks()
    {
        Assert.False(ChangeSafety.IsChange("SELECT name, value FROM v$parameter; ALTER SESSION SET optimizer_use_invisible_indexes = TRUE;"));
        Assert.Contains("set the parameter back", ChangeSafety.Note("ALTER SYSTEM SET processes = 500 SCOPE = SPFILE;", "Restart needed."), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("", ChangeSafety.Note("SELECT 1 FROM dual;", ""));
    }

    [Fact]
    public void Plan_baselines_need_no_pack_and_only_what_reads_the_repository_is_labelled()
    {
        // Oracle licensing guide 19c: SQL Plan Management does not require the Diagnostics Pack or the Tuning Pack
        Assert.False(LicenceCaveats.Needs("n := DBMS_SPM.LOAD_PLANS_FROM_CURSOR_CACHE(sql_id => 'x');", out _, out _));
        Assert.True(LicenceCaveats.Needs("n := DBMS_SPM.LOAD_PLANS_FROM_AWR(begin_snap => 1, end_snap => 2);", out var diagnostics, out var tuning));
        Assert.True(diagnostics && !tuning);
    }

    /// <summary>What contradicts the rule in one analysis; empty when nothing does.</summary>
    internal static List<string> Violations(AnalysisResult analysis)
    {
        var problems = new List<string>();
        var byId = analysis.Findings.ToDictionary(f => f.Id, StringComparer.Ordinal);
        foreach (var step in analysis.ActionPlan)
        {
            if (step.FindingIds.Count == 0 || step.FindingIds.Any(id => !byId.ContainsKey(id))) { problems.Add("a step without its finding: " + step.Action); continue; }
            var advice = step.FindingIds.SelectMany(id => byId[id].Recommendations).Select(r => Regex.Replace(r, "^(practice|documented): ", ""));
            if (step.Why.Contains(" Confidence: ", StringComparison.Ordinal) && !step.Why.EndsWith($" Confidence: {step.Confidence}.", StringComparison.Ordinal)) problems.Add("two confidences in one step: " + step.Action);
            if (!advice.Any(r => step.Action.EndsWith(r, StringComparison.Ordinal))) problems.Add("a step that its finding does not give: " + step.Action);
        }
        // one memory setting gets one answer, and it is an answer: the advisory of the report was read
        var pga = analysis.Findings.SelectMany(f => f.Recommendations).Where(r => r.Contains("PGA_AGGREGATE_TARGET", StringComparison.Ordinal)).ToList();
        if (pga.Any(r => r.StartsWith("Leave PGA", StringComparison.Ordinal)) && pga.Any(r => Regex.IsMatch(r, "^(Increase|Set) PGA_AGGREGATE_TARGET")))
            problems.Add("two answers about PGA_AGGREGATE_TARGET");
        if (analysis.Tables.Any(t => t.Title.StartsWith("PGA Memory Advisory", StringComparison.Ordinal)) && pga.Any(r => Regex.IsMatch(r, "^(Review|Check) .*Advisory")))
            problems.Add("the reader is sent to an advisory that the report contains");
        // the redo logs cannot be large enough on one page and too small on another
        if (analysis.Findings.Any(f => f.Title.Contains("redo logs", StringComparison.OrdinalIgnoreCase) && f.Title.Contains("large enough", StringComparison.Ordinal))
            && analysis.Findings.Any(f => (f.Plain + string.Join(' ', f.Recommendations)).Contains("redo logs are too small", StringComparison.OrdinalIgnoreCase)))
            problems.Add("two answers about the size of the redo logs");
        // a PL/SQL block has no execution plan, and a wait is named instead of being passed on to another tool
        foreach (var finding in analysis.Findings.Where(f => f.Title.StartsWith("SQL ", StringComparison.Ordinal)))
        {
            var text = finding.Evidence.FirstOrDefault(e => e.Label.Equals("SQL text", StringComparison.OrdinalIgnoreCase))?.Value ?? "";
            var advice = string.Join(' ', finding.Recommendations);
            if (Regex.IsMatch(text, @"^\s*(declare|begin|call)\b", RegexOptions.IgnoreCase) && Regex.IsMatch(advice, "execution plan for|Tuning Advisor on this")) problems.Add("plan advice for a PL/SQL block: " + finding.Title);
            if (advice.Contains("check ASH for the events", StringComparison.Ordinal)) problems.Add("a wait that is not named: " + finding.Title);
        }
        foreach (var finding in analysis.Findings)
        {
            foreach (var sql in finding.Sql.Where(s => ChangeSafety.IsChange(s.Code)))
                if (!ChangeSafety.IsComplete(sql))
                    problems.Add($"a change without its check and its way back: {finding.Title} / {sql.Title}");
            if (finding.Severity <= Severity.Low && finding.Evidence.Count == 0) problems.Add("a problem without evidence: " + finding.Title);
            if (finding.Severity <= Severity.Medium && finding.Recommendations.Count == 0) problems.Add("a problem without advice: " + finding.Title);
            var facts = finding.Title + finding.Technical + finding.Plain + string.Join(' ', finding.Evidence.Select(e => e.Label + " " + e.Value + " " + e.Note));
            foreach (var text in finding.Recommendations.Concat(finding.Sql.Select(s => s.Title + " " + s.Code)))
                foreach (Match id in SqlId().Matches(text))
                    if (!facts.Contains(id.Value, StringComparison.Ordinal)) problems.Add($"a statement ({id.Value}) that is not in the finding: {finding.Title}");
        }
        return problems;
    }
}
