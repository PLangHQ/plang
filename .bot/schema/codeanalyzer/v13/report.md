# schema v13: the write fix and "what isn't there" (76462bcf4, a0bd8154a)

**Verdict: NEEDS WORK.** v12 is fixed. Two names are still lost quietly (1, 2). Probes and a fuzz in throwaway worktrees,
made-up values, Release for the numbers.

## Findings

### 1. A write can't use "the file says nothing of this name" as an answer (major, run)
```json
{ "type": "object",
  "if": { "properties": { "kind": { "const": "card" } }, "required": ["kind"] },
  "then": { "properties": { "details": { "type": "object", "properties": { "number": { "type": "string" } } } } } }
```
No field outside `then`. `%form%` is `{kind: "cash"}`:

| `details` | `set %form% = … as` keeps | `set %form.details% = …` |
|---|---|---|
| `{note: "keep me"}` | `{note: keep me}` | **`{}`**, nothing said |
| `{number: 7, note: "keep me"}` | both | **`{number: 7}`** |
| `"cash"` | `cash` | **refused**, "details must be an object of fields" |

`then` doesn't apply, so nothing limits `details`. In the loop (`type/schema/make/this.cs:138-150`) an answer with no field of
that name is skipped (`Field(name) … continue`), so only the part that doesn't apply answers, and what it drops counts as
named by nobody. A file with no fields takes any name; that answer should be the value as sent. Also seen with an `anyOf`
that has an empty option. The same on 92cdcd0d4, so older than these commits.

### 2. A field named only by an `if` or a `not` inside a part's field is dropped (major, run)
103 (4) holds for the file's own field and not one level down:

| `a` is `{r}`, and … | `{r: 7, q: "2"}` is made |
|---|---|
| the file's `a` has `not q = "1"` | `{r: 7, q: 2}` |
| a `then`'s `a` has that `not` | **`{r: 7}`** |
| an `anyOf` option's `a` has it | **`{r: 7}`** |
| a `then`'s `a` has `if q = "1" then r` | **`{r: 7}`**, and with `q: "1"` `{r: 7, q: 1}` |

The write `set %form.a% = {r: 8, q: "2"}` drops `q` in the same three. Whether `q` is kept turns on its value.
`whole.Of` asks only the top type's rules (`Ask(whole)`, `schema/whole/this.cs`); the field types put together in that call
are asked only at `End()`, which is the file's read. Ask those too.

### 3. What a write now costs where a part says something of the field (run)
`set %form.items% = %rows%`, 10,000 rows of 5 fields, Release, 92cdcd0d4 → a0bd8154a, bytes a row (time; load ~20, so
times are rough):

| | before | after |
|---|---|---|
| only the file says it | 7,120 (375 ms) | **7,120** (303) |
| a `then` says more, applies | 7,792 (472) | 21,361 (643) |
| same, rows without the new field | 7,120 (488) | 19,289 (774) |
| `then` doesn't apply yet, takes it | 7,792 (401) | 24,279 (811) |
| `then` doesn't apply, rows without it | 7,120 (280) | 14,806 (444) |
| no answer keeps all (refused) | 8,464, written (342) | 33,911 (897) |

Two to five times the bytes. `Within` builds a set of every place, as text, for what was sent and for each answer, also
when the first answer is the value unchanged. 103 allows a cost here; not blocking.

### 4. Older: a member written on a text or a number does nothing (note)
`set %t.nope% = 1` with `%t%` a text succeeds and `%t%` is as it was; so does `set %n.nope% = 1` on a number. Same on
92cdcd0d4.

## The architect's two
1. **Lost quietly or wrongly refused:** 1 and 2.
2. **Made again:** 12,106 random values through `as` twice (random files with `if`, `then`, `else`, `not`, `anyOf`, rows,
   one shape per place). **No file without `anyOf` differs.** 19 with `anyOf` do; the one I read is 106's known case (an
   option refused for a field the taken one doesn't name). It takes a top with no `properties`, which I don't think people
   write, but 1 makes me less sure of that.

## v12
Fixed: `exists` is false for all the paths I had; a failed method or index, and malformed json, stop with their own error;
the key from data is gone from the words (`%s[%k%]%`); the three messages name their field.

## Not here
Gate, mutations and bench: v14, with 3b4688f2d, 7aa82e9e4 and 3f8b77c0f.
