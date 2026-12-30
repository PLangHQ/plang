# security summary: db-stage1

**Version:** v6 (run 2 of stage 1, de6eaa159). v1 and v2 read the plan; v3 and v4 run 1's code; v5 run 2's.

**What this is:** plang's database module. Run 2 gives a connection one holder, opens a database in a file, binds values,
keeps statements and reads rows when they're asked for. There is no action yet.

**What was done:** v5 read and probed the code: pass. v6 came after the tester's round: only tests changed, so the
verdict stands. `SqlGateTests` now pins that a companion file linked out of the app stops the open. The db classes are
green but for 24 stubs that need an action. Three low, latent: a half-read select gives the next select on its
connection an old view; rows owed are read with no limit; `temp` (run 1). semgrep isn't installed here.

**Next:** the tester. In run 3: how long an action keeps a connection; rollback when one goes back inside a transaction;
the setup table's refusal; `View.Send` through the real action; which paths may name a database file.

```csharp
using var connection = await database.connection.Take();   // disposed, it does nothing more
```
