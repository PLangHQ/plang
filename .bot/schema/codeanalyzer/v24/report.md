# v24: a7ae1ac79 and 73ecf913a. FAIL: a snapshot loses lists of text

## 1. A kept list or dict of text is unreadable or changed after a snapshot (new in 73ecf913a)

Where the rows' type says something of them (`maxLength`, `enum`, `pattern`), a snapshot writes text rows bare
(`"value":["a","b"]`), and `make.Entry` (`type/schema/make/this.cs`) reads them wrong. `reader.RawValue()` of a string is its
content without the quotes (`kind/json/reader.cs:158`), and `Entry` then parses those characters as json:

| row sent | after a snapshot |
|---|---|
| `"a"` (maxLength, enum; list and dict) | `MaterializeFailed`, "'a' is an invalid start of a value" |
| `"5"`, `"true"`, `"{}"` | `MaterializeFailed`, "expected a string, got Number / StartObject" |
| `"{\"type\":{\"name\":\"text\"},\"value\":\"OTHER\"}"` | **reads as `OTHER`, no error** |
| `"{\"@schema\":\"data\",…,\"value\":\"OTHER\"}"` | **reads as `OTHER`, no error** |

The last two: a caller's text replaces itself with a value that was never checked. By reading, a record naming a type with a
schema of its own is kept as that type (`type.IsShaped && !type.Equals(row) ? data`), so the text picks its type too.

On 9b5621cc4 every row above reads back as sent. `store` reads right only because it writes these rows with their records.

**Fix, at the producer:** `Entry` decides by the token (`reader.Peek()`), not by `raw[0]`. Only an object token can be a record;
a string token is the text itself. A test with text rows through a snapshot: none of the 471 schema tests has one.

## 2. A row still holds the whole value: a closure

In `make.Kept`, the lambda `whole => whole.Field(key)…` and the local function `IsTold` share one compiler scope object, so
every `_part` holds `dict`, the whole value as read, with the characters of all its rows. It stays after the holder lets go.

One row of 2,000 in a form, its strings:

| | holder's slice | the closure's `dict` |
|---|---|---|
| not asked | 328,186 chars | 328,001 chars |
| asked | gone | 328,001 chars |

**Mutation (reverted):** with `IsTold` taking `dict` as a parameter so that nothing captures it, the second copy is gone in
store and snapshot, asked and not. Fix: keep `dict` out of any scope a `part` lambda is made in (a method of its own for the
lambda, not only a rewritten local function).

On the 6.6 MB of row 37: I did not reproduce that number, so I can't say this is all of it.

## 3. A `list of order` has a holder (153 (1) did not come about): WITHDRAWN

**Wrong.** A list of a file is written `{name: "list", kind: "order.schema.json"}` (`as list of order.schema.json`), not as an
array file and not as `list<order.schema.json>`. It has no holder: with S537 mended (e63fddf28) a row of it holds nothing extra
at 500 and 2,000, store and snapshot, and S537 passes in both. What follows measured an array file, which keeps its characters
until asked, as 153 (2) says (plus finding 2's second copy).

`list of order` is declared by a schema file (`{type: array, items: {$ref}}`); `list<order.schema.json>` is an unknown type.
So its type is an address, `Kept` makes a holder, and every row holds the whole slice until asked. **S537 is red on the tip in
both places:** one row of 2,000 holds 694 KB (store) and 286 KB (snapshot); the plain list holds nothing.

`Kept` opens no file, so it can't know there whether the file has parts that apply. Telling `list of order` apart needs that
known without opening (kept in what is written, or decided later); that is the architect's.

## 4. Smaller: a kept list of integer takes 1.5

`{type: array, items: {type: integer}}` under a field: fresh refuses 1.5 ("must be a whole number"), after a snapshot
`list.add` takes it. It refuses a word, as 152 says ("must be a number"). What is left of v22's finding 4, so older.

## The architect's other questions

- **Else read back as a row of its type:** null, rows with fields `type` and `value`, `text|number`, `object|text`,
  `object|object`, list and dict rows all read as fresh. Text is finding 1. A row with an error or properties: not tried.
- **`Source.Type` nested:** list of list, list of list of objects, dict of list, a list inside a row: never the outer one's.
- **`holder` at once:** 16 first asks, 200 times, on a form with a `then`: every one answers.
- **Cost per row under a `then` (2,000):** read and open 17.2 → 6.1 KB; first missing field 31 → 36 KB.
- `SchemaAddressTests` 194/194; `SchemaStoredTests` 275/277 (the two S537).
- Shape: `IsKept` and the repeated row-type lines are known (155). Nothing else to add.

## Verdict: FAIL (1, 2, 3), to the coder

## After c60575f54 (findings 1 and 2)

- **1 closed:** text rows read as sent from store and snapshot, a record-like text stays a text. Rows with a property read the same
  kept as fresh (object, text, number, `text|number`, `object|null`; list and dict). A row with an error: not tried.
- **2 closed:** no row holds the `dict` any more. `list of order` and `dict of order` hold nothing extra; a form, an array file, a
  dict file and a dict in a form hold the one slice until asked.
- **A list in an object in a form holds two** until asked: the object's slice (its own holder) and the form's (194,110 and
  194,207 chars, 2,000 rows, store). One per level of nesting. Both go at the first ask.
- `SchemaAddressTests` 211/211; `SchemaStoredTests` 339/341, the two S540 "a field" (finding 4, the coder's next commit).
