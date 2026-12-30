# db-stage1: codeanalyzer summary

**Version:** v10 (run 4). **Verdict: FAIL.** Judged `7136c74bf`. Next: coder. Full findings: `v10/report.md`.

## What this is

Run 4 of stage 1: a program gets a database of its own (`Setup`, `db.create`, `db.insert`, `db.select`).

## What was done

Read Setup, the SQLite provider and `call/this.cs`; ran the bench's `db birth request` (rows in `record.md`); probed with
a throwaway C# test (removed). No source changed.

## For the coder

1. `Setup/Setup.goal`: `goal.IsSetup` ignores case, `setup.Find` doesn't, so it never runs.
2. `insert or ignore` that adds nothing answers an id (`module/db/code/sqlite/this.cs:92`).
3. Names: `isBuilt`, `asker`/`there`/`given`/`said`/`held`, `Begin`/`End` overloads in `handle`, `ToString()` for a value's text.

```plang
Setup
- create table users, columns: name(text)     / in Setup/Setup.goal: nothing happens, nothing is said
```

## Left

For the architect: root request +54 KB and birth +48 KB since run 3, outside the band, no decision; a second list in a
select isn't checked. The select's cost by parts is in the report (Debug build, proportions only).
