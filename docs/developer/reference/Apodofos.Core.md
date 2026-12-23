# Apodofos.Core

Folder `src/Apodofos.Core`. References: none. Packages: HtmlAgilityPack.

## ActionPlanBuilder

*class* in `src/Apodofos.Core/Analysis/ActionPlanBuilder.cs`

Ranked "Fix first" plan: the five actions with the best payoff. Root-cause groups count once (their members overlap, so their impacts are not added). Expected impact is the share of DB time the finding involves, an upper bound of what the fix can win, not a promise.

- `static List<ActionItem> Build(List<Finding> findings, List<RootCauseGroup> groups, ReportKind kind = ReportKind.Awr)`
- `static void Settle(AnalysisResult result)` — The plan and the root causes are written before a caller adds, removes or rewords findings. Afterwards every step must again answer a finding that is there, with a recommendation that this finding really gives; a step that cannot is dropped.

## AdvisoryAnswers

*class* in `src/Apodofos.Core/Analysis/AdvisoryAnswers.cs`

Reads Oracle's own memory advisories of the report and answers with them. A recommendation that would send the reader to an advisory ("increase it if advised") is replaced by what that advisory says, so every finding gives the same answer. Without the advisory in the report the sentence stays as it was written.

- `static int SmallestWorthwhile(IReadOnlyList<double> gains)` — The one rule that picks a larger size: the smallest size that brings at least 90% of the best gain that Oracle estimates, and nothing when even the best gain is below 5%. Returns the index into gains (sizes ascending), or -1.
- `static double TargetForOneWorkArea(double bytes)` — The PGA target with which Oracle lets one sort or join use bytes: a fifth of a target up to 500 MB, 100 MB up to 1 GB, a tenth above.
- `static void Apply(AnalysisContext ctx)` — Replaces the sentences that send the reader to an advisory.
- `static Answer? RedoWriteMs(AnalysisContext ctx)` — What the measured redo write time says about the redo storage; null when the report has no such figure.
- `static Answer? Pga(AnalysisContext ctx)` — Null when the report has no PGA advisory for the present target.
- `static Answer? SharedPool(AnalysisContext ctx)`
- `static Answer? BufferCache(AnalysisContext ctx)`

## Answer

*record* in `src/Apodofos.Core/Analysis/AdvisoryAnswers.cs`

What an advisory says: the sentence, and the size to set when a larger one is worth it.

- `(string Text, string? Size = null)` — constructor

## AnalysisContext

*class* in `src/Apodofos.Core/Analysis/AnalysisContext.cs`

Shared state and helpers for the rules.

- `AnalysisContext(AwrReport report)`
- `AwrReport Report`
- `AwrReportInfo Info`
- `Dictionary<string, string> Params`
- `Dictionary<string, string> SqlTexts`
- `Dictionary<string, double> Efficiency`
- `int? Cpus`
- `List<DataQualityAnalyzer.Check> SanityChecks` — Impossible values found by SanityScan (they were blanked, so rules never see them).
- `List<Finding> Findings`
- `double? ElapsedSec`
- `double? DbTimeSec`
- `double? Aas`
- `string BeginSnap`
- `string EndSnap`
- `string InstNum`
- `string Sub(string sql)` — Fills the common substitution variables used by the SQL snippets.
- `Finding Add(Finding f)`
- `bool HasFinding(string category, string titleFragment)`
- `string? Param(string name)`
- `double? LoadPerSec(params string[] labels)` — Load Profile "per second" value by label. A rate of the Load Profile; when the report leaves the column blank, the rate is computed from the totals and the length of the period.
- `double? LoadPerTxn(params string[] labels)`
- `double? Eff(string key)`
- `double? TimeModelPct(string statistic)` — Time Model "% of DB Time" for a statistic.
- `double? TimeModelSec(string statistic)`
- `double? InstanceStat(string name)`
- `double? InstanceStatPerSec(string name)`
- `double? CpuUsedPct` — CPU actually used, as a share of the server's CPU capacity (0-100+): the host's busy time when the report has it, otherwise DB CPU time over CPUs x elapsed (AWR) or the sampled "on CPU" sessions over the CPU count (ASH, an upper bound). Null when it cannot be told. Average active sessions are NOT CPU use: sessions that wait for locks or disk count as active.
- `string ActiveSessionsSentence(string noun = "user sessions")` — "On average about 4.7 sessions were active ... 5 CPUs": states that active sessions include waiting sessions and gives the CPU actually used when known, instead of calling active sessions a share of CPU capacity.
- `static string N(double? v, int decimals = 0)`
- `static string P(double? v, int decimals = 1)`
- `static string Ms(double? v)`
- `static string Dur(double? seconds)` — Human readable duration from seconds ("2.3 hours", "45 minutes").
- `static string Big(double? v)` — Compact large numbers: 1.2K, 3.4M, 5.6B.
- `static string Bytes(double? v)`

## AnalysisEngine

*class* in `src/Apodofos.Core/Analysis/AnalysisEngine.cs`

Runs every IRule in this assembly (discovered by reflection, so new rule classes need no registration), then builds the health summary, KPI tiles, charts and table payload for the UI.

- `static string Version` — The version this assembly was built with (Directory.Build.props), without build metadata. Printed on reports, so there is no made-up fallback: empty when it cannot be read.
- `static IReadOnlyList<IRule> DiscoverRules()`
- `static AnalysisResult Analyze(AwrReport report)`

## ActionItem

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

One entry of the ranked "Fix first" plan.

- `int Rank`
- `string Action`
- `string Why`
- `double ExpectedImpactPct` — Estimated share of DB time that could be removed (0-100), a rough upper bound.
- `string ExpectedImpact` — Plain wording of the expected gain, e.g. "up to ~35% of DB time".
- `string Effort` — Low | Medium | High
- `string Risk` — Low | Medium | High
- `Confidence Confidence`
- `List<string> FindingIds`

## AnalysisResult

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Everything the engine concluded about one report. It is serialised to the JSON payload the user interface reads.

- `ReportMeta Meta`
- `HealthSummary Health`
- `List<Kpi> Kpis`
- `List<Finding> Findings`
- `List<ChartSpec> Charts`
- `List<TableDto> Tables`
- `List<SqlSummary> TopSql`
- `List<string> Warnings`
- `List<Apodofos.Core.Knowledge.DocDto> Docs` — Offline Oracle documentation catalog entries relevant to this report kind (searchable Documentation tab).
- `Dictionary<string, List<string>> SectionDocs` — Report table id to catalog doc ids ("Learn more" links beside each report table).
- `DataQualityReport DataQuality` — Report-level data-quality assessment (short window, idle DB, partial report, inconsistent numbers ...).
- `List<RootCauseGroup> RootCauses` — Related findings grouped by root cause; each member finding also carries RootCauseGroup and RelatedIds.
- `List<ActionItem> ActionPlan` — Ranked "Fix first" plan (top 5 actions with expected impact, effort and risk).

## ChartSeries

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

One named series of values in a chart.

- `string Name`
- `List<double?> Values`

## ChartSpec

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Chart definition rendered by the offline SVG chart library in the web UI.

- `string Id`
- `string Group`
- `string Title`
- `string? Subtitle`
- `string Type` — hbar | bar | donut | line | stacked
- `List<string> Labels`
- `List<ChartSeries> Series`
- `string? Unit`
- `string? Explain` — Plain-English hint: how to read this chart.
- `string? TableRef`
- `bool LogScale`
- `double? Reference` — Optional reference / target line value.
- `string? ReferenceLabel`
- `string? XLabel`
- `string? YLabel`

## DataQualityReport

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Report-level data quality: how much the numbers in this report can be trusted.

- `string Level` — Good | Fair | Poor
- `List<string> Notes`
- `List<string> Alerts` — Top-of-report warnings that apply to the whole report (truncated, impossible values, ambiguous number format, unreliable health).
- `string HealthNote` — Why the health score cannot be trusted (window under 5 minutes, truncated or ambiguous report); empty when it can.

## HealthSummary

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Health score, grade, headline and the plain-English paragraphs shown first.

- `int Score`
- `string Grade`
- `string Headline`
- `List<string> Paragraphs`
- `Dictionary<string, int> Counts`
- `bool Reliable` — False when the score must not be trusted (window under 5 minutes, truncated report, ambiguous numbers): the grade is then "n/a".
- `string ReliabilityNote` — Why the health score is not reliable (empty when it is).

## Kpi

*record* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Headline number for the dashboard tiles.

- `(string Key, string Label, string Value, string? Unit, string Status, string Hint)` — constructor

## ReportMeta

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Facts about the analysed report and the analyzer that read it.

- `string SourceFile`
- `string ReportType` — Report family: AWR, ASH or Statspack.
- `string Format`
- `string DbName`
- `string DbId`
- `string Instance`
- `string Release`
- `string Host`
- `string Platform`
- `int? Cpus`
- `int? Cores`
- `double? MemoryGb`
- `bool Rac`
- `bool? Cdb`
- `string BeginSnap`
- `string EndSnap`
- `string BeginTime`
- `string EndTime`
- `double? ElapsedMinutes`
- `double? DbTimeMinutes`
- `double? AverageActiveSessions`
- `string AnalyzedAt`
- `string AnalyzerVersion`
- `string Product` — Product that produced the analysis, e.g. "Apodofos Report Analyzer" (the print/PDF report shows it).
- `string Edition`
- `string NumberFormat` — Detected number format, e.g. "Numbers read as 1.234,56 (comma decimal, dot thousands)." (shown beside the report header).

## RootCauseGroup

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

Findings that share one underlying cause (e.g. row lock contention -> blocking SQL -> hot segment).

- `string Id`
- `string Title`
- `string Summary` — Plain-English summary of how the findings connect.
- `List<string> FindingIds`
- `string LeadFindingId` — Id of the symptom finding that defines the cause (its recommendation is the group's action).
- `double ImpactPct` — Share of DB time of the causal event or metric (0-100): the largest symptom, never the share of a member SQL statement.

## SqlSummary

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

One row of the merged top SQL grid.

- `string SqlId`
- `string Module`
- `double? ElapsedSec`
- `double? CpuSec`
- `double? IoWaitSec`
- `double? Executions`
- `double? ElapsedPerExecSec`
- `double? BufferGets`
- `double? PhysicalReads`
- `double? PctDbTime`
- `double? PctCpu`
- `double? PctIo`
- `double? ParseCalls`
- `double? RowsProcessed`
- `double? VersionCount`
- `string Text`
- `List<string> AppearsIn`

## TableDto

*class* in `src/Apodofos.Core/Analysis/AnalysisResult.cs`

A report table as sent to the user interface.

- `string Id`
- `string Title`
- `string? Section`
- `string? Summary`
- `List<string> Headers`
- `List<string[]> Rows`

## AshChartBuilder

*class* in `src/Apodofos.Core/Analysis/AshChartBuilder.cs`

Curated charts for ASH reports (activity timeline, events, wait classes, SQL, sessions, objects). Ids are stable.

- `static List<ChartSpec> Build(AnalysisContext ctx)`

## AshSummary

*class* in `src/Apodofos.Core/Analysis/AshSummary.cs`

Health summary, KPI tiles and SQL summaries for ASH reports (the AWR versions read AWR-only tables).

- `static HealthSummary BuildHealth(AnalysisContext ctx, List<Finding> findings)`
- `static List<Kpi> BuildKpis(AnalysisContext ctx)`
- `static List<SqlSummary> BuildTopSql(AnalysisContext ctx)`

## ChangeSafety

*class* in `src/Apodofos.Core/Analysis/ChangeSafety.cs`

Every command that the analysis prints and that would change a database says what to check before it is run and how to take it back. The application never runs such a command; the DBA decides with these facts in view.

- `static bool IsChange(string code)` — True when the text holds a command that would change the database.
- `static bool IsComplete(SqlSnippet snippet)` — True when the text or its note already names the checks and the way back.
- `static string Note(string code, string note)` — The note of a command: what it says already, plus the checks and the way back.
- `static string WithComments(string code)` — The command followed by its checks and its way back as comments, for a place that has no room for a note.
- `static SqlSnippet WithSafety(SqlSnippet snippet)` — The snippet with its checks and its way back; unchanged when it only reads.
- `static void Apply(IEnumerable<Finding> findings)` — Completes every printed command of the findings.

## ChartBuilder

*class* in `src/Apodofos.Core/Analysis/ChartBuilder.cs`

Curated charts for the main AWR sections. Every other table is charted generically by the UI ("All metrics" explorer), so together every numeric metric in the report can be visualised. Chart ids are stable: findings reference them through Finding.ChartRefs.

- `static List<ChartSpec> Build(AnalysisContext ctx)`

## CoverageMap

*class* in `src/Apodofos.Core/Analysis/CoverageMap.cs`

Coverage matrix: for every table/section the parsers produce, which part of the analysis consumes it. Rendered as docs/coverage-matrix.md and enforced by CoverageTests (a "core" section without a real consumer fails the build; so does a parsed section that is not classified here). Consumer codes: R rule class, C chart id, K KPI key, M report header / metadata, S search key only. X = generic table explorer only (the section is still shown, charted generically and linked to documentation).

- `static IReadOnlyList<Entry> Entries`
- `static Entry? Find(string tableTitle)` — The entry that describes a table title: the longest matching prefix wins (so "Segments by Row Lock Waits" beats "Segments by").
- `static IReadOnlyList<(string Name, string[] Prefixes)> CoreSections(ReportKind kind)` — Core sections whose absence makes a report "partial" (drives the data-quality notes).

## Entry

*record* in `src/Apodofos.Core/Analysis/CoverageMap.cs`

One row of the coverage map: a topic and what the analyzer checks for it.

- `(string Title, string Kinds, bool Core, string Consumers, string? Note)` — constructor
- `bool IsAwr`
- `bool IsAsh`
- `bool IsStatspack`
- `string[] ConsumerList`
- `bool HasRealConsumer` — True when at least one consumer is a rule, chart, KPI or header extractor (not the explorer).

## Check

*record* in `src/Apodofos.Core/Analysis/DataQualityAnalyzer.cs`

One inconsistency between two numbers of the report.

- `(string Key, string Label, string Detail, bool AffectsShares, bool Impossible = false)` — constructor

## DataQualityAnalyzer

*class* in `src/Apodofos.Core/Analysis/DataQualityAnalyzer.cs`

Trust layer on top of the rules: cross-checks key numbers against each other, assesses report-level data quality (short window, idle database, few samples, missing sections) and derives a per-finding confidence. Everything here is tolerant: missing data skips a check, it never throws or blocks the analysis.

- `static List<Check> CrossChecks(AnalysisContext ctx)`
- `static void AddCrossCheckFinding(AnalysisContext ctx, List<Check> checks)` — Adds one low-confidence Info finding that lists all inconsistencies.
- `static DataQualityReport Assess(AnalysisContext ctx, List<Finding> findings, List<Check> checks, List<string> warnings)`
- `static string ScrubImpossible(string text, out bool changed)` — Replaces "1,419% of DB time" by "an invalid share of DB time": an impossible number is never printed as fact.
- `static void GuardSeverities(AnalysisContext ctx, List<Finding> findings, List<Check> checks)` — Runs after the rules and before ranking. (1) A finding whose impact is above 100% of DB time rests on an impossible number: it is clamped, never rated above Info and flagged. (2) When the report contains impossible values, such percentages are removed from the text of every finding. (3) A window under 5 minutes caps measured findings at Medium.

## Confidence

*enum* in `src/Apodofos.Core/Analysis/Finding.cs`

How far a finding can be trusted given the quality and size of the data behind it.

- `High`
- `Medium`
- `Low`

## DocRef

*record* in `src/Apodofos.Core/Analysis/Finding.cs`

A documentation link attached to a finding.

- `(string Title, string Url)` — constructor

## Evidence

*record* in `src/Apodofos.Core/Analysis/Finding.cs`

One value from the report that supports a finding.

- `(string Label, string Value, string? Note = null)` — constructor

## Finding

*class* in `src/Apodofos.Core/Analysis/Finding.cs`

One diagnosis. Text fields are written for two audiences: Plain and WhyItMatters for non-DBAs, Technical for DBAs.

- `string Id`
- `Severity Severity`
- `string Category`
- `string Title`
- `string Plain` — What we found, in plain English.
- `string WhyItMatters` — Business impact, in plain English.
- `string Technical` — DBA-level explanation with metric names.
- `List<Evidence> Evidence`
- `List<string> Recommendations`
- `List<SqlSnippet> Sql`
- `List<DocRef> Docs`
- `List<string> SourceViews` — AWR repository view(s) the underlying data comes from (e.g. DBA_HIST_SQLSTAT).
- `List<string> TableRefs` — Ids of report tables this finding is based on (used to scroll the report pane).
- `List<string> ChartRefs` — Ids of dashboard charts that illustrate the finding.
- `double Impact` — Approximate share of DB time involved (0-100), used for ranking within a severity.
- `bool ImpactIsShare` — Whether Impact is a share of database time or of sampled activity. False for a ranking score or a share of something else, which is never shown as a share of time.
- `Confidence Confidence` — High / Medium / Low: how much the data behind this finding can be trusted (see DataQuality).
- `string DataQuality` — Why the confidence is not High (short window, idle database, few samples, missing sections, inconsistent numbers). Empty when High.
- `string RootCauseGroup` — Root-cause group this finding belongs to (see AnalysisResult.RootCauses); empty when it stands alone.
- `List<string> RelatedIds` — Ids of related findings (same root cause: symptom, SQL, hot segment ...).

## Severity

*enum* in `src/Apodofos.Core/Analysis/Finding.cs`

How urgent a finding is. Lower values are worse, so sorting ascending puts Critical first.

- `Critical`
- `High`
- `Medium`
- `Low`
- `Info`
- `Ok`

## SqlSnippet

*record* in `src/Apodofos.Core/Analysis/Finding.cs`

A ready-to-run statement with its title and caution.

- `(string Title, string Code, string? Caution = null)` — constructor
- `string Code` — The text to run, always in a form that SQL*Plus accepts (see SqlSafe.Runnable).

## LicenceCaveats

*class* in `src/Apodofos.Core/Analysis/LicenceCaveats.cs`

One central place that decides which generated SQL and advice needs an Oracle licence caveat. AWR / ASH repository views and packages are part of the Diagnostics Pack; SQL Tuning Advisor, SQL Access Advisor and SQL Monitor belong to the Tuning Pack. The engine runs Apply over every finding, so individual rules never have to remember it.

- `const string Diagnostics`
- `const string Tuning`
- `static bool Needs(string? sql, out bool diagnostics, out bool tuning)` — True when this SQL touches AWR / ASH views or packages (Diagnostics Pack) or the tuning advisors (Tuning Pack).
- `static bool IsCovered(string? sql, string? caution)` — True when the caution already states the uniform licence requirement for what the SQL needs.
- `static SqlSnippet Apply(SqlSnippet s)`
- `static void Apply(Finding f)` — Adds the caveat to every snippet that needs it, and to advice text that points at those features.

## OracleOwn

*class* in `src/Apodofos.Core/Analysis/OracleOwn.cs`

What belongs to Oracle itself: the statements that the database runs on its own dictionary, and the schemas that it maintains. They are symptoms of something else. Blaming the application for such a statement, or advising a change of such an object, is a wrong diagnosis.

- `static bool IsStatement(string? text)`
- `static bool StatisticsJobRan(AnalysisContext ctx)` — True when the automatic job that gathers optimizer statistics ran in the period of the report.
- `static bool IsSchema(string? owner)`
- `static double PerSecond(AnalysisContext ctx, string table, string column)` — Per second, how often Oracle's own statements in this section ran or were parsed; the report lists only the top ones, so it is a lower limit.
- `static string TextOf(AnalysisContext ctx, AwrRow row)`
- `static bool IsNotFromTheApplication(AnalysisContext ctx, AwrRow row)` — True when nothing in the row says that the application sent the statement: it is Oracle's own, or it ran in the root of a container database without a module, or the text report cut it off before the first table.
- `static string Cause(string text)` — What makes Oracle run this statement often, and what can be done about it.
- `static void Apply(AnalysisContext ctx)` — A top statement that is Oracle's own gets no tuning advice: it has no application to change and its tables must not be indexed.

## RootCauseAnalyzer

*class* in `src/Apodofos.Core/Analysis/RootCauseAnalyzer.cs`

Links findings that describe the same underlying problem from different angles (a wait event, the SQL that causes it, the hot segment it hits) so the reader fixes one cause instead of reading five symptoms. Heuristic and conservative: a group needs at least one symptom and two members, otherwise findings stay alone.

- `static List<RootCauseGroup> Link(AnalysisContext ctx, List<Finding> findings, List<SqlSummary> topSql)`

## Theme

*record* in `src/Apodofos.Core/Analysis/RootCauseAnalyzer.cs`

A family of related symptoms that are grouped under one root cause.

- `(string Key, string Title, string Chain, Func<string, Finding, bool> IsSymptom)` — constructor

## AshCorrelationRules

*class* in `src/Apodofos.Core/Analysis/Rules/AshAndHotspotRules.cs` — extends or implements IRule

Uses the Active Session History sections of the report (Top SQL with Top Events, Top Sessions, Top Blocking Sessions, Activity Over Time) to say WHO and WHEN, which the AWR wait-event totals alone cannot.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## HotspotRules

*class* in `src/Apodofos.Core/Analysis/Rules/AshAndHotspotRules.cs` — extends or implements IRule

Where the memory reads, full scans and read-consistency work are concentrated, and hints about statistics.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## AshEventRules

*class* in `src/Apodofos.Core/Analysis/Rules/AshEventRules.cs` — extends or implements IRule

ASH events: Top User/Background Events, wait classes, decoded P1/P2/P3 and parallel-query patterns.

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`
- `static IEnumerable<string> AshActions(string[]? actions, string fallback)` — Knowledge-base actions point at AWR sections that an ASH report does not have; keep only the portable ones.
- `static (string Type, int Mode) DecodeEnqueue(long p1)`

## AshLoadRules

*class* in `src/Apodofos.Core/Analysis/Rules/AshLoadRules.cs` — extends or implements IRule

ASH: how busy the database was (average active sessions vs CPUs), CPU against waiting, the quality of the sample, and the time profile.

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`
- `static List<Slot> Slots(AnalysisContext ctx)`
- `static List<string> TableIds(AnalysisContext ctx, params string[] titles)`

## Slot

*record* in `src/Apodofos.Core/Analysis/Rules/AshLoadRules.cs`

One time slice of ASH activity.

- `(string Label, double Minutes, double Count, List<(string Event, double Pct)> Events)` — constructor

## AshHelpers

*class* in `src/Apodofos.Core/Analysis/Rules/AshRuleSupport.cs`

Shared helpers for the ASH rules: table access, severity from share + absolute load, version-aware SQL.

- `static AwrTable? T(AnalysisContext ctx, params string[] titles)` — Table by exact title, falling back to a title prefix.
- `static bool IsCpu(string ev)`
- `static double Pct(AwrRow r)` — ASH shares are "% of all sampled activity" (the 10g layout calls the event share "% Activity").
- `static double Sessions(AnalysisContext ctx, double pct)` — Sessions that were active on average because of a share of the samples (share x average active sessions).
- `static Severity Sev(AnalysisContext ctx, double pct, Severity? atMost = null, bool latencyEvidence = false)` — Severity from the share of sampled activity and the absolute load: a big share of an almost idle database is not urgent.
- `static string View(AnalysisContext ctx)` — Data source view for the SQL snippets: the history view for reports built from DBA_HIST, V$ASH otherwise.
- `static string Weight(AnalysisContext ctx)` — Expression that turns a sample count into approximate seconds of database time.
- `static string Quote(string s)`
- `static string Window(AnalysisContext ctx)` — "sample_time BETWEEN ..." for the analysed window; SQL*Plus substitution variables when the report's times cannot be converted.
- `static string Limit(AnalysisContext ctx, string select, int n)` — Row limit that works on every release: FETCH FIRST from 12.1, a ROWNUM wrapper on 11g.
- `const string HistoryCaution`
- `static SqlSnippet ByEvent(AnalysisContext ctx, string ev)` — Generic "who suffered this event" snippet.
- `static SqlSnippet Plan(string sqlId, int? planHash = null)` — Plan lookup snippet for a SQL_ID (AWR history first, cursor cache second).
- `static string SessionKey(string sid)`
- `static string SqlText(AnalysisContext ctx, string sqlId, string? fallback = null)`
- `static string Short(string s, int max = 160)`
- `static List<AwrRow> Distinct(AwrTable t, params string[] keyColumns)` — First data row per distinct value of a key column (rows repeat their parent key for each sub-line).
- `static string Pc(double v)`

## AshSessionRules

*class* in `src/Apodofos.Core/Analysis/Rules/AshSessionRules.cs` — extends or implements IRule

ASH "who and where": services/modules, clients, sessions, blockers, PL/SQL, Java, objects, files and latches.

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`

## AshSqlRules

*class* in `src/Apodofos.Core/Analysis/Rules/AshSqlRules.cs` — extends or implements IRule

ASH SQL sections: Top SQL with Top Events / Row Sources, literals, plan changes, command types and execution phases.

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`

## ConfigurationRules

*class* in `src/Apodofos.Core/Analysis/Rules/ConfigurationRules.cs` — extends or implements IRule

Redo log sizing, undo, resource limits, init.ora parameters, release level, report window and ADDM.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## CoverageGapRules

*class* in `src/Apodofos.Core/Analysis/Rules/CoverageGapRules.cs` — extends or implements IRule

Rules added after the coverage review (docs/coverage-matrix.md): sections the parsers produced that no rule used. Both checks only fire on clear evidence and never throw on missing data.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`
- `static double? SlowShare(AnalysisContext ctx, string eventName)` — Share of the waits of an event that took 32 ms or longer. The buckets differ between releases (up to 1 s in one table, or several tables: up to 512 us, 64 us, 32 ms, 2 s), so they are read from the headings. Null when no table has a limit at 32 ms.

## IRule

*interface* in `src/Apodofos.Core/Analysis/Rules/IRule.cs`

A group of related checks. Rules add findings to the context and never throw for missing sections.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## RuleHelpers

*class* in `src/Apodofos.Core/Analysis/Rules/IRule.cs`

Small null-safe helpers shared by the rules (AwrRow is a struct, so FirstOrDefault() never returns null).

- `static AwrRow? FirstRow(this AwrTable? t)`
- `static AwrRow? Find(this AwrTable? t, Func<AwrRow, bool> predicate)`
- `static double? Val(this AwrRow? r, params string[] columns)`
- `static string Txt(this AwrRow? r, params string[] columns)`
- `static double? Val(this AwrRow r, params string[] columns)`
- `static string Txt(this AwrRow r, params string[] columns)`
- `static string Clean(string? s)`
- `static (int Major, int Minor) Version(AnalysisContext ctx)` — Release as (major, minor) from e.g. "12.2.0.1.0"; (0, 0) when unknown (treated as a current release).
- `static bool AtLeast(AnalysisContext ctx, int major, int minor = 0)` — True when the report's release is at least major.minor, or when the release is unknown (be optimistic, not noisy).
- `static bool IsPdbReport(AnalysisContext ctx)` — True for a "WORKLOAD REPOSITORY PDB report" (PDB-level snapshots): CDB-wide sections are absent and some parameters are inherited.
- `static bool IsEbsSeededOwner(AnalysisContext ctx, string? owner)` — True for objects owned by an Oracle E-Business Suite seeded schema (or the application family named by a "e:XXX" module).
- `static bool IsIotIndexName(string? name)` — "SYS_IOT_TOP_12345": the primary-key index of an index-organized table (the table's data lives in it).
- `static string Plural(double? n, string singular, string? plural = null)` — "3 executions" / "1 execution".
- `static string DurFine(double? seconds)` — Seconds as a readable duration, but sub-second values in milliseconds ("4.2 ms") instead of "0.00 seconds".
- `static double? AvgMs(double? reported, double? seconds, double? waits)` — Average wait in ms: the reported value, or computed from total time and waits when the report rounded it to 0.
- `static double? HostIdle(AnalysisContext ctx)` — Host CPU %Idle from the Host CPU table (null when the report has none).
- `static string? Param(AnalysisContext ctx, string name)` — init.ora parameter value. In a CDB the report lists a parameter once for the CDB (blank PDB column) and again per PDB; the CDB-level row wins so that a blank PDB override cannot hide the real value.
- `static double? Stat(AnalysisContext ctx, string name)` — Cumulative or per-second statistic from "Instance Activity Stats" (total).
- `static double? StatPerSec(AnalysisContext ctx, string name)`
- `static AwrRow? ForegroundEvent(AnalysisContext ctx, string eventName)` — Wait-event row of the foreground event table: % DB time / avg ms / seconds.
- `static double? ForegroundEventPct(AnalysisContext ctx, string eventName)`
- `static double? WaitClassPct(AnalysisContext ctx, string waitClass)` — Share of DB time of a wait class (Foreground Wait Class / Wait Classes by Total Wait Time).
- `static int SegmentValueColumn(AwrTable seg)` — Column holding the measured value of a "Segments by ..." table (the column just before %Total / % of Capture).
- `static bool EnoughSamples(AnalysisContext ctx, double pct)` — True when the ASH figures of an AWR report rest on enough samples: it keeps one sample of an active session every ten seconds, so a share of a short or quiet period can stand for one or two samples, and that proves nothing.
- `static bool ProcessorsContended(AnalysisContext ctx)` — True when the processors were contended: a full server, sessions held back by Resource Manager, or far more active sessions than CPUs. The background processes then wait for a processor as well, and that time is inside the waits they report.
- `static double? BufferClassesCover(AnalysisContext ctx)` — The part of the buffer busy waits that 'Buffer Wait Statistics' accounts for (0 to 1); null when the section or a figure is missing. A report taken in the root of a container database counts the waits of all databases but the blocks of the root only.
- `static bool ForcesFullScan(string text)` — True when the statement itself orders the full scan with a hint: then no index and no statistics change its plan.
- `const string FullHintAdvice`
- `static bool IsShortHold(string eventName)` — Latches, mutexes and busy blocks are held for an instant by whoever uses them: the sessions that ASH names as blockers of such a wait hold no lock and have no transaction to shorten. The finding on the wait itself says what to do.
- `static bool IsCut(string name)` — True for a name that the text report cut off (marked with an ellipsis by the reader).
- `static string CutName(string name)` — The part of the name that the report shows.
- `static string NameEquals(string column, string name)` — The condition that finds an object by its name; a name that the report cut off is searched by its beginning.
- `static string SegmentName(AwrRow r)`
- `static string Container(AwrRow r)` — The 'PDB Name' / 'Container Name' of a row (CDB reports), empty otherwise.
- `static bool IsPlsqlText(string text)` — True for PL/SQL blocks and CALL statements (their elapsed time includes the SQL they run).

## SeverityMath

*class* in `src/Apodofos.Core/Analysis/Rules/IRule.cs`

Shared severity arithmetic, so every rule scales severity with the size of the load in the same way.

- `static Severity Raise(Severity s)`
- `static Severity Lower(Severity s)` — One step less severe (never below Low, never touches Info/Ok).
- `static Severity AtMost(Severity s, Severity max)` — Makes sure a severity is no worse than max (Critical is the worst).
- `static Severity FromDbTimePct(double pct)` — Severity from share of DB time (Oracle's Performance Method focuses on the largest DB time consumers).
- `static Severity ForLoad(AnalysisContext ctx, Severity s)` — A statement that uses 50% of DB time is not urgent when the whole database was nearly idle. Caps the severity when the absolute load (Average Active Sessions, DB time) is small.
- `static bool LightLoad(AnalysisContext ctx)` — True when the whole report shows very little activity (so ratios and shares carry little weight).

## IoAndMemoryRules

*class* in `src/Apodofos.Core/Analysis/Rules/IoAndMemoryRules.cs` — extends or implements IRule

Tablespace/file I/O latency, and memory sizing based on Oracle's advisories (buffer cache, PGA, shared pool, SGA).

- `string Name`
- `void Evaluate(AnalysisContext ctx)`
- `static List<(string Ts, double Reads, double RdMs, double Writes, double WrMs)> TsIo(AnalysisContext ctx, AwrTable t)` — One normalised row per tablespace. The 11.2.0.x layout of 'Tablespace IO Stats' prints its columns shifted: 'Writes' holds blocks per write, 'Writes avg/s' the write rate, and '1-bk Rds/s' the total of single-block reads. Detected by a write rate that is larger than the write count, and rebuilt as totals.

## IoFunctionAndCheckpointRules

*class* in `src/Apodofos.Core/Analysis/Rules/IoFunctionAndCheckpointRules.cs` — extends or implements IRule

"IOStat by Function summary" shows which database component (LGWR, DBWR, buffer cache reads, direct I/O) issues the I/O and how long each wait takes; and the checkpoint / instance-recovery sections show whether DBWR work is driven by redo size.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## LoadAndEfficiencyRules

*class* in `src/Apodofos.Core/Analysis/Rules/LoadAndEfficiencyRules.cs` — extends or implements IRule

Overall load (CPU demand vs capacity), host I/O wait, Load Profile, Instance Efficiency and Time Model checks.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`
- `static string SequencesInUse(AnalysisContext ctx)` — The sequences named in the statements that ran most often, busiest first.
- `static List<Evidence> RatioEvidence(AnalysisContext ctx)`

## CdbNoteRules

*class* in `src/Apodofos.Core/Analysis/Rules/PlatformRules.cs` — extends or implements IRule

Container database (CDB/PDB) context for the report.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## ParallelExecutionRules

*class* in `src/Apodofos.Core/Analysis/Rules/PlatformRules.cs` — extends or implements IRule

Parallel query on a small server: every parallel-query process is an active session, so a few parallel statements can multiply the active-session count far beyond the CPU count and turn a scan into a queue.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## RacRules

*class* in `src/Apodofos.Core/Analysis/Rules/PlatformRules.cs` — extends or implements IRule

Real Application Clusters: global cache latency and interconnect traffic (only when the report is from a RAC database).

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## ResourceManagerRules

*class* in `src/Apodofos.Core/Analysis/Rules/PlatformRules.cs` — extends or implements IRule

Resource Manager throttling, judged together with host CPU: throttling while CPUs sit idle is a configuration problem (usually the automatic maintenance-window plan), throttling on a saturated server is Resource Manager doing its job.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## StorageOptimizationRules

*class* in `src/Apodofos.Core/Analysis/Rules/PlatformRules.cs` — extends or implements IRule

Exadata / flash cache: smart I/O ("Optimized Requests") when the report shows any.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## SqlRules

*class* in `src/Apodofos.Core/Analysis/Rules/SqlRules.cs` — extends or implements IRule

Top SQL analysis based on the "SQL ordered by ..." sections (DBA_HIST_SQLSTAT / DBA_HIST_SQLTEXT).

- `string Name`
- `void Evaluate(AnalysisContext ctx)`
- `static List<SqlSummary> BuildSqlSummaries(AnalysisContext ctx)` — Merges the "SQL ordered by" sections into one list per SQL_ID for the SQL tab.

## StatspackEditionRules

*class* in `src/Apodofos.Core/Analysis/Rules/StatspackRules.cs` — extends or implements IRule

Licensing and housekeeping notes that only make sense for Statspack (free alternative to AWR/ASH on Standard Edition).

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`

## StatspackSnapshotRules

*class* in `src/Apodofos.Core/Analysis/Rules/StatspackRules.cs` — extends or implements IRule

What a Statspack report can say about itself: how much the snapshots captured (level 5 stores SQL, level 7 adds segment statistics), whether timings were valid and whether the interesting SQL fell below the capture thresholds.

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`

## StatspackWaitRules

*class* in `src/Apodofos.Core/Analysis/Rules/StatspackRules.cs` — extends or implements IRule

Events whose Statspack name is coarser than in AWR (latch free, buffer busy waits, enqueue) and a short "read the Top 5" guide.

- `string Name`
- `ReportKind[] Kinds`
- `void Evaluate(AnalysisContext ctx)`

## WaitEventRules

*class* in `src/Apodofos.Core/Analysis/Rules/WaitEventRules.cs` — extends or implements IRule

Oracle Performance Method: start with what consumes the most DB time. Evaluates the "Top Foreground Events" (DBA_HIST_SYSTEM_EVENT + time model), the wait-class breakdown and background I/O latency.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## ZHealthyFindingsRules

*class* in `src/Apodofos.Core/Analysis/Rules/ZHealthyFindingsRules.cs` — extends or implements IRule

The good news: checks that passed, so that non-DBAs also see what is healthy. Runs after the problem rules (rules are discovered in name order after the built-in ones) and only reports an area when no problem was found there.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## ZzFinalizeFindingsRule

*class* in `src/Apodofos.Core/Analysis/Rules/ZHealthyFindingsRules.cs` — extends or implements IRule

Safety net that runs last: guarantees that every finding has Plain, WhyItMatters, Technical, at least one recommendation (except Ok/Info) and a documentation reference, so the UI never shows an empty section.

- `string Name`
- `void Evaluate(AnalysisContext ctx)`

## SanityScan

*class* in `src/Apodofos.Core/Analysis/SanityScan.cs`

Finds values that cannot be true (a statement using 1,419% of DB time, host CPU above 100%) in the columns that hold shares of a whole. Such cells are marked invalid on their table, so AwrRow.Num returns null for them: no rule can escalate a severity from, or print, an impossible number. Each affected table yields one check that feeds the top-of-report warning and the data-quality level.

- `const double CpuRowTolerance`
- `static bool IsCpuRow(string? label)`
- `static List<DataQualityAnalyzer.Check> Run(AwrReport report)`

## SqlSafe

*class* in `src/Apodofos.Core/Analysis/SqlSafe.cs`

Report files are untrusted input, and the generated SQL is meant to be copied into a database session. Every value taken from a report goes through one of these before it is put into a statement: literals are escaped, identifiers, SQL_IDs and numbers must look like what they claim to be, otherwise a SQL*Plus substitution variable is offered instead.

- `static string Runnable(string text)` — The text in a form that SQL*Plus runs: a comment behind the semicolon keeps it from seeing the end of the statement, and an ampersand in a comment makes it ask for a value. The comment moves to its own line, and a name in a comment loses its ampersand.
- `static string OneLine(string? text)` — The text on one line: control characters and line separators become spaces, so it cannot leave a comment.
- `static string Literal(string? text)` — The content of a '...' string literal (the caller writes the surrounding quotes).
- `static string Identifier(string? value, string variable)` — An unquoted identifier, or &variable when the value is not one. Pass a variable ending in a period when the identifier is followed by one (SQL*Plus consumes the first period).
- `static string SqlId(string? value)` — A SQL_ID or hash value, or &sql_id.
- `static string Digits(string? value, string variable)` — An unsigned whole number, or &variable.

## StatspackAdapter

*class* in `src/Apodofos.Core/Analysis/StatspackAdapter.cs`

The shared rules were written for AWR and emit DBA_HIST_* queries, ASH snippets and AWR wording. For a Statspack report this adapter (run once after the rules) swaps in the PERFSTAT.STATS$* equivalents, drops ASH-only snippets with an explanatory note, maps the source-view names and replaces AWR wording, so a Statspack user is never told to query views they do not have.

- `static void Adapt(AnalysisContext ctx)`

## Verdict

*class* in `src/Apodofos.Core/Analysis/Verdict.cs`

Score, grade and headline of every report type. A severity says how urgent a finding is and stays low while nothing proves that users waited; the verdict also looks at the measured share of time, so that it never calls a period healthy beside a cause that took most of it.

- `static int Score(List<Finding> findings)` — 100 minus the weight of every finding. One serious problem is enough to make a database unhealthy, however well the rest works: a critical finding keeps the score below 60, a high one below 75, so the headline never contradicts the findings.
- `static int Score(AnalysisContext ctx, List<Finding> findings)` — The score with the measured shares: a share that SeverityMath.FromDbTimePct puts on its top step leaves no good grade, one on the step below leaves no A. A quiet period is exempt: a large share of little work is little work.
- `static HealthSummary Build(AnalysisContext ctx, List<Finding> findings, List<string> paragraphs)` — Score, grade and headline, in the words of the report type: ASH knows samples, the others database time.
- `static bool Unproven(AnalysisContext ctx, List<Finding> findings)` — True when the database was busy, no serious problem is proven, and the report does not show which statements used most of the time. What is missing could be one dominant statement, so a good grade would be a guess.
- `static bool ShowsTime(AwrReport r)` — Whether the report shows where the larger part of the time went: by statement, in ASH also by event.
- `static bool HasSqlByTime(AwrReport r)` — Whether statements are listed by the time they used. Oracle 9i has no such list: there the memory reads stand for it.
- `static void NameTheStart(AnalysisContext ctx, AnalysisResult result)` — The summary and the "Fix first" plan name the same start. Without a step in the plan there is nothing to start with.

## DashboardBuilder

*class* in `src/Apodofos.Core/Export/DashboardBuilder.cs`

Produces the single, self-contained HTML dashboard (UI + data + sanitised original report) used by the desktop app, the CLI export and tests. No external resources: everything is inlined. See docs/ui-contract.md for the template placeholders and the JSON shape.

- `static readonly JsonSerializerOptions JsonOptions`
- `static string ReadAsset(string name)`
- `static string ToJson(AnalysisResult? analysis, string? reportHtml, DashboardMode mode)`
- `static string Build(AnalysisResult? analysis, string? reportHtml, DashboardMode mode)` — Builds the dashboard. Pass null analysis for the empty start screen.

## DashboardMode

*enum* in `src/Apodofos.Core/Export/DashboardBuilder.cs`

Where the dashboard runs; the UI uses it to decide which toolbar actions are available.

- `Desktop`
- `Export`

## DashboardPayload

*record* in `src/Apodofos.Core/Export/DashboardBuilder.cs`

The JSON object written into the page: analysis, original report and mode.

- `(AnalysisResult? Analysis, string? ReportHtml, string Mode)` — constructor

## DocCatalog

*class* in `src/Apodofos.Core/Knowledge/DocCatalog.cs`

Embedded, offline catalog of Oracle documentation references for AWR, ASH and Statspack analysis. Loaded once from the Apodofos.Docs.doc-catalog.json resource. Never touches the network.

- `const string ResourceName`
- `static readonly JsonSerializerOptions JsonOptions`
- `static IReadOnlyList<DocEntry> Entries`
- `static string KindName(ReportKind k)`
- `static DocEntry? Get(string id)` — Lookup by id (case-insensitive); null when unknown.
- `static IEnumerable<DocEntry> ForKind(ReportKind kind)` — All entries that apply to a report kind.
- `static IReadOnlyList<DocEntry> Search(string query, ReportKind? kind = null, string? tag = null, int max = 50)` — Free-text search over id, title, keywords, tags, section titles and summary. Every whitespace-separated term must match. Exact keyword hits rank first.
- `static IEnumerable<DocEntry> ByTag(string tag)` — Entries tagged with a topic (e.g. "wait-event", "licensing").
- `static IReadOnlyList<DocEntry> ForSection(string tableTitle, ReportKind kind)` — Entries that explain a report section (table title), longest matching section first.
- `static Dictionary<string, List<string>> BuildSectionIndex(IEnumerable<(string Id, string Title)> tables, ReportKind kind, int perTable = 4)` — Report section index: table id to doc entry ids (at most perTable each).
- `static string ToJson(IEnumerable<DocEntry> entries)` — Serialises entries in the catalog file format (used by tests for round-tripping).
- `static IReadOnlyList<DocEntry> FromJson(string json)`

## DocCatalogFile

*class* in `src/Apodofos.Core/Knowledge/DocCatalog.cs`

Shape of the embedded doc-catalog.json file.

- `int Schema`
- `string? Generated`
- `List<DocEntry> Entries`

## DocDto

*record* in `src/Apodofos.Core/Knowledge/DocCatalog.cs`

Lightweight form of a catalog entry sent to the UI (analysis.docs[]).

- `(string Id, string Title, string Url, string Book, List<string> Tags, string Summary, List<string> Kinds, List<string> Releases, string? Section, string? Local)` — constructor
- `static DocDto From(DocEntry e)`

## DocEntry

*record* in `src/Apodofos.Core/Knowledge/DocCatalog.cs`

One reference into the official Oracle documentation. Only facts and original wording are stored (title, URL, anchor, keywords, a short own-words summary); no Oracle text is embedded.

- `string Id`
- `string Title` — Official page or section title (a factual reference).
- `string Url` — Canonical page URL without fragment (https://docs.oracle.com/..., or file:/// for the offline local reference).
- `string? Anchor` — Fragment id of the section inside the page (verified to exist), or null.
- `string? Section` — Human-readable hint of where to look on the page.
- `string Book`
- `string BookCode`
- `List<string> Releases`
- `List<string> Kinds` — awr | ash | statspack
- `List<string> Tags`
- `List<string> Keywords` — Statistic / wait event / parameter / view names and report section titles the entry is about.
- `List<string> Sections` — Report section (table) titles this entry explains; drives analysis.sectionDocs.
- `string Summary` — One or two sentences in our own words (max 240 characters).
- `string? VerifiedOn`
- `string? Local` — For an offline-only reference (e.g. spdoc.txt): where the file lives on the database host.
- `string FullUrl`
- `bool IsLocal`

## DocLinker

*class* in `src/Apodofos.Core/Knowledge/DocLinker.cs`

Adds the most relevant DocCatalog entries to each finding's Finding.Docs. Matching uses keywords found in the finding's evidence, title and source views; rarer keywords weigh more (inverse document frequency over the catalog), so generic words never pull in unrelated pages. Existing docs are kept and always listed first.

- `const int MaxDocs`
- `static void Link(IEnumerable<Finding> findings, ReportKind kind)` — Adds catalog docs to every finding.
- `static void Link(Finding f, ReportKind kind)`
- `static bool ContainsToken(string lowerText, string keyword)` — Case-insensitive match of keyword on identifier boundaries (letters, digits, '_', '$', '#' continue a word).

## OracleDocs

*class* in `src/Apodofos.Core/Knowledge/OracleDocs.cs`

References to the official Oracle Database 19c documentation the rules are based on. The application is offline: these are shown as citations (and copied on click), never fetched.

- `static readonly DocRef Addm`
- `static readonly DocRef Awr`
- `static readonly DocRef Measuring`
- `static readonly DocRef InstanceTuning`
- `static readonly DocRef BufferCache`
- `static readonly DocRef SharedPool`
- `static readonly DocRef Pga`
- `static readonly DocRef Sga`
- `static readonly DocRef RedoBuffer`
- `static readonly DocRef MemoryAllocation`
- `static readonly DocRef IoDesign`
- `static readonly DocRef OsResources`
- `static readonly DocRef Transient`
- `static readonly DocRef PerformanceMethod`
- `static readonly DocRef ConfiguringDb`
- `static readonly DocRef DesignForPerformance`
- `static readonly DocRef WaitEvents`
- `static readonly DocRef WaitClasses`
- `static readonly DocRef Statistics`
- `static DocRef Parameter(string name)`
- `static readonly DocRef SqlTuningAdvisor`
- `static readonly DocRef SqlProfiles`
- `static readonly DocRef Baselines`
- `static readonly DocRef PlanManagement`
- `static readonly DocRef OptimizerStats`
- `static readonly DocRef GatherStats`
- `static readonly DocRef ReadingPlans`
- `static readonly DocRef CursorSharing`
- `static readonly DocRef AccessPaths`
- `static readonly DocRef SqlProcessing`
- `static readonly DocRef DbmsXplan`
- `static readonly DocRef DbmsSqltune`
- `static readonly DocRef DbmsStats`
- `static readonly DocRef DbmsSpm`
- `static readonly DocRef DbmsLock`
- `static readonly DocRef DbmsWorkloadRepository`
- `static readonly DocRef Undo`
- `static readonly DocRef RedoLog`
- `static readonly DocRef ResourceManager`
- `static readonly DocRef ManagingMemory`
- `static readonly DocRef Processes`
- `static readonly DocRef SchemaSpace`
- `static readonly DocRef Indexes`
- `static readonly DocRef Tablespaces`
- `static readonly DocRef VActiveSessionHistory`
- `static readonly DocRef DbaHistActiveSessHistory`
- `static readonly DocRef VEventName`
- `static readonly DocRef VPxSession`
- `static readonly DocRef ParallelExecution`
- `static readonly DocRef Hprof`
- `static readonly DocRef Concurrency`
- `static readonly DocRef Rac`
- `static readonly DocRef Upgrade`
- `static readonly DocRef StatspackGuide`
- `static readonly DocRef Licensing`
- `static readonly DocRef ControlManagementPackAccess`
- `static readonly DocRef VLatch`
- `static readonly DocRef VWaitStat`
- `static readonly DocRef VSystemEvent`

## WaitClasses

*class* in `src/Apodofos.Core/Knowledge/WaitClasses.cs`

The wait class of every wait event of Oracle Database 19c. Statspack prints no class, and it cuts long event names off.

- `static string FullName(string name)` — The full name of an event that the report cut off; the name itself when it is complete, unknown or fits several events.
- `static string? Of(string name)` — The class of an event, also of one that was cut off when every event that fits has the same class; null when it is not known.

## WaitEventInfo

*class* in `src/Apodofos.Core/Knowledge/WaitEventKnowledge.cs`

Plain-English and DBA knowledge about a wait event (or a family of events).

- `required string Pattern`
- `bool Prefix` — True: Pattern is a prefix (e.g. "gc " for all RAC global cache events).
- `required string Friendly`
- `required string Plain`
- `required string Why`
- `required string Technical`
- `string[] Actions`
- `SqlSnippet[] Sql`
- `DocRef[] Docs`
- `double? HealthyAvgMs` — Healthy upper bound for the average wait in ms (null = not latency-driven).

## WaitEventKnowledge

*class* in `src/Apodofos.Core/Knowledge/WaitEventKnowledge.cs`

Knowledge base for the wait events most often seen at the top of AWR reports. All explanations are original wording written for this tool; they cite the Oracle Database documentation by link only (see OracleDocs) and do not reproduce its text.

- `const string UnindexedForeignKeysSql` — One row per application foreign key without an index, with the CREATE INDEX statement that adds it.
- `static readonly IReadOnlyList<WaitEventInfo> All`
- `static WaitEventInfo? Find(string eventName)`
- `static (string Plain, string Advice) WaitClass(string waitClass)` — Plain-English description of the Oracle wait classes (Database Reference: Classes of Wait Events).

## AwrReport

*class* in `src/Apodofos.Core/Model/AwrReport.cs`

Parsed AWR report: header info plus every table found in the report.

- `string SourcePath`
- `AwrReportFormat Format`
- `ReportKind Kind` — Report family (AWR by default); set by the provider that parsed the report.
- `AwrReportInfo Info`
- `List<AwrTable> Tables`
- `string SanitizedHtml` — Report HTML with scripts/external links removed and table ids injected (for display).
- `List<string> ParseWarnings`
- `Parsing.NumberConvention NumberConvention` — Number convention detected from the report's own cells (see Parsing.NumberConventions).
- `bool NumberConventionAmbiguous` — True when the report mixes both conventions without a clear majority: numbers cannot be trusted.
- `string NumberFormatNote` — Plain statement of the detected format, e.g. "Numbers read as 1.234,56 (comma decimal, dot thousands)."
- `(int European, int Invariant) NumberVotes`
- `bool Truncated` — True when the report is cut off (the "End of Report" marker is missing).
- `string TruncationReason`
- `List<string> IntegrityWarnings` — Notes about a damaged or partial report (truncation); consistency checks are added during analysis.
- `AwrTable? Table(params string[] exactTitles)`
- `AwrTable? TableStartingWith(params string[] prefixes)`
- `AwrTable? TableWithColumns(params string[] columns)` — First table whose headers contain all the given columns.
- `Dictionary<string, double> EfficiencyPercentages()` — Instance Efficiency is a 4-column key/value grid; this flattens it.
- `AwrTable? ParameterTable()` — The parameters of the instance. Reports of a container database (19c) print them as "Parameters modified by this container" and the settings of the pluggable databases in a table of their own.
- `static bool IsPdbParameter(string? container)` — True when a row of ParameterTable holds the setting of a pluggable database, not of the instance.
- `Dictionary<string, string> InitParameters()` — init.ora parameter name -> begin value (lower-case names).
- `Dictionary<string, string> SqlTexts()` — SQL Id -> SQL text, from "Complete List of SQL Text"; text reports have no such list, there the text printed with the statement is used.

## AwrReportFormat

*enum* in `src/Apodofos.Core/Model/AwrReport.cs`

Whether the report file is HTML or plain text.

- `Html`
- `Text`

## AwrReportInfo

*class* in `src/Apodofos.Core/Model/AwrReport.cs`

Header facts of the report (database, host and snapshot window).

- `string DbName`
- `string DbId`
- `string InstanceName`
- `int InstanceNumber`
- `string StartupTime`
- `string Release`
- `bool IsRac`
- `bool? IsCdb`
- `string HostName`
- `string Platform`
- `int? Cpus`
- `int? Cores`
- `int? Sockets`
- `double? MemoryGb`
- `string BeginSnapId`
- `string EndSnapId`
- `string BeginSnapTime`
- `string EndSnapTime`
- `double? BeginSessions`
- `double? EndSessions`
- `double? ElapsedMinutes` — Snapshot interval in minutes.
- `double? DbTimeMinutes` — Total DB Time in minutes.
- `double? AshSampleCount` — "Sample Count" of an ASH report.
- `double? AshAasPerCpu` — "Avg. Active Session per CPU" of an ASH report.
- `string AshDataSource` — "Data Source" of an ASH report (V$ACTIVE_SESSION_HISTORY or DBA_HIST_ACTIVE_SESS_HISTORY).
- `string AshReportTarget` — "Report Target" of an ASH report (None specified, or the SQL_ID / session / module filter).
- `bool AshFromHistory` — True when the ASH sample window came from DBA_HIST (one sample per 10 seconds) rather than V$ASH (one per second).
- `double? AverageActiveSessions` — Average Active Sessions = DB Time / Elapsed Time (Oracle's key load metric).
- `int? MajorVersion` — Major version, e.g. 19 for "19.0.0.0.0", 12 for "12.1.0.2.0".

## ReportKind

*enum* in `src/Apodofos.Core/Model/AwrReport.cs`

Which Oracle report family a parsed report belongs to; rules declare the kinds they apply to.

- `Awr`
- `Ash`
- `Statspack`

## AwrRow

*record struct* in `src/Apodofos.Core/Model/AwrTable.cs`

A row bound to its table so values can be fetched by column name.

- `(AwrTable Table, string[] Cells)` — constructor
- `string Label`
- `string Str(params string[] columns)`
- `double? Num(params string[] columns)`
- `double? NumAt(int index)` — Numeric value of a cell, null when blank, not numeric or flagged impossible by the sanity scan.
- `double? NumRaw(int index)` — The raw parsed value even when the sanity scan flagged it (used only to explain the problem).
- `string StrAt(int index)`

## AwrTable

*class* in `src/Apodofos.Core/Model/AwrTable.cs`

One table extracted from an AWR report, kept in a generic (header + rows) shape so that every metric in the report can be charted and the rules can address columns by name, independent of small layout differences between Oracle releases.

- `required string Id`
- `required int Index`
- `required string Title` — Nearest heading / caption text before the table (e.g. "Load Profile").
- `string? Section` — Top-level report section (h2), e.g. "Wait Events Statistics".
- `string? Summary` — The HTML "summary" attribute Oracle writes on most AWR tables.
- `List<string> Headers`
- `List<string[]> Rows`
- `Dictionary<string[], HashSet<int>> InvalidCells` — Cells whose value is impossible for their column (a share above 100%, see SanityScan), keyed by row array. AwrRow.Num returns null for them so no rule can build a finding on an impossible number.
- `int ColumnCount`
- `bool TitleIs(string title)`
- `bool TitleStartsWith(string prefix)`
- `bool TitleContains(string fragment)`
- `bool HasColumn(params string[] candidates)`
- `int Col(params string[] candidates)` — Finds a column by header. Exact (normalized) matches win over "contains" matches, and candidates are tried in order, which lets callers list the 19c header first and older variants afterwards.
- `IEnumerable<AwrRow> DataRows`
- `AwrRow? RowByLabel(params string[] labels)` — Finds the first row whose first cell (label) matches.
- `static string Normalize(string? s)` — Lower-case, alphanumerics and % only, so "Buffer Hit %:" == "buffer hit %".
- `override string ToString()`

## AshInfoExtractor

*class* in `src/Apodofos.Core/Parsing/AshInfoExtractor.cs`

Fills AwrReportInfo from the header tables of an ASH report (same shape in HTML and text): database, CPU/memory configuration and the sample window (begin/end, elapsed, sample count, average active sessions). Also gives the three header tables stable names. Never throws on missing pieces.

- `static bool LooksLikeAsh(AwrReport report)` — True when the tables look like the header of an ASH report.
- `static void Populate(AwrReport report)`
- `static double? ParseMinutes(string? text)` — "15.0 (mins)", "42 secs", "1.5 hours" to minutes.

## AshReportLoader

*class* in `src/Apodofos.Core/Parsing/AshReportLoader.cs`

Loads an ASH report (HTML or text) into the generic table model. Never touches the network.

- `static AwrReport LoadContent(string content, string sourceName = "")`

## AshTextParser

*class* in `src/Apodofos.Core/Parsing/AshTextParser.cs`

Parser for ASH plain-text reports (ashrpt.sql / DBMS_WORKLOAD_REPOSITORY.ASH_REPORT_TEXT). The text layout is one block per section: a title line ("Top User Events DB/Inst: DB/inst (...)"), optional notes, column headings, a "---- ----" ruler and the rows, closed by an indented dash line. Some sections use two stacked rulers (a second heading line belongs to a second row line); each pair of lines becomes one row. Rows that continue a previous entry (blank leading key cells) inherit those keys, which makes the result look like the HTML report's tables. The parser never throws; unrecognised shapes are skipped with a warning.

- `static AwrReport Parse(string text, string sourcePath = "")`

## Col

*record struct* in `src/Apodofos.Core/Parsing/AshTextParser.cs`

A column of a fixed-width text table.

- `(int Start, int End)` — constructor

## Tok

*record struct* in `src/Apodofos.Core/Parsing/AshTextParser.cs`

A piece of a text line with its position.

- `(int Start, string Text)` — constructor

## AwrHtmlParser

*class* in `src/Apodofos.Core/Parsing/AwrHtmlParser.cs`

Parses AWR reports produced by awrrpt.sql / awrrpti.sql / DBMS_WORKLOAD_REPOSITORY.AWR_REPORT_HTML. Each <table> becomes an AwrTable titled with the nearest preceding heading or caption text. In the same pass the document is sanitised for safe offline display.

- `static AwrReport Parse(string html, string sourcePath = "")`
- `static string Clean(string? raw)`

## AwrInfoExtractor

*class* in `src/Apodofos.Core/Parsing/AwrInfoExtractor.cs`

Fills AwrReportInfo from the header tables (same shape in HTML and text reports).

- `static void TidySessionIds(AwrReport report)` — "132,61228( 1)" and "616, 596" become "132,61228(1)" and "616,596": one spelling in every section and format.
- `static void Populate(AwrReport report)`

## AwrFormatException

*class* in `src/Apodofos.Core/Parsing/AwrReportLoader.cs` — extends or implements ReportFormatException

The file is not a readable AWR report.

## AwrReportLoader

*class* in `src/Apodofos.Core/Parsing/AwrReportLoader.cs`

Detects the report format and dispatches to the right parser. Never touches the network.

- `static AwrReport LoadFile(string path)`
- `static AwrReport LoadContent(string content, string sourceName = "")`

## AwrTextParser

*class* in `src/Apodofos.Core/Parsing/AwrTextParser.cs`

Parser for AWR plain-text reports (awrrpt.sql with report_type = 'text'). Fixed-width tables are located through their "----- ------" ruler lines, which define the column boundaries (only dash groups are columns; the area left of the first group is an implicit label column). Column headings are the 1-3 lines above the ruler (or the "~~~~" line itself) and each heading word belongs to the column whose territory contains its first character. Key/value grids such as "Instance Efficiency Percentages" are read via "Label: value" pairs. Titles lose their "DB/Inst: ... Snaps: a-b" suffix, "->" note lines are skipped, the extra "Module:" / SQL text lines of the "SQL ordered by" sections are attached to their row, and the two stacked rulers of Tablespace / File IO Stats are merged into one row per object. The parser never throws; unknown shapes become best-effort tables. A minimal HTML rendering is produced so the report can still be shown side by side.

- `static AwrReport Parse(string text, string sourcePath = "")`
- `static string FullStatistic(string name)` — The full name of a statistic that the page cut off, when one name fits.
- `static void CompleteEventNames(AwrReport report)` — The page cuts names off ("enq: TX - row lock content", "Concurre"): the full names let the sections be compared.
- `static List<string> BuildHeaders(List<List<Token>> headingLines, List<Column> cols)`
- `static List<Token> Tokens(string line)`
- `static bool IsDashRuler(string line)`
- `static bool IsTildeLine(string line)`
- `static bool IsTildeLead(string line)` — "~~~~~~~~ Per Second Per Transaction": a tilde underline that also carries column headings.
- `static List<Column> Columns(string ruler)` — Only dash groups are columns; tildes in front of them merely underline the title.
- `static bool FitsGrid(string line, List<Column> cols)` — A data line fits when the gap characters between ruler groups are blank (or the line is shorter).
- `static List<string> SliceRow(string line, List<Column> cols)` — Cuts a data line along the column boundaries. Text after the last ruler group is part of the last cell, except "Label: value" pairs separated by two or more spaces (Cache Sizes: "Std Block Size: 8K"), which become extra cells.

## Column

*record struct* in `src/Apodofos.Core/Parsing/AwrTextParser.cs`

A column of a fixed-width text table.

- `(int Start, int End)` — constructor

## Draft

*class* in `src/Apodofos.Core/Parsing/AwrTextParser.cs`

A table while its text lines are still being read.

- `int FirstLine`
- `string Title`
- `List<string> Headers`
- `List<string[]> Rows`

## State

*class* in `src/Apodofos.Core/Parsing/AwrTextParser.cs`

Parser position: which section and table the current line belongs to.

- `readonly string[] Lines`
- `readonly bool[] Consumed`
- `readonly bool[] Boundary`
- `readonly bool[] RulerOk`
- `readonly bool[] Used`
- `readonly Dictionary<int, int> StackedB`
- `int N`

## Token

*record struct* in `src/Apodofos.Core/Parsing/AwrTextParser.cs`

A piece of a text line with its position.

- `(int Start, string Text)` — constructor

## NumberConvention

*enum* in `src/Apodofos.Core/Parsing/NumberConvention.cs`

The decimal separator of a report. Invariant = '.' (US/UK, Swiss, Indian, ...); European = ',' (DE/FR/ES/IT/NL/BR/RU/PL ...). Every other separator ('.', ',', space, NBSP, narrow NBSP, apostrophe) is a thousands separator, including Indian 2-2-3 grouping.

- `Invariant`
- `European`

## NumberConventionDetection

*record* in `src/Apodofos.Core/Parsing/NumberConvention.cs`

Result of looking at the numeric cells of one report.

- `(NumberConvention Convention, bool Ambiguous, int EuropeanVotes, int InvariantVotes, string GroupStyle, string Note, bool NlsUsed)` — constructor

## NumberConventions

*class* in `src/Apodofos.Core/Parsing/NumberConvention.cs`

Decides the number convention once per REPORT, by voting across every numeric cell: patterns only one convention can produce ("1.942,31", "12,5", "0,25" vs "1,234,567.8", "12,34,567.8", "1’234.5") vote strongly, values with 1-2 decimals (the shape of percentages, ratios and per-second rates) vote weakly, and an NLS_NUMERIC_CHARACTERS value printed by the report adds a vote. Cells such as "1,234" carry no vote of their own: they are read by the report's convention. Conflicting evidence, or only ambiguous cells, is flagged Ambiguous (data quality Poor, no severity escalation).

- `static NumberConventionDetection Detect(string? content)`
- `static Parsed Begin(string? content)` — Opens the convention scope for one parse call: detects the convention from the raw content unless an outer parser already decided (the Statspack parser re-uses the AWR text parser on slices of the same report).
- `static bool IsMixed(NumberConventionDetection d)` — Real evidence for BOTH decimal characters in one report (a few stray tokens do not count).

## Parsed

*class* in `src/Apodofos.Core/Parsing/NumberConvention.cs` — extends or implements IDisposable

Result of reading one number under a given convention.

- `void Apply(AwrReport report, string? content)` — Records the decision (and the raw-content integrity facts) on the report.
- `void Dispose()`

## NumberParser

*class* in `src/Apodofos.Core/Parsing/NumberParser.cs`

Parses the number formats that appear in AWR reports, in any of the supported conventions (see NumberConvention): "1,942.31", "1.942,31", "1 942,31" (space / NBSP / narrow NBSP), "1’942.31" (Swiss), "12,34,567.8" (Indian), ".7", "90.1K", "13.4M", "-1.2", "2.01ms", "512.34us", "59.42 (mins)", "104,704M", "12,5 %". The decimal separator is decided once per report (NumberConventions) and held in an ambient scope, so a cell such as "1,234" is read as 1234 or as 1.234 by the report's convention, never by a guess on the single cell. A cell whose grouping is not valid for the convention ("1,2,3", "12 3456") is not a number: null, never a wrong value. Values with a time-unit suffix (ns/us/ms/s) are normalised to milliseconds. Magnitude suffixes K/M/G/T/P are multiples of 1000.

- `static NumberConvention Current` — The convention in force for the report being parsed / analyzed (dot decimal when none was set).
- `static bool HasScope` — True when a convention scope is already open (nested parsers reuse the outer decision).
- `static IDisposable Use(NumberConvention convention, bool mixedDecimals = false)` — Makes convention the convention used by Parse(string?) until disposed.
- `static double? Parse(string? text)`
- `static double? Parse(string? text, NumberConvention convention)`
- `static string Format(double v, string format = "0.##")` — Formats a number the way the report being parsed prints it, so that values the parsers derive and store in cells ("0.##") are read back correctly under the same convention.
- `static double ParseOrZero(string? text)` — Parses a value and returns 0 when it is blank or non-numeric.
- `static double? ParseMinutes(string? text)` — Parses a duration to minutes, honouring a unit word in any supported language: "(mins)", "(Min.)", "(Std.)", "(heures)", "(horas)", "(sec)". A bare number is minutes (the unit of the AWR Elapsed and DB Time rows).
- `static double? FirstNumberIn(string? text)` — Extracts the first number inside free text, e.g. "Host CPU (CPUs: 1 Cores: ...".

## Scope

*class* in `src/Apodofos.Core/Parsing/NumberParser.cs` — extends or implements IDisposable

Sets the number convention for the current analysis and restores the previous one when disposed.

- `void Dispose()`

## ReportIntegrity

*class* in `src/Apodofos.Core/Parsing/ReportIntegrity.cs`

Detects reports that were cut off or garbled (missing "End of Report" marker) and checks the header facts for internal consistency (window length vs begin/end time, release number, snapshot order, plausible dates). Findings of these checks become warnings and lower the data quality; they never throw.

- `static void InspectRaw(AwrReport report, string? content)` — Called by the parsers with the raw report text: flags a missing end-of-report marker.
- `static bool TryParseTime(string? text, out DateTime value)` — Parses a report timestamp, including month names in other languages ("14-janv.-26", "14-Mär-26", "14-ene-26", "14-gen-26", "14-set-26"), 12-hour clocks with AM/PM (also "a. m."/"p. m.") and dd.MM.yyyy.
- `static List<string> Consistency(AwrReport report)` — Header consistency checks; every returned string is a human-readable warning.

## ReportTextDecoder

*class* in `src/Apodofos.Core/Parsing/ReportTextDecoder.cs`

Turns the bytes of a report file into text without damaging accented characters. Oracle writes reports in the database server's character set, so a French, German or Spanish AWR is often Windows-1252 / ISO-8859-1 with no declared charset, and reading it as UTF-8 prints "Ex�cution". Order: byte-order mark, then strict UTF-8 (valid UTF-8 is almost never anything else), then a charset declared in the first bytes (<meta charset> or an XML encoding), then Windows-1252.

- `static string Decode(byte[] bytes)`
- `static string ReadFile(string path)` — Reads a file (shared read/write, so a report still open in another program can be read) and decodes it.

## Entry

*class* in `src/Apodofos.Core/Parsing/StackedSectionReader.cs`

An entry while its lines are still being read.

- `string[] Cells`

## Level

*record* in `src/Apodofos.Core/Parsing/StackedSectionReader.cs`

One heading/ruler pair of the section.

- `(List<AwrTextParser.Column> Columns, List<string> Headers)` — constructor

## Result

*record* in `src/Apodofos.Core/Parsing/StackedSectionReader.cs`

The rows and headings read from a section.

- `(List<string> Headers, List<string[]> Rows)` — constructor

## StackedSectionReader

*class* in `src/Apodofos.Core/Parsing/StackedSectionReader.cs`

Reads the activity sections that Oracle prints over several lines per entry in plain-text reports (Top SQL with Top Events, Top Sessions, Top DB Objects, Top PL/SQL Procedures ...). Such a section carries two to four stacked heading/ruler pairs ("levels"); every entry then prints one line per level, followed by the SQL text and, in a multitenant database, the container name. Values equal to those of the entry above are left blank, so a blank leading cell means "same as above". Each entry becomes one row, as in the HTML report.

- `static readonly HashSet<string> Titles` — The sections printed this way, in AWR and ASH text reports.
- `static bool IsClosing(string line)` — True for the indented dash line that closes a section.
- `static Result? Read(string[] lines, int from, int to)` — Reads the section whose lines run from from (after its title) to to (exclusive).
- `static string JoinWrapped(string text, int previousLength, string line)` — Joins the lines of a wrapped SQL statement. Oracle cuts the statement every 80 characters, in the middle of a word if need be: a line that fills the page width continues without a space, a shorter one ended in a space or a line break.

## StatspackNormalizer

*class* in `src/Apodofos.Core/Parsing/StatspackNormalizer.cs`

Maps Statspack titles, column headers and values onto the names the shared AWR rules and charts look up, adds what Statspack does not print (wait classes, % of DB time, %CPU of a statement, a SQL text list) and separates idle events.

- `static string CanonicalTitle(string raw)`
- `static bool IsIdleEvent(string name)`
- `static string WaitClassOf(string name)` — Oracle wait class of an event (Statspack before 11g does not print it).
- `static void Normalize(AwrReport report, string[] lines)`

## Section

*record* in `src/Apodofos.Core/Parsing/StatspackTextParser.cs`

One titled block of a Statspack text report.

- `(int Start, int End, string Raw)` — constructor

## StatspackTextParser

*class* in `src/Apodofos.Core/Parsing/StatspackTextParser.cs`

Parser for Statspack plain-text reports (spreport.sql / sprepins.sql, Oracle 9i to 19c layouts). The report is cut into sections (a title line carrying "DB/Inst:" or "for DB:", or a title underlined with "~~~~", ended by the dashed closing line or the next title). Most sections are read with the AWR text parser, one section at a time, so that a table can never run into the next one. Sections whose layout differs (Top 5 events, Host CPU, the SQL sections that list hash values and wrapped SQL text, the wait histogram) have their own readers. Titles and column headers are then normalised to the names the shared AWR rules and charts look up (see StatspackNormalizer). The parser never throws; unknown or damaged sections become warnings.

- `static AwrReport Parse(string text, string sourcePath = "")`

## ProductInfo

*record* in `src/Apodofos.Core/ProductInfo.cs`

Who this build is (shared by the analysis metadata, the report, the CLI and every shell). "Apodofos" is the brand (suite); a product is "Apodofos <Tool>" with its own folders, executables and installer identity, so several products and both editions can live side by side and never touch each other's data. The values come from Edition.props at build time (assembly metadata); the defaults below are the Community Report Analyzer. The word "Apodofos" is a pending trade mark: never respell, abbreviate or fuse it in user-visible text.

- `(string Name, string Edition, string Slug, string CliName, bool MigrateLegacyData)` — constructor
- `const string Brand` — The brand word, exactly as filed.
- `static ProductInfo Current`
- `static ProductInfo FromAssembly(Assembly assembly)`
- `string DataDirectory(string localAppData)` — %LOCALAPPDATA%\Apodofos\<slug>: settings, recent files and the WebView2 profile of this product only.
- `string DefaultDataDirectory`
- `string VersionLine(string version)` — The product name and version as one line, e.g. "Apodofos Report Analyzer 1.1.0 (Community Edition)".

## IReportProvider

*interface* in `src/Apodofos.Core/Providers/IReportProvider.cs`

A report family Apodofos can read and analyze (for example Oracle AWR, and in future ASH, Statspack, SQL Server or PostgreSQL reports). The Community edition ships the Oracle AWR provider; further providers plug in through ReportProviderRegistry.Register without any change to the hosts (desktop, CLI).

- `string Id` — Stable identifier, e.g. "oracle-awr".
- `string DisplayName` — Name shown to users, e.g. "Oracle AWR report".
- `string Engine` — The database engine the reports come from, e.g. "Oracle Database".
- `IReadOnlyList<string> FileExtensions` — File extensions the open dialog should offer (lower case, with dot).
- `bool CanHandle(string content, string? fileName)` — Cheap content sniff: true if this provider can parse the content.
- `ProviderResult Analyze(string content, string sourceName)` — Parses and analyzes. Throws ReportFormatException for unreadable reports.

## ProviderResult

*record* in `src/Apodofos.Core/Providers/IReportProvider.cs`

The outcome of analyzing one report: the analysis plus the sanitised original report to show beside it.

- `(AnalysisResult Analysis, string ReportHtml)` — constructor

## ReportFormatException

*class* in `src/Apodofos.Core/Providers/IReportProvider.cs` — extends or implements Exception

Thrown when a file is not a report any registered provider understands (or is malformed).

## OracleAshProvider

*class* in `src/Apodofos.Core/Providers/OracleAshProvider.cs` — extends or implements IReportProvider

Oracle Active Session History reports (ashrpt.sql, ASH_REPORT_HTML / ASH_REPORT_TEXT; 19c layout, 11g/12c tolerated).

- `string Id`
- `string DisplayName`
- `string Engine`
- `IReadOnlyList<string> FileExtensions`
- `bool CanHandle(string content, string? fileName)`
- `ProviderResult Analyze(string content, string sourceName)`

## OracleAwrProvider

*class* in `src/Apodofos.Core/Providers/OracleAwrProvider.cs` — extends or implements IReportProvider

Oracle Database AWR reports (HTML or text, 19c and above; earlier layouts tolerated).

- `string Id`
- `string DisplayName`
- `string Engine`
- `IReadOnlyList<string> FileExtensions`
- `bool CanHandle(string content, string? fileName)`
- `ProviderResult Analyze(string content, string sourceName)`

## OracleStatspackProvider

*class* in `src/Apodofos.Core/Providers/OracleStatspackProvider.cs` — extends or implements IReportProvider

Oracle Statspack reports (spreport.sql / sprepsql.sql plain-text output, 9i to 19c layouts).

- `string Id`
- `string DisplayName`
- `string Engine`
- `IReadOnlyList<string> FileExtensions`
- `bool CanHandle(string content, string? fileName)`
- `ProviderResult Analyze(string content, string sourceName)`

## ReportLoadOutcome

*record* in `src/Apodofos.Core/Providers/ReportLoader.cs`

Outcome of opening one file. Message is empty for ReportLoadStatus.Ok.

- `(ReportLoadStatus Status, string Message, ProviderResult? Result, string? ProviderId)` — constructor

## ReportLoadStatus

*enum* in `src/Apodofos.Core/Providers/ReportLoader.cs`

Why loading a file succeeded or failed.

- `Ok`
- `Partial`
- `Unsupported`
- `Unreadable`

## ReportLoader

*class* in `src/Apodofos.Core/Providers/ReportLoader.cs`

One path for opening a report from the button, drag and drop or the command line: the same checks and the same plain-English messages everywhere. Never throws for bad files; it returns a status instead.

- `const long MaxFileBytes`
- `const string UnsupportedMessage`
- `const string UnreadableMessage`
- `static string PartialMessage(string reportType)`
- `static bool IsPartial(AnalysisResult a)` — True when the parser had to skip or could not read parts of the report.
- `static ReportLoadOutcome Load(string path, string? forcedProviderId = null)`
- `static string IdForType(string reportType)` — Maps the report family shown in the UI back to the provider id used to force it.

## ReportProviderRegistry

*class* in `src/Apodofos.Core/Providers/ReportProviderRegistry.cs`

Holds the available report providers and picks the one that can read a given file.

- `static IReadOnlyList<IReportProvider> All`
- `static void Register(IReportProvider provider)` — Adds a provider (used by extension assemblies). Replaces a provider with the same id.
- `static IReadOnlyList<string> FileExtensions` — Every file extension any provider accepts, for the open-file dialog.
- `static IReportProvider? Resolve(string content, string? fileName)`
- `static IReportProvider? ById(string? id)` — Finds a provider by its stable id (for example "oracle-ash"), or null.
- `static ProviderResult AnalyzeContent(string content, string sourceName, string? forcedProviderId = null)` — Analyzes content. With forcedProviderId the content sniff is skipped and that provider is used (the "Treat this file as" override); an unknown id throws ArgumentException.
- `static ProviderResult AnalyzeFile(string path, string? forcedProviderId = null)` — Reads a file (any common report encoding) and analyzes it with the matching, or the forced, provider.
