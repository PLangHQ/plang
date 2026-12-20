# codeanalyzer v67 — stage 11 trial, `identity-immutable` 05e775f82 (and bde4685c4): bytes bench, pins, walk audit

No verdict on code (as asked). The bench times are **owed**: load was 5–19 the whole session, never under 3 (they follow as a second report).

## Bench — bytes only (not load-gated; tool built Release, `DOTNET_TieredPGO=0`, no rest — the diff touches no store or pool)
`Tools/Bench` does not build on identity's tip: `Tools/Bench/born/this.cs:24` calls `origin.code(wiring, store)` and the ctor now needs a `line` (`PLang/Executor.cs:34` passes `new module.line.@this([])`). I added that one argument as a throwaway (reverted, not committed) so the tool runs on both trees. The fix belongs to the coder.

| Number (band) | identity c6466c3b7 (load 11.8) | immutable 05e775f82 (load 4.7) | bde4685c4 (load 7.0) |
|---|---|---|---|
| sub birth KB (±5) | 51 | 52 (+1) in band | 52 |
| root birth KB (±25) | 2,182 | 2,206 (+24) in band, at its edge | 2,193 (+11) |
| sub request KB each (±10) | 233 | 234 (+1) | 232 |
| root request KB each (±120) | 3,605 | 3,645 (+40) | 3,616 |
| held MB 0/1k/2k/3k sub (±0.1, flat = last three within 0.2) | 1.6 → 2.1 → 2.1 → 2.1 | 1.6 → 2.1 → 2.1 → 2.1 flat | same |
| held MB root | 0.1 → 2.1 → 2.0 → 2.0 | 0.1 → 2.0 → 2.0 → 2.0 flat | 0.1 → 2.1 → 2.0 → 2.0 |
Every byte number is inside its band; held memory is flat on all three (failed=0). Times, read as indications only (load 5–19, so no row): sub birth 0.29 / 0.17 / 0.15 ms, root birth 19.6 / 14.1 / 13.8 ms, sub request 1.44 / 1.15 / 1.07, root request 24.7 / 24.1 / 27.2 ms; nothing there says slower, and nothing is claimed. **Owed under load < 3:** the times above, `plang --test`, the C# sweep (and A B A B). Sweep reds I saw on identity earlier today (the sqlite pool NRE flake) will confound a sweep time until it is fixed.

## The coder's pins, both trees
The three pins (`ListCostTests`) exist only on the trial; they are green on 05e775f82 (`failed: 0`). Their scenarios, as one throwaway probe on all three commits (same file, API identical):
| scenario | identity c6466c3b7 | 05e775f82 | bde4685c4 |
|---|---|---|---|
| 10k adds, each read back (bytes allocated / time) | 0.26 MB / 1,939 ms | 8.49 MB / 24 ms | 8.17 MB / 89 ms (load 19) |
| `Any` over 10k rows, first row matches / none match | 32.95 MB / 32.96 MB (walks all) | 12,424 B / 32.83 MB | 33.3 MB / 33.3 MB |
| 10k-row json read, held | 6.77 MB | 8.08 MB (+19%) | 7.93 MB (+17%) |
The coder's numbers reproduce (8.17 → 8.49 MB after the one-swap change, +4%; json +17% → +19%). The adds figure is *allocated* bytes (garbage), identity's 0.26 MB is the same list mutated in place with the 1.9 s being the array snapshot each read made.

## Walk audit — `list/this.cs`, `list/this.Held.cs`, `dict/this.cs` (every member read; walks named)
Count, last, first, a key lookup, a positional read **must never walk**:
1. **`list.Slot(int)` `:250` walks twice**: `Stored(index) is Data d ? d.Peek() : Stored(index)` runs `Locate` twice (a row walk when the list holds chunks). One local.
2. **`Locate` `:353`: a positional read in the middle of a list holding chunks walks rows** (nearer end, so ≤ rows/2). `At`, `Stored`, `Insert`, `RemoveAt`, `SetAt`, `Random` all pass through it. A list built by repeated `Add(list)` (extend) is O(chunks) per positional read. First/last are O(1) in practice; a middle read is not. Name the cost, or keep a prefix-width index with the rows.
3. **`Held.Count` `:42-50` loops `_live`** (every chunk over a structure, each asked its own `CountRaw`): `Count`, `CountRaw`, `Last`, `Random`, `IsTruthy` and every `Locate` pay one pass over the live chunks. Bounded by chunk layers, not rows, and zero for a value list; but the rule says count never walks. And `Unfold` `:80` `_live.Remove(inner)` is a linear search.
4. **`Shown(int)` `:334` `Items(context).ElementAtOrDefault(index)`**: a positional read that walks `index` rows; its callers are `type/list/Registry.cs:63` and `module/layer/this.cs:13` (`At` of the app's types/modules).
5. **`Reverse` `:471`: O(n log n) it need not be.** `Slots(held.Items)` walks immutable snapshots (a chunk's list is read once at the start of its own enumeration: an `ImmutableList` can't change under a walk; the Held it builds is made from what was walked, so its count is the walked count). So one pass without a fork: `var slots = Slots(held.Items).ToArray(); Array.Reverse(slots); new Held(ImmutableList.CreateRange(slots))` — O(n), no live-chunk hazard, same for a value and a structure.
6. **`IsTruthy` `:708`** builds a `number` (`Count`) to ask `> 0`: `CountRaw > 0`.
7. **`Clr` `:612-633`**: fills a `List<>` then `CopyTo`s an array: two copies of n for an array target; `CountRaw` is known, fill the array.
8. **`Where` `:968`, `Any` `:779`**: keep every judged element's item (`items` list) only to name fields in the no-field error — O(n) retained during a walk that `Any` stops early; collect the fields lazily (the first element's fields suffice to name the misspelling's neighbours) or only when nothing held.
9. **`Unique` `:909`: O(n·k)** compares (quadratic for distinct rows); the author says so; `Sort`'s `SortAsync` allocates `GetRange` per level (O(n log n) allocation) — both pre-date the trial; named, not new.
10. **`Remove(object, context)` `:461` drops its answer**: `RemoveAt(at); return true;` on a value list removes nothing and says true (PLNG006 does not see an implicit-`this` receiver). Its one caller (`module/this.cs:234`) is a program structure, where it works. A one-caller virtual that is wrong for every value: remove or answer the new list.
11. `Slots()` / `Items()` nest an iterator per chunk depth: O(depth) per element for deep extends. Fine today.
12. `Keyed`: any non-append change (remove, set, insert) drops the index for a keyed structure; the next `Row` rebuilds it, O(n). Documented; name it.
**dict**: `Count`, `Has`, `Get`, `Set`, `Stored`, `Child`, `Contains` all O(log n) or O(1): no walk. `Copy`/`Clone`/`Value`/`Clr`/`Variable` one pass. `AreEqual` is one pass with a lookup each (O(n log n)). Clean for the walk rule. (A dict has no remove; not a walk finding.)
**list reader** (`serializer/Reader.cs`): rows go into a `List<object?>` and then `ImmutableList.CreateRange`: a second copy of the pointers while it parses, transient; a builder would skip it.

## The two questions
- **`reverse` O(n)**: yes, one pass, no fork — item 5 above. The mid-walk hazard the comment names does not exist for the walk (immutable snapshots); the only live thing is a structure's *count*, which a Reverse does not use (it counts what it walked).
- **`Grows` vs `Holding` (pattern 12, and Ingi's flag rule)**: it is a second answer. `Holding(held) => Grows ? this : new @this(held, Type)` is the same question ("value or structure?") asked through a flag and then through the answer; `list<T>` repeats both (`GetType() != typeof(@this<T>)` in `Grows`, a ternary in `Holding`). `Held.Insert/Unfold` ask the flag on *another object's* list (`list.Grows`: T4, a fact of a different class). The owner that is missing is the structure itself: the program lists (goal.list, step.list, action.list, …) are all subclasses already, so a `structure` list type (a subclass of list, base of those) says it once: it overrides `Holding` to return itself and is asked how it joins a `Held` (a virtual `Join`: a value adds its known count, a structure its live list). Then `Grows`, both `GetType() != typeof(…)` tests (a CLR-type test for what a subtype is), and the flag disappear. Surface: `Grows` is `private protected`, so no locked-surface line is spent either way.

## First check, pattern 11/12 on the diff's own shape (`Change`, `Held`)
- `Change` (T1/T3): the edit door builds new rows, asks `Holding` for the answer, swaps (structure) or returns it (value): one door, the one-swap CAS reads right; the index update after the CAS is a second step (a reader between the two rebuilds the index O(n) — benign).
- Pattern 11: the index and the chunk array are made at the first ask (`Keyed`, `Chunks<T>`), carried by an append; good. `Held`'s facts are birth facts; good.
- Pattern 12: `Count` / `CountRaw` / `IsTruthy` / `Last`: one answer each except `Slot(int)` and `Shown` above.
