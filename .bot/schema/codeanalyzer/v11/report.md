# schema v11: 96, 97, 99 and stage 3 (f7a8a44d9)

**Verdict: NEEDS WORK.** The read side of 96 holds: your v7's case is gone and no order of parts changed a value or a
verdict. The write side drops what was written and says nothing (1, 2), and the order of rows changes what `is` answers
(3). Probes used no key, mutations ran in a throwaway worktree; all gone.

## Whose decision is it
Which parts apply to a value, and the one type they make, is `schema/whole`'s answer (96). A later write asks a second
one of its own (`make/this.cs:98-147`): the file's field type alone, else the parts one by one until one takes it.
That is pattern 12, and 1 and 2 are both it.

## Findings

### 1. A whole field written loses what only a part names (major, run)
`address` is the file's (`street`); a `then` says `address` has `state` too.

    made {country: "US", address: {street: "a", state: "CA"}}     both kept
    set %form.address% = {street: "b", state: "NY"}               ok, address is {street: "b"}

The same with an `anyOf` for the `then`, with the value from a variable, and for a list
(`set %form.items% = [{no: 4, note: "w"}]` → `[{no: 4}]`). `set %form.address.state%`, a row set and `list.add` keep it.
`make/this.cs:98`: `said.Field(name)` found the file's own, so no part is asked. 95 says the whole address can be set; it
does not say `state` goes.

### 2. A field two applying parts name is written as the first says (major, run)
    anyOf: x {a}      if k: then x {b}
    made {k: "1", x: {a: "A", b: "B"}}            both kept
    set %form.x% = {a: "C", b: "D"}               ok, x is {a: "C"}

v7's first finding, on the write (`make/this.cs:135-145`).

**Root for 1 and 2:** the type a write asks is the one type of all that say the field: the file's and those of the parts
that apply with the value in, put together by `whole`, as `as` does. "The first that takes it" then goes, and 8e is the
same question. A symptom fix (merging the dropped keys back) would be a third answer.

### 3. The order of rows changes what `is` answers (the architect's question: yes, run)
`whole.Of` keeps a type by the set of its parts (`whole/this.cs:85-86`); which of them is the value's name is not in it.
An `anyOf` option and a `then` that `$ref` one file give the very same type object when the schema beside them says
nothing else, so the sets are equal and the names differ.

    inner: anyOf [a, b];  if kind is "swap" then a, else b        rows: items anyOf [inner, {y, kind}]
    P = {x: "1", y: "2"}      Q = {y: "2", kind: "swap"}
    [P] and [P, Q]:   P is a, not b
    [Q, P]:           P is b, not a

Q is tried as `inner`, refused (no `x`), and taken by the other option; the type its try made is what P then gets. Both
orders are accepted. Fix: the key holds what names too, in the order `Said` takes it.

### 4. `set %n[0]% = 5` on a `list<number>` costs 2.9 times (minor, measured)
1,448 → 4,136 B for a number that is one already. 96 point 4 says it costs nothing. `list.SetAt` has the shortcut
(`IsRow`); the step's write goes `make.Write` → `Set(list, at, value)` (`make/this.cs:58`) past it.

### 5. An unchecked C# change keeps a schema that has no fields of its own (minor, run)
`{"type": "object", "if": {…k…}, "then": {a: integer}}`: `dict.Set("a", false, "x", context)` from C# leaves the value
shaped (`dict/this.cs:296`, `Property.Count: 0`). Row 11 and 43: a change nobody asked drops it. Steps are checked; this
is module code only.

## The architect's other points
- **Two parts that say `x`, read:** 1,400 values through every order of two or three random parts (rows, depth, `if`,
  `anyOf`, `allOf`): 481 fit, **none** differs in value or verdict. 36 differ only in words: a file refused either way
  names the two types in the parts' order.
- **Settling ends.** A part that leads back to itself is refused at load, by `$defs` and across two files.
- **A write that calls twice:** a refused write resolves an index key a third time to name the place
  (`variable/code/Index.cs`, `Place`). I found no method that answers differently each call, so no case.
- **99:** the coder's `S212r` tests are green. Not probed further.
- **12 `if`s and C# trees**, Release, A B against dca1d2d7c, load 18 to 30, so bytes are what to compare:

| rows | before | now |
|---|---|---|
| no choice, 40k | 113 MB | 113 MB |
| `anyOf`, first fails, 10k / 40k | 129 / 499 MB | 168 / 667 MB |
| `anyOf` in `anyOf`, 10k / 40k | 317 / 1,264 MB | 499 / 2,001 MB |
| 12 `if`s, 10k / 40k | 2,352 / 9,459 MB | 1,877 / 6,700 MB |
| 10k rows of 24 fields: said / by 12 `if`s | 335 / 3,241 MB | 330 / 1,534 MB |
| C# dicts 18 deep in an `anyOf` | 48 s, 8 GB | 8 ms, 0.6 MB |

  Held after is the same or less. `anyOf` pays 30 to 60% more for the one more look; the `if`s came down. No finding.
- **Writes**, Release, B each:

| | before `sensitive`, runtime2, before stage 3 | now |
|---|---|---|
| `%text%` / `%d.name%` / `%l[0]%` | 720 / 1,272 / 1,448 | the same |
| `%f.name%`, a plain text field of a schema | 1,328 | 4,968 |
| `%f.inner.a%` / `%f.nums[0]%` | 1,736 / 1,856 | 6,296 / 6,288 |
| `%n[0]%`, `list<number>` | 1,448 | 4,136 |

  Decision 29 stands: a plain member write is what it was. A checked write is 3 to 4 times an unchecked one; before stage
  3 it was not checked at all.
- **Bench** (birth, request; bytes; 07b5ee365 → f7a8a44d9): birth 53 → 53 KB, root 2,278 → 2,257 KB, request 244 → 246,
  held flat. Inside the bands. Times not read at load 15 to 28.

## One question, not counted
A field only an `if` reads is not a field of the value, so a second `as` takes the other side:
`if k is sent then {m} else {x}`: `{k: 2, m: 2}` is made `{m: 2}`, and `as` again makes that `{}`. `validate` (43) then
drops data on its second run. 96 (5) speaks of leaving it out; is this meant too?

## Gate on f7a8a44d9
- C#: Types, Data, Generator, Runtime green. Wire 1, the surface golden (waits Ingi). Modules 92 red (07b5ee365: 132);
  stage rows, and nothing newly red (the one name the two lists differ on is red on both when run alone).
- plang: 383, 373 pass, 4 fail (`ItsTypeEqualsItsName`, `EachRowIsAnOrder`, `AMissingFieldStops` stage 4,
  `AKeptUserIsStillOne` stage 5), 5 stale, 1 skipped.

## Mutations
6 on f7a8a44d9, `Schema*` (88 red before any). 2 caught: the write by what the file says, the parts' order in a write.

| Survives | what nothing asks |
|---|---|
| what is wrong outside is not handed to a nested `if` | 92's "a part asks neither side" one level down |
| the defaults are not filled before the parts are asked | **97 (1): a rule sees its schema's defaults** |
| `list` without its row shortcut | a byte pin; it is cost only |
| what a part says wrong is told though the field is told | 92's "told once" (v7 too) |
