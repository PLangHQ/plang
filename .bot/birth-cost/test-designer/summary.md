# birth-cost — test-designer, v1

## What this is
Tests for `.bot/birth-cost/architect/plan/start.md` (1 to 11 under "Tests"): nothing made before it's asked for, and a
built file asked about once. C# only.

## What was done
- `PLang.Tests/Runtime/App/Context/BirthTests.cs`: rows 1 to 6 (bytes), and the behaviour of rows 2 and 4.
- `PLang.Tests/Runtime/App/Settings/OwnRowSignatureTests.cs`: a refused row is thrown by `Setting.Get<T>` (row 3).
- `PLang.Tests/Runtime/App/Goals/LoaderAsksTests.cs` (new): rows 7 to 11. The app is made from an origin of the
  test's own that hands it a counting filesystem; counts are of one path only.

9 red, the rest green (48 run in the three classes). Seen with and without `DOTNET_TieredPGO=0`, same numbers. Debug build.

| # | Today | Bound | Red because |
|---|---|---|---|
| 1 | 88 | < 40 | a closure per ask of `Owns` |
| 2 | 2,160 | < 1,100 | values dict, trace, stack made at birth |
| 3 | 584 | < 530 | a `Data` (104) per read |
| 4 | 696 | < 660 | the set of names made at every push |
| 5 | 592 (the object is 184) | < 250 | moments, child steps, defaults made at birth |
| 6 | 560 | < 300 | the empty kind (336) made to be asked |
| 7 | 4 stats, 1 read | 1–2 stats, 1 read | four stats of the `.pr` |
| 8 | unchanged 1 stat (green); changed 6 stats, 1 read | 1–2 stats, 1 read | the changed one |
| 9 | green | | pins: changed during the read is read again |
| 10 | green | | pins: no `.pr`, nothing bound before load runs |
| 11 | 4 stats, 2 lists | 2 stats, 2 lists | asked whether there before listed; a missing folder is green |

Row 7 counts in the filesystem, where `path.Bytes` takes a stat of its own, so 2 stats is within the plan (the coder
pointed it out); 1 is accepted too. Row 3's 584 is a Debug build's (async state machines): only about 104 can go.

Behaviour already held elsewhere: `DistributedOwnerOfTests` (1: an owned class is still its owner's),
`HeldClauseTests` (5: a clause binds on an action's moments and runs), `KindListTests.Integer_AnswersTheIntKind` (6),
`SharedGoalTests.AGoalChangedOnDisk_IsReadAgain` and `LoadTests.AHeldGoal_IsNotLoadedAgain` (8).

## Added after the architect's ruling (all in `LoaderAsksTests`, 12 tests, 7 red)
The `.pr` is a link out of the app, so the gate asks the system actor.

| Test | Today | Red because |
|---|---|---|
| refused stat | `GoalNotBuilt` | the refusal is read as "no file" |
| question that waits | `Error`, "read produced ask, not a goal" | should be `PermissionDenied` with the read verb |
| the same for a `system/event/` file | the same | the actor's load fails with that error |
| folder beside a caller, listed | 2 stats | asked whether there before listed (1 expected) |
| folder beside a caller, missing | green | pins `GoalNotFound` and its message |

The waiting ones take the os's `PermissionDenied` handler off the system actor and bind `on error … ask` on the check,
with an input that answers later.

## Code example
```csharp
var (app, disk) = Counted_();
await Loaded(app);
await Assert.That(disk.Asked("stat", Pr)).IsBetween(1, 2);
```
