# v26: run 7, the end, third round (code `95dd830f6`, against `f3b967bf1`)

**Verdict: FAIL, small: one test**
**Next bot: coder**

The production code passes. v25's findings are fixed. What is left is the new test, which passes without the line it names.

## Finding

### 1. `ANameThatBecameALink_IsNotMadeWhereItLeads` doesn't hold `Make`'s look (deletion test)
`PLang.Tests/Modules/App/Modules/db/SqlConnectionTests.cs:177-191`, for `PLang/app/module/db/code/sqlite/medium/file.cs:122`.

With `Look(all, asker);` taken out of `Make`, `SqlConnectionTests` is 27 of 27 green. The link leads outside the app, so
`IsThere` (`_place.Exists`) refuses with `PermissionDenied` before `Make` gets to the look. The comment above the test says
the gate is asked again where the database is made; that is not what refuses it.

**The line can be held** (tried, reverted): let the link lead to a name inside the app, and expect `PlaceMoved`.

```csharp
var other = opened.At("sub/other.sqlite");
System.IO.File.CreateSymbolicLink(opened.At("sub/shop.sqlite"), other);
...
await Assert.That(stopped!.Error.Key).IsEqualTo("PlaceMoved");
await Assert.That(System.IO.File.Exists(other)).IsFalse();
```

With the line: the refusal is `PlaceMoved` and nothing is made. Without it: red. `Look` sees a moved link on Linux only,
so this test is a Linux one. The comment then says what it shows: a name that became a link since it was judged.

## v25's findings

| v25 | Now |
|---|---|
| 1. A reopen allocates 33 KB more | Holds: 179.7 KB (bench below) |
| 2. That the program's database was there, kept twice | Holds: one set, `_program`; `IsAgain` and the dead clause are gone; `_witness` is `_connection` |

## Deletion test (each reverted; nothing committed)

| Taken out | Red |
|---|---|
| `Make`'s look | **none** (finding 1) |
| `Open`'s look | 4 (`AFileThatBecameALink_IsNotOpened`) |
| `_program.Remove` in `Setup` | 1 |
| `_program.Add` in `Remove` | 4 |

## Passes 1 to 4
- OBP and the shape smells on what changed: nothing new. `database.Name` is a birth fact, and `Remove(database)` takes
  out only that one, not another that has its name since (the dictionary compares the value by reference).
- Lock order: `Trim` holds `Sqlite._gate`, then takes `database._gate`; nothing takes them the other way round.
- Return early: holds. Locked core: no added member, the production diff is inside `module/db`.
- For security, no action asked: in `Open` the four places are looked at once, and the second open by name now comes after
  the first one. That happens when there is no `_connection` yet (the first open, or after a close). It is what v25 proposed.

## Bench (planghost, i5-11300H, 8 cpus, load 2.4 to 3.0), `db`, A B A B against `761d3a40c`
| | HEAD | `761d3a40c` |
|---|---|---|
| A step on one that was closed | 2.7 / 2.7 ms, 179.7 / 179.7 KB | 2.6 / 2.6 ms, 181.5 / 180.1 KB |
| Insert step, `data` | 90.7 / 88.5 us, 40.6 / 40.5 KB | 90.0 / 93.8 us, 40.8 KB |
| Select by id, step | 43.1 / 37.7 us, 15.5 KB | 38.3 / 38.6 us, 15.7 KB |
| `users/5` insert, said | 56.6 us (second run), 16.4 KB | 63.4 us, 16.6 KB |
| First write, new user | 5.0 / 4.9 ms, 422.5 KB | 5.7 / 5.1 ms, 447.5 / 461.1 KB |
| One open holds | 16.2 KB, 192.4 KB, 4 files | 16.0 KB, 177.0 KB, 3 files |

Nothing has grown but what one open holds, which is the connection that is only asked (v25 has its reason). The rows are
here and not in `record.md`.

## Not run
The full suite (the coder's gate on `95dd830f6`: 21 reds, 20 stubs and one that was red before the run),
`Tools/ObpScan`, Windows. Run here: `DatabaseMovedTests` 27, `DatabaseFileTests` 51, `SqlConnectionTests` 27, none red.
