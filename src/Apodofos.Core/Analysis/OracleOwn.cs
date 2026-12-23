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
    // names that end in a dollar sign, checked against the list of dictionary tables; V$SESSION and other views are not on it, people query them too
    [GeneratedRegex(@"(?<![\w$#])(?<name>[a-z]\w*)\$(?![\w$#])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DollarName();

    // the workload repository, the marks that Oracle puts in its own statements, and the calls of the automatic maintenance jobs
    [GeneratedRegex(@"(?<![\w$])(?:wr[himrp]\$_\w+|smon_scn_time)(?![\w$])|_parallel_syspls_obey_force|'16391176:1'|/\*\s*(?:KSXM|QOSH|QOSLIVE|OPT_DYN_SAMP|DS_SVC|SQL Analyze)\b"
                    + @"|gather_database_stats_job_proc|auto_space_advisor_job_proc|dbms_auto_report_internal|dbms_report\.get_report|\bwith\s+monitor_data\s+as\b|\bprvt_hdm\b|dbms_workload_repository|statspack\.snap\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Mark();

    [GeneratedRegex(@"'(?:[^']|'')*'")]
    private static partial Regex Literal();

    private static readonly Lazy<HashSet<string>> DictionaryTables = new(() =>
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var stream = typeof(OracleOwn).Assembly.GetManifestResourceStream("Apodofos.DictionaryTables.txt");
        if (stream is null) return names;
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
            if (!line.StartsWith('#')) names.UnionWith(line.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return names;
    });

    [GeneratedRegex(@"^SQL (?<id>\w+) (?:used|accounted for) ")]
    private static partial Regex StatementFinding();

    private static readonly HashSet<string> Schemas = new(StringComparer.OrdinalIgnoreCase)
    {
        "SYS", "SYSTEM", "SYSBACKUP", "SYSDG", "SYSKM", "SYSRAC", "SYSMAN", "AUDSYS", "OUTLN", "DBSNMP", "APPQOSSYS", "DBSFWUSER", "GGSYS", "GSMADMIN_INTERNAL",
        "GSMCATUSER", "GSMUSER", "XDB", "WMSYS", "CTXSYS", "MDSYS", "ORDSYS", "ORDDATA", "ORDPLUGINS", "OLAPSYS", "LBACSYS", "DVSYS", "DVF", "OJVMSYS", "ORACLE_OCM", "PERFSTAT",
    };

    public static bool IsStatement(string? text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        if (Mark().IsMatch(text)) return true;
        return text.Contains('$') && DollarName().Matches(Literal().Replace(text, "''")).Any(m => DictionaryTables.Value.Contains(m.Groups["name"].Value));
    }

    /// <summary>True when the automatic job that gathers optimizer statistics ran in the period of the report.</summary>
    internal static bool StatisticsJobRan(AnalysisContext ctx) =>
        ctx.SqlTexts.Values.Any(IsStatisticsJob)
        || ctx.Report.Tables.Where(t => t.TitleStartsWith("SQL ordered by")).Any(t => t.DataRows.Any(r => IsStatisticsJob(r.Str("SQL Text"))));

    private static bool IsStatisticsJob(string text) => text.Contains("gather_database_stats_job_proc", StringComparison.OrdinalIgnoreCase);

    public static bool IsSchema(string? owner) => !string.IsNullOrWhiteSpace(owner) && Schemas.Contains(owner.Trim());

    /// <summary>Per second, how often Oracle's own statements in this section ran or were parsed; the report lists only the top ones, so it is a lower limit.</summary>
    internal static double PerSecond(AnalysisContext ctx, string table, string column) =>
        ctx.ElapsedSec is > 0 and var seconds && ctx.Report.Table(table) is { } t ? t.DataRows.Where(r => IsStatement(TextOf(ctx, r))).Sum(r => r.Num(column) ?? 0) / seconds : 0;

    internal static string TextOf(AnalysisContext ctx, AwrRow row) => ctx.SqlTexts.TryGetValue(row.Str("SQL Id"), out var full) ? full : row.Str("SQL Text");

    // the statement names a table or view in the part of the text that the report shows
    [GeneratedRegex(@"\b(?:from|into|update|join|begin|declare|call)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Target();

    /// <summary>
    /// True when nothing in the row says that the application sent the statement: it is Oracle's own, or it ran in the root of a
    /// container database without a module, or the text report cut it off before the first table.
    /// </summary>
    internal static bool IsNotFromTheApplication(AnalysisContext ctx, AwrRow row)
    {
        var text = TextOf(ctx, row);
        if (IsStatement(text)) return true;
        if (row.Str("SQL Module", "Module").Trim().Length > 0) return false;
        return row.Str("PDB Name", "Container Name").Trim().Equals("CDB$ROOT", StringComparison.OrdinalIgnoreCase)
               || text.Length >= 250 && ctx.Report.Format == AwrReportFormat.Text && !Target().IsMatch(text);
    }

    /// <summary>What makes Oracle run this statement often, and what can be done about it.</summary>
    internal static string Cause(string text) =>
        Regex.IsMatch(text, @"(?<!\w)undo\$", RegexOptions.IgnoreCase) || Regex.IsMatch(text, @"wrh\$_undostat", RegexOptions.IgnoreCase)
            ? "Statements on UNDO$ or the undo statistics: Oracle looks for undo space. Check the size of the undo tablespace (see the findings on undo)."
        : Regex.IsMatch(text, @"update\s+(sys\.)?seq\$", RegexOptions.IgnoreCase)
            ? "Increase CACHE on the busiest sequences: Oracle updates SEQ$ each time a sequence has used up its cached numbers."
        : Regex.IsMatch(text, @"_parallel_syspls_obey_force|\bhist_head\$|\bhistgrm\$|\boptstat_|\bwri\$_optstat|QOSH|KSXM|gather_database_stats_job_proc", RegexOptions.IgnoreCase)
            ? "Oracle was gathering optimizer statistics (automatic job in the maintenance window, or a DBMS_STATS call). This is normal work; if it hurts the application, move the maintenance window to a quieter time."
        : Regex.IsMatch(text, @"dbms_auto_report|dbms_report\.|monitor_data|prvt_hdm|dbms_workload_repository|statspack\.snap|\bwr[himrp]\$_", RegexOptions.IgnoreCase)
            ? "This is Oracle's own monitoring (snapshots and automatic reports). Its cost is fixed and small; it only shows up because the database had little else to do."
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
