# db-stage1 v36 (run 11): PASS

**Verdict: PASS.** **Next bot: security** (the brief's chain). Code read: `749735540`.

Scope: brief-run-11, "The reviews": the merge's own choices, points 2 and 3, the bench's `birth` and `request`.

## The merge (8ca48ac4c)

Sound. Nothing is wrong in what is neither side's as it was.

- `goal/setup/this.cs`: ends in `_goals.Read(file, stat, context)`, where runtime2 moved `GoalNotBuilt` (`goal/list/this.cs:114`). The refusal is kept.
- `actor/context/this.cs`, `type/item/setting/this.cs`: each side's changes are both there, nothing added.
- `content/this.cs`, `goal/step/action/this.cs`, the four C# test files: unions of the two sides.
- Surface golden: its diff against runtime2 has the same lines as the branch's diff before the merge. The merge adds no surface.
- `record.md`, `backlog.md`: no row either side added is lost. 24 backlog lines of ours are gone, all removed by runtime2.
- `on.cache`: the key still holds the data source (`this.Fingerprint.cs:24-32`), read from inside the clause's own frame, which `Place` skips. `DataSourceStackTests` covers it and is in the gate.
- Run 11 adds no member to the locked core (`Validate`, the sqlite statement, a doc comment on `IName`).

## Point 2: a data source's name the step doesn't say

Right (`goal/step/this.Validate.cs:254-255`): judged once, where texts are, and nothing in the db module.
With `&& !isName` taken out (announced, reverted), 7 of 85 `BuildSourceTests` go red.

## Point 3: what a database gets

Right. With the two `IsClosed` refusals taken out (announced, reverted), 7 of 22 `ValueInTests` go red.

Probed (throwaway, deleted): a hash saves as base64, an identity as its public key, a signed text as its text,
an encryption key alone or in a list is refused.

## Notes, none blocking (by pattern)

**The value answers**
1. `db/code/sqlite/statement/this.cs:205`: "no text of its own" is told by `text != item.GetType().ToString()`, a string
   compare standing for a question the value should answer. It holds today: I found no item that is a C# record without
   a `ToString`. An answer on `item` is a core addition, so it isn't the coder's to make. For the backlog if wanted.
2. Same file, `:197`: `Form` picks bytes by `IsLeaf` and `RawBytes`. The same answer would take it.
3. A key alone is refused, but `{"k": %key%}` saves as json with its algorithm and public key. Nothing secret, nothing
   unreadable; only the two differ.

**One name, one job**
4. Same file: two private `Text` methods, one binds a string (`:340`), one reads a value's text (`:201`). A rename does it.

## Bench (planghost, 8 cpus, A B A B in one sitting, load 1.4-2.6; rows in `record.md`)

| | runtime2 c37cb067b | db-stage1 749735540 |
|---|---|---|
| Sub birth | 0.06 ms, 35 KB | 0.06 ms, 35 KB |
| Root birth | 10.35 / 11.08 ms, 2,112 / 2,121 KB | 10.18 / 10.21 ms, **2,230 / 2,231 KB** |
| Sub request | 0.68 ms, 173 / 175 KB | 0.65 ms, 172 / 170 KB |
| Root request | 15.13 / 14.89 ms, 3,214 / 3,203 KB | **16.07 / 15.90 ms, 3,347 / 3,342 KB** |
| Held | flat 2.0 | flat 2.1 |

**What db costs a program with no database: about 115 KB at a root app's birth and 135 KB and 1 ms for a root
app's request; nothing for a sub app or a request in a server.**

- Decision 189's "67 KB" is only the growth since 95f9c3f1a. The whole, against runtime2, is about 115 KB; the rest is what
  decision 139 allows for the actions.
- A root request has about 20 KB over the birth that nobody has broken down (the coder's `v34/bytes.md` says so too).
- The 1 ms is at the edge of the band (±1 ms) and no decision names it. Run 11's code is on neither path, so it is
  stage 1's as a whole.

## The builder's report (v16)

- The brief asked 10 of 10 refused. Icelandic step 5 with `línurnar` was refused in 2 of 6 failing builds, the others a
  lone `%!data%` set. A program that builds is not reached. The C# gap (a lone `write to %x%` passes) is for the backlog.
- `--test.setting.llm=live`, the brief's gate, did not run (no key in the environment). The 13 llm tests passed live run
  as ordinary goals. **The architect's to accept, or to have run where there is a key.**
- `test/.data`'s unreadable llm setting: not verified by me. It reads like runtime2's decision 55, not this branch.

Not run: the full suites and `plang --test` (the coder's gate on 058e502de; no code changed after it).
