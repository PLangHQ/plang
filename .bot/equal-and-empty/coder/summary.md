# equal-and-empty — coder

**Version:** v1, part 1 (`\%` is a plain `%`), part 2A (equal and empty) and part 2B's action (`assert.compare`). The ten old asserts are still there. The plan is `../architect/plan/start.md`.

# Part 2B: one assert

## What this is

Ten assert actions compared values in their own ways, not always as an `if` does. `assert.compare(Left, Operator?, Right?, Message?)` asks the same operator an `if` asks, so the two answer alike.

## What was done

- `module/assert/compare.cs` and `Compare` in `module/assert/code/Default.cs`: `Operator.Evaluate`, or `Operator.Truth` when the step gives no operator. Which operands an operator takes is asked of the condition module (`IEvaluator.Operands`).
- Each side is read once, and the failure shows that read. An operator's own error is answered as it is.
- The build refuses one with no variable on either side (`Unvarying.cs`).
- Found by part 3's tests and fixed: an image is read to know whether it is empty, `code.list` with no Type lists all, a screen's view reads the frame it draws.

```
assert %x% is at least 0   →  assert.compare(Left=%x%, Operator=">=", Right=0)
                              Expected: >= 0, Actual: -1
```

## Open

- The ten old actions go last, when every goal is built anew: until then `CompareTests.TheAssertModule_HasCompare_AndNoneOfTheTen` is red. Their `Message` lines in `OptionStopsTests` go with them.
- `!=` between two kinds of value (a dict and 5) is an error, as in an `if`; `assert.notEquals` said yes.
- `ARemovedProviderIsGone.test` is red: its `.pr` lists providers of every kind, not signing's.
- The full gate last ran on ef985e40c, before the three fixes above.

# Part 2A: equal and empty

## What this is

`is empty` meant "not truthy", so 0 and false were empty. Now a value says itself whether there is nothing in it. And a type compared itself in up to three places that could differ; now it does so in one.

## What was done

- **Empty:** `data.IsEmpty()` (`data/this.cs`) opens what it holds once (`Held`) and asks `item.IsEmpty(context)`, which is false unless the type says otherwise: null, text, tag, prose, sensitive, list, dict, binary, base64, directory, table (no rows, whatever its headers), code (no characters), image (no bytes). `isempty` / `isnotempty` (`data/Operator.cs`) ask it. A file has no answer of its own; one of 0 bytes reads as an empty value in every format but `.pr`, which gives its error.
- **Equal:** each ordered type has one private `CompareTo`, asked by `Order` (a step) and `Equals` (.NET). `AreEqual` is gone from every type. `Equals` takes only a value of the same type.
- **A choice** is its name, capitals or not. **A path** compares itself, and reads a text beside it as a path. **Two images** are equal in a step when their bytes are. **A path and a guid** answer `contains` by their letters.
- `item`'s own `Order` asks `Equals`.

```csharp
private int CompareTo(@this other) => Value.CompareTo(other.Value);              // the one place
public bool Equals(@this? other) => other is not null && CompareTo(other) == 0;  // .NET; Order asks CompareTo too
```

## Open

- The builder commits the `is null` teaching with its pins, and builds the eleven plang tests.

## Where else values are compared by their text (for the backlog)

Only `module/archive/type/archive/kind/this.cs:40` was changed here. Paths under `PLang/app`:

- Both sides plang values: `goal/list/setting/this.cs:36` (rows may be text, and it has no context to read them), `shortcut/this.cs:21`.
- A value against a C# string: `goal/step/pick/question/this.cs:72`, `type/property/this.cs:144` and `type/item/note/this.cs:53` (one question: the note's line by this name), `goal/list/this.cs:324`, `type/schema/list/this.cs:213`, `goal/step/action/list/this.Route.cs:38`, `goal/step/action/keep/this.cs:17`, `goal/step/pick/list/this.cs:281`, `type/schema/serializer/Reader.cs:322`, `type/item/input/modifier/list/this.cs:31`, `module/archive/type/archive/held/this.cs:30`, `serializer/Snapshot.cs:27`, `module/llm/decider.exchange.cs:76`, `type/item/directory/this.cs:93`.
- In files `option-read` changes: `module/code/this.Snapshot.cs:104`, `module/on/error.cs:162`.

Also for the backlog: a whole number past 2^53 equals the double it rounds to but has another hash; two NaN are equal in a step and not to .NET; an identity with no key doesn't equal itself to .NET.

# Part 1: `\%`

## What this is

A step had no way to write a plain `%` where one would open a variable. Now `\%` is a `%`, and `\\` right before a `%` is a `\`. It is an escape, read where `\n` is read, so nothing outside a value has to know about it.

## What was done

- **The parser** (`type/item/variable/parser/this.cs`): a `\%` neither opens nor closes a variable.
- **A text** (`type/item/text/this.cs`): `Rendered` takes the `\` away as it fills itself in, by position. Its own `Write` for formal's writer escapes a plain text so it reads back as itself (decision 28, the core's surface re-pinned).
- **Formal** (`goal/step/action/formal/reader.cs`, `writer.cs`): a value holding no variable is read plain; one holding a variable keeps every text as written. A bad escape is a `FormalInvalid` error, no exception.
- **json** (`kind/json/source.cs`, `serializer/json.cs`): a file's `\` are counted as json writes them; a row with only a `\%` beside a row with a variable fills itself.
- **The build's check** (`goal/step/this.Validate.cs`): quoted texts are read as they are meant; an answer that doubles the `\` is refused.
- **A file read with its variables filled in** (`type/item/content/this.cs`): written out or saved, it is filled in. Bytes that are no text stay as they are.

## Tests

The gate ran on fdd4e5da4: C# 11,598 with 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, known: the tests run as root), plang 493 with 492 passed and 1 skipped, live llm 13 of 13.

## Open

- An `.html` or `.csv` file marked a template stops with an error (`source.Value` makes the type from a text, which it doesn't take). In the backlog, with a proposed way.
- The review of part 1.

## Example

```
set %x% = "\%apple\%"        →  %apple%, no variable read
set %x% = ["\%b%", "%b%"]    →  only the second is filled in
```
