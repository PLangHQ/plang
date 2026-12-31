# db-stage1: codeanalyzer summary

**Version:** v41 (coder v45, builder v22). **Status: FAIL → coder.** Code `e5a29fb2b`. Report: `v41/report.md`.

## What this is

Events on the tables and columns of a program's database: a goal runs before or after an insert, update, delete or
select, handed the rows.

## What was done

v40's finding is fixed: a step on `users/%user.id%` or `%name%` builds from words. But v45 counts every variable inside
an answer's paths as the step's own, so a dropped one passes (`set %seen[%i%]% = %i%` answered `Value=true`). Open, for
the coder: that (a one-line fix, tried, is in the report), and `Written` moves onto `variable`. The builder has nothing.

## Code example

```csharp
var answered = code.Variable.Concat(code.Variable.Where(a => !step.Variable.Contains(a)).SelectMany(Written)).Distinct().ToList();
```

## For v2+ after review

v40 asked for variables inside a path to count. v44/v45 did that, one step too wide: also inside paths the step writes
itself, where nothing was missing.
