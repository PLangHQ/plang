# allow-list — code review (at c8768c0d3)

Patterns: one door (`Pick`, used by `goal.call` and by an event), the value answers (`IsNamed`, `Each`). **No blocking finding.** No way past the list found, by reading or by probe.

## Findings, none blocking

1. **A keyed name written with a variable is always refused** (`this.Callee.cs:105-106`). `%!app.goal["Show%s%"]%` with a list answers `'Show%s%' isn't one of the goals`: the key is taken as the name without being rendered. Errs on the safe side. Confirmed by probe; sent to the architect at once. **Fixed in `94e93a1f0`** (read, not run): the key's text is given its variables in `Keyed`, so all four askers see one answer; `key.HasVariable` asks what `Index.Inside` did (`Key.Variable`), so nothing that needed a list stops needing one.
2. **Second answer, small** (`this.Callee.cs:128-129` beside `goal/this.Callee.cs:59` `IsNamed`). "Is this name that one's" is answered twice, a little differently (the second compares the listed text, not a goal's address).
3. **A folder that names no goal is said nowhere** (`allow /shp/*`): a pattern is always found, so the build is silent and the step stops at run. The plan's wording covers names; a note.
4. **A `.goal` suffix or a `\` in the name** is accepted by `goal.list.Find` and refused by `IsNamed` (by reading). Safe side.
6. **Two ways in `Call.Start`, two answers to "has a list"** (`goal/call.cs:67` `Allow is { IsInitialized: true } || Name.HasVariable`; `this.Callee.cs` `Allow` `Value.IsNull: false`). Safe as probed: a list from a variable never set or null still stops. It buys the plain call its old path.
7. **`Pick` asks `Unlisted` of the held actions too** (`this.Callee.cs`, `Unlisted(context).FirstOrDefault()`): a `goal.call` holding, in a property, a call with no list would be stopped for the inner one, only when the outer goes through `Pick`. Safe side; by reading. `Pick` is asking about its own name.
8. **`Keyed` answers a tuple with a flag** that four askers read. Private and small; the parent's goals and the app's are told apart once.
5. **Boy scout, `goal/call.cs`:** `execContext`, `given`, `settled` are names for a role, older than this branch.

## Checked and fine

- A value that is neither a goal nor a name returns before the list (`:115`), and `goal.Create` declines it: dict, list, number probed.
- A program's own `%app.goal["x"]%` is not taken for the app's (`Paths` needs the `!`): needs a list, probed.
- A list from a variable never set stops with `VariableNotFound`, a null one with `AllowNotWritten`, an empty one refuses all.
- `*`, `/` and the empty text as a sent name are refused; `shop/*` without a slash and one name written as text work.
- The name is read once; a goal value has to be the listed one itself.
- The `filesystem/this.cs` hunk in the range came with runtime2.
- Surface golden: one added line, `goal.call Allow` (decisions 1-3).

## Decisions 16 and 17 (`36f45f9e7`): PASS, read not run

A `.goal[key]` path that isn't the app's or the parent's needs a list unless what stands there is a goal of another plang; sent json can't become one. Not blocking: a written key on a variable's path (`%answer.goal[0]%`, no list) gets no build warning; `%a.goal[%name%]%` with `a` holding the app still looks the sent name up before refusing (as before).

## Bench, request part (load 54-60: bytes only, times are the load)

| | Sub request | Root request |
|---|---|---|
| parent `f3457b39d` | 206 KB | 3597 KB |
| tip `c8768c0d3`, two runs | 208 KB | 3608, 3610 KB |

Held memory flat. Root is 11-13 KB over the parent (band ±3); sub is inside. **Not measured by part.** My guess is the new `Allow` entry in a root app's module catalog, which a sub app shares. It is the option Ingi asked for; whether 12 KB a root app is fine is the branch's to say.

## Tests seen red (all reverted)

| Mutation | `AllowListTests` |
|---|---|
| no check for a variable in the list, and the event finds its goal itself (one run) | 6 of 32: the variable cases and the event's call |
| no key substitution; a goal value matched by name; a written name not held to the list (one run) | 3 of 32: one for each |
