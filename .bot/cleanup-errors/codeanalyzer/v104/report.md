# v104 — cleanup-errors items 1–6 (tip 1e123eb15), parent e720f3533

Verdict: **FAIL** (item 2). Items 1, 3, 4, 5, 6 pass with small notes. Item 7 left out of the verdict.
Item 2 is re-measured on the fixed commit once the coder pushes it; this report holds what holds whatever the fix is.

## Item 2 — the cache key (2020ac526, `action/this.Fingerprint.cs`, `on/cache.cs`)

### Pins: each mutation, which test went red (CacheWrapTests, 25 green)
| Mutation | Result |
|---|---|
| drop actor name | red `WithNoKey_AnotherActor_HasItsOwnAnswer` |
| drop setting source | red `WithNoKey_AChangedSetting_HasItsOwnAnswer` |
| drop file `Open` | red `WithNoKey_AFileThatChanged_HasItsOwnAnswer` |
| drop frozen-default source | **nothing red** |
| drop seed source | **nothing red** |
| drop `Step.Goal.Address` | **nothing red** (the two-goals test differs by parameter 1 vs 5) |
| drop action `Index` | **nothing red** (same) |
| drop all place (actor + digest only) | **nothing red**; probe: `math.add 2 3` and `math.subtract 2 3` in different steps share ONE key |
| drop the length prefix on a word | nothing red (probe shows split 'ab','c' vs 'a','bc' still differ in the control, so the prefix is not reached by a test) |
| drop the row-name mark | nothing red; probe: `{min:5}` and `{max:5}` share a key |
| drop the variable-name branch | nothing red; probe: `set %x%=1` and `set %y%=1` at one place share a key |

The removed pin `Wrap_DefaultKey_DerivedFromGoalPathAndStepIndex` held the place; nothing holds it now. Findings 2.1–2.3 below.

### Questions asked
- settings change: held. another actor: held. file changed between runs: held for content, by plan not for a path.
- unset vs null vs "" vs the word "null": four keys. Two different unset names share one (by design).
- `%NowUtc%`, `%GUID%`: a new key every call, so the cache never hits and entries pile up until expiry, silently.
- A and B in `{a,b}` vs `{b,a}`, `[1,2]` vs `[2,1]`: different keys (order counts).
- an action as a parameter: walked (named by module/name, then its options).

### Cost of a hit (warm, bytes stable, times at load 3–14)
| Value | Before | Now |
|---|---|---|
| small parameter | ~17 KB, ~0.16 ms | ~27 KB (+10 KB), 0.07–0.4 ms |
| 100 rows | 17 KB, 0.6 ms | 2.0 MB, 17–34 ms |
| 1,000 rows | 17 KB, 0.3 ms | 20 MB, 79–89 ms |
| 10,000 rows | 18 KB, 3 ms | 199 MB, 450–700 ms |

About 20 KB and 45 µs per row: each leaf runs a full wire-writer digest (new `Sha256` kind, stream, writer). The floor: ONE `Digest` of the whole 10,000-row value is 292 ms and 63 MB; the walk's 531 ms is 1.8× that. `Fingerprint` of a small action: math.add 4 options 0.19 ms / 21 KB; http.request 14 options 0.14 ms / 35 KB; llm.query 13 options 0.23 ms / 38 KB. It runs on every attempt and every hit lookup.
Root fix: walk only to open and name, then take the value's own single digest (the value answers), not one per leaf. The wire writer is itself heavy: 63 MB for 10,000 small rows is the floor to beat.

### Findings, by pattern
- **2.1 (unpinned place)** Address, Step.Index, action Index, `Module.Name.Name`: no test red. One test that runs two steps/goals with equal parameters pins all four.
- **2.2 (unpinned sources)** frozen defaults and seed: no test. Row names, word length prefix, variable-name branch: no test (probes above show each changes the answer).
- **2.3 (pattern 12, second answer / a choice on the element)** `option.Type.Name == "variable"` is a type-name string fork; `value is @this action` and `Rows` are type-switches inside the action's answer. A value's identity belongs to the value (one `Key`/digest answer each kind overrides); the action's walk then only visits its options.
- **2.4 (cost)** table above; per-leaf digest.
- **2.5 (silent growth)** non-repeating parameters fill the cache one entry per call; a warning or a refusal belongs on the cache.
- **2.6 (architect's finding)** built `.pr` options are unread sources with null `Rows`, so `%id%` as written is hashed: `EachValueHasItsAnswer` answers user 1 for user 2. None of my pins read from a `.pr`; the CacheWrapTests build actions in C#, which is why 25 green hid it.
- Answer to "does `_names ??=` still hold, one read per program": not built yet, I can't see it. A read per option to find the names means opening the option; whether that holds as "one per program, opens nothing" depends on opening being cached on the catalog action. The 365-row count came from `.pr` text where inner rows show, so it holds as a count of rows; the names per action need the read.

## Item 1 (a0daf46db, crypto encrypt/decrypt refuse) — PASS
Deleting the refusals: `EncryptRefusesTests` has both. Note: `Input` is still `[IsNotNull]` and unused. No callers found.

## Item 3 (d90fe8a2f, on.error filter) — PASS
Putting the filters back to the old match: all 7 arguments of `Handle_AFilterThatReadsToNoValue_MatchesNothing` red (M12). Nit: `Catch`'s `failed.Error is not {}` guard has no test (a failed Data with no Error).

## Item 4 (45fcd2319, unknown type in a saved setting) — PASS
Per site, each pinned: Record.cs guard off, 4 of 4 arguments red; list-reader site throwing, the `list/kind gone` argument red; type-reader site, the `gone/kind text` argument red.

## Item 5 (97eb996c5, llm OnStream refuses) — PASS
Refusal off: `Query_OnStream_RefusesBeforeItAsks` red. Note: an unreadable `OnStream` still reads as "not streamed" (options.md row 21; B's job).

## Item 6 (560100d3a) — PASS with notes
Tests green: StartRefusalTests, ChoiceOrdinalTokenReadTests, KeyTests. Enum loop back to one `Parse`: both `WrittenAsNoMember` arguments red. Notes: (a) the enum read parses every member per read and `choice/set/member` already builds a name-and-number table once (`Members()`): two answers to "which member does this symbol name" (pattern 12). Use the member set. (b) `Snapshot.cs` lists `actors.System, actors.User` by hand; the actor list should enumerate itself.

## Bench (touched parts: birth, request; A B A B at load 2–3)
| Run | Sub birth | Root birth | Sub request | Root request |
|---|---|---|---|---|
| A1 parent | 53 KB | 2227 KB | 246 KB | 4080 KB |
| B1 tip | 53 KB | 2229 KB | 242 KB | 4081 KB |
| A2 parent | 53 KB | 2226 KB | 244 KB | 4081 KB |
| B2 tip | 53 KB | 2229 KB | 242 KB | 4081 KB |
Birth +2–3 KB root (band ±25 KB), request bytes unchanged. Times inside noise (sub birth 0.16–0.19 ms, root 13.7–15.4 ms). Held memory flat (2.2 MB). The bench runs plain variable steps with no cache, so it does not touch the fingerprint: the cost above is only in the probe.

## Item 7 (adee89f0d), for information, not in the verdict
Each operand is read twice (`Unread` then `.Value()`). The coder's four failing plang tests are `assert %!error% is null` with no error; that is the open ruling.

Mutations announced, each reverted; `git status` clean in plang-review and plang.
