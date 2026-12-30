# db-stage1: codeanalyzer summary

**Version:** v29 (run 8). **Status: FAIL → coder.** Code `4636c62b4`, HEAD `229bd88c0`. Report: `v29/report.md`.

## What this is

Run 8 of the database plan: row ids that two programs don't share, memory decides how many databases are open, and
`delete data source` (`db.remove`), which asks the person first.

## What was done (the review)

Passes 1 to 5 over the changed production files, probes in C# (not committed), and the bench's `db` part with a row of its
own for more users than 64, against `1e0bf3532`.

For the coder:
1. `Sqlite.cs:341` chooses in-memory databases to close (`IsIdle` doesn't ask `IsKept`); the old code didn't. Shown by a
   probe. No developer door reaches it today.
2. `db/setting/this.cs:22` special-cases `Open` by name; the root is the base `item.setting.Set`, which writes a nested
   setting's members without its own `Set`.
3. Small: two `Remove`s with two meanings in `Sqlite.cs`; `Over` sets SQLite's limit; `ToString()` on the answer in
   `actor/permission`.

For the architect: the open databases are a missing `sqlite.list` type.

Bench: a step on an open database is unmoved (bytes identical). 500 users at random: 393 → 7,069 requests a second.

## Code example

```csharp
// today (Sqlite.cs, Trim)                       // and IsIdle should say no for one that isn't kept
all = [.. _database.Select(each => each.Value)   internal bool IsIdle
    .Where(database => database.IsIdle) ...          => IsKept && _end == null && Used != 0 && _user == 0 && connection.IsFree; // under _gate
```
