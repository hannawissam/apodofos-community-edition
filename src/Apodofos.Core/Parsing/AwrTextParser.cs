// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Apodofos.Core.Knowledge;
using Apodofos.Core.Model;

namespace Apodofos.Core.Parsing;

/// <summary>
/// Parser for AWR plain-text reports (awrrpt.sql with report_type = 'text').
/// <para>
/// Fixed-width tables are located through their "----- ------" ruler lines, which define the column boundaries
/// (only dash groups are columns; the area left of the first group is an implicit label column). Column headings
/// are the 1-3 lines above the ruler (or the "~~~~" line itself) and each heading word belongs to the column whose
/// territory contains its first character. Key/value grids such as "Instance Efficiency Percentages" are read via
/// "Label: value" pairs. Titles lose their "DB/Inst: ... Snaps: a-b" suffix, "-&gt;" note lines are skipped, the extra
/// "Module:" / SQL text lines of the "SQL ordered by" sections are attached to their row, and the two stacked rulers
/// of Tablespace / File IO Stats are merged into one row per object. The parser never throws; unknown shapes become
/// best-effort tables. A minimal HTML rendering is produced so the report can still be shown side by side.
/// </para>
/// </summary>
public static partial class AwrTextParser
{
    [GeneratedRegex(@"^[\s\-~]+$")]
    private static partial Regex RulerChars();

    [GeneratedRegex(@"([A-Za-z%][A-Za-z0-9 %/()&\-\.>]{1,45}?)\s*:\s+([-+]?[\d.,'’]*\d[KMGT]?)")]
    private static partial Regex KeyValue();

    [GeneratedRegex(@"^[0-9a-z]{13}$")]
    private static partial Regex SqlIdRegex();

    [GeneratedRegex(@"(?:\s*DB/Inst:|\s+(?:DB Id/Inst:|Snaps?:)).*$", RegexOptions.IgnoreCase)]
    private static partial Regex TitleSuffix();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Spaces();

    /// <summary>"   PDB: SALESPDB": the container an entry belongs to, printed on a line of its own in a multitenant database.</summary>
    [GeneratedRegex(@"^\s{2,4}PDB:\s+(\S+)$")]
    private static partial Regex ContainerLine();

    [GeneratedRegex(@"^\s+ADDM Report for Task\b")]
    private static partial Regex AddmReport();

    [GeneratedRegex(@"^\s{16,}(-{20,})$")]
    private static partial Regex SpanRuler();

    /// <summary>A column of a fixed-width text table.</summary>
    internal readonly record struct Column(int Start, int End);
    /// <summary>A piece of a text line with its position.</summary>
    internal readonly record struct Token(int Start, string Text);

    /// <summary>A table while its text lines are still being read.</summary>
    private sealed class Draft
    {
        public int FirstLine;
        public string Title = "";
        public List<string> Headers = [];
        public List<string[]> Rows = [];
    }

    /// <summary>Text spellings that differ from the HTML report (normalised text, see AwrTable.Normalize) -> HTML spelling.</summary>
    private static readonly Dictionary<string, string> HeaderAliases = new(StringComparer.Ordinal)
    {
        ["wait ms"] = "Avg wait (ms)",
        ["av reads/s"] = "Av Rds/s",
        ["av writes/s"] = "Writes avg/s",
        ["curs/sess"] = "Cursors/Session",
        ["total time sec"] = "Total Wait Time (sec)",
        ["db role"] = "Role",
        ["pdbs"] = "Pluggable Databases Open",
        [AwrTable.Normalize("UnOptimized Reqs per Exe")] = "UnOptimized Reqs per Exec",
        // headings that the 80-column page shortens or splits
        [AwrTable.Normalize("Load Begin")] = "Load Average Begin",
        [AwrTable.Normalize("Average End")] = "Load Average End",
        [AwrTable.Normalize("Estd P Cache Hit %")] = "Estd PGA Cache Hit %",
        [AwrTable.Normalize("Estd PGA Overallo Count")] = "Estd PGA Overalloc Count",
        [AwrTable.Normalize("Avg act")] = "Avg active sessions of the task",
        [AwrTable.Normalize("Percen")] = "Percent active sessions of finding",
        [AwrTable.Normalize("Waits 1ms to 32m")] = "Waits 1ms to 32ms",
        [AwrTable.Normalize("Proce")] = "Process Type",
        [AwrTable.Normalize("Proces")] = "Process Type",
        [AwrTable.Normalize("Wait Time (sec")] = "Wait Time (sec)",
        [AwrTable.Normalize("Read+Write/Second")] = "Read+Write Per Second",
        [AwrTable.Normalize("Read/Second")] = "Read per Second",
        [AwrTable.Normalize("Write/Second")] = "Write Per Second",
    };

    public static AwrReport Parse(string text, string sourcePath = "")
    {
        using var scope = NumberConventions.Begin(text);
        var report = ParseCore(text, sourcePath);
        scope.Apply(report, text);
        return report;
    }

    private static AwrReport ParseCore(string text, string sourcePath = "")
    {
        var report = new AwrReport { SourcePath = sourcePath, Format = AwrReportFormat.Text };
        string[] lines = [];
        var tableStarts = new Dictionary<int, int>();
        try
        {
            lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')
                .Select(l => l.Replace('\t', ' ').TrimEnd()).ToArray();
            var (logical, source) = Reflow(lines);
            var starts = new Dictionary<int, int>();
            BuildTables(logical, report, starts);
            foreach (var (line, table) in starts) tableStarts.TryAdd(source[line], table);
        }
        catch (Exception ex)
        {
            report.ParseWarnings.Add("Text report could not be fully parsed: " + ex.Message);
        }

        try { AwrInfoExtractor.Populate(report); }
        catch (Exception ex) { report.ParseWarnings.Add("Header information could not be read: " + ex.Message); }
        if (report.Tables.Count == 0) report.ParseWarnings.Add("No tables were recognised in the text report.");
        report.SanitizedHtml = RenderHtml(lines, tableStarts);
        return report;
    }

    // ------------------------------------------------------------------------------------------------ table discovery

    /// <summary>
    /// Takes the page layout out of the report. SQL*Plus prints title, notes and headings again on every page of a long
    /// section: the repeats are dropped so the section reads as one table. The dash line that groups several columns under one
    /// heading ("% of Total Waits") is dropped as well (the columns are renamed in <see cref="NameHistogramColumns"/>), and so is a
    /// comment line made of dashes inside a SQL statement, which would be taken for the underline of a heading.
    /// Returns the remaining lines and, for each, its line number in the report.
    /// </summary>
    private static (string[] Lines, int[] Source) Reflow(string[] lines)
    {
        var kept = new List<string>(lines.Length);
        var source = new List<int>(lines.Length);
        var title = -1;
        var inSql = false;
        var rulerSeen = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var l = lines[i];
            if (l.Contains("DB/Inst:", StringComparison.Ordinal))
            {
                if (title >= 0 && l == lines[title] && RepeatedHeadingEnd(lines, title, i) is var end and > 0)
                {
                    while (kept.Count > 0 && kept[^1].Length == 0) { kept.RemoveAt(kept.Count - 1); source.RemoveAt(source.Count - 1); }
                    i = end;
                    continue;
                }
                title = i;
                rulerSeen = false;
                inSql = l.StartsWith("SQL ordered by", StringComparison.OrdinalIgnoreCase);
            }
            else if (SpanRuler().IsMatch(l) && i > 0 && kept.Count > 0 && lines[i - 1].Trim() == "% of Total Waits")
            {
                kept.RemoveAt(kept.Count - 1);
                source.RemoveAt(source.Count - 1);
                continue;
            }
            else if (StackedSectionReader.IsClosing(l)) title = -1;
            else if (AddmReport().IsMatch(l)) break; // the ADDM report appended to the AWR report is prose, not tables
            else if (IsDashRuler(l))
            {
                if (inSql && rulerSeen && title >= 0) continue;
                rulerSeen = true;
            }
            kept.Add(l);
            source.Add(i);
        }
        return ([.. kept], [.. source]);
    }

    /// <summary>Last line of the headings that a new page repeats, or -1 when the lines at <paramref name="at"/> are not a repeat.</summary>
    private static int RepeatedHeadingEnd(string[] lines, int title, int at)
    {
        var end = -1;
        for (var k = 0; at + k < lines.Length && title + k < at && lines[title + k] == lines[at + k]; k++)
            if (IsDashRuler(lines[at + k])) end = at + k;
        return end;
    }

    /// <summary>Gives the histogram columns the names of the HTML report: "&lt;128u" becomes "% of Total Waits &lt;128us".</summary>
    private static void NameHistogramColumns(string title, List<string> headers)
    {
        if (!title.StartsWith("Wait Event Histogram", StringComparison.OrdinalIgnoreCase)) return;
        for (var c = 0; c < headers.Count; c++)
        {
            var h = headers[c];
            if (h.Length < 2 || h[0] is not ('<' or '>')) continue;
            if (h[^1] is 'u' or 'm') h += "s";
            else if (h == "<512") h += "us"; // first column of the histogram in milliseconds
            else if (char.IsDigit(h[^1]) && c > 0)
                h += headers[c - 1][(headers[c - 1].LastIndexOfAny(['0', '1', '2', '3', '4', '5', '6', '7', '8', '9']) + 1)..];
            headers[c] = "% of Total Waits " + h;
        }
    }

    /// <summary>Parser position: which section and table the current line belongs to.</summary>
    private sealed class State(string[] lines)
    {
        public readonly string[] Lines = lines;
        public readonly bool[] Consumed = new bool[lines.Length];
        public readonly bool[] Boundary = new bool[lines.Length];
        public readonly bool[] RulerOk = new bool[lines.Length];
        public readonly bool[] Used = new bool[lines.Length];
        public readonly Dictionary<int, int> StackedB = [];
        public int N => Lines.Length;
    }

    private static void BuildTables(string[] lines, AwrReport report, Dictionary<int, int> tableStarts)
    {
        var st = new State(lines);
        MarkBoundaries(st);

        for (var i = 0; i < st.N; i++) st.RulerOk[i] = IsValidRuler(lines, i);

        // Stacked rulers (Tablespace / File IO Stats): object-name ruler, wrapped stat headings, stat ruler.
        for (var r = 0; r < st.N; r++)
        {
            if (!st.RulerOk[r] || st.Used[r]) continue;
            var b = FindStackedB(st, r);
            if (b > 0) { st.StackedB[r] = b; st.Used[b] = true; }
        }

        // Header lines of every ruler end the previous table.
        for (var r = 0; r < st.N; r++)
        {
            if (!st.RulerOk[r]) continue;
            st.Boundary[r] = true;
            foreach (var h in FindHeadingLines(st, r)) st.Boundary[h] = true;
        }

        var drafts = new List<Draft>();
        ReadActivitySections(st, drafts);
        ReadKeyValueBlocks(st, drafts);
        for (var r = 0; r < st.N; r++)
        {
            if (!st.RulerOk[r] || st.Used[r] && !st.StackedB.ContainsKey(r)) continue;
            Draft? d;
            try { d = ReadRulerTable(st, r); }
            catch (Exception ex) { report.ParseWarnings.Add($"Table at line {r + 1} skipped: {ex.Message}"); d = null; }
            if (d != null) drafts.Add(d);
        }

        drafts.Sort((a, b) => a.FirstLine.CompareTo(b.FirstLine));
        var titleCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in drafts)
        {
            var t = new AwrTable
            {
                Id = $"awr-t-{report.Tables.Count}",
                Index = report.Tables.Count,
                Title = d.Title.Length > 0 ? d.Title : $"Table {report.Tables.Count + 1}",
                Headers = d.Headers,
                Rows = d.Rows
            };
            Uniquify(t, titleCounts);
            tableStarts.TryAdd(d.FirstLine, t.Index);
            report.Tables.Add(t);
        }

        // Header tables come first in the text layout; give them stable names like the HTML parser does.
        foreach (var t in report.Tables.Take(10))
        {
            if (t.HasColumn("DB Name") && (t.HasColumn("Release") || t.HasColumn("DB Id"))) t.Title = "Database Instance Information";
            else if (t.HasColumn("Host Name")) t.Title = "Host Information";
            else if (t.HasColumn("Snap Id") && t.HasColumn("Snap Time")) t.Title = "Snapshot Information";
            else if (t.HasColumn("Inst Num") && t.HasColumn("Startup Time")) t.Title = "WORKLOAD REPOSITORY report for (2)"; // the title the HTML report gives it
            else if (t.HasColumn("Container DB Id")) t.Title = "WORKLOAD REPOSITORY report for (3)";
        }
        MergeInstanceTable(report);
        PivotInstanceCpu(report);
        CompleteEventNames(report);
    }

    private static readonly string[] WaitClassNames =
        ["Administrative", "Application", "Cluster", "Commit", "Concurrency", "Configuration", "Network", "Other", "Queueing", "Scheduler", "System I/O", "User I/O"];

    /// <summary>The statistics that the analysis reads and whose names are longer than their column in a text report.</summary>
    private static readonly string[] LongStatistics =
    [
        "data blocks consistent reads - undo records applied", "cleanouts and rollbacks - consistent read gets", "cell physical IO bytes eligible for predicate offload",
        "cell physical IO bytes saved by storage index", "cell physical IO interconnect bytes returned by smart scan"
    ];

    /// <summary>The full name of a statistic that the page cut off, when one name fits.</summary>
    internal static string FullStatistic(string name)
    {
        var n = name.Trim();
        if (n.Length < 30) return name;
        var fits = LongStatistics.Where(s => s.StartsWith(n, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return fits.Count == 1 ? fits[0] : name;
    }

    /// <summary>The page cuts names off ("enq: TX - row lock content", "Concurre"): the full names let the sections be compared.</summary>
    internal static void CompleteEventNames(AwrReport report)
    {
        foreach (var t in report.Tables)
            for (var c = 0; c < t.Headers.Count; c++)
            {
                var heading = t.Headers[c];
                if (heading is "Event" or "Top Event" or "Event Caused")
                    foreach (var r in t.Rows.Where(r => c < r.Length)) r[c] = WaitClasses.FullName(r[c]);
                else if (heading == "Statistic")
                    foreach (var r in t.Rows.Where(r => c < r.Length)) r[c] = FullStatistic(r[c]);
                else if (heading == "Function Name")
                    foreach (var r in t.Rows.Where(r => c < r.Length && r[c] == "Buffer Cache Re")) r[c] = "Buffer Cache Reads";
                else if (heading == "Wait Class")
                    foreach (var r in t.Rows.Where(r => c < r.Length && r[c].Length >= 6))
                        r[c] = WaitClassNames.FirstOrDefault(n => n.StartsWith(r[c], StringComparison.OrdinalIgnoreCase)) ?? r[c];
            }
    }

    /// <summary>"% of busy  CPU for Instance:  93.8" lines become the one-row table of the HTML report.</summary>
    private static void PivotInstanceCpu(AwrReport report)
    {
        var t = report.Tables.FirstOrDefault(x => x.Title == "Instance CPU");
        if (t == null || t.Headers.Count > 0 || t.Rows.Count == 0) return;
        t.Headers.AddRange(t.Rows.Select(r =>
            r[0].Contains("total CPU", StringComparison.OrdinalIgnoreCase) ? "%Total CPU"
            : r[0].Contains("busy", StringComparison.OrdinalIgnoreCase) ? "%Busy CPU"
            : r[0].Contains("waiting for CPU", StringComparison.OrdinalIgnoreCase) ? "%DB time waiting for CPU (Resource Manager)"
            : r[0].TrimEnd(':')));
        var values = t.Rows.Select(r => r.Length > 1 ? r[1] : "").ToArray();
        t.Rows.Clear();
        t.Rows.Add(values);
    }

    /// <summary>The activity sections (Top SQL with Top Events, Top Sessions ...) print several lines per entry and have their own reader.</summary>
    private static void ReadActivitySections(State st, List<Draft> drafts)
    {
        var lines = st.Lines;
        for (var i = 0; i < st.N; i++)
        {
            if (!lines[i].Contains("DB/Inst:", StringComparison.Ordinal)) continue;
            var title = CleanTitle(lines[i]);
            if (!StackedSectionReader.Titles.Contains(title)) continue;
            var to = i + 1;
            while (to < st.N && !lines[to].Contains("DB/Inst:", StringComparison.Ordinal) && !StackedSectionReader.IsClosing(lines[to])) to++;
            if (StackedSectionReader.Read(lines, i + 1, to) is not { Rows.Count: > 0 } section) continue;
            for (var k = i; k < to; k++) { st.Used[k] = true; st.Consumed[k] = true; st.StackedB.Remove(k); }
            drafts.Add(new Draft { FirstLine = i, Title = title, Headers = section.Headers, Rows = section.Rows });
        }
    }

    /// <summary>Lines that always start a new block: titles (above "~~~~" or "-&gt;" notes, or carrying "DB/Inst:"), tilde lines.</summary>
    private static void MarkBoundaries(State st)
    {
        var lines = st.Lines;
        for (var i = 0; i < lines.Length; i++)
        {
            var l = lines[i];
            if (l.Length == 0) continue;
            if (IsTildeLine(l) || IsTildeLead(l))
            {
                st.Boundary[i] = true;
                if (i > 0 && lines[i - 1].Length > 0 && !IsTildeLine(lines[i - 1])) st.Boundary[i - 1] = true;
            }
            else if (l.Contains("DB/Inst:", StringComparison.Ordinal) || l.StartsWith("End of Report", StringComparison.OrdinalIgnoreCase))
                st.Boundary[i] = true;
            else if (l.StartsWith("->", StringComparison.Ordinal) && i > 0)
            {
                var p = lines[i - 1];
                if (p.Length > 0 && !p.StartsWith("->", StringComparison.Ordinal) && !char.IsWhiteSpace(p[0])) st.Boundary[i - 1] = true;
            }
        }
    }

    private static bool IsValidRuler(string[] lines, int i)
    {
        if (!IsDashRuler(lines[i])) return false;
        // A real ruler sits directly under its headings and directly above its rows; the dash line that closes a
        // section has a blank line below it.
        // The line above a total ("sum") is not one either.
        return i > 0 && lines[i - 1].Length > 0 && i + 1 < lines.Length && lines[i + 1].Length > 0
               && !lines[i + 1].StartsWith("sum ", StringComparison.OrdinalIgnoreCase);
    }

    private static int FindStackedB(State st, int a)
    {
        var lines = st.Lines;
        for (var j = a + 1; j < st.N && j <= a + 4; j++)
        {
            var l = lines[j];
            if (l.Length == 0 || l.TrimStart().StartsWith("->", StringComparison.Ordinal)) return -1;
            if (IsDashRuler(l)) return j > a + 1 && st.RulerOk[j] ? j : -1;
            if (Tokens(l).Any(t => NumberParser.Parse(t.Text) is not null)) return -1;
        }
        return -1;
    }

    /// <summary>
    /// Heading lines above a ruler: stops at blanks, notes, tilde underlines and other rulers. A ruler that starts with tildes
    /// underlines its title too ("Load Profile   Per Second ..."): only the line above it is heading, whatever is printed before.
    /// </summary>
    private static List<int> FindHeadingLines(State st, int r)
    {
        var list = new List<int>();
        var max = st.Lines[r].TrimStart().StartsWith('~') ? 1 : 6;
        for (var k = r - 1; k >= 0 && list.Count < max; k--)
        {
            var l = st.Lines[k];
            if (l.Length == 0 || l.TrimStart().StartsWith("->", StringComparison.Ordinal) || IsTildeLine(l) || IsDashRuler(l)) break;
            list.Insert(0, k);
            if (IsTildeLead(l)) break;
        }
        return list;
    }

    // ------------------------------------------------------------------------------------------ key/value grids

    /// <summary>"Instance Efficiency Percentages" style blocks: a title, a "~~~~" underline and "Label: value" pairs.</summary>
    private static void ReadKeyValueBlocks(State st, List<Draft> drafts)
    {
        var lines = st.Lines;
        for (var i = 1; i < st.N; i++)
        {
            if (!IsTildeLine(lines[i])) continue;
            var title = lines[i - 1].Trim();
            if (title.Length == 0 || IsTildeLine(title)) continue;
            var k = i + 1;
            while (k < st.N && lines[k].Length == 0 && k <= i + 2) k++;
            if (k >= st.N || !KeyValue().IsMatch(lines[k]) || st.RulerOk[k] || IsDashRuler(lines[k])) continue;

            var rows = new List<string[]>();
            for (; k < st.N && rows.Count < 200; k++)
            {
                var l = lines[k];
                if (l.Length == 0 || IsDashRuler(l) || IsTildeLine(l)) break;
                var matches = KeyValue().Matches(l);
                if (matches.Count == 0) break;
                var row = new List<string>();
                foreach (Match m in matches) { row.Add(m.Groups[1].Value.Trim() + ":"); row.Add(m.Groups[2].Value); }
                rows.Add([.. row]);
                st.Consumed[k] = true;
            }
            if (rows.Count == 0) continue;
            st.Consumed[i - 1] = true;
            drafts.Add(new Draft { FirstLine = i - 1, Title = CleanTitle(title), Rows = rows });
        }
    }

    // ------------------------------------------------------------------------------------------------ ruler tables

    private static Draft? ReadRulerTable(State st, int r)
    {
        var lines = st.Lines;
        var cols = Columns(lines[r]);
        if (cols.Count == 0) return null;
        var stackedB = st.StackedB.TryGetValue(r, out var b) ? b : -1;
        var tildeRuler = lines[r].TrimStart().StartsWith('~');
        var heads = FindHeadingLines(st, r);
        var firstLine = heads.Count > 0 ? heads[0] : r;
        var above = firstLine - 1;

        // Implicit label column: the area left of the first ruler group ("Redo size (bytes):   6,004,534.4 ...").
        var hasLabel = false;
        if (stackedB < 0 && cols[0].Start >= 3)
        {
            var labelled = 0;
            for (var i = r + 1; i < st.N && i <= r + 6 && lines[i].Length > 0; i++)
                if (lines[i].Length >= cols[0].Start && lines[i][..cols[0].Start].Trim().Length > 0) labelled++;
            var headLabel = heads.Count > 0 && Tokens(StripTilde(lines[heads[0]])).Any(t => t.Start < cols[0].Start);
            hasLabel = tildeRuler || labelled > 0 || headLabel;
            if (hasLabel) cols.Insert(0, new Column(0, cols[0].Start - 1));
        }

        var headTokens = heads.Select(h => Tokens(StripTilde(lines[h]))).ToList();
        var title = "";
        var titleLine = -1;

        // "Load Profile      Per Second ..." / "Shared Pool Statistics   Begin  End": title shares the heading line.
        if (hasLabel && headTokens.Count > 0 && !IsTildeLead(lines[heads[0]]) && (tildeRuler || above < 0 || lines[above].Length == 0))
        {
            var labelToks = headTokens[0].Where(t => ColumnFor(t.Start, cols) == 0).ToList();
            if (labelToks.Count > 0)
            {
                title = CleanTitle(string.Join(' ', labelToks.Select(t => t.Text)));
                titleLine = heads[0];
                headTokens[0] = headTokens[0].Where(t => ColumnFor(t.Start, cols) != 0).ToList();
            }
        }
        if (title.Length == 0) (title, titleLine) = FindTitle(st, above);
        if (titleLine >= 0 && titleLine < firstLine) firstLine = titleLine;

        var headers = BuildHeaders(headTokens, cols);
        List<Column>? colsB = null;

        if (stackedB > 0)
        {
            colsB = Columns(lines[stackedB]);
            var between = new List<List<Token>>();
            for (var i = r + 1; i < stackedB; i++) between.Add(Tokens(lines[i]));
            headers.AddRange(BuildHeaders(between, colsB));
        }

        // IOStat by Function/Filetype: the name is printed on a line of its own above the figures.
        var named = stackedB < 0 && title.StartsWith("IOStat by Function/File", StringComparison.OrdinalIgnoreCase);
        if (named) headers.Insert(0, "Function/File Name");
        var rows = named ? ReadPairedRows(st, r + 1, [new Column(0, 79)], cols, headers)
            : stackedB <= 0 ? ReadRows(st, r + 1, cols, headers, out headers)
            : headers[cols.Count].Equals("Object Name", StringComparison.OrdinalIgnoreCase) ? ReadPairedRows(st, stackedB + 1, cols, colsB!, headers)
            : ReadStackedRows(st, stackedB + 1, cols, colsB!);
        NameHistogramColumns(title, headers);

        if (rows.Count == 0 && headers.All(h => h.Length == 0)) return null;
        for (var i = r; i < st.N && i <= r; i++) st.Consumed[i] = true;
        var width = Math.Max(headers.Count, rows.Count == 0 ? 0 : rows.Max(x => x.Length));
        while (headers.Count < width) headers.Add("");
        for (var i = 0; i < rows.Count; i++)
            if (rows[i].Length < width) rows[i] = [.. rows[i], .. Enumerable.Repeat("", width - rows[i].Length)];
        if (hasLabel && headers.Count > 0 && title.Length > 0 && headers[0] == title) headers[0] = "";

        return new Draft { FirstLine = firstLine, Title = title, Headers = headers, Rows = rows };
    }

    private static List<string[]> ReadRows(State st, int start, List<Column> cols, List<string> headersIn, out List<string> headers)
    {
        var lines = st.Lines;
        headers = headersIn;
        var rows = new List<string[]>();
        var extraMod = new List<string>();
        var extraText = new List<string>();
        var sqlCol = headers.FindIndex(h => AwrTable.Normalize(h) == "sql id");
        var textCol = headers.FindIndex(h => AwrTable.Normalize(h) == "sql text");
        var modCol = headers.FindIndex(h => AwrTable.Normalize(h) is "sql module" or "module");
        var sqlMode = sqlCol >= 0;
        var blankRun = 0;
        var misfits = 0;
        var containers = new List<string>();
        var containerAhead = "";      // Process Memory Summary prints the container above the row it belongs to
        var containerFirst = false;
        var fragment = 0;             // length of the last line of SQL text

        for (var i = start; i < st.N; i++)
        {
            var line = lines[i];
            if (line.Length == 0) { if (++blankRun >= 2 && !sqlMode) break; continue; }
            if (st.Boundary[i] || IsDashRuler(line) || IsTildeLine(line)) break;
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("->", StringComparison.Ordinal)) continue;
            if (ContainerLine().Match(line) is { Success: true } named)
            {
                st.Consumed[i] = true;
                if (rows.Count == 0) containerFirst = true;
                if (containerFirst) containerAhead = named.Groups[1].Value;
                else containers[^1] = named.Groups[1].Value;
                continue;
            }

            List<string>? cells = null;
            if (FitsGrid(line, cols))
            {
                cells = SliceRow(line, cols);
                if (sqlMode && !SqlIdRegex().IsMatch(sqlCol < cells.Count ? cells[sqlCol] : "")) cells = null;
            }
            if (cells != null)
            {
                if (cells.All(x => x.Length == 0)) continue;
                rows.Add([.. cells]);
                extraMod.Add("");
                extraText.Add("");
                containers.Add(containerAhead);
                containerAhead = "";
                fragment = 0;
                st.Consumed[i] = true;
                blankRun = 0; misfits = 0;
                continue;
            }
            if (rows.Count == 0) { if (++misfits > 15) break; continue; }
            if (blankRun > 0 && !(sqlMode && extraText[^1].Length > 0)) break; // free text after a blank line: the table is over
            if (sqlMode)
            {
                // "Module: ..." and (truncated) SQL text lines that follow a "SQL ordered by" row.
                var idx = rows.Count - 1;
                st.Consumed[i] = true;
                if (trimmed.StartsWith("Module:", StringComparison.OrdinalIgnoreCase))
                    Attach(rows[idx], modCol, extraMod, idx, trimmed[7..].Trim());
                else if (textCol >= 0) Attach(rows[idx], textCol, extraText, idx, trimmed);
                else
                {
                    extraText[idx] = StackedSectionReader.JoinWrapped(extraText[idx], fragment, line);
                    fragment = line.Length;
                }
                continue;
            }
            if (++misfits > 15) break;
        }

        // Extra columns for captured module / SQL text when the heading does not already have them.
        var addMod = modCol < 0 && extraMod.Any(x => x.Length > 0);
        var addText = textCol < 0 && extraText.Any(x => x.Length > 0);
        if (!addMod && !addText) AddContainers(rows, containers, headers);
        else
        {
            var addContainer = containers.Any(x => x.Length > 0);
            var baseWidth = Math.Max(headers.Count, rows.Count == 0 ? 0 : rows.Max(x => x.Length));
            headers = [.. headers, .. Enumerable.Repeat("", baseWidth - headers.Count)];
            if (addMod) headers.Add("SQL Module");
            if (addContainer) headers.Add("PDB Name");
            if (addText) headers.Add("SQL Text");
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Length < baseWidth) row = [.. row, .. Enumerable.Repeat("", baseWidth - row.Length)];
                var list = row.ToList();
                if (addMod) list.Add(extraMod[i]);
                if (addContainer) list.Add(containers[i]);
                if (addText) list.Add(extraText[i]);
                rows[i] = [.. list];
            }
        }
        return rows;
    }

    private static void Attach(string[] row, int col, List<string> extras, int idx, string value)
    {
        if (value.Length == 0) return;
        if (col >= 0 && col < row.Length) row[col] = row[col].Length == 0 ? value : row[col] + " " + value;
        else extras[idx] = extras[idx].Length == 0 ? value : extras[idx] + " " + value;
    }

    /// <summary>Segments by ...: owner and tablespace on one line, the object and its figures on the next, then the container.</summary>
    private static List<string[]> ReadPairedRows(State st, int start, List<Column> colsA, List<Column> colsB, List<string> headers)
    {
        var lines = st.Lines;
        var rows = new List<string[]>();
        var containers = new List<string>();
        List<string>? pending = null;
        var segments = headers.Contains("Object Name");
        for (var i = start; i < st.N; i++)
        {
            var line = lines[i];
            if (line.Length == 0) continue;
            if (st.Boundary[i] || IsDashRuler(line)) break;
            st.Consumed[i] = true;
            if (pending == null && rows.Count > 0 && ContainerLine().Match(line) is { Success: true } m) { containers[^1] = m.Groups[1].Value; continue; }
            if (pending == null) { pending = SliceRow(line, colsA); continue; }
            var figures = SliceRow(line, colsB);
            if (segments)
            {
                // a name that fills its column was cut off: the object name at its end, the partition name at its beginning
                if (figures[0].Length >= colsB[0].End - colsB[0].Start + 1) figures[0] += "…";
                if (figures.Count > 1 && colsB.Count > 1 && figures[1].Length >= colsB[1].End - colsB[1].Start + 1) figures[1] = "…" + figures[1];
            }
            rows.Add([.. pending, .. figures]);
            containers.Add("");
            pending = null;
        }
        AddContainers(rows, containers, headers);
        return rows;
    }

    /// <summary>Adds the "PDB Name" column of the HTML report when the text report names the containers.</summary>
    private static void AddContainers(List<string[]> rows, List<string> containers, List<string> headers)
    {
        if (containers.All(c => c.Length == 0)) return;
        var width = Math.Max(headers.Count, rows.Max(r => r.Length));
        while (headers.Count < width) headers.Add("");
        headers.Add("PDB Name");
        for (var i = 0; i < rows.Count; i++)
            rows[i] = [.. rows[i], .. Enumerable.Repeat("", width - rows[i].Length), containers[i]];
    }

    /// <summary>Tablespace / File IO Stats: an object-name line (which may wrap) followed by its stats line.</summary>
    private static List<string[]> ReadStackedRows(State st, int start, List<Column> colsA, List<Column> colsB)
    {
        var lines = st.Lines;
        var rows = new List<string[]>();
        List<string>? pending = null;
        var blankRun = 0;
        var misfits = 0;
        for (var i = start; i < st.N; i++)
        {
            var line = lines[i];
            if (line.Length == 0) { if (++blankRun >= 2) break; continue; }
            if (st.Boundary[i] || IsDashRuler(line) || IsTildeLine(line)) break;
            if (line.TrimStart().StartsWith("->", StringComparison.Ordinal)) continue;

            var tokens = Tokens(line);
            var isStat = tokens.Count >= 2 && NumberParser.Parse(tokens[0].Text) is not null;
            if (isStat)
            {
                List<string> stat;
                if (FitsGrid(line, colsB)) stat = SliceRow(line, colsB);
                else if (tokens.Count == colsB.Count) stat = tokens.Select(t => t.Text).ToList(); // slightly misaligned: assign in order
                else { if (++misfits > 15) break; continue; }
                var a = pending ?? [.. Enumerable.Repeat("", colsA.Count)];
                rows.Add([.. a, .. stat]);
                st.Consumed[i] = true;
                pending = null; blankRun = 0; misfits = 0;
                continue;
            }
            if (rows.Count > 0 && blankRun > 0 && pending == null) break;
            if (pending == null)
            {
                if (!FitsGrid(line, colsA)) { if (++misfits > 15) break; continue; }
                pending = SliceRow(line, colsA);
            }
            else
            {
                // Wrapped object name: glue the fragment to the last filled cell.
                var idx = pending.FindLastIndex(x => x.Length > 0);
                if (idx < 0) idx = 0;
                var width = idx < colsA.Count ? colsA[idx].End - colsA[idx].Start + 1 : 0;
                var sep = pending[idx].Length >= width ? "" : " ";
                pending[idx] = pending[idx] + sep + line.Trim();
            }
            st.Consumed[i] = true;
            blankRun = 0;
        }
        if (pending != null && pending.Any(x => x.Length > 0)) rows.Add([.. pending]);
        return rows;
    }

    /// <summary>Finds the table title above the headings: line above a "~~~" underline, or the first non-note line of the note block.</summary>
    private static (string Title, int Line) FindTitle(State st, int k)
    {
        var lines = st.Lines;
        var j = k;
        var blanks = 0;
        while (j >= 0 && lines[j].Length == 0 && blanks < 2) { j--; blanks++; }
        if (j < 0 || lines[j].Length == 0 || st.Consumed[j]) return ("", -1);

        if (IsTildeLine(lines[j]))
            return j > 0 && lines[j - 1].Length > 0 && !st.Consumed[j - 1] ? (CleanTitle(lines[j - 1]), j - 1) : ("", -1);

        var top = j;
        while (top - 1 >= 0 && lines[top - 1].Length > 0 && !st.Consumed[top - 1] && !IsDashRuler(lines[top - 1]) && !IsTildeLine(lines[top - 1])) top--;
        if (lines[top].Contains("DB/Inst:", StringComparison.Ordinal)) return (CleanTitle(lines[top]), top);
        for (var i = j; i >= top; i--)
        {
            var t = lines[i];
            if (t.TrimStart().StartsWith("->", StringComparison.Ordinal)) continue;
            if (char.IsWhiteSpace(t[0]) && NoteAbove(lines, top, i)) continue;
            return (CleanTitle(t), i);
        }
        return ("", -1);
    }

    private static bool NoteAbove(string[] lines, int top, int i)
    {
        for (var p = top; p < i; p++) if (lines[p].TrimStart().StartsWith("->", StringComparison.Ordinal)) return true;
        return false;
    }

    private static string CleanTitle(string raw)
    {
        var t = TitleSuffix().Replace(raw.Trim(), "");
        t = Spaces().Replace(t.Trim(), " ");
        return t.TrimEnd(':').Trim();
    }

    // ----------------------------------------------------------------------------------------------------- headings

    internal static List<string> BuildHeaders(List<List<Token>> headingLines, List<Column> cols)
    {
        var parts = new List<string>[cols.Count];
        for (var c = 0; c < parts.Length; c++) parts[c] = [];
        foreach (var line in headingLines)
            foreach (var t in line) parts[ColumnFor(t.Start, cols)].Add(t.Text);
        return parts.Select(p => NormalizeHeader(string.Join(' ', p))).ToList();
    }

    private static string NormalizeHeader(string h)
    {
        h = h.Trim();
        return h.Length > 0 && HeaderAliases.TryGetValue(AwrTable.Normalize(h), out var alias) ? alias : h;
    }

    /// <summary>A heading word belongs to the column whose territory (previous ruler group end + 1 .. own end) holds its first character.</summary>
    private static int ColumnFor(int pos, List<Column> cols)
    {
        for (var c = cols.Count - 1; c > 0; c--)
            if (pos >= cols[c - 1].End + 1) return c;
        return 0;
    }

    internal static List<Token> Tokens(string line)
    {
        var res = new List<Token>();
        var i = 0;
        while (i < line.Length)
        {
            if (line[i] == ' ') { i++; continue; }
            var s = i;
            while (i < line.Length && line[i] != ' ') i++;
            res.Add(new Token(s, line[s..i]));
        }
        return res;
    }

    private static string StripTilde(string line)
    {
        if (!IsTildeLead(line)) return line;
        var chars = line.ToCharArray();
        for (var i = 0; i < chars.Length && (chars[i] == '~' || chars[i] == ' '); i++) chars[i] = ' ';
        return new string(chars);
    }

    // --------------------------------------------------------------------------------------------------- merging etc.

    /// <summary>19c text reports split "Instance / Inst Num / Startup Time" into a second table.</summary>
    private static void MergeInstanceTable(AwrReport report)
    {
        var db = report.Tables.FirstOrDefault(t => t.Title == "Database Instance Information");
        var inst = report.Tables.FirstOrDefault(t => t.HasColumn("Inst Num") && t.HasColumn("Startup Time") && !t.HasColumn("DB Name"));
        if (db == null || inst == null || db.Rows.Count == 0 || inst.Rows.Count == 0 || db.HasColumn("Startup Time")) return;
        db.Headers.AddRange(inst.Headers);
        db.Rows[0] = [.. db.Rows[0], .. inst.Rows[0]];
    }

    private static void Uniquify(AwrTable t, Dictionary<string, int> counts)
    {
        var key = t.Title;
        counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
        if (counts[key] > 1) t.Title = $"{key} ({counts[key]})";
    }

    // ------------------------------------------------------------------------------------------------ line classifiers

    internal static bool IsDashRuler(string line)
    {
        var t = line.Trim();
        if (t.Length < 3 || !RulerChars().IsMatch(t) || !t.Contains('-')) return false;
        var dashes = t.Count(ch => ch == '-');
        return dashes >= 3 && dashes >= t.Count(ch => ch == '~') - 40;
    }

    internal static bool IsTildeLine(string line)
    {
        var t = line.Trim();
        return t.Length >= 3 && t.All(ch => ch == '~');
    }

    /// <summary>"~~~~~~~~     Per Second   Per Transaction": a tilde underline that also carries column headings.</summary>
    internal static bool IsTildeLead(string line)
    {
        var t = line.TrimStart();
        return t.StartsWith("~~~", StringComparison.Ordinal) && !IsTildeLine(line) && !IsDashRuler(line);
    }

    /// <summary>Only dash groups are columns; tildes in front of them merely underline the title.</summary>
    internal static List<Column> Columns(string ruler)
    {
        var cols = new List<Column>();
        var i = 0;
        while (i < ruler.Length)
        {
            if (ruler[i] == '-')
            {
                var s = i;
                while (i < ruler.Length && ruler[i] == '-') i++;
                cols.Add(new Column(s, i - 1));
            }
            else i++;
        }
        return cols;
    }

    /// <summary>A data line fits when the gap characters between ruler groups are blank (or the line is shorter).</summary>
    internal static bool FitsGrid(string line, List<Column> cols)
    {
        var violations = 0;
        for (var c = 0; c + 1 < cols.Count; c++)
        {
            for (var p = cols[c].End + 1; p < cols[c + 1].Start; p++)
                if (p < line.Length && line[p] != ' ') { violations++; break; }
        }
        // Left-aligned first column text may overflow into the gap; tolerate one violation there.
        return violations == 0 || (violations == 1 && cols.Count > 2 && line.Length > 0 && !char.IsWhiteSpace(line[0]) && FirstGapViolated(line, cols));
    }

    private static bool FirstGapViolated(string line, List<Column> cols)
    {
        for (var p = cols[0].End + 1; p < cols[1].Start; p++)
            if (p < line.Length && line[p] != ' ') return true;
        return false;
    }

    /// <summary>
    /// Cuts a data line along the column boundaries. Text after the last ruler group is part of the last cell, except
    /// "Label: value" pairs separated by two or more spaces (Cache Sizes: "Std Block Size:  8K"), which become extra cells.
    /// </summary>
    internal static List<string> SliceRow(string line, List<Column> cols)
    {
        var last = cols[^1].End;
        List<string>? pairs = null;
        if (line.Length > last + 2 && line[last + 1] == ' ' && line[last + 2] == ' ')
        {
            var rest = line[(last + 1)..];
            var ms = KeyValue().Matches(rest);
            if (ms.Count > 0 && rest[..ms[0].Index].Trim().Length == 0)
            {
                pairs = [];
                foreach (Match m in ms) { pairs.Add(m.Groups[1].Value.Trim() + ":"); pairs.Add(m.Groups[2].Value); }
                line = line[..(last + 1)];
            }
        }
        var cells = new List<string>(cols.Count + (pairs?.Count ?? 0));
        for (var c = 0; c < cols.Count; c++) cells.Add(SliceColumn(line, cols, c).Trim());
        if (pairs != null) cells.AddRange(pairs);
        return cells;
    }

    private static string SliceColumn(string line, List<Column> cols, int c)
    {
        var start = c == 0 ? 0 : cols[c - 1].End + 1;
        var end = c == cols.Count - 1 ? line.Length - 1 : cols[c].End;
        return Slice(line, start, end);
    }

    private static string Slice(string s, int start, int endInclusive)
    {
        if (start >= s.Length) return "";
        endInclusive = Math.Min(endInclusive, s.Length - 1);
        return endInclusive < start ? "" : s.Substring(start, endInclusive - start + 1);
    }

    // ----------------------------------------------------------------------------------------------------- HTML view

    private static string RenderHtml(string[] lines, Dictionary<int, int> tableStarts)
    {
        var sb = new StringBuilder(lines.Sum(l => l.Length + 1) + 1024);
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">")
          .Append("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline';\">")
          .Append("<style>body{margin:12px;background:#fff;color:#111}pre{font:12px/1.35 Consolas,'Cascadia Mono',monospace;margin:0}")
          .Append("pre.awr-highlight,table.awr-highlight{outline:3px solid #f59e0b;outline-offset:3px}</style></head><body>");
        sb.Append("<pre>");
        for (var i = 0; i < lines.Length; i++)
        {
            if (tableStarts.TryGetValue(i, out var idx))
            {
                sb.Append("</pre>");
                sb.Append("<pre id=\"awr-t-").Append(idx).Append("\">");
            }
            sb.Append(WebUtility.HtmlEncode(lines[i])).Append('\n');
        }
        sb.Append("</pre></body></html>");
        return sb.ToString();
    }
}
