# security v6: db-stage1 run 2, judged de6eaa159: PASS

- **Production is unchanged** since v5. `git diff 42b6bb0f9..HEAD` outside `.bot` and `PLang.Tests` is
  `Tools/Bench/record.md` alone, and v5 judged a commit after 42b6bb0f9.
- **The tests** make no security property weaker. Endless statements got an end, so a broken stop is red and not hung.
- **New, and closes part of a v5 note:** `SqlGateTests` pins that a `-wal`, `-shm` or `-journal` linked out of the app
  stops the open. A link to another file inside the app still rests on SQLite's own refusal (seen in v5), with no test.
- **Run here:** SqlGate 3/3, SqlConnection 23/23, SqlStatement 53/53, SqlRows 21/21, TableType 38/38, SqlAllowList 64
  of 88. The 24 reds are four stub methods (`Assert.Fail`), all in the baseline list.
- **Not done:** no mutations of my own (the coder's and codeanalyzer's are theirs), no new probes since the code is the
  same, and semgrep isn't installed, so no static scan.

The three low findings from v5 stand, all latent until an action exists (run 3): a half-read select shows the next
select on its connection old data; rows owed are read with no limit; `temp` is reachable (run 1).
