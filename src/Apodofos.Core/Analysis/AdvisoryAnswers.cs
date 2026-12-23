// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Globalization;
using System.Text.RegularExpressions;
using Apodofos.Core.Model;
using Apodofos.Core.Parsing;

namespace Apodofos.Core.Analysis;

/// <summary>
/// Reads Oracle's own memory advisories of the report and answers with them. A recommendation that would send the reader to an advisory ("increase it if advised")
/// is replaced by what that advisory says, so every finding gives the same answer. Without the advisory in the report the sentence stays as it was written.
/// </summary>
public static class AdvisoryAnswers
{
    private const double Material = 0.05;
    private const double MB = 1024d * 1024;

    /// <summary>What an advisory says: the sentence, and the size to set when a larger one is worth it.</summary>
    public sealed record Answer(string Text, string? Size = null);

    /// <summary>
    /// The one rule that picks a larger size: the smallest size that brings at least 90% of the best gain that Oracle estimates, and nothing when even the best
    /// gain is below 5%. Returns the index into <paramref name="gains"/> (sizes ascending), or -1.
    /// </summary>
    public static int SmallestWorthwhile(IReadOnlyList<double> gains)
    {
        var best = gains.Count == 0 ? 0 : gains.Max();
        if (best < Material - 1e-9) return -1;
        for (var i = 0; i < gains.Count; i++)
            if (gains[i] >= best * 0.90 - 1e-9 && gains[i] >= Material - 1e-9) return i;
        return -1;
    }

    /// <summary>The PGA target with which Oracle lets one sort or join use <paramref name="bytes"/>: a fifth of a target up to 500 MB, 100 MB up to 1 GB, a tenth above.</summary>
    public static double TargetForOneWorkArea(double bytes) => bytes <= 100 * MB ? bytes * 5 : bytes * 10;

    /// <summary>Replaces the sentences that send the reader to an advisory.</summary>
    internal static void Apply(AnalysisContext ctx) => Apply(ctx.Findings, ctx);

    /// <summary>The same for a list of findings.</summary>
    private static void Apply(IReadOnlyCollection<Finding> findings, AnalysisContext ctx)
    {
        if (RedoWriteMs(ctx) is { } redo)
            foreach (var finding in findings.Where(f => f.Recommendations.Any(r => r.StartsWith(AsksRedo, StringComparison.Ordinal))))
                finding.Recommendations = finding.Recommendations.Select(r => r.StartsWith(AsksRedo, StringComparison.Ordinal) ? redo.Text : r).ToList();
        var pga = new Lazy<Answer?>(() => Pga(ctx));
        var shared = new Lazy<Answer?>(() => SharedPool(ctx));
        var buffer = new Lazy<Answer?>(() => BufferCache(ctx));
        foreach (var finding in findings)
        {
            if (!finding.Recommendations.Any(r => r.Contains("Advisory", StringComparison.Ordinal))) continue;
            var answered = new List<string>();
            foreach (var text in finding.Recommendations)
            {
                bool Asks(string advisory) => text.Contains(advisory, StringComparison.Ordinal) && Regex.IsMatch(text, "^(Review|Check|Otherwise increase)|and checking the");
                var answer = Asks("PGA Memory Advisory") ? pga.Value : Asks("Shared Pool Advisory") ? shared.Value : Asks("Buffer Pool Advisory") ? buffer.Value : null;
                if (answer is null) { answered.Add(text); continue; }
                var kept = text.Replace(" and checking the Buffer Pool Advisory", "", StringComparison.Ordinal);
                if (!kept.Equals(text, StringComparison.Ordinal)) answered.Add(kept);
                answered.Add(answer.Text);
            }
            finding.Recommendations = answered.Distinct(StringComparer.Ordinal).ToList(); // a new list: knowledge entries are shared
        }
    }

    private const string AsksRedo = "If the average 'log file parallel write' takes longer than about 5 ms";

    /// <summary>What the measured redo write time says about the redo storage; null when the report has no such figure.</summary>
    internal static Answer? RedoWriteMs(AnalysisContext ctx)
    {
        if (ctx.Report.Table("Background Wait Events")?.RowByLabel("log file parallel write") is not { } row) return null;
        var ms = Rules.RuleHelpers.AvgMs(row.Num("Avg wait (ms)", "Avg Wait(ms)", "Wait Avg(ms)", "Avg wait"), row.Num("Total Wait Time (s)", "Total Wait Time (sec)", "Time (s)", "Time(s)"), row.Num("Waits"));
        if (ms is not > 0) return null;
        return new Answer(ms <= 5
            ? $"The redo storage is not the cause: a redo write took {AnalysisContext.Ms(ms)} on average ('log file parallel write'), within the usual 5 ms. Faster storage would hardly help."
            : Rules.RuleHelpers.ProcessorsContended(ctx)
            ? $"A redo write took {AnalysisContext.Ms(ms)} on average ('log file parallel write'), above the usual 5 ms, but the processors were contended and the log writer waits for one as well. Solve that first; the figure does not prove that the storage is slow."
            : $"The redo writes are slow: one took {AnalysisContext.Ms(ms)} on average ('log file parallel write'), and under 5 ms is usual. Check the devices of the online redo logs, and place the logs on faster, dedicated storage.");
    }

    /// <summary>Null when the report has no PGA advisory for the present target.</summary>
    internal static Answer? Pga(AnalysisContext ctx)
    {
        if (ctx.Report.Table("PGA Memory Advisory") is not { } table) return null;
        var rows = table.DataRows.Where(r => r.Num("Size Factr") is > 0 && r.Num("Estd PGA Cache Hit %") is not null)
            .Select(r => (Factor: r.Num("Size Factr")!.Value, Mb: r.Num("PGA Target Est (MB)"), Hit: r.Num("Estd PGA Cache Hit %")!.Value, Over: r.Num("Estd PGA Overalloc Count") ?? 0))
            .OrderBy(r => r.Factor).ToList();
        if (rows.All(r => Math.Abs(r.Factor - 1) > 0.001)) return null;
        var now = rows.First(r => Math.Abs(r.Factor - 1) <= 0.001);
        var larger = rows.Where(r => r.Factor > 1 && r.Over <= 0 && r.Mb is > 0).ToList();
        if (now.Over > 0 && larger.Count == 0)
            return new Answer("Increase PGA_AGGREGATE_TARGET: Oracle had to use more than the target, and even the largest size that the PGA Memory Advisory tested is too small. Take the largest PGA that was really allocated (V$PGASTAT, 'maximum PGA allocated') plus a fifth, provided host memory allows.");
        var pick = now.Over > 0 ? 0 : SmallestWorthwhile(larger.Select(r => (r.Hit - now.Hit) / 100).ToList());
        if (pick >= 0)
        {
            var size = Math.Ceiling(larger[pick].Mb!.Value).ToString("0", CultureInfo.InvariantCulture) + "M";
            return new Answer($"Increase PGA_AGGREGATE_TARGET to {size}: the smallest size for which the PGA Memory Advisory predicts "
                + (now.Over > 0 ? "no over-allocation" : "nearly the best result") + ", provided host memory allows.", size);
        }
        // no gain is predicted; the work areas that went to disk may still be larger than one of them is allowed to be
        var spilled = (ctx.Report.Table("PGA Aggr Target Histogram")?.DataRows ?? [])
            .Select(r => (Low: Bytes(r.Str("Low Optimal")), High: Bytes(r.Str("High Optimal")), Count: (r.Num("1-Pass Execs") ?? 0) + (r.Num("M-Pass Execs") ?? 0)))
            .Where(r => r.Count > 0 && r.High > 0).ToList();
        var bound = (ctx.Report.Table("PGA Aggr Target Stats")?.DataRows.Cast<AwrRow?>().LastOrDefault()?.Num("Global Mem Bound(K)") ?? 0) * 1024;
        if (spilled.Count > 0 && bound > 0)
        {
            var total = spilled.Sum(r => r.Count);
            var largest = spilled.Where(r => r.Count >= total * 0.1).OrderByDescending(r => r.High).First();
            if (largest.High > bound * 1.01)
                return new Answer($"The PGA Memory Advisory predicts no gain from a larger PGA_AGGREGATE_TARGET, but one sort or join may use at most {Size(bound)} now, and the ones that went to disk need {Size(largest.Low)} to {Size(largest.High)}. "
                    + $"Make them handle fewer rows first. Where that is not possible, a target of {Size(TargetForOneWorkArea(largest.High))} lets one of them use {Size(largest.High)}, provided host memory allows.");
        }
        return new Answer("Leave PGA_AGGREGATE_TARGET as it is: the PGA Memory Advisory of this report predicts no real gain from a larger one.");
    }

    internal static Answer? SharedPool(AnalysisContext ctx) =>
        Curve(ctx.Report.Table("Shared Pool Advisory")?.DataRows, ["SP Size Factr"], ["Shared Pool Size(M)"], ["Est LC Time Saved Factr"], lowerIsBetter: false,
            (size, gain) => $"Give the shared pool about {size}: the Shared Pool Advisory predicts {gain} more parse time saved, provided host memory allows.",
            "Leave the shared pool at its size: the Shared Pool Advisory of this report predicts no real gain from a larger one.");

    internal static Answer? BufferCache(AnalysisContext ctx) =>
        Curve(ctx.Report.Table("Buffer Pool Advisory")?.DataRows.Where(r => r.Str("P") is "D" or ""), ["Size Factor", "Size Factr"], ["Size for Est (M)"], ["Est Phys Read Factor", "Estd Phys Read Factor"], lowerIsBetter: true,
            (size, gain) => $"Give the buffer cache about {size}: the Buffer Pool Advisory predicts {gain} fewer disk reads, provided host memory allows.",
            "Leave the buffer cache at its size: the Buffer Pool Advisory of this report predicts no real gain from a larger one.");

    private static Answer? Curve(IEnumerable<AwrRow>? rows, string[] factor, string[] size, string[] cost, bool lowerIsBetter, Func<string, string, string> more, string enough)
    {
        var points = (rows ?? []).Select(r => (Factor: r.Num(factor), Mb: r.Num(size), Cost: r.Num(cost))).Where(p => p is { Factor: > 0, Mb: > 0, Cost: not null }).OrderBy(p => p.Mb).ToList();
        var now = points.FirstOrDefault(p => Math.Abs(p.Factor!.Value - 1) < 0.001);
        if (now.Cost is not > 0) return null;
        var larger = points.Where(p => p.Factor > 1).ToList();
        if (larger.Count == 0) return null;
        var gains = larger.Select(p => (lowerIsBetter ? now.Cost.Value - p.Cost!.Value : p.Cost!.Value - now.Cost.Value) / now.Cost.Value).ToList();
        var pick = SmallestWorthwhile(gains);
        if (pick < 0) return new Answer(enough);
        return new Answer(more(Size(larger[pick].Mb!.Value * MB), (gains[pick] * 100).ToString("0", CultureInfo.InvariantCulture) + "%"), larger[pick].Mb!.Value.ToString("0", CultureInfo.InvariantCulture) + "M");
    }

    /// <summary>"128M", "2K" or "1,024K" of the work-area histogram as bytes; 0 when it is no size.</summary>
    private static double Bytes(string text)
    {
        var match = Regex.Match(text.Trim(), @"^([\d.,]+)\s*([KMGT]?)B?$", RegexOptions.IgnoreCase);
        if (!match.Success || NumberParser.Parse(match.Groups[1].Value) is not { } value) return 0;
        return value * Math.Pow(1024, " KMGT".IndexOf(match.Groups[2].Value.ToUpperInvariant() is { Length: 1 } unit ? unit : " ", StringComparison.Ordinal));
    }

    private static string Size(double bytes) => bytes >= 10 * 1024 * MB
        ? (bytes / 1024 / MB).ToString("0.#", CultureInfo.InvariantCulture) + " GB"
        : Math.Round(bytes / MB) >= 1 ? Math.Round(bytes / MB).ToString("#,0", CultureInfo.InvariantCulture) + " MB" : Math.Round(bytes / 1024).ToString("0", CultureInfo.InvariantCulture) + " KB";
}
