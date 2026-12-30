# security summary: db-stage1

**Version:** v5 (run 2 of stage 1, 5a451bd9d). v1 and v2 read the plan; v3 and v4 run 1's code.

**What this is:** plang's database module. Run 2 gives a connection one holder, opens a database in a file, binds values,
keeps statements and reads rows when they're asked for. There is no action yet.

**What was done:** read the new code and probed it. `v5/result.md`: **pass**. Fixed since run 1: two holders, no interrupt.
Three low, latent: a half-read select gives the next select on its connection an old view; rows owed are read with no
limit; `temp` (run 1). semgrep isn't installed here, so the static scan didn't run.

**Next, run 3:** how long an action keeps a connection; rollback when one goes back inside a transaction; the setup
table's refusal; `View.Send` through the real action; which paths may name a database file.

```csharp
using var connection = await database.connection.Take();   // disposed, it does nothing more
```
