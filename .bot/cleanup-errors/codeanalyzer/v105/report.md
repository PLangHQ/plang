# v105 — cleanup-errors: item 2 fixed (4a78d4f17, ffb44cb49, ac310d166, 719543a56) and item 7 (adee89f0d, bbaf1a0f0), tip c8c1e5ecf

Verdict: **FAIL, small** (one unpinned part of the key). Everything else holds.

## Item 2

### Pins: each mutation (CacheWrapTests, green on the tip), which test went red
| Mutation | Result |
|---|---|
| drop goal address | red `ItsKey_IsItsPlaceAndItsAction(other…)` |
| drop step index / action index | red `(null,2…)` / `(null,1,1…)` |
| drop the seed source | red `ItsKey_ReadsWhatCSharpGave` |
| drop frozen defaults | red `ItsKey_ReadsTheFrozenDefaults` |
| row name mark | red `ItsKey_ReadsNames` |
| files inside a list opened | red `ItsKey_ReadsAFileInAList` |
| a variable's value (the `holds` loop) | red (3) |
| action-as-value arm | red (3) |
| word length prefix | red `ADigestOfWords_IsOfEachWord` |
| **drop `"written"` + the written text** | **nothing red** |

**Finding 2.1 (unpinned, the one that fails it):** the text a row is written as (`"user %n%"` against `"id %n%"`) is in the key and no test needs it. With it gone, two built steps that differ only in their text, at one place, with the same variable values, share a key: a step edited and rebuilt at the same place would be answered from the old one's entry. One test: two `Loaded(...)` actions with `Value="a %n%"` / `"b %n%"`, equal `n`, keys differ. Coder's.
(Not mutated, pinned by name: actor name `…AnotherActor…`, settings, file content, module.name.)

### The new rule, probed (tip, a probe on CacheWrapTests, deleted)
- `"hi %user.name%"`: other member of `user` changes → same key; `name` changes → different. `%list[0]%`: index 1 changes → different; index 1 changes → same.
- unset `%q%` against set-to-null: different keys. `%!error%` none against one: different. `1` against `"1"`: different. Same call twice: same key.
- A variable holding the TEXT `%b%` (or a dict holding `"%n%"`): `b`/`n` changes → same key, since the text is not rendered. That follows the rule; it is right only if the action never renders what a variable holds. Not checked at run, no action I know does.
- Pins read from `.pr` text: `Loaded` writes the step and reads it through `RealGoalLoad.ViaChannel`, the loader's own read. Good.

### Digest bytes (signing)
Old code (MemoryStream, `Utf8JsonWriter`) against the new streaming `Digest`, on text, number, null, dict with a nested list holding null, list with a dict, a file reference, a path, a text with é/ü/日本/quote/newline, in Store, Out and Debug views: **24 of 24 the same bytes.** So a signature made with the old code verifies with the new and the other way, for those shapes. Not covered: a Data that carries its own signature or properties (they go through the same writer, `Hashed = true` unchanged).

### Cost of a hit (bytes stable; times at load 13–20, so only bytes are claimed)
| Rows | via variable: key / one digest | from `.pr` text: key |
|---|---|---|
| 100 | 0.94 MB / 0.54 MB | 1.15 MB |
| 1,000 | 9.3 MB / 5.4 MB | 11.1 MB |
| 10,000 | 96 MB / 58 MB (1.66×) | 111 MB (1.9× the one digest) |
Before v104: 199 MB. A small parameter: math.add 21 KB, http.request 35 KB, llm.query 38 KB a key. Time of the key at 10,000 rows: 450–540 ms at load 20 (one digest 270 ms in the same sitting): the same ratio. 1.66–1.9× is the floor plus the walk that opens each row; I agree with the architect's acceptance. The wire writer's 58 MB for 10,000 small rows is the number to beat, and it is not this branch's.

### Questions
- **d** (`value is @this action` in `Open`): confirmed. `action` has no `Rows`; a `Rows` on it would make `item.Holds` (walks `Rows`, `item/this.cs:453`) and `goal.call`'s binding of an action in `Parameter` walk it too. A check on the action it stays.
- **6a**: confirmed not done. `reflection/this.cs` is not in the diff; the enum read still loops its members, `test.Status` has no set.
- ac310d166: `actor.list.Items()` and typed refusals fine. The coder's note on the typed `Context.Error<T>` form holds.
- 719543a56: the byte pin counts its own thread, bound `< 2×` one digest, between the two states (1.66× against over 5×). Right shape.

## Item 7 (adee89f0d, bbaf1a0f0)
Tests green on the tip: AssertTests 65, ShortcutTests 23, SystemShortcutTests 14, CurrentNodeTests 8, SurfaceTests 3 (not moved), MatchTests 43, CollectedTypeTests 9.
- **Shortcut `Read`:** `answer.IsInitialized ? answer : NotFound`. A failure (`FromError`, `Error()`) is an initialized Data with its error, so it passes whole; only an answer with no value is unset. Pinned: `AShortcutWhoseGoalFails_AnswersItsFailure` (a `throw` inside the goal reaches `Left==null` as `Broke`). Reverting the guard: all four `WithNoneInPlay_AQuestionReadsNull` red. A failure that came back uninitialized WITH an error would read as null; I found none (`context.Error`, `FromError`, `Fail` all keep the Data initialized).
- **`current` answering unset:** its readers are the path walk (`node/current/this.cs:34,37`, now `IsInitialized`) and the event list's own `current`. No other C# caller. `Held` then makes it null in a question; `set` refuses (`VariableNotFound`, pinned).
- **`Names`:** `Runs` before `Start` keeps shortcuts named, and a `%!…%` that is nothing is still refused: removing `Runs` turns `ABangVariableNamingNothing_IsRefused_PlangsOwnAreTaken` and `AQuotedTextWithEscapes…` red.
- **assert:** each operand once (`AnOperand_IsReadOnce`, 12 kinds); a failed read is the answer (`Unread` after the reads). Same `Held` as `if`. Not probed: an empty text/list operand against `if`; both go through `Held` and the value's own truthiness, so same by construction.
- Open, small: `a name that doesn't exist` (`%!app.nosuch%`) stays for the never-set branch, as ruled.

## Bench (44ea36fa0 against the parent's numbers, A B A B earlier in the day, same machine)
| | Sub birth | Root birth | Sub request | Root request | Held |
|---|---|---|---|---|---|
| parent (4 runs) | 53 KB | 2226–2229 KB | 242–246 KB | 4080–4081 KB | 2.2 MB |
| tip 44ea36fa0 | 53 KB | 2228 KB | 242 KB | 4081 KB | 2.1 MB |
Nothing moves; the bench has no cache step and signs nothing, so the digest's gain is shown only by the probe above.

Mutations announced and reverted; plang-review clean.
