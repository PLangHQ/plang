# v16: the fixes of 118, with 115, 119, 120 — FAIL

## Findings

### 1. A schema of a few small files that have themselves in them takes the process down (new, `whole.Side`/`Sided`)
`s` has itself in `a` and `b`, and a `then` that says `a` is also `q1`. `q_i`'s `then` says `a` and `b` are `q_(i+1)`.
Which sides a field n steps down has can be any subset, and a type is put together for each.

| files | load |
|---|---|
| 5 | 2 MB |
| 9 | 6 MB |
| 11 | 17 MB |
| 13 | 64 MB, 2.3 s |
| 14 | 129 MB, 2.1 s |
| 15 | **stack overflow** in `whole.Default` (exit 134): no error, the process is gone |

Doubles per file. The files are made for it, and a developer writes schema files, not a sender. But nothing says no.
- **Fix:** a limit on the types one file puts together, answered as `SchemaInvalid` (as `schema.field.Deepest` does
  for nesting). `Default` walking by a list instead of by calling itself would only move the failure to memory.

Without the self-reference there is no growth of this kind: ten `if`s over one field give 10 parts and load in ms.

### 2. An `anyOf` field still goes by `dict` when an applying `then` says more of it (118 (1), row 12ab)
`pet: anyOf cat, dog`, `if k == "1"`:

| the `then` says of `pet` | k "1" (applies) | k "2" |
|---|---|---|
| a `not` naming `bark` | **dict** | cat |
| `lives: {maximum: 9}` | **dict** | cat |
| a new field `tag` | **dict** | cat |
| `type: object` | cat | cat |

Row 12ab says "the same with a `not` in a `then`". `AFieldThatIsOneOfTwo_…` has a `then` only under
`if required "nope"`, which never applies, so it is green. The `not` case was so in v15 too. An applying `if`/`not`
that only asks is fixed.
- **Test:** the same two arguments with a `then` that applies.

### 3. A small rest of the false refusal
The random test's "refused, yet made at once" is 2 of 2,500 (was 16). The sample: the applying `anyOf` option says
`a.p` is `{q}`, the other says `a.p` is any object; `set %form.a% = {p: {q, r}, r}` answers "a.p.r would be lost: only a
part of the schema that doesn't apply has it", where `as` of the whole takes it and leaves `r` out. No part names `r`
under `a.p`; the open one would only let it through. 112 (1) against 113's wording: yours to say which.

## Your other asks
- **119:** no name lost in 2,500 seeds (12,106 made, 9,485 written). The closed-field refusals are gone.
- **`then`/`else` field:** reads empty, also read alone and after a write. Its limits don't stop a write while it
  doesn't apply, nor while it does (121: the form's rule waits). A broken one is told once at `as`.
- **A name only an untaken `anyOf` option has** stops, also inside a `then`, applying or not.
- **`_side`, `_parts` (by reading):** `??=` assigns after `Through` has returned its whole local list. Two asking at once
  may both work it out; neither can see half of one. `Sided` changes only schemas its own `whole` made.
- **HTTP:** signature checked in `Decode`, at the read, before the response's facts are written, as before; tampered
  and unsigned content are refused. All five spellings behave alike (good, refused; the stream by the coder's tests,
  not probed by me). A refused answer to an **unsigned** request leaves nothing of its text in the message. A **signed**
  request refused with a plang body that fails its check still has that raw text in the message
  (`403 Forbidden: {"@schema":"signature",…`), as any content type's body is. Say if unverified plang text shouldn't.
- **`IsAsked`:** always false now turns `AWrite_ThatIsWrongWhereTheIfAsks_IsToldOnce(else, 9)` red.

## Cost, 10,000 rows, bytes a row (Release, TieredPGO=0)
| case | 173aedec4 | b0f7bc916 |
|---|---|---|
| only the file says it | 7,248 | 7,248 |
| `then` says more, applies | 10,075 | 10,076 |
| same, rows **without** the new field | 8,915 | 8,916 |
| `then` does not apply yet, takes it | 14,555 | 14,557 |
| `then` does not apply, rows **without** it | 8,912 | 8,912 |
| no answer keeps all, refused | 46,380 | 45,744 |

A row that lacks the field pays 8.9K against 7.2K for a plain one, unchanged by 115 (2). The bench is still for the
branch's end (59).

## Gate (no key)
Modules 94 red, Wire 1, the rest green. `plang --test`: 385, 376 pass, 2 known fails, 6 stale, 1 skipped.
New since 173aedec4: two `S428_…` rows (they read `%!error.detail%`, not on this branch) and
`S813_AStepInAGoalNothingCalls`, which fails alone on 173aedec4 too.

## Verdict: NEEDS WORK
1 is new; 2 is a ruled row not met.
