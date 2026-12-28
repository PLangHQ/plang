# kept-values — coder summary

**Version:** v1

## What this is

A file or a url that was read and then kept (a `.plang` file, the store) or sent was written under the name of what refers to it, so it came back empty, or opened a file of that name in the reader's app. Now what is written is the content, with the content's own type. A type that makes nothing of what it is handed says so.

## What was done

- `PLang/app/View.cs`: `View.Write` asks `Content` for what a reference is written as in plang's own format. `snapshot` keeps the reference; `sent` gives the content the reference's name, so a secret in it is named.
- `PLang/app/type/item/content/this.cs`: a `.plang` file writes the value it holds, not the signed document around it; a read that waits for permission is an error.
- `PLang/app/type/reader/Record.cs`, `bool/serializer/Reader.cs`, `number/serializer/Reader.cs`: a value the type makes nothing of is an error naming the type.
- `PLang/app/module/http/IAddressed.cs`: `Expect()`, what the build says of the answer, once for `request` and `upload`; nothing for `.plang`.
- Tests: `KeptFileTests`, `MadeOfNothingTests`, `PlangAddressTests`, `SentIdentityTests` (124).

No locked surface changed; `SurfaceTests` is green. Details per point: `v1/result.md`. Test counts: `v1/baseline-tests.md`.

**Left:** points 4 to 8 of the plan, its plang tests, and a full run (not run, as asked).

## Code example

```csharp
if (writer is global::app.type.item.wire.kind.plang.Writer && data.Error == null
    && data.Peek() is global::app.type.item.content.@this reference)
    data = await Content(data, reference, writer.Context);
```
