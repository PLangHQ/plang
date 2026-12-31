# codeanalyzer v3 — db-stage1 run 1, round 3

**Verdict: PASS.** Judged `ef2e939bd`. Next: security and the tester, on all of run 1.

Patterns: one door (`list.Of` is now how `or` answers "some of my rows", as `Where`, `Sort`, `Unique`, `Flatten` and
`Group` do), one question one answer (`and`, `or` and a comparison answer the same type).

## `where/condition/or/this.cs`: CLEAN

The clone, the empty add, the `RemoveAt` loop and the structure's arm are gone; one list is made for the answer. A
program's structure needs no arm: `Of` never changes the list it is asked on, and `structure<T>` doesn't override it.

Two nits, neither blocks:
- `:37` `foreach (Data? element …)` then `element!`: the elements are never null, so the `?` and `!` say otherwise.
- `:40-41` are the two lines of `list`'s private `Answer`. Sharing them means opening a second member of `list`, which
  decision 98 rules out. Not worth a proposal.

## `type/item/list/this.cs`, `type/table/this.cs`: CLEAN

One word each: `Of` is `internal`, still virtual, and `table` overrides it. `Of` doesn't run `Admit`, so its callers must
pass only the list's own elements, as its doc says. The one caller outside `list` does.

## Does anybody else build "some of these rows" beside `Of`?

No. `Where`, `Sort`, `Unique`, `Flatten` and `Group` go through it. `reverse` answers through `Holding` (the same kind,
older and right for a table). `range` makes numbers, and `list.Value()` renders every row. Neither is a subset.

## Locked core

No new member. `list.Of` widened from `private protected` to `internal` (decision 98, Ingi: "Yes"). No other member
opened. `surface_golden.txt` didn't move, and `Surface` is green.

## Shape smells on the diff

glued name, creative name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw
hand-off, stray helper, broken seal, opened box, clr leak, late stamp, envelope, fork, eager placement, second answer,
verb+noun: no. v2's `fork` and `second answer` on `or` are gone.

## Tests

`OneRowOfAListOfDict_IsAPlainList_WhateverTheConditionIs` pins the three answering `list`. The coder reports the `or` case
seen red first.

| class (planghost) | result |
|---|---|
| TableStepTests | 25/25 |
| TableTypeTests | 27/27 |
| ArrivedQueryTests | 11/11 |
| Surface | 3/3 |

Not run: the full sweep and `plang --test` (the coder's gate on `a9ce50f64`; later commits touch only `.bot/`). The
allocation table in the coder's summary is theirs, not re-measured. No bench: a query condition is on no birth or request
path.

## Still open, for run 2

The pooled connection disposed twice is in `brief-run-2.md`.
