# v27: run 7's end, fourth round (HEAD `952d81059`, against v26's `95dd830f6`)

**Verdict: PASS**
**Next bot: security, then the tester**

## What changed
One test: `SqlConnectionTests.ANameThatBecameALink_IsNotMadeWhereItLeads`, as v26 proposed. No production file differs from
`95dd830f6`, which passed, so v26's passes over it stand.

## v26's finding
Fixed. The link now leads to a name inside the app, so the gate has nothing against it and only `Make`'s look refuses.

| `SqlConnectionTests` (run here) | Total | Red |
|---|---|---|
| HEAD | 27 | 0 |
| `Look(all, asker);` taken out of `Make` (`sqlite/medium/file.cs:122`) | 27 | 1: this test, "no exception was thrown" |
| the line back | 27 | 0 |

The mutation was reverted; nothing committed but `.bot/`. The comment above the test now says what it shows.

## A note, not held against the run
`Look` looks on Linux only (`filesystem/this.cs:158`), and this test, like the other moved-link tests in the file, has no
`RunOn(OS.Linux)`. Elsewhere it would be red. Nothing runs the suite there today.

## Not run
The full suite (the coder's gate on `4d094ad1b`: 21 reds, 20 stubs and one that was red before the run; only `.bot/` changed
after it). The bench: no production change since v26's rows.
