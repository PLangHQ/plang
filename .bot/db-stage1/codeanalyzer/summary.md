# db-stage1: codeanalyzer summary

**Version:** v42 (coder v46, builder v23). **Status: PASS → security** (the brief's chain). Code `62d4ddc51`. Report: `v42/report.md`.

## What this is

Events on the tables and columns of a program's database: a goal runs before or after an insert, update, delete or
select, handed the rows.

## What was done

v41's finding is fixed: a variable inside a path the step writes no longer counts as the one the step writes on its own.
The new test goes red without the fix. The build-only diff leaves v40's bench rows standing.

Open, not blocking: `held` in `variable.Change` (older creative name), the parsers named `step` and `code` in `Cover`, a
timing-sensitive timeout test (backlog), and the two notes for architect and security at the end of the report.

## Code example

```csharp
var answered = code.Variable.Concat(code.Variable.Where(a => !step.Variable.Contains(a)).SelectMany(a => a.Inside)).Distinct().ToList();
```

## For v2+ after review

v41: `set %seen[%i%]% = %i%` answered `Value=true` was accepted. Now refused (`this.Validate.cs:57-58`).
