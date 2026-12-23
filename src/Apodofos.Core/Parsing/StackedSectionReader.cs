// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;

namespace Apodofos.Core.Parsing;

/// <summary>
/// Reads the activity sections that Oracle prints over several lines per entry in plain-text reports (Top SQL with Top
/// Events, Top Sessions, Top DB Objects, Top PL/SQL Procedures ...).
/// <para>
/// Such a section carries two to four stacked heading/ruler pairs ("levels"); every entry then prints one line per level,
/// followed by the SQL text and, in a multitenant database, the container name. Values equal to those of the entry above
/// are left blank, so a blank leading cell means "same as above". Each entry becomes one row, as in the HTML report.
/// </para>
/// </summary>
internal static partial class StackedSectionReader
{
    /// <summary>One heading/ruler pair of the section.</summary>
    private sealed record Level(List<AwrTextParser.Column> Columns, List<string> Headers);

    /// <summary>The rows and headings read from a section.</summary>
    internal sealed record Result(List<string> Headers, List<string[]> Rows);

    /// <summary>The sections printed this way, in AWR and ASH text reports.</summary>
    internal static readonly HashSet<string> Titles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Top SQL with Top Events", "Top SQL with Top Row Sources", "Top Sessions", "Top Blocking Sessions", "Top Sessions running PQs",
        "Top DB Objects", "Top DB Files", "Top PL/SQL Procedures", "Top Events", "Top Event P1/P2/P3 Values", "Activity Over Time",
        "Top Parsing Module/Action", "Top Service/Module", "Top SQL using literals"
    };

    [GeneratedRegex(@"^\s{6,}-{40,}\s*$")]
    private static partial Regex Closing();

    [GeneratedRegex(@"^\s*-{3,}(\s+-+)*\s*$")]
    private static partial Regex Ruler();

    [GeneratedRegex(@"^%|Activity|\bCount\b|Sessions$|Plan ?Hash|Executions|^Object ID$|XIDs|SIGNATURE|Versions$", RegexOptions.IgnoreCase)]
    private static partial Regex NumericHeading();

    [GeneratedRegex(@"\bSid\b|\bID$|SIGNATURE|^%", RegexOptions.IgnoreCase)]
    private static partial Regex RightAlignedKey();

    [GeneratedRegex(@"^[-+]?\d[\d.,'’]*(E[-+]?\d+)?%?$|^[-+]?[.,]\d+$")]
    private static partial Regex Number();

    [GeneratedRegex(@"^[0-9a-z]{13}$")]
    private static partial Regex SqlId();

    /// <summary>True for the indented dash line that closes a section.</summary>
    internal static bool IsClosing(string line) => Closing().IsMatch(line);

    /// <summary>Reads the section whose lines run from <paramref name="from"/> (after its title) to <paramref name="to"/> (exclusive).</summary>
    internal static Result? Read(string[] lines, int from, int to)
    {
        for (var k = from; k < to; k++)
            if (IsClosing(lines[k])) { to = k; break; }

        var first = -1;
        for (var k = from + 1; k < to; k++)
            if (Ruler().IsMatch(lines[k]) && lines[k - 1].Length > 0 && !Note(lines[k - 1])) { first = k; break; }
        if (first < 0) return null;

        var headingStart = first;
        while (headingStart - 1 >= from && first - headingStart < 4 && lines[headingStart - 1].Length > 0 && !Note(lines[headingStart - 1])) headingStart--;

        var levels = new List<Level> { MakeLevel(lines, headingStart, first) };
        var last = first;
        for (var again = true; again;)
        {
            again = false;
            for (var k = last + 1; k < to && k <= last + 4 && lines[k].Length > 0; k++)
            {
                if (!Ruler().IsMatch(lines[k])) continue;
                if (k == last + 1) break;
                levels.Add(MakeLevel(lines, last + 1, k));
                last = k;
                again = true;
                break;
            }
        }

        var containerEnd = -1;
        if (levels.Count > 1 && levels[^1].Headers is ["Container Name"])
        {
            containerEnd = levels[^1].Columns[0].End;
            levels.RemoveAt(levels.Count - 1);
        }
        var hasSql = levels[0].Headers.Any(h => h.Equals("SQL ID", StringComparison.OrdinalIgnoreCase));
        var width = levels.Sum(l => l.Headers.Count);

        var rows = new List<string[]>(); // the cells of every level, then the SQL text, then the container
        var state = new Entry(width);
        string[]? previous = null;
        var level = -1;          // level of the last line read in the current entry
        var continuation = false;
        var gap = true;
        var fragment = 0;        // length of the last SQL text line

        for (var i = last + 1; i < to; i++)
        {
            var line = lines[i];
            if (line.Length == 0) { gap = true; continue; }
            if (Note(line)) continue;

            if (level >= 0 && containerEnd >= 0 && IsContainer(line, containerEnd))
            {
                state.Cells[width + 1] = line.Trim();
                gap = true;
                continue;
            }

            var next = -1;
            if (level >= 0 && !gap)
            {
                if (level + 1 < levels.Count) next = level + 1;
                else if (hasSql && !StartsEntry(line, levels[0])) { AppendText(line); continue; }
            }

            if (next < 0)
            {
                next = StartLevel(line, levels, hasSql);
                if (next < 0 && hasSql)
                {
                    if (level >= 0) { AppendText(line); gap = false; }
                    continue;
                }
                next = Math.Max(next, 0);
                Close();
                var cells = AwrTextParser.SliceRow(line, levels[next].Columns);
                continuation = previous != null && (next > 0 || cells[0].Length == 0);
                fragment = 0;
                if (continuation)
                    for (var c = 0; c < Offset(levels, next); c++) state.Cells[c] = previous![c];
            }

            Fill(line, next);
            level = next;
            gap = false;
        }
        Close();

        var headers = levels.SelectMany(l => l.Headers).ToList();
        var keepText = rows.Any(r => r[width].Length > 0);
        var keepContainer = containerEnd >= 0;
        if (keepText) headers.Add("SQL Text");
        if (keepContainer) headers.Add("Container Name");
        var result = rows.Select(r =>
        {
            var row = r.Take(width).ToList();
            if (keepText) row.Add(r[width]);
            if (keepContainer) row.Add(r[width + 1]);
            return row.ToArray();
        }).ToList();
        return new Result(headers, result);

        void Close()
        {
            if (level < 0) return;
            if (continuation && previous != null)
            {
                for (var c = Offset(levels, level + 1); c < width; c++) state.Cells[c] = previous[c]; // levels left out altogether
                if (state.Cells[width].Length == 0) state.Cells[width] = previous[width];
                if (state.Cells[width + 1].Length == 0) state.Cells[width + 1] = previous[width + 1];
            }
            rows.Add(state.Cells);
            previous = state.Cells;
            state = new Entry(width);
            level = -1;
        }

        void Fill(string line, int at)
        {
            var cells = AwrTextParser.SliceRow(line, levels[at].Columns);
            var offset = Offset(levels, at);
            var leading = continuation;
            for (var c = 0; c < levels[at].Headers.Count; c++)
            {
                var value = c < cells.Count ? cells[c] : "";
                if (value.Length > 0 && at > 0) leading = false;
                state.Cells[offset + c] = value.Length == 0 && leading && previous != null ? previous[offset + c] : value;
            }
        }

        void AppendText(string line)
        {
            state.Cells[width] = JoinWrapped(state.Cells[width], fragment, line);
            fragment = line.Length;
        }
    }

    /// <summary>An entry while its lines are still being read.</summary>
    private sealed class Entry(int width)
    {
        public string[] Cells { get; } = Enumerable.Repeat("", width + 2).ToArray();
    }

    /// <summary>
    /// Joins the lines of a wrapped SQL statement. Oracle cuts the statement every 80 characters, in the middle of a word if
    /// need be: a line that fills the page width continues without a space, a shorter one ended in a space or a line break.
    /// </summary>
    internal static string JoinWrapped(string text, int previousLength, string line)
    {
        var piece = line.TrimEnd();
        if (text.Length == 0) return piece.TrimStart();
        if (piece.StartsWith('_')) return text + piece; // no name starts with an underscore: the word was cut
        if (previousLength >= 80) return text + (piece.Length > 0 && piece[0] == ' ' ? " " : "") + piece.TrimStart();
        return text + " " + piece.TrimStart();
    }

    private static int Offset(List<Level> levels, int level) => levels.Take(level).Sum(l => l.Headers.Count);

    private static bool Note(string line) => line.TrimStart().StartsWith("->", StringComparison.Ordinal);

    private static bool IsContainer(string line, int end) =>
        line.Length == end + 1 && line.StartsWith("  ", StringComparison.Ordinal) && !line.Trim().Contains(' ');

    private static Level MakeLevel(string[] lines, int firstHeading, int ruler)
    {
        var columns = AwrTextParser.Columns(lines[ruler]);
        var headings = new List<List<AwrTextParser.Token>>();
        for (var h = firstHeading; h < ruler; h++) headings.Add(AwrTextParser.Tokens(lines[h]));
        return new Level(columns, AwrTextParser.BuildHeaders(headings, columns));
    }

    /// <summary>True for a line that names a statement of its own: reports that print no blank line between the entries.</summary>
    private static bool StartsEntry(string line, Level top) =>
        AwrTextParser.FitsGrid(line, top.Columns) && SqlId().IsMatch(AwrTextParser.SliceRow(line, top.Columns)[0]);

    /// <summary>The level a line belongs to when it starts an entry: 0 for a new one, higher when the levels above were left blank.</summary>
    private static int StartLevel(string line, List<Level> levels, bool hasSql)
    {
        for (var l = 0; l < levels.Count; l++)
        {
            var columns = levels[l].Columns;
            if (!AwrTextParser.FitsGrid(line, columns)) continue;
            var cells = AwrTextParser.SliceRow(line, columns);
            var fits = cells.Any(c => c.Length > 0);
            for (var c = 0; c < levels[l].Headers.Count && fits; c++)
            {
                var value = c < cells.Count ? cells[c] : "";
                var heading = levels[l].Headers[c];
                if (value.Length == 0) continue;
                if (NumericHeading().IsMatch(heading) && !heading.Contains("Samples", StringComparison.OrdinalIgnoreCase)
                    && value != "N/A" && !Number().IsMatch(value)) fits = false;
                if (heading.Equals("SQL ID", StringComparison.OrdinalIgnoreCase) && !SqlId().IsMatch(value)) fits = false;
                // A name printed indented is a detail of the entry above ("   package.procedure"), not a new entry.
                if (c == 0 && l == 0 && !hasSql && levels.Count > 1 && line[0] == ' ' && !RightAlignedKey().IsMatch(heading)) fits = false;
            }
            if (fits) return l;
        }
        return -1;
    }
}
