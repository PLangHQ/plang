# schema v7: stage 2, parts 2 and 3 (c594022d6 to dca1d2d7c), decisions 81 to 92

**Verdict: NEEDS WORK.** Two parts that apply to one value don't put their fields together, and what was sent is lost
(1). Read at the end state. 94's two holes are ruled and not repeated here. Probes used no key, mutations were made in a
throwaway worktree; all gone.

## Whose decision is it

### 1. The walk puts two parts' fields together itself, and the later one wins (major)
```
properties: {k: {type: string}}
anyOf: [ {properties: {x: {type: object, properties: {a: {type: string}}}}} ]
if: {properties: {k: {const: "1"}}}
then: {properties: {x: {type: object, properties: {b: {type: string}}}}}
```
`{k: "1", x: {a: "A", b: "B"}}` is made `{k: "1", x: {b: "B"}}`. **`a` is gone, and nothing says so.** The same for rows:
`x: [{a, b}]` keeps only `b`. By the same line a field one part makes a date and a later one a text stays a text (read,
not run).

`make.With` sets `entries[name] = entry` and `return new list(rows…)`. Putting two schemas together is `whole`'s job, and
it does it all the way down; `make.With` and `Named` are a second answer to the same question (pattern 12), with their own
field list and their own cache (one dictionary for both, under keys that mean different things).
**Root:** settle which parts apply, then make the value once by the one schema for that set of them. Then `With` and
`Named` go.

### 2. A kept answer is kept by the object, and a C# dictionary makes a new one at each ask (major, not reached from outside)
Two options of an `anyOf` that both walk `child`, a `$ref` to itself:

| the value is | 14 deep | 18 deep |
|---|---|---|
| a file, json's text, a step's literal, built of variables, a `JsonElement` | 4 to 65 ms | 3 to 42 ms |
| C# dictionaries | 4.9 s, 456 MB | **34 s, 7.5 GB** |

With no `anyOf`, C# dictionaries 18 deep take 4 ms. `dict.Slot` makes a fresh value of a nested C# one at every read
("never cached back"), so `Fit`'s key never meets it again. I found no way such a value comes from outside; a module or
code that hands C# dictionaries would. The key should be what the dict holds, or the walk should read each child once.

### Small
- `schema.Written` keeps each field's default as the `Data` the first reader made, with that reader's context, on a schema
  every app shares, and a later read asks it (`whole.Made`). A schema "made once and never changed" holds what only its
  reading needs. Read, not run.
- `Reader.Format` takes the image's rule as `type.Schema?.Rule[0]`: whatever `field.Of` happens to put first.
- `if: {required: ["card"]}` (and in `not`, `then`) is refused when nothing declares `card`, a usual json schema way to
  ask whether a field was sent. Refused by name; is it meant?

## The architect's four
1. **Can a value that doesn't fit be answered as one that does?** No. A problem is dropped only when its field is told
   already, so the whole is refused anyway; `not` and `if` count a walk's own problems, and the key holds type, value and
   place.
2. **Time and memory for chosen data**, Release, load 30. Linear in rows everywhere:

| | 10,000 rows | 40,000 rows |
|---|---|---|
| no choice | 0.3 s, 28 MB allocated, +15 MB held | 1.1 s, 109 MB, +46 MB |
| `anyOf`, the first option fails | 1.4 s, 91 MB, +24 MB | 2.5 s, 356 MB, +85 MB |
| `anyOf` in `anyOf` | 2.1 s, 241 MB, +39 MB | 4.8 s, 959 MB, +160 MB |
| 12 `if`s, each row another set of them | 6.1 s, 892 MB, +162 MB | 20 s, 3.6 GB, +632 MB |

   The `if`s cost: rows of 24 fields that all match all twelve take 1.7 times as long and 4.7 times the bytes of the same
   fields said outright. One dict with 400 `if`s that all apply: 0.6 s. No stall, but 12 `if`s cost about 90 KB a row; finding 1's
   fix (one walk by one schema) would take most of it away.
3. **A part's own walk.** No message shows a secret. A `const` or a `maxLength` on a secret compares its characters, and
   the answer ("otp is required") tells which way it went: the file asks for that.
4. **`Is` and `Equals`** go by the file (`Said`), so two values with different parts have equal types. After 94,
   `%a!type% == %b!type%` can be true while `as` each makes another thing.

## Cost of a schema with none of the new words
10,000 rows of 5 texts, A B A B against d48ecb1b5, no tiered PGO: **13 B a field less** (1,317 → 1,304), with `minLength`
and `pattern` alike. Times are noise at this load. `Tools/Bench/run.sh` not run (59: at the branch's end).

## Mutations
16, `Schema*` tests (124 red before any). 10 caught: the kept answers, `not`, the `if` on a field already wrong, the rules'
turns, 1,000, what is only asked, null among parts, `additionalProperties` told once, the kept `with`, `Said`.

| Survives | what nothing asks |
|---|---|
| a sent null on a nullable field gets the default for a part | a part that asks about that null |
| the part's field over one it only knows is there | a typed field a part only requires |
| `anyOf` says "must fit one of these" though a field is told already | 92's "told once" |
| the same, when what is wrong is wrong whichever it is | the shared problem told alone |
| `dependentRequired` tells a field told already | told once |
| the kept answer's key without the place | one value at two places |

## Shape smells
Yes: **second answer** (1). `nullable` is now in `property.Nullable`, `schema.Nullable` and `Written`, the third only for
reading. No new one found for the others. `ObpScan` not run.

## Gates (dca1d2d7c)
- C#: Modules 130 red of 4243: rows of stages 3 to 8, the two waiting for Ingi (S35a), `ATeachingFileThatCantBeRead…`,
  S207a (waits for stage 5); S217b and S219b timed out under load and pass alone. Wire 1: the surface golden's `.details`
  line (88). Types, Data, Generator, Runtime green.
- plang: 368 pass, 2 fail (`ItsTypeEqualsItsName`, `EachRowIsAnOrder`, both known), 11 stale (later stages' tests).
- Not run: the live llm, each commit alone, an http answer (its body is read by the same json reader as a file's).

## Ahead of this review, fixed
Reading `$defs` that combine each other never ended and the walk over parts was exponential (e98c9cff4); b647704ef ends
both, and refuses over 1,000 sets (87), which is quick and enough. v6's finding 1 is fixed (9e9f4a756) and 3 is too.
