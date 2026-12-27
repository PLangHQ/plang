# schema v6: decisions 54 and 56 to 75, 79, and 52's `==` (08ea45d5b to 3d7f49595)

**Verdict: NEEDS WORK.** One type has two spellings, and only one is refused (finding 1). Read at the end state.
74 and 75 read after my own pass. Probes were throwaway C# tests with no key, mutations in a scratch worktree; all gone.

## Whose decision is it (patterns 2 and 12)

### 1. What `Coin`'s "no" means is decided by each caller, and two drop it (major)
`set %t% = {name: "dict", kind: {name: "path"}}`, then `as %t%`: refused, by name (57).
`set %t% = {name: "dict", kind: "path"}`, then `as %t%`: **a dict, its values unchecked**, type `dict`. The same with
`"variable"`, and with `Type={name: "dict", kind: "path"}` written in a step. `kind: "number"` checks every value in both
spellings.

`type/list/this.cs:72` and `:259` turn the null into a plain kind of that name. `type/this.cs:336`,
`schema/field:106`, `schema/serializer/Reader:105` and `type/serializer/Reader:100` each refuse in their own words.
57 says it is refused by name. Root: one member answers the type of a type or why none, and nobody else reads a null.

### 2. What a dict answers for a name it doesn't hold is composed three times
`null.Get`, `dict.Get` and `dict.Field` each chain `Schema.Unsent`, the element kind's `Unsent` and `Schema.Unknown`,
in different orders: `null` asks `Type.Property[key] == null` before the element, `dict.Get` its own members, `Field`
neither. It is a fact of the type: one member there, asked by all three.

### 3. The walk and the readers answer for types and rules
- Which rule an image has is decided twice: `field.Of` by `type.Name == "image"`, `Reader.Rule` by the format's type name.
- `make.Made` asks `rule is text.rule.format` to name the problem, so `image.rule.format` inherits a text rule to be
  found. A rule that refuses in `From` could tell it itself.
- `make.Made` still switches on number's `BoxedValue` for NaN (v4).

### Small
- "Is this a word of plang's" is written in `data.Is` and in `Operator.IsType` (`Contains || HasKind`); the type list
  can answer it.
- `Operator.cs`, `IsType`'s summary: "a reference to nothing is no type: false". It is VariableNotFound, before 79 too.
- `item.Is(name, context)` returns a `ValueTask` that nothing awaits and is not virtual. 75's signature; only a note.

### 74 and 75
Built as written. `data.Is` and the operator now ask the left once (79). The only change I see from 79 is
`%o.nope% is "nosuchword"`: VariableNotFound, was UnknownType, as 79 says.

## Behaviour
- **54, `\b`** (minor): `\d`, `\w`, `.` and `$` are narrowed, `\b` and `\B` are not. `\bcat\b` doesn't match in `écat`;
  json schema's does.
- **52:** as ruled for the cases tried (`number`, `order`, `list<path>`, capitals, two types, `in`, `contains`).
  `list<order>` and `list<path>` also equal `"list"`, while a createUser doesn't equal `"dict"`. The coder's choice, beyond
  52's "the word it's printed as": the architect's call.
- Seen in passing, not traced: `%x!type%` of `[] as %t%`, `%t%` a list of a list of a list, says `list<list>`.

## Cost

10,000 rows of 5 texts, Release, nothing wrong:

| Fields' rules | B a field at 4204810e4 | now |
|---|---|---|
| none | 663.5 | 663.3 |
| `minLength` | 880 | 839 |
| `pattern` | 816 | 775 |
| both | 880 | 839 |

58, point 4: **the first rule on a field costs 176 B** (was 216), `pattern` alone 112 B, a second rule nothing. Times are
noise at load 26.

63's keyed hash, one `GetHashCode`, Release:

| value | before | now |
|---|---|---|
| whole number | 39 ns | 293 ns |
| number with a point | 41 ns | 104 ns |
| datetime | 17 ns | 78 ns |
| duration | 5 ns | 74 ns |
| time | 5 ns | 34 ns |
| guid | 11 ns, 0 B | 123 ns, **96 B** |
| binary, 32 B | 54 ns | 49 ns |

The times are 63's price. The guid's bytes are not needed: `Value.ToString()` allocates; its 16 bytes written on the stack
and hashed as `binary` does would not. A whole number goes through `BigInteger`; a `long` has 8 bytes to write.

## Mutations
23, `Schema*` tests (781, 112 red before any, the S219 timing rows left out). 20 are killed: the depth of 64, the closed
list for a dict, both image rules, the null rows, `additionalProperties: true`, two values in a text, `data.Is` reading,
the value's own type first, the history of a retyped value, "is empty" in NotA, each arm of `pattern`, the email's 254,
both `Unsent`s of an element kind.

| Survives | |
|---|---|
| `type.Create`'s depth not counting a type held as a value | I couldn't build a deep one from a program (see above) |
| `uri` without the whitespace check | a trailing space, U+00A0 or U+2028 passes `IsWellFormedUriString` and nothing asks |
| `uri` without the control check | U+0090 passes, and nothing asks |

## Shape smells
Yes: **second answer** (1, 2, 3, the word of plang's). No new one found for: glued name, creative name, naked collection,
middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper, broken seal, opened box,
clr leak, late stamp, envelope, fork, eager placement, verb+noun. `rule/same`'s switch over item classes is the
architect's backlog item on values compared as text. `ObpScan` not run.

## Gates
- C#, d48ecb1b5: Modules 120 red of 3986, rows of later parts and waiting ones and `ATeachingFileThatCantBeRead`; five
  suites green.
- plang: 375, 365 pass, 5 fail, 4 stale, 1 skipped. `ItsTypeEqualsItsName` fails on the unquoted `is createUser` alone
  (waits for Ingi); the other four are of later parts and stage 8.
- Not run: the bench (59: at the branch's end), the live llm.
