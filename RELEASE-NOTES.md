# Apodofos Report Analyzer: release notes

## 1.3.4 (2026-12-23)

Corrections to the verdict. No new features. Please update.

- **The grade follows the measured share.** Version 1.3.3 could give an ASH report the grade A and say "nothing alarming" although one statement took almost all of the sampled activity. A finding that is proven to concern 40% or more of the time now leaves no A or B, and one from 25% leaves no A. The headline names the share. The severity of the findings is unchanged, and quiet periods stay without alarm.
- **No good grade when the main statements are missing.** A Statspack report from a busy database that does not show which statements used most of the time was called healthy. It now says that the score is not reliable, and why. Problems that the report proves keep their grade.
- **Lists by memory reads are not taken for lists by time.** When Statspack prints no statements by elapsed time or CPU, the analysis says that they are missing.
- **The summary and "Fix first" name the same start.**

## 1.3.3 (2026-12-23)

Corrections to how reports are read and explained. No new features. Please update.

### Reading the reports
- **Text reports of Oracle 19c are read completely.** AWR and ASH text reports lost rows when a section continued on the next page, when an entry was printed over several lines, or when the database had containers. The same report now gives the same result as text and as HTML.
- **Statspack shares are right.** The share of database time is computed from the waits of user sessions. Idle waits are no longer listed as problems, and figures that the report contains are no longer called missing.
- **Parameters of container databases are found.** 19c prints them under another title.
- **Incomplete reports are called incomplete.** When Oracle hit an error while it wrote the report, the analysis says so, names the error and does not give a health score.

### Findings and advice
- **The advice follows the measured cause.** A row lock is answered with the blocking transaction, not with an index. A busy block is answered with the way rows are inserted. A statement that is cheap but runs millions of times is answered with fewer runs, not with a new plan.
- **Oracle's own work is not blamed on the application.** This covers its internal statements, its automatic jobs and its own tables.
- **Queues for the processor are named.** Oracle records no wait for them, so a report can look healthy while sessions queue. The finding now says so and tells where to look first.
- **Slow waits are measured correctly.** With 19c reports, earlier versions could say that commits were slow when they were fast. Slow redo writes are blamed on the storage only when the processors were free.
- **The right object is named.** For row locks this is the table where sessions really waited. When the report does not prove it, the finding says so.
- **A quiet period gives no advice.** A large share of a few seconds, or of a handful of samples, proves nothing.
- **The headline agrees with the findings.** One serious problem is enough to keep a report out of the healthy range.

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
