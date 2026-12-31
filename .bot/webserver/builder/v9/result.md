# builder v9: webserver stage 8, result

**Status: question** (`verdict.json`): three things need C#.

## The sentences, three uncached builds each

| step | built as | with the teaching as it was | now |
|---|---|---|---|
| `end goal` | `goal.return()` | refused (the decider offered `goal.call`) | 3 of 3 |
| `end goal and previous` | `goal.return(Depth=2)` | refused | 3 of 3 |
| `return %value%, 2 levels up` | `goal.return(Data=%value%, Depth=2)` | right in the one traced build | 3 of 3 |
| `cancel it` | `on.cancel(Value=null)` | right | 3 of 3 |
| `cancel it, value = "instead"` | `on.cancel(Value="instead")` | right | 3 of 3 |
| `end goal and 1 level up` | should be `goal.return(Depth=2)` | refused | **refused, 3 of 3** |
| `before request "/admin/**", cancel it` | should be `on.event(…, Action=on.cancel())` | refused | **refused** |

`cancel it` is written `on.cancel(Value=null)`, not `on.cancel()`: `Value` is not marked optional in `on/cancel.cs`,
though its comment says it may be left out. It runs the same; a `?` there would tidy it (coder's).

## What was wrong, and what changed (teaching)

The whole prompt was read first. Nothing in it was out of date or said twice; three things were missing:

- the decider's wording for `goal.return` spoke only of `return`, so `end goal` was offered `goal.call`;
- nothing said what `Depth` counts, so the number check refused the 2 of `end goal and previous`;
- no example had a depth.

Changed: `os/system/builder/llm/decider.json` (`goal.return`), `os/system/modules/goal/return.{description,notes,examples}.md`.
My first wording of the note ("counted from the step's own") made one build of `2 levels up` answer 3; it now says the
step's number is the `Depth`. `pick_golden.json` re-pinned: every changed line is one of these. `ConfirmTemplate`,
`ConfirmActionTemplate`, `LineTwin`, `PickOption` did not move. `ModulePageTests` has its one baseline red.

## The three that need C#

1. **`end goal and 1 level up`.** `step.Cover` (`goal/step/this.Validate.cs:105-113`) wants a digit the step writes to
   stand in the answer. The right answer, `Depth=2`, holds no 1. `and 2 levels up` fails the same way. No teaching can
   pass this.
2. **`before request "/admin/**", cancel it`.** The writer answers it right the first time. The decider lists only
   `on.event`, and `Agree` refuses any held action that isn't `goal.call` (`goal/step/pick/list/this.cs:260-266`).
   Listing `on.cancel` through the teaching would make it a common action, which settles the `on` module and drops
   `on.event` from the list.
3. **`BeforeAStep` is red:** `cannot make a 'file' from a text value`. `file.read.Build` (`module/file/read.cs:64`) tells
   the build a literal path answers a `file`, so `write to %content%` is a `set` with `Type=file`, and the text `cancel it`
   answers can't go in. A variable path has no type and would pass; the test is not changed to hide it.

## The tests

Built in a throwaway app, copied unedited: `LevelsUp`, `BeforeAStep`, `EndsTheGuard`, `WebFiles`, `AGuardsStatus`.

`plan/webserver` (without keys): 61 total, 50 pass, 1 fail (`BeforeAStep`, above), 10 stale (stage 5's, left alone).

The keys went as `CLAUDE.md` describes.
