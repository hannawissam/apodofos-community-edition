// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using System.Text.RegularExpressions;

namespace Apodofos.Core.Analysis;

/// <summary>
/// Every command that the analysis prints and that would change a database says what to check before it is run and how to take it back.
/// The application never runs such a command; the DBA decides with these facts in view.
/// </summary>
public static class ChangeSafety
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant;
    private const string CheckFirst = "Check first: ";
    private const string ToUndo = "To undo: ";

    /// <summary>Any command that changes the database, its files or its settings (a session setting changes nothing for others).</summary>
    private static readonly Regex Change = new(@"\b(ALTER\s+(?!SESSION\b)\w+|DROP\s+\w+|TRUNCATE\s+\w+|PURGE\s+\w+|CREATE\s+(UNIQUE\s+|BITMAP\s+)?(INDEX|TABLE|TABLESPACE|USER|PROFILE)|DBMS_STATS\.\w+|DBMS_SPM\.\w+|DBMS_SQLTUNE\.(CREATE|EXECUTE|LOAD|ACCEPT|DROP)\w*|DBMS_REDEFINITION\.\w+|DBMS_SCHEDULER\.\w+|DBMS_WORKLOAD_REPOSITORY\.(CREATE|MODIFY|DROP)\w*|STATSPACK\.\w+)\b", Options);

    private static readonly (Regex Pattern, string Check, string Undo)[] Kinds =
    [
        (new(@"\bDROP\s+LOGFILE\b", Options),
            "V$LOG must show the old group as INACTIVE and ARCHIVED = YES (in ARCHIVELOG mode); never drop a CURRENT or ACTIVE group.", "add the group again with its old size."),
        (new(@"\bADD\s+LOGFILE\b", Options),
            "the group numbers must be free in V$LOG and V$STANDBY_LOG and the location needs the space; with Data Guard give the standby databases the same redo and standby redo log sizes.", "drop the new groups once they are INACTIVE."),
        (new(@"\bADD\s+(DATAFILE|TEMPFILE)\b", Options),
            "the disk or disk group needs the free space, also for the growth that is allowed.", "ALTER TABLESPACE ... DROP DATAFILE or DROP TEMPFILE works only while the new file is empty."),
        (new(@"\b(DATAFILE|TEMPFILE)\b[^;]*\b(RESIZE|AUTOEXTEND)\b", Options),
            "the disk or disk group needs the free space, also for the growth that is allowed.", "resize the file back; it cannot become smaller than its last used block. Switch the growth back with AUTOEXTEND OFF or the old MAXSIZE."),
        (new(@"\bALTER\s+SYSTEM\s+(SWITCH\s+LOGFILE|CHECKPOINT)\b", Options),
            "it causes a short burst of writes, so run it in a quiet moment.", "nothing remains to be undone."),
        (new(@"\bALTER\s+SYSTEM\s+SET\b", Options),
            "write down the present value (SELECT name, value, ispdb_modifiable FROM v$parameter) and, for memory settings, the free memory of the server.", "set the parameter back to the value that you wrote down; with SCOPE = SPFILE both changes need a restart."),
        (new(@"\bDBMS_STATS\.FLUSH_DATABASE_MONITORING_INFO\b", Options),
            "it only writes change counters that Oracle already holds in memory.", "nothing has to be undone."),
        (new(@"\bDBMS_STATS\.", Options),
            "new statistics can change execution plans, so run it in a quiet moment and compare the main statements afterwards.", "DBMS_STATS.RESTORE_TABLE_STATS brings the previous statistics back (31 days by default)."),
        (new(@"\bDBMS_SPM\.", Options),
            "confirm on the plan history that the chosen plan is really the better one for all values of the statement.", "DBMS_SPM.ALTER_SQL_PLAN_BASELINE (ENABLED = NO) or DROP_SQL_PLAN_BASELINE."),
        (new(@"\bDBMS_SQLTUNE\.", Options),
            "it uses CPU and I/O while it runs; it changes no plan until you accept one of its proposals.", "DBMS_SQLTUNE.DROP_TUNING_TASK or DROP_SQLSET removes what it created."),
        (new(@"\bCREATE\s+(UNIQUE\s+|BITMAP\s+)?INDEX\b", Options),
            "an index needs space and makes every insert, delete and update of its columns dearer; other statements may choose it too.", "drop the new index."),
        (new(@"\b(DROP|ALTER)\s+INDEX\b[^;]*\b(VISIBLE|INVISIBLE)\b|\bDROP\s+INDEX\b", Options),
            "make sure that no other statement or constraint needs the index.", "make it invisible, or create it again from DBMS_METADATA.GET_DDL."),
        (new(@"\b(INITRANS|PCTFREE|MOVE|REBUILD)\b", Options),
            "read INI_TRANS and PCT_FREE of the segment and keep a value that is already higher; the operation needs free space of the size of the segment and writes that much redo.", "run it again with the values that you read before."),
        (new(@"\bALTER\s+SEQUENCE\b", Options),
            "read the present definition in DBA_SEQUENCES and keep a cache that is already larger; a larger cache leaves larger gaps after a restart.", "set the previous values again."),
        (new(@"\bSTATSPACK\.SNAP\b", Options),
            "a snapshot uses space in the PERFSTAT tablespace.", "remove the snapshot with sppurge.sql."),
        (new(@"\bSTATSPACK\.", Options),
            "write down the present values in STATS$STATSPACK_PARAMETER; lower thresholds or a higher level store more in every snapshot.", "run it again with the values that you wrote down."),
    ];

    /// <summary>True when the text holds a command that would change the database.</summary>
    public static bool IsChange(string code) => Change.IsMatch(code);

    /// <summary>True when the text or its note already names the checks and the way back.</summary>
    public static bool IsComplete(SqlSnippet snippet)
    {
        var all = snippet.Code + "\n" + snippet.Caution;
        return all.Contains(CheckFirst, StringComparison.Ordinal) && all.Contains(ToUndo, StringComparison.Ordinal);
    }

    /// <summary>The note of a command: what it says already, plus the checks and the way back.</summary>
    public static string Note(string code, string note) => WithSafety(new SqlSnippet("", code, note)).Caution ?? "";

    /// <summary>The command followed by its checks and its way back as comments, for a place that has no room for a note.</summary>
    public static string WithComments(string code)
    {
        code = SqlSafe.Runnable(code);
        var note = Note(code, "");
        return note.Length == 0 ? code : code.TrimEnd() + "\n-- " + note.Replace(" " + ToUndo, "\n-- " + ToUndo, StringComparison.Ordinal);
    }

    /// <summary>The snippet with its checks and its way back; unchanged when it only reads.</summary>
    public static SqlSnippet WithSafety(SqlSnippet snippet)
    {
        if (!IsChange(snippet.Code) || IsComplete(snippet)) return snippet;
        var kinds = Kinds.Where(k => k.Pattern.IsMatch(snippet.Code)).ToList();
        if (kinds.Any(k => k.Undo.StartsWith("DBMS_STATS.RESTORE", StringComparison.Ordinal)) && !Regex.IsMatch(snippet.Code, @"\bDBMS_STATS\.(?!FLUSH_DATABASE)", Options))
            kinds.RemoveAll(k => k.Undo.StartsWith("DBMS_STATS.RESTORE", StringComparison.Ordinal));
        if (kinds.Any(k => k.Undo.StartsWith("run it again with the values that you wrote", StringComparison.Ordinal)) && !Regex.IsMatch(snippet.Code, @"\bSTATSPACK\.(?!SNAP\b)", Options))
            kinds.RemoveAll(k => k.Undo.StartsWith("run it again with the values that you wrote", StringComparison.Ordinal));
        if (kinds.Count == 0)
            kinds.Add((Change, "try it on a test system and write down the present definition.", "apply the definition that you wrote down."));
        static string Sentences(IEnumerable<string> parts) => string.Join(" ", parts.Distinct(StringComparer.Ordinal).Select((p, i) => i == 0 ? p : char.ToUpperInvariant(p[0]) + p[1..]));
        var safety = CheckFirst + Sentences(kinds.Select(k => k.Check)) + " " + ToUndo + Sentences(kinds.Select(k => k.Undo));
        return snippet with { Caution = string.IsNullOrWhiteSpace(snippet.Caution) ? safety : snippet.Caution.TrimEnd() + " " + safety };
    }

    /// <summary>Completes every printed command of the findings.</summary>
    public static void Apply(IEnumerable<Finding> findings)
    {
        foreach (var finding in findings)
            if (finding.Sql.Any(s => IsChange(s.Code)))
                finding.Sql = finding.Sql.Select(WithSafety).ToList(); // a new list: knowledge entries are shared between analyses
    }
}
