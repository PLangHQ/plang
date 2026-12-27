# v19: c2efe27f0, f757c8f17, aa0319bf2, 49c209039 — FAIL

Two findings, both run. Everything else these commits set out to fix holds.

## Findings

### 1. c2efe27f0: a write now drops a nested field and says nothing (112 (1))

```json
{ "type": "object",
  "properties": { "k": {"type": "string"},
                  "a": {"type": "object", "properties": {"p": {"type": "object"}}} },
  "if": {"properties": {"k": {"const": "1"}}, "required": ["k"]},
  "then": {},
  "else": {"properties": {"a": {"type": "object", "properties": {
      "r": {"type": "integer"},
      "p": {"type": "object", "properties": {"p": {"type": "string"}}}}}}} }
```

`%form%` is made from `{k: "1"}`, then `set %form.a% = {r: 7, p: {q: "x"}}`:

| | result |
|---|---|
| `as` of the whole with the value in | `{k: 1, a: {p: {q: x}}}` |
| the write at d4bef1c9a (parent) | refused: "a.r would be lost: only a part of the schema that doesn't apply has it" |
| the write at 81e1c2b64 | taken: `{k: 1, a: {p: {}, r: 7}}`, and `p.q` is gone |

- Cause, by reading `make.Set`: the answer of the parts that apply loses `a.r`, which a part names, so the next answer is asked. The `else`'s answer keeps `a.r` and drops `a.p.q`. `known` counts only named places, and no part names `p.q`, so it is taken.
- `p` is an object with no fields: `as` keeps all of it, and so did every part that applies.
- Found by the random files (seeds 1377, 4187, 4391, 4746 agreed with `as` at the parent and lose a field now). Reduced from 4391.
- What it has to hold: an answer from a part that doesn't apply is not taken when it lacks something the applying answer has. Refusing, as the parent did, is enough.

### 2. 49c209039: a body nested 63 deep is saved to a file that can't be read

`application/json` body of 63 arrays (or objects), unread, `file.save` to `x.plang`, `file.read`:

| depth | parent d4bef1c9a | 81e1c2b64 |
|---|---|---|
| 62 | ok | ok |
| 63 | save stops, ValueTooDeep | **saves; read back DataHashMismatch** |
| 64 | save stops, ValueTooDeep | ok |

Only the `.plang` file; a snapshot holds it. By guess, not traced: the file writes the value raw at 63, and the hash is taken one level deeper, where it becomes the quoted string. The commit's own rule (141) is that such a body is kept as it came. Worth a test at exactly the edge, both shapes.

## c2efe27f0, the rest

- v16 finding 1 (exponential load): fixed. 12 to 40 such files answer SchemaInvalid, 10 to 13 MB, about 1 s (parent: 64 MB at 12, a crash at 14 and 16, over time at 24 and 40).
- v16 finding 2 (`anyOf` under a `then` that applies): fixed, all four variants. v16 finding 3 (refused though `as` keeps all): gone.
- `first.Made!`: by reading it needs an answer with nothing made and no problem told; none in 5,000 seeds.
- The limit: agreed, no real file comes near 1,000. 50 and 250 country `if`s, 2,000 rows, `allOf` of 1,100 parts and 500 object fields under one `then` load. Refused where the parent loaded: 999 object fields under one `then`, and 600 independent `if`s (43 s there).
- http: every content type that names a goal is refused now (`application/x+pr`, `text/html+pr`, `plang-goal; charset=utf-8`, …); all of them ran at the parent. By reading, not run: a `code.load` type with `Store = true` is refused too; one without is its author's choice.
- The `@schema` half of `IsRow`: gone.

## f757c8f17

Holds. Seeds 2500 to 5000: no ServiceError left (6 before). `order.schema.json` of my early note loads.

## aa0319bf2

- Broken, empty, whitespace, byte-order mark, two values, `NaN`, a lone surrogate: kept in a `.plang` file and a snapshot, and answer the same error when read. At the parent the save stopped, and the snapshot threw a raw `JsonReaderException`.
- The space around a body: `DataHashMismatch` on the file at the parent, the same value now.
- A sender and the two forms: a string under `{item, json}` is always characters, parsed by the reader. A json string parses to its text, broken characters to the error. They don't read alike.
- Cost of a 6.7 MB body per save: good json 78 MB, was 109. Broken json 141 MB (it was an error before).
- `null` comes back as `item null`, before and after. Not this commit's.

## A write against `as` of what `%form%` holds (139)

5,000 files at 81e1c2b64: 18,703 writes taken, 5,359 refused. They differ far more often than the long run against what was sent showed, and the parent differs the same way or more. Sorted by kind, examples read, not every case:

| kind | count | read as |
|---|---|---|
| refused, no part names the field | 2,725 | `as` leaves it out |
| `as` drops the written field, the write keeps it | 1,290 | 139 |
| both keep it, different inside | 1,565 | options of `anyOf` or `if` trade fields and types (106) |
| refused though the field is named, `as` takes | 1,040 | mostly `as` dropping it |
| taken though `as` refuses | 82 | another part takes it (106) |
| another field differs | 22 | `as` drops one the taken option doesn't name (139) |
| the write lacks or changes something `as` keeps | 19 | finding 1 and its like (24 at the parent) |

So "anything else is a finding" can't be read off the counts. If the architect means a write and `as` to agree beyond 106 and 139, say which kind, and I'll reduce it.

Also seen, older than these commits and the same at the parent: a list holding a read body 55 to 64 deep stops the save with ValueTooDeep, and so does signing it first.

## Gate

At f91328532 (includes stage 5's first commit): Modules 122 red of 5,074, Runtime, Data, Types, Wire and Generator green; plang --test 381 of 389, the two known fails, 5 stale, 1 skipped. Against c21b30d14 one test is newly red, `S807_SetAgainToTheSchema_TheSchemaIsAsked`: a stage 8 row, not built, red at 173aedec4 too and green in my c21b30d14 run only (not traced). 35 rows went green (S525, S524, S212ad, S432, S523, S801, S812).

## Not done

- Tools/Bench: not run. None of the four touches a birth or a request path; I run it on stage 5's commit (v20).
- ba74a6573 (the test designer's tests): run in the gate, not reviewed line by line.

