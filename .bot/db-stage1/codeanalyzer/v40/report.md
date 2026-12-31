# v40: coder v44 and builder v21 reviewed: FAIL, for the coder

Code `a5b5755430`. One fault, in `Cover`. The builder found its first case; it has a second. Behaviour below was run
with a throwaway C# test, since removed.

Pattern: one question, one answer. "Which variables is this path written with?" The parser answers with the path as a
whole, and `Missing` and `Known` also read the hops' insides. `Cover` asks only the first.

## 1. An event whose path holds a variable is refused when the step is written in words (major)

`PLang/app/goal/step/this.Validate.cs:57-75`, with `type/item/variable/this.cs:108` (`Names`)

| Step, and the right answer | Build |
|---|---|
| `after insert into items in data source users/%user.id%` → `%!db.source["users/%user.id%"].table["items"].on.insert%` | `%user.id% is in the step but not in your answer: copy it exactly` |
| `after insert into %name%` → `%!db.table[%name%].on.insert%` | the same, for `%name%` |

So an event on a per-user data source can't be written in words at all. The builder measured 15 of 15 refused.

My v39 finding (a variable in the path) is fixed only for a step whose words don't hold the variable: the tests of v44
say `after that, call Changed`. The tests of the per-user table are formal steps, which don't pass through `Cover`.

**Two shapes, so reading `hop.Inside` alone is not enough:**

| Hop | `Inside` |
|---|---|
| `[%name%]` | `%name%` |
| `["users/%user.id%"]` | empty: the key is a text, taken as written (`code/Index.cs:89`) |

**Root fix:** `Cover` counts as said what is written inside the answer's paths: each hop's `Inside`, and the variables
written in a text key (ask the parser for them).

**It must still refuse** (the fix keeps the rule), for the step with `users/%user.id%`: `source["shop"]`,
`source["users/5"]`, another variable in the key, and `db.table["items"]` with no source.

**The other direction, same cause:** `this.Validate.cs:78` never sees a variable inside a path either, so a path with a
variable the step doesn't name passes (the v44 tests build so). Reading the insides there too closes it; the words of
`APathWithAVariableInIt_Builds_WithAWarning` then have to name `%name%`.

**Test:** a whole build from words that hold the variable, for both rows of the first table, seen red first. The build
only; a run does not change.

## The builder's v21, two points corrected

- `on.event` does **not** skip the per-user hop, since its `Inside` is empty. A misspelled table, a misspelled column and
  `.on.start` behind `source["users/%user.id%"]` are each refused at build (run). There is nothing to fix in `on/event.cs`.
- For the same reason, a fix that only reads `Inside` would leave the builder's case red.

## Coder v44

- `on/event.cs`: does what v39 asked. A moment that is no moment, `.on.before`, a table that isn't there and
  `column["nmae"]` are refused; `db.tabel`, `.columm` and a goal not there are warnings (run).
- `IRefusing` on the two lists: right, and the column one is held by the `stored` build test.
- OBP shape smells on the four touched files: none. No addition to a locked surface.

## Bench, db part, planghost (i5-11300H), load 2.76

| | before events (v38 A) | v39 | v40 |
|---|---|---|---|
| Insert, a step | 84.5 us, 38.7 KB | 90.5 us, 38.8 KB | 90.1 us, 38.8 KB |
| Select one | 37.6 us, 14.8 KB | 45.5 us, 14.8 KB | 39.0 us, 14.8 KB |
| Loop, 10,000 | 401.3 MB | 401.6 MB | 401.6 MB |
| Request | 209.2 KB | 209.8 KB | 209.8 KB |
| One open database holds | 16.8 KB | 17.6 KB | 17.6 KB |

v39's 45.5 us was the load: it reads 39.0 now. Item 8 of the brief holds. The csv read is 6.3 ms against 4.9 to 5.2
(11.8 once before): one reading, and no code on that path changed.

## Verdict: NEEDS WORK → coder
