# 468992b24 (`remove`) and 1162a07bc (a goal's own `%!data%`)

Verdict: **one thing for the architect to rule**; otherwise CLEAN. The branch stays FAIL on stage 1 finding 1.

Patterns: one door (the goal frame's `Keeper`), the value answers on its element. Neither commit adds a non-private member to the locked core (`Keeper` is an override; `Remove`, `Contains` keep their signatures).

## 1. A goal's parameters list `!data` once a step has answered
`call/goal/this.cs` keeps `!data` in the frame's `Parameter` list, which is what `%!call.scope.parameter%` shows.

Probe, `call Child order=7`, Child writing the list before and after `math.add`:

    BEFORE {"order":7}
    AFTER {"!data":3,"order":7}

A program that writes, counts or passes on its parameters now gets its last answer among them (as large as that answer is), and which names it gets depends on whether a step has answered. Decision 17 calls this a behaviour with no new member; nothing says the list changes.

The other shape, a slot of its own on the goal frame, keeps the list as it was, but decision 18 needs `!data` saved with the run, and today it is saved because it is in `Parameter`: a slot would need a `[Snapshot]` member, which is locked surface. So: rule it kept, or ask Ingi.

## Bytes (`DOTNET_TieredPGO=0`, 5,000 starts of one goal)
| goal | 48b7ce2f7 | 1162a07bc | |
|---|---|---|---|
| one step that answers | 14,632 | 15,456 | +824 |
| two steps that answer | 27,856 | 28,680 | +824 |

One list (its `ConcurrentDictionary`) at the first answer, once a goal, as the coder said. The reason is decision 17. A kept call history now also keeps each goal's last answer alive.

## Saved runs
Saved after the step that answered, then resumed: `file.read`, `file.list`, `file.exists`, `math.add`, `timer.sleep`, `goal.call`, a type, a goal, a module, an actor, an earlier snapshot. All resume, before and after; `!data` is in the saved file only after. An answer that can't be written (row 58) is the test designer's, not probed here.

## Read, nothing found
- `Remove`, `Contains`, the variable list, `Known`, the property list's bare null. The list is a `ConcurrentDictionary`, so parallel writes of `!data` into one frame are safe.
- The build's walk has a context with its own call stack, so its `Set` and `Remove` of `!data` don't reach a running goal's frame.
- The callers in `http`, `llm` (validator, tool, tool call), terminal line, shell page.

Not done: a deletion test per caller. Rows 50 to 59 are the tests; I ran none of them.

## 5d34bbbb4 (decision 21) and d201c3e1d

**CLEAN** but for one leftover. Read at d201c3e1d, probed the same way as above.

- A goal's parameters are `{"order":7}` before and after a step answers. Eleven saved runs resume, none holds `!data`.
- Bytes: one answering step 14,656 a goal start (14,632 before 17, 15,456 with the list); two 27,896. What is left is the field itself, 8 bytes on every frame (three frames for one step, five for two).
- `_answer`, `IsAnswer` are private; `Set`, `Holds`, `TryGet` keep their signatures. A removed answer is held in the slot.
- Saved as before: a `!data` a goal is handed (event, recovery, line, channel), and what a recovery that is no goal call answers into its frame. The coder has asked the architect about the recovery.
- Leftover, `pick/list/this.cs`: `IsKept` is gone, but the set's variable is still `a["Name"]?.Value?.ToString()?.Trim('%', '"')`. Ask the value's reference.
- `Uses` also answers yes for a set that only mentions `%!data%` in a text; such a set is now asked by its variable too, which is the question that guards the overwrite.

## bd0727d10 (decision 22) and e0c047b98

Read from the diff, not probed or run.

- 22: **CLEAN**. Every frame keeps `!data` in the slot, `Born` goes through `Set`, so a handed one is never in `Parameter`. One thing that follows: a frame come back from a snapshot no longer has `!data` among its born names, so it doesn't keep a later answer, which lands in the frame beyond it. A goal's frame keeps its own as before.
- The `%!event!data%` leak (test designer's red row) is with the architect; its fix is to read.
- e0c047b98: the kept set's variable is asked of its value. Fine.
- `Writes()`'s comparison (same method, `a["Name"]?.Value?.ToString()?.Trim('%', '"')`): yes, in the same pass. It is the same smell in a file the branch touches.

## cb2d8924c (decision 23), 521924587, 9b0b0fb74: CLEAN

- 23: `%!event!data%` read from the event frame's slot. Probed: the same answer before and after, in a goal the event waits for and one it doesn't. A composed call leaves no `%!data%`, so nothing overwrites the slot. `Copy` copies the properties, so the saved `Event` stays without the data.
- 521924587: fine.
- 9b0b0fb74: probed a set of a variable read only as an index (`%items[%i%]%`, set `%i%`) and of a plainly read one: both refused, before and after.
