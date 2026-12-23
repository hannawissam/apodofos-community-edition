// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using Apodofos.Core.Analysis;
using Apodofos.Core.Knowledge;
using Apodofos.Core.Model;
using Apodofos.Core.Parsing;

namespace Apodofos.Tests;

/// <summary>
/// The 80-column text layout of a 19c container database: headings repeated on every page, entries printed over several lines,
/// the container on a line of its own, names cut off. Synthetic reports, invented names and figures.
/// </summary>
public class ContainerTextLayoutTests
{
    private static readonly string Data = Path.Combine(AppContext.BaseDirectory, "TestData");
    private static string AwrText => File.ReadAllText(Path.Combine(Data, "awr-19c-cdb-layout.txt"));
    private static string AshText => File.ReadAllText(Path.Combine(Data, "ash-19c-cdb-layout.txt"));

    private static AwrReport Awr() => AwrReportLoader.LoadContent(AwrText, "awr.txt");
    private static AwrReport Ash() => AshReportLoader.LoadContent(AshText, "ash.txt");

    private static string[][] Rows(AwrReport r, string title) => [.. r.Table(title)!.Rows];

    [Fact]
    public void ATableThatContinuesOnTheNextPageIsOneTable()
    {
        var r = Awr();
        Assert.Equal(4, Rows(r, "Instance Activity Stats").Length);
        Assert.Equal(3, Rows(r, "SQL ordered by Elapsed Time").Length);
        Assert.Equal(3, Rows(r, "Wait Event Histogram").Length);
        Assert.DoesNotContain(r.Tables, t => t.Title.EndsWith("(2)", StringComparison.Ordinal) && !t.Title.StartsWith("WORKLOAD", StringComparison.Ordinal));
    }

    [Fact]
    public void ALoadProfilePrintedDirectlyUnderAnotherTableIsReadAndTheOtherTableKeepsItsRows()
    {
        var r = Awr();
        Assert.Equal("90,000.0", r.Table("Load Profile")!.RowByLabel("Logical read (blocks)")!.Value.Str("Per Second"));
        Assert.Equal(3, Rows(r, "Top ADDM Findings by Average Active Sessions").Length);
    }

    [Fact]
    public void SqlTextIsJoinedWithoutBreakingWordsAndTheContainerHasItsOwnColumn()
    {
        var t = Awr().Table("SQL ordered by Elapsed Time")!;
        var row = t.DataRows.ElementAt(1);
        Assert.Equal("a1b2c3d4e5f6g", row.Str("SQL Id"));
        Assert.Equal("reports", row.Str("SQL Module"));
        Assert.Equal("SALESPDB", row.Str("PDB Name"));
        Assert.Contains("FROM sales_orders o JOIN customers c ON c.customer_id = o.customer_id JOIN addresses a", row.Str("SQL Text"));
        // a comment made of dashes is no heading, and the block behind it is still recognised as a program call
        Assert.StartsWith("begin sales_api.close_day", t.DataRows.ElementAt(2).Str("SQL Text"));
    }

    [Fact]
    public void EntriesPrintedOverTwoLinesBecomeOneRow()
    {
        var r = Awr();
        var seg = r.Table("Segments by Row Lock Waits")!.DataRows.ToList();
        Assert.Equal(2, seg.Count);
        Assert.Equal(("SALES", "STOCK_LEVELS", "99.89", "SALESPDB"), (seg[0].Str("Owner"), seg[0].Str("Object Name"), seg[0].Str("% of Capture"), seg[0].Str("PDB Name")));
        // a name that fills its column was cut off, and it is marked as such
        Assert.Equal("CUSTOMER_ORDER_LINES…", seg[1].Str("Object Name"));
        Assert.Equal("LGWR (Log File)", Rows(r, "IOStat by Function/Filetype summary")[0][0]);
    }

    [Fact]
    public void ShortenedHeadingsAndNamesGetTheirFullForm()
    {
        var r = Awr();
        Assert.Contains("% of Total Waits <128us", r.Table("Wait Event Histogram")!.Headers);
        Assert.Contains("% of Total Waits >=512us", r.Table("Wait Event Histogram")!.Headers);
        Assert.Equal("Application", r.Table("Top 10 Foreground Events by Total Wait Time")!.DataRows.ElementAt(1).Str("Wait Class"));
        Assert.NotNull(r.Table("Foreground Wait Events")!.RowByLabel("enq: TX - row lock contention"));
        Assert.Equal("88.6", r.Table("Instance CPU")!.DataRows.First().Str("%Busy CPU"));
        Assert.True(r.Table("Host CPU")!.HasColumn("Load Average Begin"));
    }

    [Fact]
    public void TheParametersOfTheInstanceWinOverThoseOfAPluggableDatabase()
    {
        var p = Awr().InitParameters();
        Assert.Equal("FORCE", p["cursor_sharing"]);
        Assert.Equal("8589934592", p["sga_target"]);
        Assert.DoesNotContain(AnalysisEngine.Analyze(Awr()).DataQuality!.Notes, n => n.Contains("init.ora Parameters"));
    }

    [Fact]
    public void ActivitySectionsWithThreeAndFourHeadingLinesAreRead()
    {
        var awr = Awr().Table("Top SQL with Top Events")!.DataRows.ToList();
        Assert.Equal(3, awr.Count);
        Assert.Equal("a1b2c3d4e5f6g", awr[2].Str("SQL ID"));                  // the statement is not repeated for its second event
        Assert.Equal("direct path write temp", awr[2].Str("Event"));
        Assert.Equal("SALESPDB", awr[2].Str("Container Name"));

        var ash = Ash();
        var top = ash.Table("Top SQL with Top Events")!.DataRows.ToList();
        Assert.Equal(["7h5x2k9m1c3vz", "a1b2c3d4e5f6g", "a1b2c3d4e5f6g"], top.Select(r => r.Str("SQL ID")));
        Assert.Equal("25.00", top[2].Str("% Activity"));
        Assert.Equal(2, ash.Table("Top SQL with Top Row Sources")!.Rows.Count);
        Assert.Equal(2, ash.Table("Top Sessions")!.Rows.Count);
        Assert.Equal(3, ash.Table("Top Blocking Sessions")!.Rows.Count);
        Assert.Equal("SALES.STOCK_LEVELS (TABLE)", ash.Table("Top DB Objects")!.DataRows.Single().Str("Object Name (Type)"));
        Assert.True(ash.Table("CPU and Memory Configuration")!.HasColumn("In-memory Area Size"));
        Assert.Single(ash.Table("CPU and Memory Configuration")!.Rows);
    }

    [Fact]
    public void TheAddmReportBehindTheReportIsNotReadAsTables() =>
        Assert.DoesNotContain(Awr().Tables, t => t.Headers.Any(h => h.Contains("Analysis Period", StringComparison.Ordinal)));

    [Fact]
    public void TheHiddenCauseIsFoundInBothReports()
    {
        var awr = AnalysisEngine.Analyze(Awr());
        var wait = awr.Findings.Single(f => f.Title.Contains("enq: TX - row lock contention", StringComparison.Ordinal));
        Assert.Equal(Severity.Critical, wait.Severity);
        Assert.Contains(wait.Recommendations, r => r.Contains("SALES.STOCK_LEVELS", StringComparison.Ordinal));
        Assert.Contains(awr.Findings, f => f.Title.Contains("pluggable database(s) SALESPDB", StringComparison.Ordinal));
        // Oracle's own statement is parsed 50 times a second: that is not the application
        Assert.DoesNotContain(awr.Findings, f => f.Title.Contains("re-parsed", StringComparison.Ordinal));

        var ash = AnalysisEngine.Analyze(Ash());
        Assert.Contains(ash.Findings, f => f.Title.StartsWith("3 sessions blocked others in turn", StringComparison.Ordinal));
        var hot = ash.Findings.Single(f => f.Title.StartsWith("Object SALES.STOCK_LEVELS", StringComparison.Ordinal));
        Assert.All(hot.Recommendations, r => Assert.DoesNotContain("missing index", r, StringComparison.OrdinalIgnoreCase)); // an index does not remove a row lock
        // the phase 'Parse' (26%) contains the hard parses (20%): 6% of soft parsing is no finding
        Assert.DoesNotContain(ash.Findings, f => f.Title.StartsWith("Parsing took", StringComparison.Ordinal));
        Assert.Contains(ash.Findings, f => f.Title.StartsWith("Hard parsing took 20%", StringComparison.Ordinal));
    }

    [Fact]
    public void AReportThatOracleCouldNotFinishIsCalledIncomplete()
    {
        var broken = AwrText.Replace("Host CPU\n", "ERROR at line 13:\nORA-01476: divisor is equal to zero\n\nHost CPU\n", StringComparison.Ordinal);
        Assert.NotEqual(AwrText, broken);
        var a = AnalysisEngine.Analyze(AwrReportLoader.LoadContent(broken, "awr.txt"));
        Assert.False(a.Health.Reliable);
        Assert.Contains(a.Warnings, w => w.Contains("ORA-01476", StringComparison.Ordinal) && w.Contains("not generated completely", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("select obj#,type#,ctime from obj$ where owner#=:1", true)]
    [InlineData("SELECT /*+ OPT_PARAM('_parallel_syspls_obey_force' 'false') */ SPARE4 FROM SYS.OPTSTAT_HIST_CONTROL$ WHERE SNAME = :B1", true)]
    [InlineData("select timestamp, flags from fixed_obj$ where obj#=:1", true)]
    [InlineData("call dbms_stats.gather_database_stats_job_proc ( )", true)]
    [InlineData("SELECT sid FROM v$session WHERE status = 'ACTIVE'", false)]
    [InlineData("SELECT price FROM rates WHERE currency = 'US$' AND kind = 'obj$'", false)]
    [InlineData("SELECT amount$ FROM invoices", false)]
    public void OraclesOwnStatementsAreTold(string sql, bool own) => Assert.Equal(own, OracleOwn.IsStatement(sql));

    [Fact]
    public void EventNamesThatWereCutOffAreCompletedOnlyWhenOneEventFits()
    {
        Assert.Equal("enq: TX - row lock contention", WaitClasses.FullName("enq: TX - row lock content"));
        Assert.Equal("db file sequential read", WaitClasses.FullName("db file sequential read"));
        Assert.Equal("db file", WaitClasses.FullName("db file"));
        Assert.Equal("Application", WaitClasses.Of("enq: TX - row lock content"));
        Assert.Null(WaitClasses.Of("an event nobody knows of"));
    }

    [Fact]
    public void ACutOffObjectNameIsSearchedByItsBeginning()
    {
        Assert.Equal("object_name = 'STOCK_LEVELS'", Name("STOCK_LEVELS"));
        Assert.Equal(@"object_name LIKE 'CUSTOMER\_ORDER%' ESCAPE '\'", Name("CUSTOMER_ORDER…"));
        static string Name(string n) => Core.Analysis.Rules.RuleHelpers.NameEquals("object_name", n);
    }
}
