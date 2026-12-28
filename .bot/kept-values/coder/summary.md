# kept-values — coder summary

**Version:** v2

## What this is

A file or a url that was read and then kept (a `.plang` file, the store) or sent was written under the name of what refers to it, so it came back empty, or opened a file of that name in the reader's app. Now what is written is the content, with the content's own type. A type that makes nothing of what it is handed says so.

## What was done

- `PLang/app/View.cs`: `View.Write` asks `Content` for what a reference is written as in plang's own format. `snapshot` and `debug` keep the reference; `sent` gives the content the reference's name, so a secret in it is named.
- `PLang/app/type/item/content/this.cs`: a `.plang` file writes the value it holds, not the signed document around it; content whose read waits for permission is refused (`Refusal`), in `Decode` and `Open`.
- `PLang/app/type/reader/Record.cs`, `bool/serializer/Reader.cs`, `number/serializer/Reader.cs`: a written value the type makes nothing of is an error.
- `PLang/app/type/item/setting/serializer/Reader.cs` (internal): a bare setting reads as not there.
- `PLang/app/module/http/IAddressed.cs`: `Expect()`, what the build says of the answer, once for `request` and `upload`; nothing for `.plang`.
- Tests: `KeptFileTests`, `MadeOfNothingTests`, `GateContentWaitsTests`, `PlangAddressTests`, `SentIdentityTests` (140), one case in `StartTests`.

No locked surface changed; `SurfaceTests` is green. Details: `v1/result.md`, `v2/result.md`.

## What the reviewer flagged (v1)

A debug dump read files and failed on a gone one; `Record` picked `setting` by class. Both fixed, and the smaller ones. v1 had also broken `--test.enabled=5` (a raw .NET exception), which the review didn't have; fixed.

**Left:** points 4 to 8 of the plan, its plang tests, and a full run (not run, as asked). Two questions in `.bot/architect/backlog.md`.

## Code example

```csharp
// before, in Record: the general reader knew one type by its class
if (data.Error == null && owner.ClrType == typeof(setting.@this)) return new @null.@this(…);

// after, in setting's own reader
if (!string.IsNullOrEmpty(kind) || reader.Peek() != TokenKind.Object) return new Record(type.Name).Read(ref reader, kind);
reader.Skip();
return new @null.@this(type);
```
