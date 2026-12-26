# v23: d15727945 and 0ab13c34e, the fix for v22. FAIL, one finding

Both v22 blockers are fixed. What is left is memory, and it is new with this fix.

## v22's findings

- **List actions on a kept value: fixed.** `add`, `reverse`, `remove` answer as fresh, under `then` and `anyOf`, store and snapshot.
- **Writes the file refuses: fixed.** `else`, `then`, `anyOf`, and S526's write asked first, are refused.
- The whole-object write is as ruled (103 (1)).

## 1. One row kept from a kept list holds the whole list

A kept list of rows under a `then`, one row taken out and kept, the list dropped. Bytes held per kept row:

| rows | plain | with a schema, row never asked | asked once for a missing field |
|---|---|---|---|
| 500 | 428 | **1,148,587** | 8,796 |
| 2,000 | 428 | **4,559,493** | 8,796 |

On 9d850d080 the same row holds a few KB. About 2.3 KB a row of the list: 10,000 orders is some 23 MB per row someone keeps.

`holder` lets its value go only inside `Type()` (`type/schema/holder/this.cs:52-60`), which runs on a miss, a write or an `is`.
Reading a field the row has, writing the row out or passing it on never asks. So the comment there ("one row kept in memory
doesn't keep them all") holds only after an ask.

**A fix, untried:** `holder` keeps the unread slice the value was read from (`wire.Read` has it), not the read value, and reads
it again when it is asked. It is bytes and not a materialized row each. It could ride with the third commit, which is reworking
how a row stays characters (152).

## 2. What held

- **Nesting:** three levels, each with its own `then`, written at every depth and through objects and rows taken out, kept once,
  twice and three times: 125 runs, all as fresh.
- **`$ref` under a `then`,** on a field and on rows (the fallback to the file's type in `schema.this.Inside`): refused as fresh.
- **First asks at once:** 16 rows of an unopened value, 200 times: every one answers.
- **The whole's parts are settled once:** bytes per row asked are the same at 500 and 2,000 rows.
- **A holder that makes a value anew (for `Change`, 151): none found.** Tried: list settings (`test.setting.include`,
  `exclude`, `build.setting.files`, a number into each), an entry of a map, a kept value inside a plain dict, rows and lists
  taken out. A `dict<list>` can't be named in a step, so one is only had from a schema file.
- **A door probe** of 40 steps: only the lost element type of `list<number>`/`list<text>` differs (third commit).
- **Random files** (my 300, not the coder's long tests): no throw, nothing unopened. The differences left are `list<dict>`
  (third commit) and a kept value fitting one more `anyOf` option than the fresh one remembers (139, 148).
- `SchemaAddressTests` 168/168; `SchemaStoredTests` 3 red of 257 (S516, S529 two).

## 3. Cost (not new with this fix, for the third commit)

| per row, 2,000 rows | plain | 9d850d080 | now |
|---|---|---|---|
| read and open the list | 3.7 KB | 16.9 KB | 17.2 KB |
| ask the row for a field it lacks | 2.4 KB | 27.6 KB | 31.1 KB |

**Corrected:** a row's own parts are settled once, at its first ask, not at every ask as first written here. On a read row
(500 rows), the first missing field costs 15.3 KB a row, a second one or the same again 712 B, a field it holds nothing.

## 4. Shape

- **Three kinds in one class.** An address is now plain, of the whole (`_holder`, no `_part`) or of a part (both), told apart by
  two nullable fields, `IsHeld`, and `IsAddress` (pattern 2: a type per kind, decided at birth). `Inside` is the switch on it.
- **Two `In`s are two jobs:** one copies a slot with a type, the other binds the addresses in a type to a holder. Name each for
  what it does. `Address(slot)` answers a type, not an address.
- `holder` is a fair word for what it has, the value the parts are asked of; `whole` is taken (`schema.whole`).
- `Put` and `By`: as in v22.

## Verdict: FAIL (finding 1), to the coder
