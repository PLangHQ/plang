# codeanalyzer v70 — `identity-immutable` c87c1e4c1 (step 2, decision 162), b6fe214dc (v69), f95b07575 (test)

Verdict: **NEEDS WORK** (one finding that matters, two small). v69 #1, #2, #4 are closed; #3 is not. Reds: **61, the same names** as the trial and step 1 (compared after a forced full sweep: 56 distinct names each, no difference). Generator suite (PLNG006) green, 195.

## Mutations (announced, reverted, tree clean)
- `Keys.Hold`: the refusal dropped (a second key held silently): **red**, but only `RowsLaidOut_UnderAHeldKey_AreRefused`; `ListPositionTests` green. Nothing pins the refusal at the index's *birth* (rows that already hold two under a key) or a single-row `SetAt` onto a held key on its own: the one test carries all three claims.
- `Keys.Follow` renumber `row >= end` → `row > end` (off by one after a middle remove): **red** (`EveryGoal_IsFoundByItsPr_ThroughReplacesAndARemove`).

## v69 findings
1. Flags — **closed**: `Grows`, both `GetType() != typeof(…)` tests, `Held.Laid/Added/Removed` are gone. `structure<T>` is the owner (public abstract; overrides `Holding` = itself and `Joined` = one chunk; a value's `Joined` = its rows, so no recursion); one `Edit(At, Out, In)`; the index is `Keys` (key → position, `Follow(edit, rows)`). Cost vs doc matches for every touched member.
2. A key names one row, one door — **closed**: `Follow` holds each put-in row through `Hold`, laid-out rows too.
3. **Not closed — a refused second key is still a plain `InvalidOperationException`, now pinned as one.** `ListKeyTests.RowsLaidOut_UnderAHeldKey_AreRefused` asserts `Throws<InvalidOperationException>` for `goals.Add(valueListWithAHeldPr)`. A step reaches that: `list.add <a list of goals> to %!app.goal.list%` (the value list joins as its rows). So does `list.set` onto a keyed structure with a goal whose `.pr` is held elsewhere (`Out:1 In:1`, which `Fit` doesn't rewrite). The handler's catch turns it into `Error.FromException` = `ServiceError` 500 "a list holds one row under a key…", the CLAUDE.md "plang itself is broken" signal for a user's step. A program's error answers: the refusal belongs as an `AppException` carrying a keyed error (`KeyHeld`, 400), and the pin asserts that answer. `Keyed(held)`'s `new Keys(...)` throws the same from a **lookup** (`this[pr]`) when rows already hold two under a key (a list read into a goal list), so a read throws too. The step-level pin (`AStepsListAdd…`) is skipped to step 3 and would have shown this.
4. Walk — **closed** for the replace: `Fit` answers the held goal's place from one look (`index.At(pr)`), `Follow` with `Out 1 In 1` renumbers nothing, O(log n). A remove or a middle insert renumbers every key after it by iterating the whole dictionary and testing each (`Keys.cs:52-53`): O(keys), documented. A position-keyed index pays that on every remove; a rare edit for goals, named so the next keyed list knows.

## Cost
`ProbeCost` (same scenario as v67, throwaway, removed): 10k adds each read back **9.29 MB** at b6fe214dc vs 9.13 MB at 86c9b03d4 (+1.7%; 8.49 MB at 05e775f82, so +9% across steps 1–2); 10k-row json read held 8.08 MB, unchanged. Each add now makes an `Edit` and a one-row `ImmutableList` and calls `InsertRange` (not `Insert`): inside the byte pin's bound (60 MB) and the band I'd read as noise per step, but the trend is up each step.

## First check, 11 and 12 on the touched files whole
- `Fit(Edit, Keys?)` (a virtual with an identity default, overridden once by `goal.list`): the element answers how a row put in beside its key is made (T1/T3); it is the "optional-override branch" the fork smell names only if a second list overrides it differently; one today. Fine.
- `Keyed(held)` and `Keyed(held, edit)`: two members of one name, one that always answers an index and one that may answer null: two answers to "the index of these rows" (pattern 12). A name for the second (what the edit needs) reads better than an overload.
- `Held.Inserted`/`Apply` read `inner.Laid` and `Chunk` rows: each list answers its own laid-out rows (T4 respected). `Held.Apply` re-sorts `_live` after every chunk join: O(live log live), small.
- Pattern 11: `Keys` made at the first keyed ask and followed by every change after: right.
- `f95b07575` (test only): IdentityHandlerTests print the exception whole and the SQLite assembly's location: they will show whether the Deactivate NRE is the netstandard or the net8 build when it comes back.
