# birth-cost review (v1): 13682d2fa..6760dd8fb

**Verdict: PASS** for the branch. **Row 6 comes out** (finding 1). Nothing else blocks.

## Bench

Same machine (i7-8665U, 8 cpus), same way, one sitting, `BENCH_SKIP="build sweep ptest"`, load 2.5–2.9.

| | parent 13682d2fa | 6760dd8fb | saved |
|---|---|---|---|
| Sub app birth | 37 KB | 35 KB | 2 KB |
| Root app birth | 2,090 KB | 2,018 KB | 72 KB |
| Sub request | 207 KB | 173 KB | 34 KB |
| Root request (root start) | 3,427 KB | 3,106 KB | 321 KB |
| Held, sub / root | 2.0 / 2.0 MB | 2.0 / 1.9 MB | flat |

Every number is the lowest on record for this machine. Times differ by no more than one run differs from the next.
The parts are the plan's rows together; only row 6 was measured apart.

### Row 6 apart (`HasKind`)

In = 6760dd8fb. Out = the same with `HasKind => true`. Two bench runs each, alternated:

| | in | out |
|---|---|---|
| Sub app birth | 35, 35 KB | 35, 35 KB |
| Root app birth | 2,018, 2,019 KB | 2,022, 2,019 KB |
| Sub request | 168, 168 KB | 173, 171 KB |
| Root request | 3,099, 3,095 KB | 3,106, 3,106 KB |

That is inside run-to-run spread, so I counted the empty kinds made for a type with no kind of its own, on the
bench's own request app (1,000 requests, two runs each):

| | in | out |
|---|---|---|
| Per root request | 146 | 147 |
| Per sub request | 0 | 0 |
| Once, at the server's start (sub mode) | 143 | 143 |

Row 6 avoids **one empty kind per root start and none in a sub request**. The sub request's few KB in the table
above cannot be row 6's, as it avoids nothing there.

## Findings, by pattern

1. **Pattern 2 (a type per kind, decided at birth): row 6 is a guard in the core that buys one object.**
   `PLang/app/type/this.cs:138, 192, 208, 873, 944, 970`. `HasKind` adds a condition to five facts so that one empty
   kind per root start is not made. Take out `HasKind` and its five uses, with
   `BirthTests.ATypeWithNoKindOfItsOwn_IsAskedItsFactsWithNoKindMade`. The `Owns` loop in the same file stays.

2. **Pattern 10 (the first asker loads it): the `.pr` is now stamped before `before load` runs.** Minor, your call.
   `PLang/app/goal/list/this.cs:66-69, 118, 137`. The plan states this order. Its consequence: an event bound
   `before` a goal's load that writes the `.pr` (a build on demand) leaves the stamp older than the content.
   Probed: load 1 reads the new content, load 2 reads it again and runs `before load` and `after load` again, load 3
   answers the held goal. By the parent's code (stat after the event) load 2 answered the held goal. If that matters,
   ask the stat again when something was bound `before`: no new member, and one stat still when nothing is bound.
   No test covers a `before load` that writes.

3. **Pattern 9 (one concept, one birth method): the loader births the file reference itself.** Minor.
   `PLang/app/goal/list/this.cs:144`. It does what `path.file.Read` does (`this.Operations.cs:64-70`) without the
   stat, and also without `content.Type.kind.Check`. No behaviour changes today, as `.pr`'s format declares no check.
   If a `.pr` format ever checks its content (a signed one), `path.Read` would refuse and the loader would not. One
   line in the loader calls the same `Check`; it is public already, so nothing is added to a locked surface.

4. **Stored twice: `Read` takes `pr` and `source`, and `pr` is always `source.Pr`.** Nit.
   `PLang/app/goal/list/this.cs:107`, callers `:69` and `goal/setup/this.cs:56`. Taking the file path alone as the
   source says it once. `Read` is internal.

5. **`Extension` makes a type only to carry its name.** Nit. `PLang/app/type/list/this.cs:179-180`.
   `Full(new app.type.@this(...), name)` uses the new object for `Name`, `Strict` and `Template` and drops it.
   `Made(Named(name), name, kind)` needs none, and the found-kind arm is what `Of(kind, context)` already does.
   The behaviour is unchanged, an upper-case extension included (a kind's name is lowercased at birth).

6. **A comment names a method that is not there.** Nit, older. `PLang/app/actor/context/this.cs:124` says
   `Goal.RunAsync`; it is `Start`.

## What I looked hard at, and found sound

- **Two loads at once.** One read in flight per `.pr`. A load holding an older stat than the read that just ended
  reads once more and then settles.
- **A file changed between the stat and the read.** The stamp is the older one, so the next load reads again. A file
  deleted there answers the read's NotFound.
- **A goal held from the app's origin, or added as it is.** Stamp with no stat: no disk ask, never stale by itself.
- **A refused and a waiting stat.** The refusal is the answer; a waiting one is `PermissionDenied`, never
  `GoalNotBuilt`. Setup takes the same road.
- **Listing without asking first.** A missing or refused folder is the listing's error and is passed over, as before.
- **Made late and shared.** Context values, trace, action defaults and child steps are made with a
  compare-and-swap. The deadline stack and an action's moments are written by one flow (the context's run, the read),
  as before. A clone deep-copies, so a copy made before the first ask shares nothing.
- **The tag merge without its lock.** The dict is immutable, `Tags` is materialized into the field before the
  swap, and a lost swap merges again.
- **`Get<T>`.** `Readable` throws the same error `Opened` landed.

## The locked core: members added or widened

None. Every new member is private (`context.Value`/`_value`/`_trace`, `action._default`/`_childType`, `type.HasKind`).
`call._tagging` is gone. One public signature changed: `actor.context.trace.@this` takes the context's time beside
the types (`trace/this.cs:31`). The context is its only caller. `goal.list.Read` is internal and changed its parameters.

## Tests

Classes run, all green: BirthTests 37, LoaderAsksTests 12, OwnRowSignatureTests 6, SetupTests, GoalTests,
HeldClauseTests, HeldClauseAttemptTests, NeverSetClauseTests, TimeoutRecordTests, TimeoutAfterTests,
PLangContextTests, AnUnreadableSettingRowIsNamedLoudlyTests, MadeOfNothingTests, CallStackSnapshotTests,
FormatLookupTests, FormatKindTests, TagActionTests, SystemEventsTests, TypeMemberTests, SurfaceTests, CallTests,
FrameFirstAskTests. No full run, and no `plang --test`.

Mutations, each caught and reverted: the waiting-stat refusal; the read's stamp; setup's skip of a missing file; the
tag swap; the context's disposal; the deadline pop; an action's second clause dropping its first; the typed read of a
refused setting.

The coder's summary (46c4fa435, no code change) reports the Runtime, Types, Wire and Data suites green on this code;
all of Modules, `plang --test` and `dev.sh full` are still to run on the last commit. Its "145 empty kinds, 143 by the
scan" agrees with the count above (143 once in sub mode, 146 per root request).
