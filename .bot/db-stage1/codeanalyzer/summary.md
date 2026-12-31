# db-stage1: codeanalyzer summary

**Version:** v37 (run 12 and its end). **Status: PASS → architect.** Code `bda72a611`. Report: `v37/report.md`.

## What this is

The end of stage 1 (a SQLite database for plang programs): a data source's name counts as said only as a name of its
own, and a step that asks for a transaction stops the build, since plang has none yet.

## What was done

Read the two C# changes, the teaching and the new tests, ran the touched test classes, saw the tests go red with each fix
broken, and probed what the name check still lets through. Nothing for the coder or builder.

## Code example

```csharp
// the act says why it's refused, so the build and the run say the same
internal string Refusal(allow.@this allow) => Code is raw.SQLITE_TRANSACTION or raw.SQLITE_SAVEPOINT
    ? "There are no transactions yet: each step is saved by itself. Take the transaction out of the step."
    : $"The SQL would {this}, and {allow.Name} may not do that.{allow.Written}";
```

## For v2+ after review

For the architect, not blocking: `shop-old`, `shop.old` and `%order.data.id%` still say `shop`/`data`; one dead
`ToString` arm; `í færslu` stops only 3 of 5 (the brief's point 6).
