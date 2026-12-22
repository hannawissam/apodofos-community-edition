# Apodofos Report Analyzer: release notes

## 1.3.3 (2026-12-22)

Corrections to findings and recommendations. No new features. Please update.

### Corrected
- **Oracle's own statements are not blamed on the application.** Oracle runs statements for itself, for example to look for undo space. When a report shows them running very often, they now get their own entry with the usual cause, instead of advice to change the application.
- **The place to start is one that explains the waits.** When sessions wait for the same data block (`buffer busy waits`), a table or an index is named first only if the report shows that it accounts for these waits. Otherwise the finding starts with the kind of block that sessions waited for.
- **Oracle's own objects are left alone.** Tables of the Oracle dictionary, objects without a name and objects with hardly any share are no longer suggested as a place to start.

As before, the application only reads the report file that you open. It never connects to a database and makes no internet connection.

## 1.3.2 (2026-12-22)

Apodofos Report Analyzer reads the Oracle performance reports that you already have and explains them: what is wrong, why it matters, and what to fix first. It is free software for Windows and Linux.

It only reads the report file that you open. It never connects to a database and makes no internet connection.

### Reports
- **AWR** (HTML and text), **ASH** (HTML and text) and **Statspack** (text). The type is recognised from the content.
- AWR layouts from Oracle 11g to 19c and later. The rules are calibrated for 19c.
- Number formats and character sets of other countries are understood.
- A missing section never stops the analysis: you get a warning instead.

### Analysis
- **Findings in plain English:** what is wrong, why it matters and what to do, with the evidence from the report. A technical view for DBAs is one click away.
- **Fix first:** the actions in order of expected gain, with impact, effort, risk and confidence.
- **Health score**, key numbers and severity. The score is shown as "not reliable" when the data cannot support one.
- **Confidence** on every finding, and related findings grouped by cause.
- **Recommendations with SQL** that you can copy, review and run yourself. The application never runs it. Changes say what to check first and how to undo them, and statements that need an Oracle licence pack say so.

### Views
- The original report and the analysis side by side, in a light or dark theme.
- **Charts** of wait events, load, top SQL, I/O, memory, contention and ASH activity. Any table of the report can be charted.
- **Top SQL** with filter, sorting and full text, and all suggested SQL in one script.
- **Documentation catalogue** with over 500 links to the official Oracle documentation. It works offline; a page opens in your web browser only when you click it.

### Exports
- One HTML file that opens in any browser, a complete PDF or printed report, JSON, and a SQL script.

### Programs
- **Windows 10/11 (x64):** desktop application, as an installer without administrator rights or as a portable zip, plus the command line `apodofos-report`.
- **Linux (x64 and ARM64):** the command line `apodofos-report`, and `apodofos-local`, which shows the same interface in your browser on your own computer. It deletes its copies of your reports when it stops.

### Privacy
- No account, no telemetry, no update check. Your reports stay on your computer. See the [privacy notice](https://github.com/hannawissam/apodofos-community-edition/blob/main/docs/privacy.md).

### Known limits
- Text ASH reports and Statspack reports from 12c and later are read from their documented structure and from synthetic samples, not from a broad set of real reports.
- A report covers one database instance and one period. The application cannot see anything that the report does not contain.
- The files are not code-signed, so Windows SmartScreen may show a warning. Check the SHA-256 checksums before you run them.
- Review every recommendation, and test it before you use it in production.

## How this file is maintained
Every release gets a section at the top of this file before it is built. It says what changed for the user, in plain words, and it is the text of the GitHub release. Only synthetic samples are used here, never names or SQL from real reports.

Apodofos™ is a trademark of Wissam HANNA (French trade mark application no. 5322937, filed 20 November 2026, not yet registered). Apodofos is not an Oracle product and is not affiliated with, sponsored by or endorsed by Oracle. Oracle and all Oracle product names are trademarks or registered trademarks of Oracle Corporation and/or its affiliates.
