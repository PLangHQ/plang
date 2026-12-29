# equal-and-empty — coder

**Version:** v1, part 1 (`\%` is a plain `%`) and part 2A (equal and empty). Parts 2B and 3 are not started. The plan is `../architect/plan/start.md`.

# Part 2A: equal and empty

## What this is

`is empty` meant "not truthy", so 0 and false were empty. Now a value says itself whether there is nothing in it. And a type compared itself in up to three places that could differ; now it does so in one.

## What was done

- **Empty:** `data.IsEmpty()` (`data/this.cs`) opens what it holds once (`Held`) and asks `item.IsEmpty(context)`, which is false unless the type says otherwise: null, text, tag, prose, sensitive, list, dict, binary, base64, directory. `isempty` / `isnotempty` (`data/Operator.cs`) ask it. A file has no answer of its own; one of 0 bytes reads as an empty value in every format but `.pr`, which gives its error.
- **Equal:** each ordered type has one private `CompareTo`, asked by `Order` (a step) and `Equals` (.NET). `AreEqual` is gone from every type but text (`on error key=` asks it). `Equals` takes only a value of the same type.
- **A choice** is its name, capitals or not. **A path** compares itself, and reads a text beside it as a path. **Two images** are equal in a step when their bytes are. **A path and a guid** answer `contains` by their letters.
- `item`'s own `Order` asks `Equals`.

```csharp
private int CompareTo(@this other) => Value.CompareTo(other.Value);              // the one place
public bool Equals(@this? other) => other is not null && CompareTo(other) == 0;  // .NET; Order asks CompareTo too
```

## Open

- **For Ingi:** whether a table with no rows, code with no characters and an image with no bytes are empty. Until then a `.csv`, `.html` or `.png` of 0 bytes is not.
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
