# kept-values — codeanalyzer summary

**Version:** v1

## What this is
Review of kept-values: a `file` or `url` that was read is kept and sent as its content, and a type that makes nothing
of a value says so.

## What was done
FAIL, next coder. Details in `v1/report.md`.
1. `View.Debug` takes the new `Content` write: a dump reads files, and fails on a gone one.
2. `Record.cs:64` picks out `setting` by class.
Four smaller ones. No source changed (mutations reverted, probes deleted). Bench row added.

## Code example
```csharp
// in View.debug, as snapshot has it
private protected override ValueTask<data.@this> Content(data.@this data, content.@this reference, context.@this context) => new(data);
```
