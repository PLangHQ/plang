# own-names — codeanalyzer v1: NEEDS WORK

c3dcc04ef against runtime2 eb1834c49. One thing to fix (1), one worth fixing here (2), the rest are answers.

## 1. `!type` costs 1,192 bytes, 184 on the parent (blocking; plan row 12)

`Property.cs:89`: `IsAnswer` asks `fact.Exits` before it looks at whether the answer holds anything, and `Exits`
(`data/this.Result.cs:72`) builds the value's type each time.

```csharp
=> !fact.Success || !fact.Peek().IsNull || fact.Peek() is global::app.IExitsGoal;
```

With this, `!type` is 184 B again (measured; reverted). The other growth stays:

| 1,000 reads, Release | parent | branch |
|---|---|---|
| `.total` | 112 | 112 |
| `!type` | 184 | **1,192** |
| `!error` / `!cost` / absent | 184 / 184 / 152 | 368 / 368 / 344 |
| `!path` of a file | 184 | 184 |
| `!cost`, raw unread value | 680 | text, number, item 712; list 832; dict 864 |
| `set` bare / a property on a dict | 1,296 / 472 | 1,296 / 504 |
| `set` path, deep path | 1,120 / 1,528 | 1,152 / 1,560 |

The raw rows show what `Tells` costs: an empty value of the type, built for each `!` read (dict ~180 B, list ~150 B).
I take `!error` and absent's extra to be the same, reached through the value's history.

## 2. A note set beside a member write is lost, and says it went well

`set %x!note% = 1` beside `set %x.total% = 9`. `variable/list/this.cs:292` `expected.Copy(name)` copies what the
variable carries; a note written after the copy stays on the old binding.

| lost of 5,000 | parent | c3dcc04ef |
|---|---|---|
| the variable's first property | 290 (38 in an earlier run) | **747** (185) |
| it had one already | 47 (102) | 12 (4) |

The counts move with load; the first-property case was worse than the parent in both runs. A rebind is the same
variable, so it keeps what it carries:

```csharp
rebound.SetValue(value);
rebound.Attachment = expected.Attachment;   // one line, list/this.cs after :293
```

Tried at ca4e93198 (that method is unchanged since): 0 of 10,000, and no extra bytes on any `set`.

## 3. The late opener

Two first writes at once: 0 of 3,000. A first write beside a **use**, on a file with properties of its own:

| of 3,000 | parent | branch |
|---|---|---|
| note lost | 53 | 33 |
| the dropped signature back | 53 | 16 |

So about 1% and 0.5% when the two are started together, on a file already decoded; a slow address would widen it. Older
than the branch. Keeping the opener's copy from replacing what's there isn't enough: it also puts `_signature` back
(`data/this.cs:95`). The use's carry (`variable/this.cs:331`, `content/this.cs`) has no check at all.

A way without a lock, **not tried**: a property write makes a new binding and swaps it in, as a member write does
(compare and swap, the retry loop is there). A late opener then carries onto the old one. It covers 2 too. Its price is a
Data per `!` write, and whether `on.set` is then asked has to be decided.

## Your other points

- **`is source or content.@this`** (`Variable.cs:148`): no member answers it today. `IsFinal` is false for dicts and
  lists too, `Cacheable` for templates. Keep it.
- **Who asked for `kind`:** nobody. No C# or .goal reads `!kind`; `Data.Kind` answers before a use, the history after.
- **`source.Tells` on every type:** every entry of the type list makes its empty value without throwing; only `dict`
  answers a fact (`key`). So it is sound today. A later type with a fact and no empty value would answer nothing, silently.
  A raw unparsable dict asked `!key` leaves the variable failed, as a use would.
- **Copies:** `set %two% = %one%`, then a note on one: the other has none.
- **Two `.` properties, or `.` beside `!`, on a text:** 0 lost of 3,000 each (ca4e93198).

## Tests

- No pin sees `!` read bytes (row 12); `!type`'s growth passed.
- `Variable.cs:160` `ReferenceEquals(data.Peek(), item)`: removed, `PlangAnswersFirstTests` (37) and `DictKeyTests` (5)
  stay green.

No locked surface gets a member. Not run: `./dev.sh full`, the plang tests.
