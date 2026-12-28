# as-decimal — codeanalyzer v1: NEEDS WORK

10f4bb937 against runtime2 11cb7c7a9. Two places break a decision of the branch with no error. The rest is sound.

## Findings

### 1. A typed list asked for another kind keeps its old rows (pattern 2: a type per kind, decided at birth)
`PLang/app/type/item/list/this.Generic.cs:71` — `if (value is @this<T> already) return already;`

`list<number<int>>` and `list<number<decimal>>` are both `@this<number>`, so `as` hands the list back and its type stays
the old one. `Element` then judges the rows by that old type. Breaks decisions 2 and 13. Seen:

| step | rows now |
|---|---|
| list of int `as list of decimal` | int |
| list of double `as list of int` (`[1, 2.5]`) | double, no error |
| list of number `as list of decimal` | long, double |
| plain list `as list of decimal` | decimal (right) |

Fix, tried (all branch tests green, the four rows right, 2.5 refused):
```csharp
if (value is @this<T> already && (type?.Element is not { kind.IsEmpty: false } || already.Type.Is(type))) return already;
```
It needs a test: a typed list declared another kind.

### 2. Two answers to "this number as a decimal" (pattern 12: one question, one answer)
`number/this.cs:249` is `Written ?? ToDecimal()`; `ToDecimal()` (line 318), which all the arithmetic uses
(`this.Arithmetic.cs:123-126, 164-166, 213`), reads the boxed double. So decision 9's "the order of the steps doesn't
matter" doesn't hold:

```
%a% = 0.1234567890123456789            (a literal, a double)
%a% as decimal                      -> 0.1234567890123456789
%a% * %one% (%one% a decimal 1)     -> 0.123456789012346
```
Fix, tried (green): `ToDecimal()` starts with `if (Written is { } written) return written;`, and `Clr` calls
`ToDecimal()`. While there: `Clr(typeof(decimal?))` misses `Written` too (read, not probed); compare
`Nullable.GetUnderlyingType(target) ?? target`.

### 3. `as` still hands back the old value for `hash` and `path` (decision 2)
`Make` now sends a same-type, other-kind leaf to the class's `Create`. `hash.Create`
(`module/crypto/type/hash/this.cs:94`) and `path.Create` (`type/item/path/this.cs:84`) return `self` whatever kind was asked.

- a keccak256 hash `as` `{hash, sha256}` → success, still keccak256
- a file path `as` `{path, http}` → success, still file

Neither can be made into the other, so the answer is an error. `hash` is the one a program could plausibly write. Both
behaved this way on the parent; the promise is new.

## The five questions

**`Make`: did a caller count on the old value?** None found. The callers are `data/this.cs:291,357`, `item/source.cs`,
`property/this.cs:254` (a default) and `variable/set.cs:63`; the six test classes of the branch are green. The full run
is still to come.

**`Written`: can a history hold a number that isn't this one?** Not that I could make happen. A history is added to only
where a source materializes (`source.cs:191,209,213,223,249`), so its characters are the ones this value was read from.
A template's characters hold `%` and never parse. A literal declared `float` has no history (probed), so it gives the
float's digits. One thing stays unproven: a source declared `float` with more digits than a float holds would give the
extra ones.

**`Element`: cost.** Release, TieredPGO=0, parent and branch twice each:

| reading a row | parent | branch |
|---|---|---|
| list of long | 112 B, 0.3–0.5 µs | 112 B, 0.4–0.5 µs |
| list of int from json | 112 B, 0.3–0.5 µs | 632 B, 1.0–1.1 µs |
| list of decimal from json | 112 B, 0.3–0.4 µs | 648 B, 0.9–1.3 µs |

+520–536 B a row, at every read (100,000 rows: +52 MB a pass). The parent was cheap because it handed back the wrong
kind, and decision 13 explains the work. Not blocking. If it ever matters, the rows are made once, not at each read.

**The one question asked three times.** Members already answer it; nothing new is needed.
- `type/this.cs:552-553` is the private `Same(minted)` (line 449), which `Answer` already uses: `if (Same(minted)) return leaf;`
  (tried, green).
- `list/this.Generic.cs:119-120` can be `row.Type.Is(Type.Element)`, keeping the `kind.IsEmpty` guard (read, not tried).
- `number/this.cs:169` compares names only, so `integer` over an `int` is made again. `same.Type.kind.Names(named)` answers
  aliases (read, not tried).

**The mix in `DoOp`, `DoDivide`, `DoPower`.** One private method that answers which carrier the two give and throws for
`Error`:
```csharp
private static Category Joined(@this a, @this b, Precision precision);
// integer+integer -> Integer; a double and a decimal -> what precision says; any double -> BinaryFloat; else Decimal
```
`DoOp` switches on it, `DoDivide` asks `== BinaryFloat`, `DoPower` takes `isDecimal = Joined(a, exp, precision) == Category.Decimal`.
Simplification, private, not blocking.

## Smaller, not blocking
- **A list row that doesn't fit** (`[1, 3.5] as list of int`): the step succeeds, reading the row errors, and
  `"is %a%"` succeeds with the error object written into the text. A list of guid does the same, so it is not this
  branch's mechanism; a number list reaches it now (the parent wrote `3.5`). For the backlog, or say at `as`.
- **`10 ^ -30` with a decimal 10 is now `0`**, no error (was `1E-30` by default). What a decimal holds; worth knowing.
- **`intdiv` has a `Precision` property that nothing reads** (`math/intdiv.cs:19-21`, `number/this.Arithmetic.cs:33-34`;
  older). Removing it changes the catalog, so it is the architect's.
- **`set %b% = %a%` of an int costs 112 B more a step** (15,000 against 14,888 B for the two-step goal; the decimal one is
  the same). I did not find the source.
- Older, in touched files: an orphaned doc comment at `number/this.cs:85`; a "goes with the kinds item" note at
  `number/this.cs:30-31`; the doc comment at `type/this.cs:321-330` describes a member that isn't under it.
- `text "1,50" as decimal` is `150` (number's parse, older). For the backlog if not there.

## Tests (mutations, reverted)
| taken out | red |
|---|---|
| `Element`'s kind check | 6 |
| `Written` | 6 |
| `Create`'s `OverflowException` answer | 2 |
| `ToDecimal`'s too-large answer | 1 |
| `power`'s throw for `Precision=error` | **0** |
| `!Names(minted.Name) &&` (`type/this.cs:556`) | **0** |

The last two want a test each, or the guard goes.

## OBP and shape
No locked surface gets a member: `Written`, `IsOfKind` are private, `ToDecimal` was public already. No new verb+noun
name. The seven math actions repeat the two properties, as before; only the default changed. `number.Precision`'s default
changing is decision 7. Already-built apps keep `Precision=Error` in their `.pr` until rebuilt (the coder says so too).

Not run: `./dev.sh full`, the plang tests (three wait for the builder).
