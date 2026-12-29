# codeanalyzer v2 — db-stage1 run 1, round 2

**Verdict: QUESTION.** Judged `057389878`. Everything in v1 that blocked is fixed. One small thing is left, and its
clean fix needs a member on `list`, which is locked. With "leave it", run 1 is a **pass** and the tester is next.

Patterns at stake: one door (`list.Of`, a list's way to answer "some of my rows"), one question one answer.

## The question for the architect

**What I was doing:** reading the new `or`. **What I found:** on a plain list whose type names its element, `or`
answers another type than its siblings. Probed (throwaway test, removed), `list<dict>`, one row kept:

| where | answers |
|---|---|
| `{field: "a", value: "1"}` | `list` |
| `{and: [that]}` | `list` |
| `{or: [that]}` | `list<dict>` |

At the branch's base `or` answered `list` too, so the branch changed it (round 1, with the table's columns).

**Why:** `Where` answers through `list.Of` (a plain list; a table overrides it). `Of` is `private protected`, so `or`
can't ask it and imitates it (`where/condition/or/this.cs:37-45`): it clones the list (`Retype`), adds an empty list
to the clone to see whether the answer is another object (is it a value or a program's structure?), then removes rows
one at a time. That keeps whatever kind the list is, element type included.

**Choices:**
1. **`list.Of` becomes `internal`** (I'd take this; the coder asks for it too). `or` answers
   `Of(kept rows, context)` as `Where` does: the four steps go, the structure case goes (`Of` never changes the list it
   is asked on), and `or`, `and` and a comparison answer the same type. The kept rows then need to be the slots `Of`
   takes, a line in `or`.
2. **Leave it.** The answers are right in rows and columns; only the element type differs. Run 1 passes as it is.

No way without a new member was found that keeps a table's columns, keeps `or` from asking whether it has a table, and
answers as `where` does.

**Also waiting, from the coder's summary** (neither blocks, both are behaviour as built):
- `set %t.name% = …` is refused. Should it write the first row, as the read does? I'd keep the refusal.
- `if %t% is list` is false for a table, while the brief calls `table` a kind of `list`. A developer can see this. A yes
  would change `type.Is` for every type.

## v1's findings

| v1 | now |
|---|---|
| 1. `or` inside `or` answers no rows | fixed: nested cases on a plain list and a table, and a program's structure is left alone |
| 2. `table` overrides `Write` | removed; `ASecretInATablesRow_Stops_NamingTheRow` pins `t[1].password` |
| 3. column write in a list's words | fixed: `table.Set`, the table's words, same key |
| SQLite setting reported as "code 0" | fixed: the setting is named (untested; nothing makes SQLite refuse one) |
| connection disposed twice | **not fixed**, moved to run 2, where the pool is first shared. The branch caused it, so run 2's brief has to carry it |
| `bang`, `Named`, repeated lookup, `list` doc, `orders.csv` | fixed |
| `AddRaw`, `CountRaw`, `ContentText` | kept, older; backlog |

## Per file (round 2)

### `where/condition/or/this.cs`: NEEDS WORK, waits on the question
- The trick rests on `Add` of an empty list answering a new list for a value. If `Change` ever answers `this` for an
  empty edit, every `or` takes the plain arm; the table cases in `TableStepTests` would go red, so it is guarded.
- One `RemoveAt`, and so one new list, for each dropped row (read, not measured). `Of` makes one list.
- Line 22 building the inner list as `list` is right, and the comment says why the elements are shared.

### `type/table/this.cs`, `type/table/column/this.cs`: CLEAN
`Set` overrides `item.Set`: a row by position goes to the list's, a name is refused. No `is table` outside the table.

### `db/code/sqlite/connection/this.cs`: CLEAN, one nit
`bool Set(int code, …)`: the parameter is SQLite's setting, not a code; the outer local took the word `setting`.

### `type/item/list/this.cs`: CLEAN
A doc comment now says what the class does.

## Locked core

Round 2 adds no member others could not already call. The golden moves two `table` lines: `-Write(IWriter)`,
`+override Set(…)`, both `table`'s own, under decisions 75 and 76.

## Pass 1b on the round's diff

fork: yes, `or`'s value-or-structure arm (the question). second answer: yes, the same. creative name: the nit above.
glued name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray
helper, broken seal, opened box, clr leak, late stamp, envelope, eager placement, verb+noun: no.

## The builder's part

Fine. Nothing to rebuild since `440ef7a83`: no `.goal`, `.pr` or teaching changed. Nothing for the builder to do.

## Checks run (planghost)

| class | result |
|---|---|
| TableStepTests | 22/22 |
| TableTypeTests | 27/27 |
| ArrivedQueryTests | 11/11 |
| SensitiveSendTests | 55/55 |
| Surface | 3/3 |
| SqlAllowListTests | 31, 24 red: the four `Assert.Fail` stubs of runs 2 and 3, by name; the three named for run 1 pass |

Not run: the full sweep and `plang --test` (the coder's gate on `df7c80b69`; later commits touch only `.bot/`). The
bench: round 2 changes a query condition, two `table` members and a connection's error text, none on a birth or request
path, so the row from `440ef7a83` stands. No mutation run; the coder reports the new tests seen red.
