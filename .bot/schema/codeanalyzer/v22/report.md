# v22: f8deac430, stage 5's second commit. FAIL

A kept value does not behave as it did before it was kept. Under `if`/`then`/`else` or `anyOf`, list actions change it wrongly
with no error, and it takes values its file refuses.

## 1. Blocking, new: list actions run twice on a kept value (data is lost or doubled)

A file with rows, and a `then` or an `anyOf` that says more of them. `%form%` kept in the store or a snapshot, read as `%back%`:

| step on `%back.rows%` | fresh | kept |
|---|---|---|
| `list.add` `{q:"z"}` | one row added | **two** added |
| `list.add` a row the file refuses | refused | **taken, twice** |
| `list.reverse` | reversed | **unchanged** (reversed twice) |
| `list.remove` `{q:"a"}` of `[a, a, b]` | `[a, b]` | **`[b]`** |

Every step answers success. A file with no conditions behaves.

**Mechanism, confirmed by mutation:** `Variable.Change` writes the new list back and takes a stored object that isn't the one it
wrote as another writer's, so it makes the change again (`type/item/variable/this.cs:255-261`). `dict.Shaped`'s `make.Write`
branch (`type/item/dict/this.cs:53-54`) remakes what is written. With the branch off: one add, one row. The branch is needed
(S526's four rows go red without it), so it can't just be dropped. Fix at one of the two: what `Shaped` stores is the object it
was handed when that object fits, or `Change` tells a newer value by the binding, not by the object.

No test adds to, removes from or reorders a list inside a kept value.

## 2. Blocking, new: a kept value takes a write its file refuses, with no error

`a.q` is a text; an `else`, a `then` or an `anyOf` option adds `maxLength: 2`.

| `%x.a.q% = "long"` | fresh | store | snapshot |
|---|---|---|---|
| `else`, `then`, `anyOf` | refused | **taken** | **taken** |
| `allOf` | refused | refused | refused |

The same for a row: `%back.rows[0].p% = "long"`.

- **S526_AWriteInsideAnObjectThatAnOptionSaysMoreOf passes only because of its first write.** With its own file, `"abcd"`
  asked first is taken (store and snapshot). Asked after `"abc"` it is refused. The row needs a case with no write before it.
- **146 doesn't cover it.** 146 is the `anyOf` case, excused as "never silent"; this is silent, and is in `if`/`then`/`else` too.
- By reading, not proved: the object handed out of a kept value has the file's type only, and `Schema.Is`
  (`type/schema/this.cs:162-165`) answers yes for the put-together field by place, though it says more (142.2).

## 3. Older (on 0a3f16147 too), and I missed it before: a whole object written into a field isn't checked

`%form.a% = {q: "long"}` is taken under `then`, `else` and `anyOf`, **fresh**, with the `then` applying. `as` on the result
refuses it ("a.q must have at most 2 characters"). `allOf` refuses the write. Not 148(3), which is a file that is only an
`anyOf`; not 112, which is a `then` that doesn't apply.

## 4. Known from 148, with what it costs

- A kept `list<number>` or `list<text>` takes anything: `list.add` of `"word"` into integers and of a dict into texts, and
  `list.set` of `"word"`, all succeed (they are `list` once opened).
- `set %y% = %back% as text` answers `TypeConversionFailed: the schema at /door.schema.json# is asked before it is opened`.
  `text` belongs beside `list`, `path`, `image`, `file`, `url` in 148(1) and row 32.

## 5. What held

- **Who can make plang open a file:** nothing outside the app. `..`, `//`, a full path, a symlinked file and folder, `file://`
  and `http://` in a snapshot's address each answer `SchemaUnread` or `NotFound`, with no file content.
- 32 first asks at once on one kept value: all answer. (A sub app over the same folder: by reading only.)
- Random files: nothing threw on a write, `as` of a kept value matched fresh on every one, and reading and writing it out
  were equal in all four ways (store, snapshot, unread, kept twice).

## 6. Cost (one value of three fields, an object and two rows; bytes, under load)

| a store read | plain dict | with a schema |
|---|---|---|
| unread | 21,177 | 69,156 |
| and a held field | 21,545 | 68,898 |
| and a missing field | 21,569 | 82,647 |

148(2) (reflection for every type read) is in these. The snapshot's text is 822 characters beside 415.

## 7. Shape

- `IsAddress` is asked at seven sites (`item.Is`, `history.Has`, `make.Open`, `make.Start`, `schema.list.Open`, `Schema.Is`,
  `Unsent`): one question, answered by whoever remembers to ask (pattern 12). Findings 1, 2 and 4 are all at places that have
  to know an address from an opened schema.
- `Put` (a verb, holding the type a field was put together as) and `By` (where the one it is named by stands) are names by role.
- **A simpler shape for `Stand`/`Put`, untried:** don't read a nested kept type from the wire as its own address; let opening
  the whole make the value through `make`, the door a fresh value takes. The nested types are then the same by construction,
  and findings 1 and 2 have no second kind of object to differ on. It costs one walk of the value at the first open.

## Tests and bench

- `SchemaAddressTests` 16/16. `SchemaStoredTests` (with 24369fc66's new rows) 9 red of 132: S532 four (rows awaiting the
  coder), S514 two, S516, S529 two.
- No full gate, no bench (load 14 to 32).
- One mutation (`dict.Shaped`), announced and reverted; probes deleted; the tree clean.

## 9d850d080 (148's four points), reviewed with it

- **Findings 1, 2 and 3 reproduce on it, unchanged.**
- **Holds:** `set %y% = %back% as text` no longer differs (the second line of finding 4 is fixed); the other `as` targets
  (`image`, `path`, `list`, `number`, `bool`, `file`, `dict`), on the whole and on parts of it, answer the same kept and fresh;
  no message said "is asked before it is opened" (149's warning: the door probe compares messages, the random run now marks
  them), over 40 steps and 4,037 random asks. `type.Is(name)`'s callers: none relied on the schema's name beside `item.Is`,
  which asks it now (`module/variable/set.cs:275` asks `dict`/`list` words, by reading).
- The kept `list<number>` and `list<text>` still take anything (the third commit).
- `SchemaAddressTests` 47/47; `SchemaStoredTests` 3 red of 142 (S516, S529 two).

## Verdict: FAIL, to the coder
