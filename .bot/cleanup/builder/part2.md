# cleanup part 2: how counting in a step builds (measured at 8427b9aa0, nothing changed)

Ten builds each; names no teaching uses (`%tally%`, `%extra%`, `%ready%`). No failed first answer was saved by a retry.

| step | right first | right after retry | refused |
|---|---|---|---|
| `set %tally% = %tally% + 1` (alone, or after `set %tally% = 0`) | 10 | 0 | 0 |
| `… - 1`, `… + %extra%` (not in an if) | 10 | 0 | 0 |
| `if %ready%, set %tally% = %tally% + 1` | 4 | 0 | 6 |
| `if %ready% exists, set %tally% = %tally% + 1` | 0 | 0 | 10 |
| `if %ready%, set %tally% = %tally% - 1` | 8 | 0 | 2 |
| `if %ready%, set %tally% = %tally% + %extra%` | 10 | 0 | 0 |
| `cache every http request for 10 minutes` (binds `http.on.start`) | 9 | 0 | 1 |
| `before each file.read, cache for 10 minutes` | 7 | 0 | 3 |
| `every http request times out after 5 seconds` | 0 | 0 | 10 |
| `before each timer.sleep, timeout after 100 ms` | 10 | 0 | 0 |
| `add an event before each timer.sleep that sets a timeout of 100 ms on it` | 10 | 0 | 0 |
| `bind to the start of every timer.sleep: timeout after 100 ms` | 10 | 0 | 0 |

In the three timer.sleep sentences `on.timeout` scores 0.68-0.78 (under 0.9), so `on` isn't settled and `on.event`
is offered: the same rule, the other way out.

## Cause

The writer can only use actions the decider listed, and the listing drops the second one.

1. **Which modules stage 2 asks** (`goal/step/pick/list/this.cs:542`): only the top two of the one-of "which
   module does the main work" choice, the second at 0.2 or more. A module already answered by a certain common
   action (`condition`, by `condition.if`) still takes one of the two places. So `math` in third, or under 0.2, is
   never asked and `math.add` is not listed. With `exists` in the step `variable` holds 0.97, so `math` is ~0.01.
   Six samples of the ranking match the counts: listed means right, not listed means refused.
2. **The check** (`pick/list/this.cs:276`): an unlisted action inside a body is refused outright; in the main
   place it is asked back to the decider (`:277`). On retry the writer writes `math.add(…); variable.set(…)`,
   which is right, and is refused for it (seen in 9 builds).
3. **The first answer**, with no `math.add` to use, writes `Value=%tally% + 1`, which doesn't parse. The retry
   message (`expected ,`) doesn't say a calculation is an action.

Part 1 is the same rule from the other side: `on.cache` and `on.timeout` are common actions, so a certain one
settles module `on`, stage 2 never asks it, and `on.event` is never listed. The writer writes the clause alone,
which doesn't parse.

## The plan's two known facts

- No `math.add` offered in an `if`: confirmed, this is it.
- No `if` around the body in the line handed to the writer: only when `condition.if` is under 0.9; the writer wrote
  the `if` anyway. Not a cause.
- "Alone, the writer leaves `A` out": not seen (10/10, twice).

## Read in the prompt, besides the cause

- `variable.set` notes: "`set %x% = …` is one variable.set", against math's `set %total% = %total% + %item%`
  → `math.add; variable.set` in the same prompt.
- Four examples with no formal (`get …`, `hash …`, `call GetUser …`, `sort …`): their actions aren't in the prompt.
- The `variable` module's description still says "asking whether a variable was ever set", nothing about `exists`.

## What could fix it

- Teaching (mine): `math.add`/`subtract` (and multiply, divide) as common actions in `decider.json`, asked by name
  whatever the ranking. Unmeasured; two to four more questions per step. Does nothing for `on.event`.
- C# (coder): a settled module takes none of the two places; an unlisted action in a body is asked back, not
  refused. The second alone would have saved the 9 retries.
- For `on.event`: a certain `on.cache`/`on.timeout` shouldn't settle `on` against `on.event` (C#), or `on.event`
  becomes a common action (teaching, unmeasured).
