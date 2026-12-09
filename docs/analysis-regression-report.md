# C04 regression check

The missing `../baseline-before` was reconstructed from pre-C01 `origin/main` (`14e713e`) in a temporary source copy. All eight committed fixtures were run through the CLI in text, HTML, and JSON modes (24 outputs per baseline). Findings are matched by title rather than ID because list ordering changes can renumber otherwise unchanged findings. No findings were added. There were 26 changed findings: 21 updates and 5 removals; all are intended.

| Fixture | Finding | Change and disposition |
|---|---|---|
| `awr-11g-synthetic.html` | Many SQL statements are compiled from scratch (18.3 hard parses per second) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-11g-synthetic.html` | 1 frequently run statement(s) are re-parsed on every execution | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-11g-synthetic.html` | Compiled SQL is being thrown out of memory and reloaded (42,100 reloads) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-11g-synthetic.html` | Only 40.1% of cached SQL statements were run more than once | No longer reported after C03 shared-pool evidence tightening — **intended**. |
| `awr-19c-synthetic.html` | 1 statement(s) have hundreds of versions in memory | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | 2 frequently run statement(s) are re-parsed on every execution | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Applications connect and disconnect too often (12.4 logons per second) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Large tables are read in full again and again (0.1 long scans per second) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Many SQL statements are compiled from scratch (142.7 hard parses per second) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Reading single blocks from disk: 'db file sequential read' took 22.0% of database time | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Redo logs switch 9.0 times per hour (common target: every 15-30 minutes, i.e. 2-4 per hour) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | SQL 3fg7h2jk5s8ab used 6.5% of all database time (module SQL*Plus) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | SQL 7ab3k9xq2m5tn used 32.5% of all database time (module Application Server) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | SQL 9cd4m1pw8z6rv used 20.3% of all database time (module Batch Loader) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Waiting for a lock on a database object definition: 'library cache lock' took 1.1% of database time | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Waiting for another user's locked row: 'enq: TX - row lock contention' took 5.9% of database time | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | Waiting for COMMIT to be saved: 'log file sync' took 9.1% of database time | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `awr-19c-synthetic.html` | APPUSER.ORDERS receives 37.8% of all memory reads | No longer reported after C03 memory-hotspot evidence tightening — **intended**. |
| `awr-19c-synthetic.html` | Growing the SGA by 50% is estimated to reduce DB time by 16% | No longer reported after C03 SGA evidence tightening — **intended**. |
| `awr-19c-synthetic.html` | Only 68.4% of cached SQL statements were run more than once | No longer reported after C03 shared-pool evidence tightening — **intended**. |
| `statspack-10g-layout.txt` | 1 frequently run statement(s) are re-parsed on every execution | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `statspack-10g-layout.txt` | 1 statement(s) run hundreds of times per second, each returning about one row or none | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `statspack-10g-layout.txt` | Many SQL statements are compiled from scratch (95.4 hard parses per second) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `statspack-10g-layout.txt` | Statements are re-parsed almost every time they run (Execute to Parse 46.7%) | `relatedIds` recalculated with C01 root-cause grouping — **intended**. |
| `statspack-10g-layout.txt` | Only 48.3% of cached SQL statements were run more than once | No longer reported after C03 shared-pool evidence tightening — **intended**. |
| `statspack-19c-layout.txt` | APPOWNER.ORDER_HEADER receives 62.5% of all memory reads | C03 evidence now retains only the hot table (not the hot index) and updates supporting docs — **intended**. |

No finding changes were observed in the two ASH fixtures, `awr-19c-layout.txt`, or `small-awr.txt`. The debug desktop started, opened `awr-19c-synthetic.html`, and displayed its AWR metadata and analysis.

Validation: `dotnet build Apodofos.slnx` passed with 0 warnings; `dotnet test tests\Apodofos.Tests\Apodofos.Tests.csproj --no-build` passed (531 passed, 7 skipped, 538 total). Every fixture completed all three CLI output modes.
