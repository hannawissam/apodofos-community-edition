// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;
using Apodofos.Core.Model;
using static Apodofos.Core.Analysis.AnalysisContext;

namespace Apodofos.Core.Analysis;

/// <summary>
/// Ranked "Fix first" plan: the five actions with the best payoff. Root-cause groups count once (their members overlap,
/// so their impacts are not added). Expected impact is the share of DB time the finding involves, an upper bound
/// of what the fix can win, not a promise.
/// </summary>
public static class ActionPlanBuilder
{
    private static readonly Regex HighEffort = new(@"redesign|re-?architect|partition|rewrite|change the application|application change|add (more )?(cpu|memory|disk)|hardware|migrate|upgrade|resharding|new storage|schema", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SourceLabel = new(@": (practice|documented): ", RegexOptions.Compiled);
    private static readonly Regex LowEffort = new(@"alter system|parameter|gather|statistics|increase|enable|set |resize|check ", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex HighRisk = new(@"restart|downtime|outage|upgrade|spfile|flush|kill|resize.*redo|drop |truncate|hardware|migrate", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MediumRisk = new(@"alter (system|table|index)|index|hint|baseline|profile|plan|cursor_sharing|parameter|create |rebuild|partition|rewrite", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static List<ActionItem> Build(List<Finding> findings, List<RootCauseGroup> groups, ReportKind kind = ReportKind.Awr)
    {
        var plan = new List<ActionItem>();
        try
        {
            var actionable = findings.Where(f => f.Severity <= Severity.Low && f.Category is not ("Report scope" or "Report quality" or "Statspack")).ToList();
            var byId = actionable.ToDictionary(f => f.Id);
            var used = new HashSet<string>();
            var candidates = new List<(ActionItem Item, double Score, bool Urgent)>();

            foreach (var g in groups)
            {
                var ms = g.FindingIds.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
                if (ms.Count == 0) continue;
                foreach (var m in ms) used.Add(m.Id);
                // the group's own cause (symptom) supplies title, recommendation and impact; members only add context
                var lead = byId.TryGetValue(g.LeadFindingId ?? "", out var l) ? l : Lead(ms);
                candidates.Add(Make(lead, ms, g.Title, g.Summary, kind, g.ImpactPct > 0 ? g.ImpactPct : null));
            }
            // a program whose own statements are reported is not a second action: the statements are
            foreach (var f in actionable.Where(f => !used.Contains(f.Id) && !f.Recommendations.Any(r => r.StartsWith("Tune the statements it runs instead", StringComparison.Ordinal) || r.StartsWith("Use these indicators together", StringComparison.Ordinal))))
                candidates.Add(Make(f, [f], null, null, kind, null));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // a failure (Critical or High with solid evidence) comes before any share of time: failed queries cost no DB time and would never rank
            foreach (var (item, _, _) in candidates.OrderBy(c => c.Urgent ? 0 : 1).ThenByDescending(c => c.Score).ThenBy(c => c.Item.FindingIds.First()))
            {
                if (!seen.Add(item.Action)) continue;
                item.Rank = plan.Count + 1;
                plan.Add(item);
                if (plan.Count == 5) break;
            }
        }
        catch { /* the plan is a convenience: never fail the analysis */ }
        return plan;
    }

    /// <summary>
    /// The plan and the root causes are written before a caller adds, removes or rewords findings. Afterwards every step must again answer a finding that is there,
    /// with a recommendation that this finding really gives; a step that cannot is dropped.
    /// </summary>
    public static void Settle(AnalysisResult result)
    {
        var byId = result.Findings.Where(f => f.Id.Length > 0).GroupBy(f => f.Id, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        string Bare(string text) => SourceLabel.Replace(": " + text, ": ", 1)[2..];
        string Reworded(string text, string advice, Confidence confidence)
        {
            const string from = "Fix first: ", to = " Confidence: ";
            var start = text.LastIndexOf(from, StringComparison.Ordinal);
            var end = start < 0 ? -1 : text.IndexOf(to, start, StringComparison.Ordinal);
            return end < 0 ? text : text[..(start + from.Length)] + advice + to + confidence + ".";
        }

        foreach (var group in result.RootCauses)
        {
            group.FindingIds = group.FindingIds.Where(byId.ContainsKey).ToList();
            if (group.FindingIds.Count == 0) continue;
            if (!byId.ContainsKey(group.LeadFindingId)) group.LeadFindingId = group.FindingIds[0];
            if (byId[group.LeadFindingId].Recommendations.FirstOrDefault(r => r.Length > 0) is { } first) group.Summary = Reworded(group.Summary, first, byId[group.LeadFindingId].Confidence);
        }
        result.RootCauses.RemoveAll(group => group.FindingIds.Count == 0);

        var plan = new List<ActionItem>();
        var steps = new Dictionary<string, ActionItem>(StringComparer.Ordinal);
        foreach (var item in result.ActionPlan)
        {
            item.FindingIds = item.FindingIds.Where(byId.ContainsKey).ToList();
            var members = item.FindingIds.Select(id => byId[id]).ToList();
            if (members.Count == 0) continue;
            var given = members.SelectMany(f => f.Recommendations).Where(r => r.Length > 0 && item.Action.EndsWith(Bare(r), StringComparison.Ordinal)).OrderByDescending(r => r.Length).FirstOrDefault();
            if (given is null)
            {
                var group = result.RootCauses.FirstOrDefault(g => item.Action.StartsWith(g.Title + ": ", StringComparison.Ordinal) && g.FindingIds.Intersect(item.FindingIds, StringComparer.Ordinal).Any());
                var lead = group is not null && byId[group.LeadFindingId].Recommendations.Count > 0 ? byId[group.LeadFindingId] : members.FirstOrDefault(f => f.Recommendations.Count > 0);
                if (lead?.Recommendations.FirstOrDefault(r => r.Length > 0) is not { } advice) continue;
                item.Action = (group?.Title ?? Shorten(lead.Title)) + ": " + Bare(advice);
                given = advice;
                if (!members.Contains(lead)) // the leading finding of the cause gives the advice: the step links to it
                {
                    members.Add(lead);
                    item.FindingIds = [lead.Id, .. item.FindingIds];
                }
            }
            // the explanation names the same action, and the step is as certain as the finding that gives it
            item.Confidence = members.Where(f => f.Recommendations.Contains(given, StringComparer.Ordinal)).Select(f => f.Confidence).DefaultIfEmpty(item.Confidence).Min();
            item.Why = Reworded(item.Why, given, item.Confidence);
            // one action answers several findings: it is one step
            if (steps.TryGetValue(Bare(given), out var same))
            {
                same.FindingIds = same.FindingIds.Union(item.FindingIds, StringComparer.Ordinal).ToList();
                continue;
            }
            steps[Bare(given)] = item;
            item.Rank = plan.Count + 1;
            plan.Add(item);
        }
        result.ActionPlan = plan;
    }

    private static string Shorten(string title)
    {
        var t = title.TrimEnd('.', ':', ' ');
        return t.Length <= 110 ? t : t[..107].TrimEnd() + "...";
    }

    private static Finding Lead(List<Finding> ms) =>
        ms.Where(f => f.Recommendations.Count > 0).OrderBy(f => f.Severity).ThenByDescending(f => f.Impact).FirstOrDefault()
        ?? ms.OrderBy(f => f.Severity).ThenByDescending(f => f.Impact).First();

    private static (ActionItem, double, bool) Make(Finding lead, List<Finding> members, string? groupTitle, string? groupSummary, ReportKind kind, double? causalImpact)
    {
        // members of a group overlap (the same DB time seen from several angles), so use the largest share, not the sum
        var timeWord = kind == ReportKind.Ash ? "active session time" : "DB time";
        // a group is worth what its cause is worth (the wait event / resource), not what its member statements add up to
        var impact = Math.Clamp(causalImpact is > 0 ? causalImpact.Value : members.Max(m => m.Impact), 0, 100);
        // only a member whose figure is a share of time may be quoted as one; the others carry a ranking score
        var share = Math.Clamp(members.Where(m => m.ImpactIsShare).Select(m => m.Impact).DefaultIfEmpty(0).Max(), 0, 100);
        if (causalImpact is > 0 && share > 0) share = Math.Min(share, causalImpact.Value);
        var rec = lead.Recommendations.FirstOrDefault(r => !r.StartsWith("This is a PL/SQL call", StringComparison.OrdinalIgnoreCase)) ?? lead.Recommendations.FirstOrDefault() ?? lead.Title;
        // label = what the recommendation is about: the group's cause, or the finding's own title for a finding that stands alone
        var action = groupTitle != null ? $"{groupTitle}: {rec}" : $"{Shorten(lead.Title)}: {rec}";
        var probe = string.Join(" ", lead.Recommendations.Take(2)) + " " + lead.Title;
        // the source of an advice ("practice:", "documented:") is a label of the finding, not part of the action
        action = SourceLabel.Replace(action, ": ", 1);
        var effort = HighEffort.IsMatch(probe) ? "High" : LowEffort.IsMatch(rec) ? "Low" : "Medium";
        var risk = HighRisk.IsMatch(probe) ? "High" : MediumRisk.IsMatch(probe) ? "Medium" : "Low";
        var conf = members.Select(m => m.Confidence).Min(); // the best-supported member decides
        var why = groupTitle != null ? $"{groupTitle}: {lead.Title}. {groupSummary}" : lead.Title + ".";
        var item = new ActionItem
        {
            Action = action,
            Why = why,
            ExpectedImpactPct = Math.Round(impact, 1),
            ExpectedImpact = impact >= 99 ? "affects the whole workload"
                : share >= 1 ? $"involves about {N(share, 0)}% of {timeWord} (upper bound)"
                : impact >= 1 ? $"ranked by severity: not one share of {timeWord}"
                : $"stability / hygiene: not measured in {timeWord}",
            Effort = effort,
            Risk = risk,
            Confidence = conf,
            FindingIds = members.OrderBy(m => m.Severity).ThenByDescending(m => m.Impact).Select(m => m.Id).ToList()
        };
        var sev = members.Min(m => m.Severity) switch { Severity.Critical => 40, Severity.High => 25, Severity.Medium => 12, _ => 3 };
        var confFactor = conf switch { Confidence.High => 1.0, Confidence.Medium => 0.7, _ => 0.4 };
        var effortPenalty = effort switch { "High" => 8, "Medium" => 3, _ => 0 };
        // a figure that is not a share of time (a percentage of reads, a rate) must not outrank measured time
        var weight = share >= 1 || impact < 1 ? impact : impact * 0.15;
        var score = Math.Min(weight, 60) * confFactor + sev * confFactor - effortPenalty;
        return (item, score, members.Any(m => m.Severity <= Severity.High && m.Confidence == Confidence.High));
    }
}
