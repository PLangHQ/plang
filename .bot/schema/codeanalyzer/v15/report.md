# v15: 112, 113, 114 at 173aedec4 — FAIL

## Findings

### 1. An `anyOf` field loses its option's name when the file asks inside it (new, `item/rule/asked.cs`)
`whole.IsOnlyChoice` (`schema/whole/this.cs:143`) asks that every rule `Names`. `asked` does not.

| file, field `pet: anyOf cat, dog` | `%form.pet!type%` at HEAD |
|---|---|
| no `if` | cat / dog |
| an `if`, or a `then`'s `not`, that asks inside `pet` | **dict** |

The same after a write. With `asked` not counted (tried as a probe edit, reverted) the names are back.
- **Pattern:** one question, one answer, on the element. "Are you only a choice" is being asked of each rule as `Names`; `asked` is a rule that only keeps names and has no say in it.
- **Fix:** `asked` must not count against the choice. Not `rule.Asks != null`, which would also take in `not`.
- **Test:** an `anyOf` field with an `if` asking inside it, `%x.pet!type%` / `is cat`.

### 2. `+plang` gets past "an unsigned request takes no plang answer" (`module/http/code/Default.cs:471`, `:639`)
Signature checking is the same for every spelling: tampered gives DataHashMismatch and unsigned content UnsignedPlang,
in a good answer and in a refused one. Sending signs both the same. The difference:

| answer type, request `Unsigned=true`, signed answer | |
|---|---|
| `application/plang`, `application/plang+json` | stops, UnsignedPlang |
| `application/x+plang`, `text/html+plang`, `APPLICATION/X+PLANG` | **taken** |

Both lines decide on the MIME text while `type.list.Mime` (new with `+suffix`) decides the format. By reading, not probed:
at `:639` a `+plang` stream also goes to `StreamLines`, raw lines with nothing verified, not `StreamPlang`.
- **Pattern:** one question, one answer. "Is this plang" is answered twice.
- **Fix:** ask the format `Mime(contentType)` answers, at both lines.
- A refused answer never applied this rule (`ReadErrorResponse` doesn't look at `unsigned`): an unsigned request can
  read a signed plang body from a 4xx. By reading. Say if that is meant.

### 3. A write is refused, with a false sentence, for a name no part has
```
file: a = {q}          if k == "1" then a = {q}, additionalProperties: false
sent: k "2", a {q, p}  as  -> a {q}              (p left out)
%form.a% = {q, p}      refused: "a.p would be lost: only a part of the schema that doesn't apply has it"
```
No part has `p`. The same file without `additionalProperties: false` takes the write and leaves `p` out, as `as` does
(112 (1): a write keeps what `as` would keep). The fuzz's "refused, yet made at once" (16 of 2,500 seeds; one sample is
printed, this shape) is this.
- **Cause (checked):** `make:167` counts a name any candidate *refused* as a name that is known. The closed part refuses
  `p`, so `p` is "known", no answer has it, and `Lost` says a part has it.
- **Fix:** not removing the clause: without it the refusal goes, but `AFieldThePartThatAppliesRefuses_IsNotLeftOutQuietly`
  turns red. Count the refusals of the answer with the parts that apply (`asked[0]`), not a part's that doesn't.

### Not findings
- The 19 "again differs" are all printed as the anyOf case already ruled (106). One sample is printed.
- No write lost a name quietly in 2,500 seeds (12,106 made, 9,469 written).

## The shape of `schema/make` (707 lines, from 572)

| member | it answers about | where |
|---|---|---|
| `Every(types)` | a schema: itself, its parts, what its rules only ask | `schema.@this`, beside `Parts()` |
| `IsAsked(said, name)` | a schema: may a part turn on this field | `schema.@this` (`schema.Asks(name)`); `make` stops reading `rule.Asks/Names/Parts` |
| `IsAny(type)` | a schema: no fields said, any name taken | `schema.@this`, one answer: `make:108`, `whole:210-215` and `whole:143` ask pieces of it separately |
| `Says(field)` | a property | `type.property` is locked; as `schema.Says(name)` it stays in the branch's own type |
| `Named(types, item, place)` | a walk over a value against types | stays in `make`. It picks list or not by `type.Name == "list"` where `whole` asks `Element(type)` |
| `Keeps`, `IsKept`, `Lost`, `AsSent` | two values, and `make`'s own problems and writes | stay. `Keeps` on the value would need a virtual on `item` (locked) |

Pattern: **one question, one answer, on the element**. None of this needs a new member on `type`. Not blocking.

`decider.exchange`: fine. `Sum` and `Of` are small helpers about usage and a dict; a nit.

## Cost, 10,000 rows, bytes a row (Release, TieredPGO=0; load 23-33, so times are left out)

| case | v13 (a0bd8154a) | 173aedec4 |
|---|---|---|
| only the file says it | 7,120 | 7,248 |
| `then` says more, applies | 21,361 | 10,075 |
| same, rows without the new field | 19,289 | 8,915 |
| `then` does not apply yet, takes it | 24,279 | 14,555 |
| `then` does not apply, rows without it | 14,806 | 8,912 |
| no answer keeps all, refused | 33,911 | 46,380 |

Much cheaper where it was dear. The refusal is 37% dearer, on the refusing path only.

## "%request% is not set"
Not reproduced: `SchemaWriteEdgeTests` 122 runs, two processes at a time, load 25-50, plus the gate. The only reds in
them were its two expected ones. One binary, never rebuilt during the loop. I found no cause, so I don't call it either
a setup fault or a race.

## Gate (C# sweep, `plang --test`, no key)
Modules 105 red, Wire 1, the other four green. plang: 385, 376 pass, 2 known fails, 6 stale, 1 skipped.
The reds that are new since v14 are tests written ahead of 115 (empty reads, `error.detail`, the build's misspelt
fields) by name and by the reasons I read; S308j waits for Ingi.

## Deletion test
Schema tests, 76 red at base.
- `IsAsked` always false: **nothing fails.** It decides whether the written value is read again before the parts are
  asked about it (`Settle(..., isMade:)`). Either a write needs that (text "9" to a field an `if` compares with 9) and
  has no test, or the method goes. The test or the removal is the coder's.
- `Says` always true: only the byte pin `S308n` fails, so it is a cost guard and pinned as one.

## Verdict: NEEDS WORK
1 and 2 are new with this round; 3 goes against 112 (1).
