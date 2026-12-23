# Start here

This guide is for a developer who takes over or extends **Apodofos Report Analyzer**. It is written to be read in order once, then used as a reference. After the guide come the class diagrams and the class reference, both generated from the source code.

Apodofos Report Analyzer reads an Oracle **AWR**, **ASH** or **Statspack** report file and explains it in plain English. It never connects to a database or to the internet. It is free software under AGPL-3.0-only, in the public repository `hannawissam/apodofos-community-edition`.

![Who uses the application and what for](01-use-case)

## What you need

- .NET 11 SDK.
- Windows 10 or 11 with the WebView2 Runtime for the desktop application. The core, command line, browser shell and tests also run on Linux.
- PowerShell 7 for the scripts.
- Optional: Node.js for the browser checks in `tools/ui-qa/`; Python, Java, the VS Code PlantUML extension and Microsoft Edge to rebuild this document.

## Build, test, run

```
dotnet build Apodofos.slnx
dotnet test
dotnet run --project src/Apodofos.Cli -- "<report>" --text --html out.html
dotnet run --project src/Apodofos.Desktop
dotnet run --project src/Apodofos.Local
./publish.ps1
```

Ready-made synthetic reports to try are in `tests/Apodofos.Tests/TestData/`.

## Where things are

| Folder | What is in it |
|---|---|
| `src/Apodofos.Core` | Parsing, providers, model, rules, knowledge, export and the user interface files |
| `src/Apodofos.Host` | Behaviour every shell shares: loading, exports, recent files, messages from the page |
| `src/Apodofos.Desktop` | Windows shell (WinForms and WebView2) |
| `src/Apodofos.Local` | Browser shell for Linux (loopback web server) |
| `src/Apodofos.Cli` | The `apodofos-report` command |
| `tests/Apodofos.Tests` | xunit tests and synthetic report fixtures |
| `tools/` | Icon generator, licence headers, documentation and packaging scripts, checks |
| `installer/` | WiX MSI installer |
| `docs/` | Contracts and design notes; `docs/developer/` is the source of this document |

# How it works

![Projects and main parts](02-components)

## From file to screen

1. A shell (desktop, browser or command line) gets a file path.
2. `ReportLoader` and `ReportProviderRegistry` read the file, detect the character set and ask each `IReportProvider` whether it recognises the content.
3. The provider's loader and parser turn the report into an `AwrReport`: header facts plus every table of the report as `AwrTable` (headers and rows of text). Report HTML is sanitised.
4. `AnalysisEngine` runs every `IRule` that applies to the report kind. Rules add `Finding` objects. Then come the cross-checks, severity guard, charts, root causes, the "Fix first" plan, the health score and documentation links. `Verdict` makes the score, grade and headline for every report type: the severities count, and so does the largest proven share of time.
5. `DashboardBuilder` puts the user interface, the result as JSON and the sanitised report into one self-contained HTML page.
6. The shell shows the page. The page sends actions (open, export, copy, print) back through `HostMessageRouter`.

![Opening a report in the desktop application](03-sequence-open-report)

## The analysis step

![What the analysis engine does, in order](04-activity-analysis)

A rule that throws does not stop the analysis: its name is added to the warnings and the other rules continue. Keep it that way.

## The data model

- `AwrReport` is the parsed file. It is deliberately generic, so a new Oracle layout rarely breaks it.
- Rules find a table by title (`ctx.Report.Table("Load Profile")`) and a value by row label and column name. Column names are normalised, and several alternatives can be given.
- Numbers are read with the report's own number convention (`NumberParser`), so comma and dot decimals both work. Never call `double.Parse` on report text.
- `AnalysisResult` and `Finding` are the output. Their JSON names are fixed by `docs/ui-contract.md`. Adding a field is safe; renaming or removing one breaks saved dashboards and the page.

## The user interface

The interface is plain HTML, CSS and JavaScript in `src/Apodofos.Core/Web/`, embedded in the core assembly. `app.js` drives the screens, `charts.js` draws SVG charts, `report.js` builds the printed and PDF report. There is no framework and no external request. Text that comes from a report is inserted with `textContent` or escaped.

## Shells

`Apodofos.Host` holds everything that must behave the same everywhere. A shell implements `IHostPlatform` (file dialogs, clipboard, printing, opening a link, running a script in the page) and forwards page messages to `HostMessageRouter`.

The browser shell serves the same page from `127.0.0.1` only, with a random token for each start. Host-to-page calls travel as server events.

![The browser shell](05-sequence-browser-shell)

# How to extend it

Every recipe ends the same way: add a test with a synthetic fixture, run `dotnet test`, update the release notes if a user can see the change, and rebuild this document (see "Keeping this document current").

## Add an analysis rule

Rules are found automatically; there is nothing to register.

1. Create a class in `src/Apodofos.Core/Analysis/Rules/` that implements `IRule`. The default report kinds are AWR and Statspack; set `Kinds` for ASH.
2. Read values from `ctx.Report` with `Table`, `RowByLabel` and `Num`, or with the helpers in `AnalysisContext` and `RuleHelpers`. Return quietly when a section is missing.
3. Base the threshold on evidence, and use `SeverityMath.ForLoad` so that a nearly idle database is not reported as urgent.
4. Add the finding with `ctx.Add`.

```
public sealed class MyRule : IRule
{
    public string Name => "My check";

    public void Evaluate(AnalysisContext ctx)
    {
        if (ctx.LoadPerSec("Logons") is not { } logons || logons < 10) return;
        ctx.Add(new Finding
        {
            Severity = SeverityMath.ForLoad(ctx, Severity.Medium),
            Category = "Configuration",
            Title = "...",
            Plain = "what is happening, for someone who is not a DBA",
            WhyItMatters = "what it costs them",
            Technical = "the numbers and the reasoning, for a DBA",
            Evidence = [new("Logons per second", AnalysisContext.N(logons, 1))],
            Recommendations = ["..."],
            Sql = [new("Title", "SELECT ... valid on Oracle 19c ...")],
        });
    }
}
```

Three steps run after the rules and keep the advice true and safe:

- `AdvisoryAnswers` reads Oracle's memory advisories of the report and answers with them, so no finding sends the reader to an advisory that is in the report and every finding gives the same answer.
- `ActionPlanBuilder.Settle` ties the plan to the findings again when a caller removes or changes findings: a step without a finding is dropped, and its text is always a recommendation of that finding.
- `ChangeSafety` completes every printed command that would change a database with what to check first and how to undo it. Values in such a command come from the report, or are named placeholders with the query that supplies them.

`TruthRuleTests` enforces this for every sample report; never weaken it.

Every finding needs `Plain`, `WhyItMatters`, `Technical`, at least one recommendation, valid Oracle 19c SQL and a documentation reference. SQL that uses a report value must go through `SqlSafe`. SQL that needs a licensed option must say so (`LicenceCaveats`).

Add two tests: one report where the problem is present and one quiet report where nothing may be reported. `AnalysisScoreboardTests` holds the planted and quiet cases.

## Add a report type

1. Implement `IReportProvider` in `src/Apodofos.Core/Providers/`. It is discovered automatically. `CanHandle` must be cheap and must not claim another provider's files.
2. Add a loader and parser in `Parsing/` that fill an `AwrReport`. Missing sections add to `ParseWarnings`; they never throw.
3. If the report kind is new, add it to `ReportKind` and check every place that switches on it (`AnalysisEngine`, `ChartBuilder`, `DocCatalog`, the wording in `app.js`).
4. Sanitise any HTML before it can reach the page.
5. Add synthetic fixtures. Never commit a real report.

## Add a chart

Add it in `ChartBuilder.Build` (or `AshChartBuilder`) with a stable `Id`. A finding links to it by putting the id in `ChartRefs`; ids that do not exist are dropped. Tables without a curated chart are still chartable in the "All metrics" explorer.

## Add a documentation link

1. Check the page and anchor, then add the entry to `Knowledge/doc-catalog.json` or `Knowledge/OracleDocs.cs`. Store titles, URLs and your own summary only, never Oracle text.
2. Run `tools/verify-doc-links.ps1` (it needs the network, so it is not part of the tests).

## Add an action to the interface

1. In `app.js`, send `host({ type: 'myAction', ... })` and keep a fallback for saved pages, where there is no host.
2. Add the case to `HostMessageRouter` and the method to `HostSession`.
3. If the platform must do something new, add it to `IHostPlatform` and implement it in **both** `MainForm` and `LocalHostPlatform`.
4. Record the message in `docs/ui-contract.md`.

## Add a command line option

Edit `src/Apodofos.Cli/Program.cs`: parse the option, add it to the help text, keep the exit codes documented and add a case to `CliTests`.

## Add a shell for another platform

Implement `IHostPlatform`, load `DashboardBuilder.Build` output, forward messages to `HostMessageRouter` and call `HostSession.OnPageReadyAsync`. `Apodofos.Local` is the smallest complete example. Do not put behaviour in the shell that another shell would also need.

## Release a new version

Follow `docs/release.md`: set `<Version>` in `Directory.Build.props`, update `RELEASE-NOTES.md`, run `release.ps1`, verify the installer, run the offline network check, publish.

# Rules that must not be broken

- No connection to a database, no network request, no telemetry, no external fonts or scripts.
- Reports are untrusted input. Sanitise, escape, and never build SQL or HTML by joining raw report text.
- Parsing is tolerant: a missing section is a warning, not an error.
- No real customer or employer report in tests, documents, screenshots or releases. Synthetic samples only.
- Target framework `net11.0` (`net11.0-windows` for the desktop).
- New source files carry the SPDX header (`tools/spdx-headers.ps1`).
- Spell the brand "Apodofos" exactly; it is a pending trade mark.
- This is a separate product from any other Apodofos product: do not copy code between them.
- Work on a branch, use Conventional Commits, merge through a pull request with green build and tests.

# Where the project stands

Read `RELEASE-NOTES.md` for the features. Version 1.3.4 is the current release at the time of writing. It reads AWR, ASH and Statspack reports and ships a Windows desktop application (installer and portable zip), a command line for Windows and Linux, and a browser shell for Linux.

Known limits and natural next steps:

- Text ASH and Statspack 12c and later layouts are inferred from synthetic fixtures. Validating them against more real layouts (without committing those files) is the most useful parsing work.
- Release files are not code-signed, so Windows SmartScreen may warn.
- The offline network check must be repeated on every release, because the WebView2 Runtime updates on its own.
- macOS has no shell or package yet.
- Linux packages are built on demand; check `docs/linux-build.md` for what has been tested.
- `docs/coverage-matrix.md` shows which report sections the rules use; unused sections are candidates for new rules.

# Keeping this document current

This document is part of the code. A change that adds, changes or removes a class, project, flow or screen updates it in the same pull request.

1. Update this guide and the diagrams in `docs/developer/diagrams/` if behaviour or structure changed. Give new classes a `/// <summary>`.
2. Run `python tools/make-documentation.py`. It regenerates `docs/developer/reference/` and builds the PDF and diagram images.
3. Commit the sources. The test `DeveloperDocumentationTests` fails when a class is missing from the reference or the reference names a class that no longer exists.
