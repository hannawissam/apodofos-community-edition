# Analysis scoreboard

Measured 2026-12-09 with the committed synthetic fixtures and synthetic mutations in `AnalysisScoreboardTests`.
The tests infer text layouts for 12c+ Statspack and ASH; the results are not real-corpus coverage.

| Report type | I/O | Commit/log sync | Row lock | Latch | Buffer busy | Hard parse | CPU-bound | Memory | Top SQL | False-positive categories in quiet control |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AWR | found | found | found | found | found | found | found | found | found | 0 |
| ASH | found | found | found | found | found | found | found | found | found | 1 |
| Statspack | found | found | found | found | found | found | found | found | found | 2 |

Residual false positives are the number of scoreboard categories that produced a non-OK finding in the quiet control after C03, measured by `AnalysisScoreboardTests`.
The synthetic planted and quiet controls use the committed HTML/text layouts; text ASH and 12c+ Statspack coverage is inferred from synthetic fixtures.
