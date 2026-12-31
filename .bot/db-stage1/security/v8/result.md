# Security v8: run 4 of stage 1, judged 785142983

**Verdict: PASS.** No critical or high. semgrep isn't installed, so the static rules didn't run.

## Since v7

No production code, teaching, `.goal` or `.pr` changed (`git diff 5fdba9d95..HEAD -- . ':!.bot'`). Two C# test files
gained four tests. The builder's v8 report says it had nothing to build, which matches the diff. v7's reading of the six
security points stands.

Two of the new tests guard what I care about: `AConnectionThatGoesBack_UndoesItsOpenTransaction` (brief 24) and
`ABuild_RunsNoSetup` (brief 14). Both pass. Codeanalyzer v13 reports each red under its break; I did not repeat that.

Links at the database's place are covered by tests that pass: the file and `-wal`, `-shm`, `-journal`
(`SqlConnectionTests`, `SqlGateTests`) and the `.data/.db` folder (`DatabaseRunTests.AFolderThatIsALink_IsRefused`).

## Tests run here (planghost)

| Class | Total | Red |
|---|---|---|
| `SetupRunTests` | 46 | 5 |
| `SqlRowsTests` | 24 | 0 |
| `SqlGateTests` | 3 | 0 |
| `SqlConnectionTests` | 26 | 0 |
| `DatabaseRunTests` | 26 | 3 |
| `SelectReadingTests` | 21 | 2 |

The ten reds are the same counts as v7, and their names are for what the brief leaves to later runs or stage 3. The full
gate and `plang --test` weren't rerun (coder v14 has them on 44afba8dc).

## Open, unchanged, all low

2 (temp pragmas, run 5), 5 (rows read ahead have no byte limit, medium at run 7), 6 (`insert or replace` under
`[Implied]` SQL). Details in `../../security-report.json`.
