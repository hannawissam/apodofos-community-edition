// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;
using Apodofos.Core.Model;

namespace Apodofos.Core.Analysis;

/// <summary>
/// What belongs to Oracle itself: the statements that the database runs on its own dictionary, and the schemas that it maintains.
/// They are symptoms of something else. Blaming the application for such a statement, or advising a change of such an object, is a wrong diagnosis.
/// </summary>
public static partial class OracleOwn
{
    // the base tables of the dictionary and of the workload repository; views such as V$SESSION are left out, people query them too
    [GeneratedRegex(@"(?<![\w$])(?:(?:undo|seg|uet|fet|ts|file|obj|tab|col|ind|icol|cdef|ccol|con|user|seq|objauth|sysauth|histgrm|hist_head|syn|view|dependency|access|trigger|lob|props|aud|sum|tabpart|indpart|recyclebin|tab_stats|smon_scn_time|mon_mods|col_usage)\$|wr[himrp]\$_\w+)(?![\w$])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Dictionary();

    [GeneratedRegex(@"^SQL (?<id>\w+) (?:used|accounted for) ")]
    private static partial Regex StatementFinding();

    private static readonly HashSet<string> Schemas = new(StringComparer.OrdinalIgnoreCase)
    {
        "SYS", "SYSTEM", "SYSBACKUP", "SYSDG", "SYSKM", "SYSRAC", "SYSMAN", "AUDSYS", "OUTLN", "DBSNMP", "APPQOSSYS", "DBSFWUSER", "GGSYS", "GSMADMIN_INTERNAL",
        "GSMCATUSER", "GSMUSER", "XDB", "WMSYS", "CTXSYS", "MDSYS", "ORDSYS", "ORDDATA", "ORDPLUGINS", "OLAPSYS", "LBACSYS", "DVSYS", "DVF", "OJVMSYS", "ORACLE_OCM",
    };

    public static bool IsStatement(string? text) => !string.IsNullOrEmpty(text) && Dictionary().IsMatch(text);

    public static bool IsSchema(string? owner) => !string.IsNullOrWhiteSpace(owner) && Schemas.Contains(owner.Trim());

    /// <summary>Per second, how often Oracle's own statements in this section ran or were parsed; the report lists only the top ones, so it is a lower limit.</summary>
    internal static double PerSecond(AnalysisContext ctx, string table, string column) =>
        ctx.ElapsedSec is > 0 and var seconds && ctx.Report.Table(table) is { } t ? t.DataRows.Where(r => IsStatement(TextOf(ctx, r))).Sum(r => r.Num(column) ?? 0) / seconds : 0;

    internal static string TextOf(AnalysisContext ctx, AwrRow row) => ctx.SqlTexts.TryGetValue(row.Str("SQL Id"), out var full) ? full : row.Str("SQL Text");

    /// <summary>What makes Oracle run this statement often, and what can be done about it.</summary>
    internal static string Cause(string text) =>
        Regex.IsMatch(text, @"(?<!\w)undo\$", RegexOptions.IgnoreCase) || Regex.IsMatch(text, @"wrh\$_undostat", RegexOptions.IgnoreCase)
            ? "Statements on UNDO$ or the undo statistics: Oracle looks for undo space. Check the size of the undo tablespace (see the findings on undo)."
        : Regex.IsMatch(text, @"update\s+(sys\.)?seq\$", RegexOptions.IgnoreCase)
            ? "Increase CACHE on the busiest sequences: Oracle updates SEQ$ each time a sequence has used up its cached numbers."
        : "Statements on the other dictionary tables usually follow from parsing, space allocation or DDL. Look at the findings on these subjects.";

    /// <summary>A top statement that is Oracle's own gets no tuning advice: it has no application to change and its tables must not be indexed.</summary>
    internal static void Apply(AnalysisContext ctx)
    {
        foreach (var finding in ctx.Findings)
        {
            if (StatementFinding().Match(finding.Title) is not { Success: true } match || !ctx.SqlTexts.TryGetValue(match.Groups["id"].Value, out var text) || !IsStatement(text)) continue;
            finding.Recommendations = ["Oracle runs this statement for itself. Do not tune it and do not change the dictionary tables: remove what causes it.", Cause(text)];
            finding.Sql = [];
        }
    }
}
