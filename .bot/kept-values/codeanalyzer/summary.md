# kept-values — codeanalyzer summary

**Version:** v2

## What this is
Review of kept-values: a `file` or `url` that was read is kept and sent as its content, and a type that makes nothing
of a value says so.

## What was done
v1 FAIL (a dump read files; `Record` picked `setting` by class). v2 PASS, next tester: both fixed, the fixes go red
without them, tests green, bench flat. Left for the coder: one stale comment at `type/item/setting/this.cs:78-80`.
Details in `v2/report.md`. No source changed; one bench row added.

## Code example
```csharp
// the fix for v1's first finding
private protected override ValueTask<data.@this> Content(data.@this data, content.@this reference, context.@this context) => new(data);
```
