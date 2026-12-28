# last-answer: decision 25 (5fd89412a) and `[Implied]` (830daee19)

**Finding 1 closed by 0079408e8 (decision 31):** the question about a text is gone, so there is no state to miss.
Nothing names `question.text`, `Kind.Text` or `UnwrittenText`; `confirm.template` and the confirm pin are what they were
before 830daee19; the surface golden keeps `IsImplied`. `DataBuildTests` 35 of 35, `ConfirmTemplateTests` 2 of 2,
`SurfaceTests` 3 of 3. One change in behaviour, said by the coder: a `Key` with a variable in it is no longer judged by
the text around the variable. It fits "the writer's word is taken".

Verdict was: **FAIL** (coder), on finding 1. Probes were throwaway C# tests, deleted; no whole suite and no bench.

## 830daee19: a key the step gives in other words

### 1. The decider is asked about a key with no state (`confirm.state.template`)
`confirm.template` got `when "Number", "Text"`; `os/system/builder/llm/templates/confirm.state.template` did not. Its
flags are `Number`, `Action`, `Variable`, so a `Text` question sets none of them.

Rendered for one `Text` question (`delete 'gone.txt', ignore if not found`): `confirm.state.template` gives
**0 characters**, `confirm.template` the one noul (371).

So for `ignore if not found`, the case decision 26 is for, `llm.decider` sends `State=""` (`TypeSafe.cs`): no steps
section, no `on.error` description, no `Key` notes. A number asked the same way gets all three. When a number or an
action is asked in the same goal, the state is about them and not about the key.

It does not stop the good case: the builder's rebuild (9191e669b, `Tools/Build/record.md`) has seven
`ignore if not found` steps holding `Key="NotFound"`, so the live decider takes an empty state and said yes. What
nobody has measured is the other half, the one the question exists for: that it says **no** to a key the words don't
give, judging with nothing about what `Key` is.

No test holds it: `ConfirmTemplateTests` pins numbers only, and nothing under `PLang.Tests` names `question.text`,
`IsImplied` or `UnwrittenText`. Not run against the live decider (no key spent), so what it answers with an empty state
is unmeasured. Row 71's plang test goes through this.

Fix: `Text` beside `Number` in the state template (the header's paragraph is about digits, so it needs its own words for
a text), and one `Text` question in the pinned fixture.

### What falls between `Texts` and `Unwritten`: nothing, by reading
- A key with a variable in it is not implied (`HasVariable`), stays in `Texts`, and its static parts are judged as any text.
- A key inside a recovery's own clause: both walk `a.Action` and the bodies the same way, so it is asked, not skipped.
- Two clauses writing the same key give one question (equal records), which is right.

## 5fd89412a: an option is worked out when an event reads it

### Numbers (bytes per run, `DOTNET_TieredPGO=0`, a C# before event that reads nothing)

| step | none | after | before | before, stage 1 |
|---|---|---|---|---|
| `set %x% = 5` | 14,648 | 15,752 | 15,928 | 22,048 |
| `set %y% = "a %x% b %x% c"` | 12,471 | 13,575 | 13,752 | 35,211 |

Before is after + 176 / 177, as the coder measured. A run with no event is where it was (14,656 / 12,479), so the new
ask in `Found` allocates nothing on a plain read. Time was not measured: load 30 to 70.

### `Found` and `Get(context)`
By reading, no type answers anything new: `source` and `text` answer only when they are a reference, and `Found` has
returned before asking those; `variable` likewise; only `option` answers. A plain read pays two virtual calls.

### `Stand`
Both callers are `async` methods (`Get(context)`, `Get(parent, key)`), and what an async method sets in its flow is
undone as it leaves, by return or throw. `Value`, `Fact` and `Write` reach the frame only through them. A parallel
flow has its own copy.

### Probed: what an event keeps of `%!data%`
`set %x% = %!event!data%`, `list.add`, a list literal and a dict literal each keep the value as it was (`one` after the
step's variable is `two`). Read, set, read gives the two values and the file holds the second, as 25 says. Index, count,
`!type`, `contains` as a condition and `foreach` answer as a dict does.

### 2. Kept whole as the event, it is live (minor)
`set %e% = %!event%` in the event's goal, `%e!data.value%` after the save, with `%text%` changed since: **`two`**. The
file holds `one`. Before 5fd89412a the event held the dict. It is the one way found to keep the options unworked.

### 3. A before event on its own reads the program's later values (for the architect)
`Action=goal.call(Name="Check", Parallel=true)` before `file.save`, Check sleeps 1 s and writes
`%!event!data.value%`; the step after the save sets `%text%`. Check writes **`two`**, the file holds `one`. Before
5fd89412a the dict was settled before Check started. A "log what is saved, don't wait" event logs what was not saved.
It follows from "worked out when read"; nothing in decision 25 or the rows speaks of an event that isn't waited for.
The plain fix a program has is none: whatever Check reads first, it reads after the program has gone on.

### Not checked
`%!data%` read whole in `--debug` output or a variable dump from inside the event's goal (by reading it works the
options out there). Rows 62 to 72 not run by me. 32dfdb08c is a decision with no code.
