// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using Apodofos.Core.Analysis.Rules;
using Apodofos.Core.Model;
using static Apodofos.Core.Analysis.AnalysisContext;

namespace Apodofos.Core.Analysis;

/// <summary>
/// Score, grade and headline of every report type. A severity says how urgent a finding is and stays low while nothing proves that users
/// waited; the verdict also looks at the measured share of time, so that it never calls a period healthy beside a cause that took most of it.
/// </summary>
internal static class Verdict
{
    /// <summary>The lowest score of a good grade (A or B).</summary>
    private const int Good = 75;

    /// <summary>
    /// 100 minus the weight of every finding. One serious problem is enough to make a database unhealthy, however well the rest
    /// works: a critical finding keeps the score below 60, a high one below 75, so the headline never contradicts the findings.
    /// </summary>
    internal static int Score(List<Finding> findings)
    {
        var score = 100 - findings.Sum(f => f.Severity switch { Severity.Critical => 25, Severity.High => 10, Severity.Medium => 4, Severity.Low => 1, _ => 0 });
        var limit = findings.Any(f => f.Severity == Severity.Critical) ? 59 : findings.Any(f => f.Severity == Severity.High) ? Good - 1 : 100;
        return Math.Clamp(score, 0, limit);
    }

    /// <summary>
    /// The score with the measured shares: a share that <see cref="SeverityMath.FromDbTimePct"/> puts on its top step leaves no good grade,
    /// one on the step below leaves no A. A quiet period is exempt: a large share of little work is little work.
    /// </summary>
    internal static int Score(AnalysisContext ctx, List<Finding> findings)
    {
        var score = Score(findings);
        if (SeverityMath.LightLoad(ctx)) return score;
        return SeverityMath.FromDbTimePct(LargestShare(findings)) switch
        {
            Severity.Critical => Math.Min(score, Good - 1),
            Severity.High => Math.Min(score, 89),
            _ => score
        };
    }

    /// <summary>The largest share of time that a finding proves, 0 when there is none. Low findings, ranking figures and shares of something else do not count.</summary>
    private static double LargestShare(List<Finding> findings) =>
        findings.Where(f => f.Severity <= Severity.Medium && f.ImpactIsShare && f.Confidence != Confidence.Low).Select(f => f.Impact).DefaultIfEmpty(0).Max();

    /// <summary>Score, grade and headline, in the words of the report type: ASH knows samples, the others database time.</summary>
    public static HealthSummary Build(AnalysisContext ctx, List<Finding> findings, List<string> paragraphs)
    {
        var ash = ctx.Report.Kind == ReportKind.Ash;
        var counts = Enum.GetValues<Severity>().ToDictionary(s => s.ToString(), s => findings.Count(f => f.Severity == s));
        var score = Score(ctx, findings);
        var grade = score switch { >= 90 => "A", >= Good => "B", >= 60 => "C", >= 40 => "D", _ => "F" };
        var headline = score switch
        {
            >= 90 => ash ? "Nothing alarming in the sampled activity of this period." : "The database looks healthy in this period.",
            >= Good => ash ? "The sampled activity shows a few things worth improving." : "The database is in reasonable shape, with a few things worth improving.",
            >= 60 => ash ? "The sampled activity shows performance problems worth fixing." : "The database shows performance problems that are worth fixing.",
            >= 40 => ash ? "The sampled activity shows significant performance problems." : "The database has significant performance problems.",
            _ => ash ? "The sampled activity shows serious performance problems that need urgent attention." : "The database has serious performance problems that need urgent attention."
        };
        // a dominant share without proof that users waited is told as what it is: a share
        var share = LargestShare(findings);
        if (score >= 60 && SeverityMath.FromDbTimePct(share) == Severity.Critical && !findings.Any(f => f.Severity < Severity.Medium))
            headline = SeverityMath.LightLoad(ctx)
                ? $"There was little work in this period. One finding concerns {P(share, 0)} of it."
                : $"One finding stands out in this period: it concerns {P(share, 0)} of the {(ash ? "sampled activity" : "database time")}.";
        return new HealthSummary { Score = score, Grade = grade, Headline = headline, Paragraphs = paragraphs, Counts = counts };
    }

    /// <summary>
    /// True when the database was busy, no serious problem is proven, and the report does not show which statements used most of the time.
    /// What is missing could be one dominant statement, so a good grade would be a guess.
    /// </summary>
    internal static bool Unproven(AnalysisContext ctx, List<Finding> findings) =>
        !SeverityMath.LightLoad(ctx) && ctx.Aas is not null && !ShowsTime(ctx.Report) && Score(ctx, findings) >= Good;

    /// <summary>Whether the report shows where the larger part of the time went: by statement, in ASH also by event.</summary>
    internal static bool ShowsTime(AwrReport r)
    {
        bool Has(params string[] titles) => r.Tables.Any(t => t.Rows.Count > 0 && titles.Any(t.TitleStartsWith));
        if (r.Kind == ReportKind.Ash) return Has("Top User Events", "Top SQL with Top Events", "Top SQL Statements");
        if (!HasSqlByTime(r)) return false;
        // AWR keeps the statements with the highest figures, so a statement that dominates cannot be missing.
        // Statspack keeps those above a threshold and says how much of the total it covers.
        return r.Kind != ReportKind.Statspack || CapturedTimePct(r) is not < 50;
    }

    /// <summary>Whether statements are listed by the time they used. Oracle 9i has no such list: there the memory reads stand for it.</summary>
    internal static bool HasSqlByTime(AwrReport r) => r.Tables.Any(t => t.Rows.Count > 0 && t.TitleStartsWith("SQL ordered by")
        && (t.Title.Contains("Elapsed", StringComparison.OrdinalIgnoreCase) || t.Title.Contains("CPU", StringComparison.OrdinalIgnoreCase)
            || r.Info.MajorVersion is < 10 && t.Title.Contains("Gets", StringComparison.OrdinalIgnoreCase)));

    /// <summary>The part of the total time that the listed statements cover, null when the report does not say.</summary>
    private static double? CapturedTimePct(AwrReport r)
    {
        var rows = r.Table("SQL Capture Summary")?.DataRows.ToList() ?? [];
        double? Of(string section) => rows.Where(x => x.Str("Section").Contains(section, StringComparison.OrdinalIgnoreCase)).Select(x => x.Num("Captured SQL %")).FirstOrDefault(v => v is not null);
        return Of("Elapsed") ?? Of("CPU");
    }

    /// <summary>The summary and the "Fix first" plan name the same start. Without a step in the plan there is nothing to start with.</summary>
    public static void NameTheStart(AnalysisContext ctx, AnalysisResult result)
    {
        var start = Unproven(ctx, result.Findings) && result.Findings.FirstOrDefault(f => f.Category == "Statspack" && f.Severity <= Severity.Medium) is { } missing
            ? missing
            : result.Findings.FirstOrDefault(f => result.ActionPlan.FirstOrDefault()?.FindingIds.Contains(f.Id) == true);
        if (start is not null) result.Health.Paragraphs.Add($"Where to start: {start.Title}.");
    }
}
