# db-stage1: codeanalyzer summary

**Version:** v38 (events on tables). **Status: FAIL → coder.** Code `9413053d70`. Report: `v38/report.md`.

## What this is

Events on the tables and columns of a program's database: a goal runs before or after an insert, update, delete or
select, handed the rows.

## What was done

Reviewed the whole diff, probed the suspects with a throwaway C# test (removed), benched the db part with A/B against
the commit before the events. For the coder: a restored event loses its data source (major), table and column moments
that bind and never run, `on.event` refusing a goal not built yet, no test for the look-again path, one second-answer
smell in `db/event/this.cs`, +1.3 KB held per open database.

## Code example

```csharp
// db/table/this.cs: the data source isn't stored, so a restored table is every data source's
[Out, Store] public string Name { get; }
internal Source? Source { get; }
...
if (raw is dict row && ... is { } name) return new(name, null, [], context.App);
```

## For v2+ after review

Nothing yet: this is the first review of the events.
