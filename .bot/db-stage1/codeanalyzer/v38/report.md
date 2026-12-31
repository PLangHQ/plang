# v38: events on tables — FAIL, for the coder

Code `9413053d70`. The builder's part holds (the 14 `.pr` files bind the table, column and data source each step names);
everything below is the coder's. All behaviour below was run with a throwaway C# test, since removed.

The patterns the branch follows: one door (202), a choice on the element (`IRefusing`), the value answers (`Has`), saved
data maps by a view and its tags. The findings are by pattern.

## 1. Saved data maps by its tags: a restored event loses its data source (major)

`PLang/app/module/db/table/this.cs:21-24` stores `Name` alone; `Source` has no tag, and `Create` at `:71` answers
`new(name, null, [], …)`, the table of **every** data source.

Run: bind `after insert` on `%!db.source["shop"].table["items"]%`, save the run, unbind, restore.

- before the save, an insert in `data` starts nothing;
- after the restore, an insert in `data` starts the goal, and it is handed `data`'s rows.

So a goal bound to one database is handed another's rows, and a `before` guard of one blocks them all. A column is the
same, through its table (`column/this.cs:68-72`). `AnEventOnAColumn_ComesBackWithTheSavedRun` has no data source, so it
is green.

Fix: the table keeps the name Setup writes for its data source (`[Store]`), and a restored one is that source's table.
One with no data source still restores to every one. Test: the saved-run test on `shop`, with a write in `data` that
must say nothing.

## 2. One question, on the element: moments that bind and never run (major)

Binds with success and never runs:

- `%!db.table["items"].on.start%`, `.on.create%`, `.on.error%`
- `%!db.table["items"].column["name"].on.start%`

`db.source` and the data sources refuse every moment (`IRefusing`); a table has no `Refused`, and a column refuses only
a computed one before an update. Same shape, two more sites. The coder reported it in v42.

Fix: the table refuses what isn't insert, update, delete, select; the column what isn't update, select, and still the
computed one before an update.

## 3. `on.event`'s build refuses a goal that isn't built yet (major, a regression)

`PLang/app/module/on/event.cs:49`, `if (!reached.Success) return reached;`. A `.goal` with no `.pr` answers
`GoalNotBuilt`, so `- before goal Process, call Log` fails when `Process` is built later, as on a first build:

`on.event: Goal /Process.goal isn't built; run plang build`

Before the branch this was the warning `EventUnreached`, and the step was saved. I ran the action's `Build`, not a whole
`plang build`.

The brief's "an error on the way refuses the step" was for a table or column that isn't there. Fix: `GoalNotBuilt` stays
the warning. A missing table, column, data source or moment name must still refuse.

## 4. No test for "the tables changed, look again"

`code/sqlite/this.cs:250` and `:335` (`IsStale … continue`). `EventTests` alters tables only in Setup, so no test changes
them between the look and the run. It works: a `before insert` goal that sleeps while raw SQLite adds a column gives the
row with the new column, the before event run once. Only another program can reach it (`alter` is Setup's). A test of
that shape is wanted: without the two lines a step returns `DatabaseBusy`, or nothing, where it should run.

## 5. Second answer: `db/event/this.cs`

`_event.Items().Any(…)` is written seven times (`:46, :54, :63, :148, :149, :152`), and `Is` has four overloads, one of
them a string compare (`:156`, a stray helper). `Has`, `IsAfter`, `IsBefore`, `Bound` and `Is` ask one thing: is an
event bound on X, for this moment, on this side. One member asks it. It must still make nothing when nothing is bound.
A new file of the branch, so it is fixed here; no behaviour changes.

## Bench, planghost (i5-11300H), db part, load 2.4

A = `8cb852d8a` (before the events), B = `9413053d70`, run one after the other. Rows are in `Tools/Bench/record.md`.

| | A | B (two runs) |
|---|---|---|
| Insert, a step | 84.5 us, 38.7 KB | 89.1 / 90.1 us, 38.8 KB |
| Select one | 37.6 us, 14.8 KB | 38.3 / 39.0 us, 14.8 KB |
| Loop, 10,000 | 401.3 MB | 401.6 MB |
| Request | 209.2 KB | 209.8 KB |
| **One open database holds** | **16.8 KB** | **18.1 / 18.1 KB** |
| First write, new user | 402.5 KB | 406.1 KB |

- Against the last planghost row (`5879aade8`) insert and select are level or lower, in time and bytes.
- **Holds +1.3 KB** for each open database with nothing listening. It has read 16.0–16.3 in every row before the merge.
  Not taken apart. The candidates are the fields a kept statement gained (`_cell`, `Act`, `Version`, `_table`), the
  `bool` in the cache's key, and the connection's `_hook` and `_running`; they don't obviously add to 1.3 KB. Coder:
  say which part it is, and drop it or give the reason.
- About +100 bytes a step (the coder measured 32–160): the state machines of `Do`, `Read` and `Write` hold `@event`,
  `hook` and `turn`. Small; named so it is decided, not missed.
- At once read 1,765 a second in the first B run and 3,154 in the second, against A's 3,601. Older rows go down to 2,247.
  Not a finding.

## For security

- `insert or replace` in the goal of a `before delete` on the same table: **run, and stopped** (`DeleteGuarded`, both
  rows stay). v41 had only read it.
- Finding 1 is in its area.

## For the architect (not fixed here, not run)

- A table's plang form writes its rows without what they were, so a run saved inside an `after` event's goal would go
  on with `%!data!old%` empty. Read from `type/table/this.cs`, not run.

## OBP and locked core

The shape smells were run on the new files; 5 is what hit. Core: a private method in `module`'s `Get` (202, 208),
internal members on `table`, `row` and its columns, `%x!old%` (207), four types pinned in the surface golden. No
unapproved addition seen.
