# db-stage1: codeanalyzer summary

**Version:** v30 (run 8). **Status: PASS → tester** (the architect runs the line; the brief also has security). Code
`329460e34`, HEAD `f8c329c57`. Report: `v30/report.md`.

## What this is

Run 8 of the database plan: row ids that two programs don't share, memory decides how many databases are open, and
`delete data source` (`db.remove`), which asks the person first. v29 failed it on two findings; v30 reviews the fix.

## What was done

Both v29 findings and the small ones are fixed. Probe: every option that holds members is a setting, and a dict written
to it goes through the base `Set`. Bench `db` part twice: bytes unmoved.

Left for the coder, to take with the next reviewer's findings:
1. `Sqlite.cs:289`: `IsKept: true` is dead.
2. `type/item/setting/this.cs`: `IsComposite` and `IsSetting` answer the same question; the first can go.
3. `Sqlite.cs:338`: counting goes through every open database at each open (0.5 ms at 10,000, Debug build).

For the architect: the open databases are a missing `sqlite/list` type.

## Code example

```csharp
// the v29 fix in the base: a member that is a setting takes its dict itself, and may refuse one
if (raw is global::app.type.item.dict.@this && IsSetting(key))
{
    var written = await ((@this)(option.GetValue(this) ?? Construct(option.PropertyType, context))).Set(raw, context);
    return written.Success ? context.Ok(this) : written;
}
```
