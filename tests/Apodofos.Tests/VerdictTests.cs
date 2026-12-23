// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Globalization;
using Apodofos.Core.Analysis;
using Apodofos.Core.Model;

namespace Apodofos.Tests;

/// <summary>The score, the headline and the first step must agree with the findings: in both directions, and only as far as the report proves it. All figures are invented.</summary>
public class VerdictTests
{
    private static string S(double v) => v.ToString("0.0##", CultureInfo.InvariantCulture);

    private static void Table(AwrReport r, string title, string[] headers, params string[][] rows) =>
        r.Tables.Add(new AwrTable { Id = $"awr-t-{r.Tables.Count}", Index = r.Tables.Count, Title = title, Headers = [.. headers], Rows = [.. rows] });

    private static AwrReport Report(ReportKind kind, double sessions, double minutes = 30)
    {
        var r = new AwrReport { Kind = kind, Format = AwrReportFormat.Html };
        r.Info.DbName = "SYNTH"; r.Info.Release = "19.0.0.0.0"; r.Info.HostName = "synthhost";
        r.Info.Cpus = 16; r.Info.Cores = 8; r.Info.ElapsedMinutes = minutes; r.Info.DbTimeMinutes = sessions * minutes;
        return r;
    }

    /// <summary>One statement on CPU with the given share of the samples; the rest is spread.</summary>
    private static AnalysisResult Ash(double sessions, double share, double? samples = null)
    {
        var r = Report(ReportKind.Ash, sessions);
        r.Info.AshSampleCount = samples ?? sessions * 1800;
        Table(r, "Top User Events", ["Event", "Event Class", "% Event", "Avg Active Sessions"], ["CPU + Wait for CPU", "CPU", "97.00", S(sessions * 0.97)]);
        Table(r, "Top SQL with Top Events", ["SQL ID", "Planhash", "Sampled # of Executions", "% Activity", "Event", "% Event", "Top Row Source", "% RwSrc", "SQL Text"],
            ["abcdefghjkmn1", "1234567", "50", S(share), "CPU + Wait for CPU", S(share), "HASH JOIN", S(share / 2), "SELECT a FROM b"]);
        return AnalysisEngine.Analyze(r);
    }

    /// <summary>A busy database whose waits are harmless; <paramref name="capturedPct"/> is what the listed statements cover, null for no list by time.</summary>
    private static AnalysisResult Statspack(double sessions, double? capturedPct, bool byGets = false, params (string Event, string Class, double Pct)[] waits)
    {
        var r = Report(ReportKind.Statspack, sessions);
        var seconds = sessions * 1800;
        Table(r, "Load Profile", ["", "Per Second", "Per Transaction"], ["DB time(s):", S(sessions), "0.1"], ["DB CPU(s):", S(sessions * 0.9), "0.1"], ["Transactions:", "20.0", ""]);
        Table(r, "Time Model Statistics", ["Statistic Name", "Time (s)", "% of DB Time"], ["DB CPU", S(seconds * 0.9), "90.0"], ["DB time", S(seconds), ""]);
        Table(r, "Top 5 Timed Events", ["Event", "Waits", "Total Wait Time (sec)", "Avg Wait", "% DB time", "Wait Class"],
            [["DB CPU", "", S(seconds * 0.9), "", "90.0", ""], .. waits.Select(w => new[] { w.Event, "9000", S(seconds * w.Pct / 100), S(seconds * w.Pct / 900) + "ms", S(w.Pct), w.Class })]);
        Table(r, "SQL ordered by Parse Calls", ["Parse Calls", "Executions", "Old Hash Value"], ["900", "900", "1234567890"]);
        var capture = new List<string[]> { new[] { "SQL ordered by Parse Calls", "20.0", "" } };
        if (byGets)
        {
            Table(r, "SQL ordered by Gets", ["Buffer Gets", "Executions", "Gets per Exec", "%Total", "Old Hash Value"], ["9,000", "900", "10.0", "95.0", "1234567890"]);
            capture.Add(["SQL ordered by Gets", "95.0", ""]);
        }
        if (capturedPct is { } pct)
        {
            Table(r, "SQL ordered by Elapsed time", ["Elapsed Time (s)", "Executions", "Elapsed Time per Exec (s)", "%Total", "Old Hash Value"],
                [.. Enumerable.Range(1, 20).Select(i => new[] { S(seconds * pct / 2000), "90", "1.0", S(pct / 20), (1234567890 + i).ToString(CultureInfo.InvariantCulture) })]);
            capture.Add(["SQL ordered by Elapsed time", S(pct), ""]);
        }
        Table(r, "SQL Capture Summary", ["Section", "Captured SQL %", "Threshold"], [.. capture]);
        return AnalysisEngine.Analyze(r);
    }

    private static bool GoodGrade(AnalysisResult a) => a.Health.Grade is "A" or "B";

    [Theory]
    [InlineData(5, 99, "C")]  // most of the activity: no good grade, although nothing proves that users waited
    [InlineData(2, 45, "C")]
    [InlineData(5, 30, "B")]  // worth improving, not a stand-out
    [InlineData(5, 12, "A")]  // an ordinary share does not make a period bad
    public void TheMeasuredShareDecidesHowGoodTheGradeCanBe(double sessions, double share, string grade)
    {
        var a = Ash(sessions, share);
        Assert.Equal(grade, a.Health.Grade);
        Assert.Equal(share < 25, a.Health.Headline.StartsWith("Nothing alarming", StringComparison.Ordinal));
        Assert.Equal(share >= 40, a.Health.Headline == $"One finding stands out in this period: it concerns {share}% of the sampled activity.");
        // the severity stays what the load allows: the share alone proves no urgency
        Assert.Equal(Severity.Medium, a.Findings.First(f => f.Title.StartsWith("SQL abcdefghjkmn1", StringComparison.Ordinal)).Severity);
    }

    [Theory]
    [InlineData(0.05, 90)] // idle
    [InlineData(0.15, 100)]
    [InlineData(5, 40)]    // busy by the header, but only 40 samples
    public void NothingIsConcludedFromLittleWorkOrFewSamples(double sessions, double samples)
    {
        var a = Ash(sessions, 95, samples);
        Assert.Equal("A", a.Health.Grade);
        Assert.StartsWith("Nothing alarming", a.Health.Headline);
    }

    [Fact]
    public void ALargeShareOfAQuietPeriodIsSaidWithoutAlarm()
    {
        var a = Ash(0.6, 90);
        Assert.Equal("A", a.Health.Grade);
        Assert.Equal("There was little work in this period. One finding concerns 90% of it.", a.Health.Headline);
    }

    [Theory]
    [InlineData(true, true, Confidence.High, 74)]
    [InlineData(false, true, Confidence.High, 96)] // a share of reads or a ranking figure is no share of time
    [InlineData(true, false, Confidence.High, 99)] // a finding of low priority
    [InlineData(true, true, Confidence.Low, 96)]   // not proven
    public void OnlyAProvenShareOfTimeCounts(bool isShare, bool medium, Confidence confidence, int score) =>
        Assert.Equal(score, Verdict.Score(new AnalysisContext(Report(ReportKind.Awr, 5)),
            [new Finding { Severity = medium ? Severity.Medium : Severity.Low, Impact = 80, ImpactIsShare = isShare, Confidence = confidence, Category = "x", Title = "x", Plain = "x" }]));

    [Theory]
    [InlineData(null, false)]
    [InlineData(null, true)]  // a list by memory reads does not show who used the time
    [InlineData(20.0, false)] // most of the time is missing from the list
    public void ABusyReportWithoutItsMainStatementsGetsNoGrade(double? captured, bool byGets)
    {
        var a = Statspack(4, captured, byGets);
        Assert.False(a.Health.Reliable);
        Assert.Equal("n/a", a.Health.Grade);
        Assert.Contains("does not show which SQL statements used most of the time", a.Health.ReliabilityNote);
        Assert.DoesNotContain("healthy", a.Health.Headline);
        if (captured is null) Assert.Contains("Where to start: The report does not show which SQL statements used the time.", a.Health.Paragraphs);
    }

    [Theory]
    [InlineData(4, 85.0)]    // the statements are there and none dominates
    [InlineData(0.05, null)] // an idle database has nothing to show
    public void AReportThatHidesNothingKeepsItsGoodGrade(double sessions, double? captured)
    {
        var a = Statspack(sessions, captured);
        Assert.True(a.Health.Reliable);
        Assert.True(GoodGrade(a), a.Health.Grade + " " + string.Join(" | ", a.Findings.Where(f => f.Severity <= Severity.Low).Select(f => f.Title)));
    }

    [Fact]
    public void AProvenProblemKeepsItsGradeWhenTheStatementsAreMissing()
    {
        var a = Statspack(6, null, false, ("enq: TX - row lock contention", "Application", 60));
        Assert.True(a.Health.Reliable);
        Assert.False(GoodGrade(a));
        Assert.NotEqual("n/a", a.Health.Grade);
    }

    [Fact]
    public void TheSummaryStartsWhereThePlanStarts()
    {
        foreach (var a in new[] { Ash(5, 99), Ash(5, 30), Statspack(6, 85, false, ("enq: TX - row lock contention", "Application", 60)) })
        {
            var start = Assert.Single(a.Health.Paragraphs, p => p.StartsWith("Where to start: ", StringComparison.Ordinal));
            Assert.Contains(a.Findings, f => start == $"Where to start: {f.Title}." && a.ActionPlan[0].FindingIds.Contains(f.Id));
        }
        var idle = Ash(0.05, 5, 90);
        Assert.Empty(idle.ActionPlan);
        Assert.DoesNotContain(idle.Health.Paragraphs, p => p.StartsWith("Where to start", StringComparison.Ordinal));
    }
}
