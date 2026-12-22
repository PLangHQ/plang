# codeanalyzer v6 — the coder's nits commit f5db04a53 (merged cbc8d9b2e, reviewed at 4609bb0ee)

Pattern: 8 (the value answers), 11 (lazy), 12 (one answer); late stamp (smell).
Verdict: **FAIL** for f5db04a53 + 3969701c5 together: the blocker is the static `Item.Read` (see the addendum, finding 1). Nit 4 below is held by the coder (`Copy(name, context)` is private protected on locked data), not a finding.

## The four nits
1. **Memory above Item's doc** (`Fluid.cs:293-318`): done. Each class now has its own summary; the stranded doc is gone. OK.
2. **`variable` → `builtin`** (`variable/list/system/builtin.cs`, 7 subclasses, `this.cs`): done, builds, no longer shadows the namespace; `Reserved.X` plain. OK. Small: `this.cs` names the lambda parameter `builtin` (`Builtin.FirstOrDefault(builtin => …)`, `Select(builtin => builtin.Called)`) like the type; rename it to what it is held as (`one`/`system`) or drop the lambda form — readability only.
3. **Memory: any read error fails the render** (`Fluid.cs:297-309`, `if (variable.Error is { } failed) throw`; a name not there is nil through `IsInitialized`), with `Render_AVariableTheTemplateNames_WhoseFileIsGone_FailsTheRender` (`RenderTests.cs:492`). Done and green. (The architect's correction: the 88 build reverses this to the 404 rule; not a finding.)
4. **myidentity/identity Read: copy-then-stamp-Name → `Copy(name, context)`**: **not done; held by the coder** (the door is `private protected` on locked data; the architect takes it to Ingi).
   - `myidentity.cs:11-12` and `identity.cs:11-12` still `(await …Identity(context)).Copy(context); answer.Name = Called;`.
   - Pattern: late stamp (construct, then stamp). `Data.Name` keeps a public `{ get; set; }` (`data/this.cs:54`) only so these two can stamp it; the door that names a copy is `Copy(Name, context)` (`data/this.cs:727`, `data/this.cs:151` uses `named.Copy(Name, named._context)`).
   - Fix: `return (await context.Actor.Identity(context)).Copy(Called, context);` (and the System one likewise); then no stamp, and the `answer` variable goes. Check `Name`'s setter then has no other caller.

## Whole-file read (boy scout), touched files
- `Fluid.cs`: no new smell. Asymmetry (readers `PlangDoorAccessor.GetAsync` :270 and `Item.Read` pass a NotFound as nil, Memory fails on any) is the nit's decision and the 88 build changes it.
- `builtin.cs`, `this.cs`, the seven built-ins: clean apart from the lambda name above. `Called` is a name read each ask: fine (a dot-path name `called`, a fact of the class).
- `RenderTests.cs` new test: reads the way production does (a `file.read`, a set, the file deleted, a render): good, asserts the error's key.

## For the 88 build (collisions in Fluid.cs)
- The three readers (`PlangDoorAccessor.GetAsync` :281, `Memory` :302, `Item.Read` ~:335) each read `Error` off the Data AFTER `await …Value()`. They only work while `data.Value()` still stamps the held Data. Under the 94 shape (a Data's `Value()` stamps nothing) `Error` is null there and every failed read renders as a value (the run 5 failure mode). Under 88 as probed (v3: stamp kept, `Carry` clears on success, `Success &&` before the cache) they keep working; probed green, `plang --test` 323/1 skipped.
- The new test `…WhoseFileIsGone_FailsTheRender` must be reversed with Memory's rule.

## Sweep (4609bb0ee, `./dev.sh test --force`, built)
Modules 1 red, Runtime 1 red, Types/Wire/Data/Generator green:
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: baseline (root ignores the 000 chmod).
- `AVariableWhoseUseFails_IsReadAgainAtItsNextUse`: the 88 pin (red since f4429e279, expected until 88 is built; "Data failed: [NotFound] File not found: late.txt").
`plang --test` not run for this review.

## Bench
See the reply (waits for load < 3; the machine was at 36 after the sweep).

---
# Addendum: 88 build 3969701c5 (decision 95; merged c599f114e), reviewed at 0bef07b71

Pattern: 11/12 (one door), 8 (the value answers), stray helper. Verdict for both commits: **FAIL** (one blocker).

## Against decision 95 (`architect/summary.md` row 95)
- `data/this.cs:373` keeps an answer only on `Success`: done. `Carry` `Error = read.Error;` (:92): done. Doc comments updated to say it.
- Fluid's three readers are one, `Item.Read`: nothing bound or a 404 is nil, any other error throws `AppException`: done as 95 words it. `RenderTests` gone-file test now renders nothing; `AFailedUseTests` asserts `%doc%` success.
- Probed beforehand (v3): same result. At 0bef07b71: C# sweep only the baseline red, `plang --test` 324 / 323 pass / 0 fail / 1 skipped, `AFailedUseTests` green.

## Findings
1. **Blocking, stray helper / statics:** `Item.Read` is `internal static` (`Fluid.cs` ~:335) and is asked by `PlangDoorAccessor.GetAsync` (:278) and `Memory` (:296) from outside its class. The rule "how a template reads a value" belongs to the template, not to the `Item` wrapper: an instance member on the `Fluid` template, which the accessor, `Memory` and `Item` hold (decided by the architect). Same file, same kind: `Item.Liquid` (~:315) and `Plang` (~:61) are statics too: boy scout, one fix.
2. **Nit:** `GetAsync` returns `(await Item.Read(...))!`: the `!` says non-null exactly where nil is returned.
3. **Nit (kept):** the lambda parameter in `variable/list/system/this.cs` is named `builtin`, like its type.
4. **Watch (not blocking, no test):** `Carry`'s `Error = read.Error` clears whatever Error the Data held when a content read succeeds: a handler's `Fail` on a Data that holds an unread file is cleared by a later read. That is the rule (a successful read clears the error); recorded so it is known.
5. Nit 4 of the v6 nits (copy-then-stamp Name, `Copy(name, context)`) is held by the coder (`Copy(name, context)` is `private protected` on locked data): not a finding here.

## Bench (0bef07b71, whole run, `LOAD_MAX=100`: load 16.97 at the start, the machine was busy)
Sub birth 0.17 ms / 54 KB; root birth 15.87 ms / 2178 KB; sub request 1.24 ms / 238 KB; root request 28.00 ms / 3582 KB; held memory sub 1.5 → 2.0 → 2.0 → 2.0 MB, root 0.1 → 2.0 → 2.0 → 2.0 MB (flat: no leak); `plang --test` 3.8 s (316 pass, 0 fail, bench's own tag set); C# sweep 38.2 s (red: Modules, the baseline); build clean 27.4 s, incremental 10.6 s.
No earlier row on this branch to compare with (the last rows in `record.md` are from October); times at load 17 are not comparable, bytes are stable and held memory is flat. Not a finding. `record.md` reverted, not committed.
