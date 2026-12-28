# read-signature — codeanalyzer v1: PASS

7b679f053 against runtime2 bb2ff1a1e. Nothing blocks. Decision 4 (a sender's property never answers `!signature`,
`Property.cs:46-47`) came after this commit and isn't reviewed here; security saw that one, I didn't.

## 1. A better owner than the name check? (pattern: the value answers; one door)

One, not required. The name is tested in four places (`Property.cs:57`, `content/this.cs:23`, `file/this.cs:60`,
`source.cs:355`). `content` can have its own member for it instead, which isn't a locked surface:

```csharp
// Property.cs, inside the name check
previous.Peek() is global::app.type.item.content.@this content ? await content.Signer(previous) : null
// content: internal virtual Signer(data) — the Decoded block, moved out of Fact
// file: override Signer — null unless the kind is plang's
```

`source.cs` then needs nothing, `file` overrides a named member instead of a string, and `Fact` is as it was. The price
is a type test in the hop, and a parameter option (`goal/step/action/option.cs:59`), which forwards `Fact`, would no
longer pass a signer on.

## 2. Nothing bound, no failure kept

Holds on the variable (test 5; a file gone and then back answers). One limit, the same as a use has: once the bytes are
fetched they are the reference's, so a file that didn't verify stays refused on that reference after it is mended
(probed: `SignatureInvalid` twice). `content/this.cs:121` says "the next ask reads again"; for a decode failure it
decodes the same bytes again.

## 3. A changed value names nobody

Probed, right after the read and after a use: a member, a nested member, a list's item, `list.add`, `list.remove`,
`list.reverse`, a `math` write-back, a changed copy, and a property on a template: all name nobody.

One case names the signer: `set %config!note% = "x"` on a file nobody has used.

| steps after the read | parent | branch |
|---|---|---|
| `!note`, ask | empty | **signed** |
| `!note`, use, ask | signed | signed |
| use, `!note`, ask | empty | empty |

The order dependence is older (the last two rows). The content is what was signed in all three; the property isn't.
Whether a `!` property is a "change" is a decision: if it is, the second row is wrong too, and the data would have to
remember it (a locked surface).

## Deletion test (mutations, reverted)

| taken out | red |
|---|---|
| `file`'s "not plang's format, not read" | `AJsonFile_AnswersEmpty_AndIsNotRead` |
| `source`'s "not opened for it" | `ARawTextNamingAVariableNeverSet_AnswersEmpty_AndStaysUsable` |
| `value == null &&` (`Property.cs:57`) | none (44 green in the two signature classes) |

The third guards "the binding's own signature wins over the reference's". No test pins it; I found no program where the
two differ.

## Cost

`!path`, `!kind`, `!error`, `!type`, `!size`, 1,000 reads each, Release: 192, 448, 192, 192, 5,824 B on both. No bench
row: run.sh has no part for a `!` read.

## Seen, not this branch

`variable.remove(Name=%config.a%)` answers success and removes nothing.

No locked surface gets a member. Not run: `./dev.sh full`, the plang tests.
