# schema — can a sender choose a hash? (architect's question on decisions 56, 63, row 19b)

Code read at 459fc953d (63 not built). Hash counts from a .NET 10.0.16 script outside plang; no plang run, no code changed.

## 1. The keyed text hash for number, datetime, duration, time

Enough. `string.GetHashCode` is Marvin with a seed per process, made for this attack. The sender sees no hash; a
collision costs one extra compare, nanoseconds inside a request, so there is nothing to learn a seed from. It is .NET's
flood defence, not a cryptographic promise. It must keep equal values equal (1 and 1.0, one instant at two offsets,
0.0 and -0.0). No allocation: `string.GetHashCode` over the value's bytes cast to chars.

## 2. Other places

| Where | What | How known |
|---|---|---|
| `binary` (`type/item/binary/this.cs:262`), `HashCode.AddBytes` | **100,000 different 8-byte values, 2 hashes** (63's two halves as the bytes). `binary` is a field type (31) and is not among 63's four | run in .NET |
| `number`, whole (`this.Equality.cs:122`), `HashCode.Combine(BigInteger)` | 63's halves as a whole number: **100,000 values, 4 hashes**. Row 19b's "to be run" is red | run in .NET |
| a list's hash (`type/rule/same.cs`), `HashCode.Add` of row hashes | the same function, its input the rows' hashes. Safe only if the sender knows none of them; `date` (its day number), `bool`, `null` stay known. No collision built from those: days are under 3.7 million | read |
| a dict's hash (`same.cs`), XOR of `Combine(name, value)` | fine once the values' hashes are keyed: the name's is keyed and fixed per field | read |
| dict keys (`ImmutableDictionary`, OrdinalIgnoreCase), `group` (`Dictionary<string>`) | fine: .NET's text hash is keyed, or turns keyed on collisions | read |
| `text`, `guid` | fine, keyed | read |

## What I'd rule

A schema's sameness hashes only with the keyed hash: `binary` and `number`, `datetime`, `duration`, `time` over their
bytes; a list over the bytes of its rows' hashes, not `HashCode`. Then `date` and `bool` need nothing. Add a `binary`
row beside 19b.

## Seen on the way (not hashes)

- `image` and `sensitive` have no `Equals` / `GetHashCode`, so `same` compares them by reference: `uniqueItems` passes
  two equal images, or two equal secrets. By reading, not run.
- `list.unique` (`type/item/list/this.cs:903`) compares every row with every one kept: 100,000 different rows are five
  billion compares. Older than this branch, not part of the schema check.
