# equal-and-empty — coder

**Version:** v1, part 1 (`\%` is a plain `%`). Parts 2 and 3 are not started. The plan is `../architect/plan/start.md`.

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
