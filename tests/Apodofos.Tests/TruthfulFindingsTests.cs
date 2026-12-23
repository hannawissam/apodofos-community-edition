// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using Apodofos.Core.Analysis;
using Apodofos.Core.Model;

namespace Apodofos.Tests;

/// <summary>
/// Each test is a statement that would be wrong: the report is built so that the true cause is known, and the analysis must name
/// it and must not claim anything else. All figures are invented.
/// </summary>
public class TruthfulFindingsTests
{
    private static AwrTable Table(AwrReport r, string title, string[] headers, params string[][] rows)
    {
        var t = new AwrTable { Id = $"awr-t-{r.Tables.Count}", Index = r.Tables.Count, Title = title, Headers = [.. headers], Rows = [.. rows] };
        r.Tables.Add(t);
        return t;
    }

    [Fact]
    public void A_comment_in_a_script_shows_a_name_with_one_dot_and_the_statement_keeps_two()
    {
        var sql = SqlSafe.Runnable("DROP INDEX &index_owner..&index_name;\n-- later: DROP INDEX &index_owner..&index_name;");
        Assert.Contains("DROP INDEX &index_owner..&index_name;", sql);
        Assert.Contains("-- later: DROP INDEX index_owner.index_name;", sql);
    }

    private static readonly string[] TopSqlHeaders = ["Elapsed Time (s)", "Executions", "Elapsed Time per Exec (s)", "%Total", "%CPU", "%IO", "SQL Id", "SQL Module", "SQL Text"];

    /// <summary>30 minutes on 16 CPUs (8 cores); the callers fill in what happened.</summary>
    private static AwrReport Report(double sessions, double cpuPct, params (string Event, string Class, double Waits, double Pct)[] waits)
    {
        var dbSeconds = sessions * 1800;
        var r = new AwrReport { Kind = ReportKind.Awr, Format = AwrReportFormat.Html };
        r.Info.DbName = "SYNTH"; r.Info.Release = "19.0.0.0.0"; r.Info.HostName = "synthhost"; r.Info.Platform = "Linux x86 64-bit";
        r.Info.Cpus = 16; r.Info.Cores = 8; r.Info.Sockets = 1; r.Info.MemoryGb = 64;
        r.Info.BeginSnapId = "100"; r.Info.EndSnapId = "101"; r.Info.ElapsedMinutes = 30; r.Info.DbTimeMinutes = dbSeconds / 60;
        static string S(double v) => v.ToString("0.0##", System.Globalization.CultureInfo.InvariantCulture);
        Table(r, "Load Profile", ["", "Per Second", "Per Transaction"],
            ["DB Time(s):", S(sessions), "0.1"], ["DB CPU(s):", S(sessions * cpuPct / 100), "0.1"], ["Redo size (bytes):", "100,000.0", "1.0"], ["Logical read (blocks):", "50,000.0", "1.0"],
            ["Parses (SQL):", "50.0", "1.0"], ["Hard parses (SQL):", "1.0", "0.1"], ["Executes (SQL):", "2,000.0", "1.0"], ["Transactions:", "20.0", ""]);
        Table(r, "Host CPU", ["CPUs", "Cores", "Sockets", "Load Average Begin", "Load Average End", "%User", "%System", "%WIO", "%Idle"], ["16", "8", "1", "2.0", "2.0", "50.0", "2.0", "0.0", "48.0"]);
        Table(r, "Time Model Statistics", ["Statistic Name", "Time (s)", "% of DB Time"],
            ["sql execute elapsed time", S(dbSeconds * 0.99), "99.0"], ["DB CPU", S(dbSeconds * cpuPct / 100), S(cpuPct)], ["parse time elapsed", "1.0", "0.1"], ["DB time", S(dbSeconds), ""]);
        string[][] events = [["DB CPU", "", S(dbSeconds * cpuPct / 100), "", S(cpuPct), ""], .. waits.Select(w => new[] { w.Event, S(w.Waits), S(dbSeconds * w.Pct / 100), S(dbSeconds * w.Pct * 10 / w.Waits) + "ms", S(w.Pct), w.Class })];
        Table(r, "Top 10 Foreground Events by Total Wait Time", ["Event", "Waits", "Total Wait Time (sec)", "Avg Wait", "% DB time", "Wait Class"], events);
        Table(r, "Foreground Wait Class", ["Wait Class", "Waits", "Total Wait Time (s)", "Avg wait", "%DB time"],
            [["DB CPU", "", S(dbSeconds * cpuPct / 100), "", S(cpuPct)], .. waits.GroupBy(w => w.Class).Select(g => new[] { g.Key, S(g.Sum(w => w.Waits)), S(dbSeconds * g.Sum(w => w.Pct) / 100), "", S(g.Sum(w => w.Pct)) })]);
        Table(r, "Foreground Wait Events", ["Event", "Waits", "%Time -outs", "Total Wait Time (s)", "Avg wait", "Waits /txn", "% DB time"],
            [.. waits.Select(w => new[] { w.Event, S(w.Waits), "0", S(dbSeconds * w.Pct / 100), S(dbSeconds * w.Pct * 10 / w.Waits) + "ms", "0.1", S(w.Pct) })]);
        return r;
    }

    private static List<Finding> Findings(AwrReport r) => AnalysisEngine.Analyze(r).Findings.Where(f => f.Severity != Severity.Ok).ToList();
    private static string Advice(Finding f) => string.Join(" ", f.Recommendations);

    [Fact]
    public void TimeSpentQueuingForAProcessorIsNamedAlthoughNoWaitIsRecorded()
    {
        var a = AnalysisEngine.Analyze(Report(24, 50, ("log file sync", "Commit", 1000, 1)));
        var queue = Assert.Single(a.Findings, f => f.Title.StartsWith("Sessions queued for a processor during 49", StringComparison.Ordinal));
        Assert.True(queue.Severity <= Severity.High);
        Assert.Contains("CPU limit", Advice(queue)); // half of the server was idle: something keeps the database from using it
        Assert.DoesNotContain("looks healthy", a.Health.Headline);
    }

    [Fact]
    public void ASmallRestOfDbTimeIsNoQueue() =>
        Assert.DoesNotContain(Findings(Report(24, 50, ("enq: TX - row lock contention", "Application", 5000, 45))), f => f.Title.StartsWith("Sessions queued", StringComparison.Ordinal));

    [Fact]
    public void SamplesThatContradictTheQueueWin()
    {
        var r = Report(24, 50, ("log file sync", "Commit", 1000, 1));
        Table(r, "Top Events", ["Event", "Event Class", "Session Type", "% Activity", "Avg Active Sessions"], ["CPU + Wait for CPU", "CPU", "FOREGROUND", "50.0", "12"], ["an unrecorded wait", "Other", "FOREGROUND", "50.0", "12"]);
        Assert.DoesNotContain(Findings(r), f => f.Title.StartsWith("Sessions queued", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("99.0", "1.0", false)] // 19c: the last bucket of the first table means "512 us and more", which is no slow commit
    [InlineData("80.0", "20.0", true)]
    public void SlowCommitsAreReadFromTheBucketThatStartsAt32Milliseconds(string fast, string slow, bool expected)
    {
        var r = Report(4, 60, ("log file sync", "Commit", 10000, 10));
        Table(r, "Wait Event Histogram", ["Event", "Total Waits", "% of Total Waits <8us", "% of Total Waits <256us", "% of Total Waits <512us", "% of Total Waits >=512us"], ["log file sync", "10000", "", "1.0", "2.0", "97.0"]);
        Table(r, "Wait Event Histogram (up to 32 ms)", ["Event", "Waits 1ms to 32ms", "% of Total Waits <512us", "% of Total Waits <1ms", "% of Total Waits <32ms", "% of Total Waits >=32ms"], ["log file sync", "9000", "3.0", "40.0", fast == "99.0" ? "56.0" : "37.0", slow]);
        Assert.Equal(expected, Findings(r).Any(f => f.Title.Contains("very slow even if the average", StringComparison.Ordinal)));
    }

    [Fact]
    public void ACheapStatementThatRunsVeryOftenIsAnsweredWithFewerRuns()
    {
        var r = Report(4, 90);
        Table(r, "SQL ordered by Elapsed Time", TopSqlHeaders, ["2,880.0", "9,000,000", "0.00", "40.0", "95.0", "0.0", "abcdefghjkmn1", "web", "SELECT rate FROM currency_rates WHERE code = :1"]);
        Table(r, "SQL ordered by Gets", ["Buffer Gets", "Executions", "Gets per Exec", "%Total", "Elapsed Time (s)", "SQL Id", "SQL Text"], ["36,000,000", "9,000,000", "4.0", "40.0", "2,880.0", "abcdefghjkmn1", "SELECT rate FROM currency_rates WHERE code = :1"]);
        var f = Assert.Single(Findings(r), x => x.Title.Contains("abcdefghjkmn1", StringComparison.Ordinal));
        Assert.Contains("The number of executions is what costs the time", Advice(f));
        Assert.DoesNotContain("Tuning Advisor", Advice(f));
        Assert.DoesNotContain("0.00 seconds", f.Plain);
    }

    [Fact]
    public void AStatementThatWaitsForALockGetsNoPlanAdvice()
    {
        var r = Report(6, 5, ("enq: TX - row lock contention", "Application", 9000, 92));
        Table(r, "SQL ordered by Elapsed Time", TopSqlHeaders, ["9,900.0", "9,000", "1.10", "92.0", "0.2", "0.0", "abcdefghjkmn2", "orders", "UPDATE stock SET qty = qty - 1 WHERE item_id = :1"]);
        var f = Assert.Single(Findings(r), x => x.Title.Contains("abcdefghjkmn2", StringComparison.Ordinal));
        Assert.DoesNotContain("Compare the current plan", Advice(f));
        Assert.DoesNotContain("Tuning Advisor", Advice(f));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LockAttemptsThatDoNotWaitDoNotNameTheObject(bool withSamples)
    {
        var r = Report(4, 80, ("enq: TX - row lock contention", "Application", 2000, 15));
        // a queue read with SKIP LOCKED: many attempts are counted for it, but no session waited there
        Table(r, "Segments by Row Lock Waits", ["Owner", "Tablespace Name", "Object Name", "Subobject Name", "Obj. Type", "Row Lock Waits", "% of Capture"],
            ["SHOP", "USERS", "JOB_QUEUE", "", "TABLE", "4,000", "66.7"], ["SHOP", "USERS", "ITEMS", "", "TABLE", "2,000", "33.3"]);
        if (withSamples)
            Table(r, "Top DB Objects", ["Object ID", "% Activity", "Event", "% Event", "Object Name (Type)", "Tablespace"], ["70001", "15.00", "enq: TX - row lock contention", "15.00", "SHOP.ITEMS (TABLE)", "USERS"]);
        var f = Assert.Single(Findings(r), x => x.Title.Contains("enq: TX - row lock contention", StringComparison.Ordinal));
        Assert.DoesNotContain("SHOP.JOB_QUEUE) accounts for", Advice(f));
        if (withSamples) Assert.StartsWith("Start with SHOP.ITEMS", f.Recommendations[0]);
        else Assert.StartsWith("The report does not prove which object", f.Recommendations[0]);
    }

    [Fact]
    public void AQueryIsNotSaidToWaitForARowLock()
    {
        var r = Report(20, 15, ("enq: TX - row lock contention", "Application", 9000, 50), ("latch: cache buffers chains", "Concurrency", 90000, 20));
        Table(r, "SQL ordered by Elapsed Time", TopSqlHeaders,
            ["5,400.0", "900,000", "0.01", "15.0", "4.0", "0.0", "abcdefghjkmn8", "web", "SELECT name, price FROM items WHERE category = :1"],
            ["18,000.0", "9,000", "2.00", "50.0", "0.4", "0.0", "abcdefghjkmn9", "web", "UPDATE items SET stock = stock - 1 WHERE item_id = :1"]);
        Table(r, "Segments by Row Lock Waits", ["Owner", "Tablespace Name", "Object Name", "Subobject Name", "Obj. Type", "Row Lock Waits", "% of Capture"],
            ["SHOP", "USERS", "JOB_QUEUE", "", "TABLE", "12,000", "57.0"], ["SHOP", "USERS", "ITEMS", "", "TABLE", "9,000", "43.0"]);
        var found = Findings(r);
        Assert.DoesNotContain("enq: TX", Advice(Assert.Single(found, x => x.Title.Contains("abcdefghjkmn8", StringComparison.Ordinal))));
        // the statement that waits and changes the table names the object when there are no samples
        Assert.StartsWith("Start with SHOP.ITEMS: statement abcdefghjkmn9", found.Single(x => x.Category == "Wait events" && x.Title.Contains("enq: TX", StringComparison.Ordinal)).Recommendations[0]);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(100, true)]
    public void SlowRedoWritesProveSlowStorageOnlyWhenProcessorsWereFree(double sessions, bool contended)
    {
        var r = Report(sessions, 10, ("log file sync", "Commit", 90000, 20), ("enq: TX - row lock contention", "Application", 9000, 60));
        Table(r, "Background Wait Events", ["Event", "Waits", "%Time -outs", "Total Wait Time (s)", "Avg wait", "% bg time"], ["log file parallel write", "90,000", "0", "1,980", "22.00ms", "50.0"]);
        var f = Assert.Single(Findings(r), x => x.Title.StartsWith("Redo log writes", StringComparison.Ordinal));
        Assert.Equal(contended, f.Plain.Contains("do not prove that the storage is slow", StringComparison.Ordinal));
        Assert.Equal(contended, !Advice(f).Contains("faster, dedicated storage", StringComparison.Ordinal));
    }

    [Fact]
    public void AFullHintIsNamedAsTheCauseOfTheScan()
    {
        var r = Report(4, 95);
        Table(r, "SQL ordered by Elapsed Time", TopSqlHeaders, ["6,000.0", "1,200", "5.00", "83.0", "99.0", "0.5", "abcdefghjkmn3", "reports", "SELECT /*+ full(o) */ COUNT(*) FROM orders o WHERE status = :1"]);
        var f = Assert.Single(Findings(r), x => x.Title.Contains("abcdefghjkmn3", StringComparison.Ordinal));
        Assert.StartsWith("The statement carries a FULL hint", f.Recommendations[0]);
    }

    [Fact]
    public void AProgramThatBuildsItsStatementsIsNotCalledACalculation()
    {
        var r = Report(4, 80);
        r.Table("Time Model Statistics")!.Rows.Add(["hard parse elapsed time", "2,000.0", "27.8"]);
        Table(r, "SQL ordered by Elapsed Time", TopSqlHeaders, ["1,800.0", "1", "1,800.00", "25.0", "95.0", "0.0", "abcdefghjkmn4", "batch", "begin for i in 1..n loop execute immediate 'select 1 from t where id='||i into x; end loop; end;"]);
        var f = Assert.Single(Findings(r), x => x.Title.Contains("abcdefghjkmn4", StringComparison.Ordinal));
        Assert.Contains("USING clause", Advice(f));
        Assert.DoesNotContain("calculates", Advice(f));
    }

    [Fact]
    public void WaitsForTheDictionaryCacheThatComeFromASequenceAreAnsweredWithTheSequence()
    {
        var r = Report(15, 8, ("row cache lock", "Concurrency", 2_000_000, 89));
        r.Table("Time Model Statistics")!.Rows.Add(["sequence load elapsed time", "25,000.0", "93.0"]);
        Table(r, "SQL ordered by Executions", ["Executions", "Rows Processed", "Rows per Exec", "Elapsed Time (s)", "SQL Id", "SQL Text"], ["1,600,000", "1,600,000", "1.0", "25,000.0", "abcdefghjkmn5", "INSERT INTO journal VALUES (journal_seq.NEXTVAL, :1)"]);
        var f = Assert.Single(Findings(r), x => x.Title.Contains("'row cache lock'", StringComparison.Ordinal));
        Assert.Contains("JOURNAL_SEQ", Advice(f));
        Assert.DoesNotContain("logon", Advice(f), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RedoLogsAreJudgedByTheRedoBetweenTwoSwitches()
    {
        var r = Report(4, 60);
        Table(r, "Instance Activity Stats - Thread Activity", ["Statistic", "Total", "per Hour"], ["log switches (derived)", "60", "120.00"]);
        // the figure for all logs together must not be sold as the size of one log
        Table(r, "Instance Recovery Stats", ["", "Actual RedoBlks", "Log Sz RedoBlks"], ["E", "1000", "10192149"]);
        var f = Assert.Single(Findings(r), x => x.Title.StartsWith("Redo logs switch", StringComparison.Ordinal));
        Assert.Contains("long before they are full", f.Title); // 100 KB/s make 3 MB in 30 seconds
        Assert.Contains("ARCHIVE_LAG_TARGET", Advice(f));
        Assert.DoesNotContain(f.Evidence, e => e.Label.Contains("current log size", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void OneSwitchInAShortPeriodIsNoRate()
    {
        var r = Report(4, 60);
        r.Info.ElapsedMinutes = 5.5;
        Table(r, "Instance Activity Stats - Thread Activity", ["Statistic", "Total", "per Hour"], ["log switches (derived)", "1", "10.90"]);
        Assert.DoesNotContain(Findings(r), f => f.Title.StartsWith("Redo logs switch", StringComparison.Ordinal));
    }

    [Fact]
    public void AQuietDatabaseGetsNoAdviceAboutSecondsOfWork()
    {
        var r = Report(0.01, 90, ("undo segment extension", "Configuration", 5, 3));
        r.Table("Time Model Statistics")!.Rows.Add(["parse time elapsed", "7.0", "39.0"]);
        Table(r, "SQL ordered by Elapsed Time", TopSqlHeaders, ["4.0", "10", "0.40", "22.0", "99.0", "0.0", "abcdefghjkmn6", "", "SELECT a FROM b"]);
        Table(r, "Top SQL with Top Events", ["SQL ID", "Plan Hash", "Executions", "% Activity", "Event", "% Event", "Top Row Source", "% Row Source"], ["abcdefghjkmn7", "1", "1", "50.00", "CPU + Wait for CPU", "50.00", "SORT", "50.00"]);
        Assert.DoesNotContain(Findings(r), f => f.Severity <= Severity.Low);
    }

    [Theory]
    [InlineData(Severity.Critical, 59)]
    [InlineData(Severity.High, 74)]
    [InlineData(Severity.Medium, 96)]
    public void OneSeriousProblemIsEnoughForTheScore(Severity severity, int most) =>
        Assert.Equal(most, AnalysisEngine.Score([new Finding { Severity = severity, Category = "x", Title = "x", Plain = "x" }]));

    [Fact]
    public void ATemporaryFileIsNoHotDataFile()
    {
        var r = new AwrReport { Kind = ReportKind.Ash, Format = AwrReportFormat.Html };
        r.Info.AshSampleCount = 4000; r.Info.ElapsedMinutes = 30; r.Info.DbTimeMinutes = 150; r.Info.Cpus = 16; r.Info.Release = "19.0.0.0.0";
        Table(r, "Top User Events", ["Event", "Event Class", "% Event", "Avg Active Sessions"], ["direct path write temp", "User I/O", "85.00", "4.2"], ["CPU + Wait for CPU", "CPU", "12.00", "0.6"]);
        Table(r, "Top DB Files", ["File ID", "% Activity", "Event", "% Event", "File Name", "Tablespace"], ["12", "52.00", "direct path write temp", "51.00", "/data/users01.dbf", "USERS"]);
        Table(r, "Top DB Objects", ["Object ID", "% Activity", "Event", "% Event", "Object Name (Type)", "Tablespace"], ["900", "35.00", "direct path write temp", "35.00", "SALES.ORDERS (TABLE)", "USERS"]);
        Assert.DoesNotContain(Findings(r), f => f.Title.Contains("users01", StringComparison.Ordinal) || f.Title.Contains("SALES.ORDERS", StringComparison.Ordinal));
    }

    [Fact]
    public void BlockersOfAMutexHaveNoTransactionToShorten()
    {
        var r = Report(6, 60, ("library cache: mutex X", "Concurrency", 100000, 20));
        Table(r, "Top Blocking Sessions", ["Blocking Sid (Inst)", "% Activity", "Event Caused", "% Event", "User", "Program", "# Samples Active", "XIDs"], ["301,4711(1)", "18.00", "library cache: mutex X", "18.00", "APP", "JDBC", "9/180", "0"]);
        Assert.DoesNotContain(Findings(r), f => f.Title.Contains("blocked others", StringComparison.Ordinal));
    }
}
