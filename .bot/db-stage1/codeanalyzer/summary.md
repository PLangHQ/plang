# db-stage1: codeanalyzer summary

**Version:** v39 (re-review of coder v43). **Status: FAIL → coder.** Code `80730ae0da`. Report: `v39/report.md`.

## What this is

Events on the tables and columns of a program's database: a goal runs before or after an insert, update, delete or
select, handed the rows.

## What was done

v38's findings are fixed (restored event keeps its data source, table and column refuse foreign moments, `IsOn`, tests).
Open, for the coder: `on.event`'s build (`module/on/event.cs:51`) refuses any path holding a `%variable%`, though it binds
and runs, and a goal whose `.pr` is in an old format. v38 missed the first. db bench: bytes level; "select one" read
45.5 us once (38 before), not confirmed because of load.

## Code example

```csharp
// every hop error is final, one key excepted by name
if (reached is { Success: false, Error: not { Key: "GoalNotBuilt" } }) return reached;
```

The wanted rule: a hop holding a variable isn't walked at build (warning), a goal not usable yet is a warning, a literal
name that isn't there is still refused.

## For v2+ after review

v38 asked for `GoalNotBuilt` to stay a warning; the coder did exactly that. The wider rule above is what was missing.
