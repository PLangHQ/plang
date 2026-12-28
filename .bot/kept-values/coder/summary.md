# kept-values — coder summary

**Version:** v3

## What this is

A file or a url that was read and then kept (a `.plang` file, the store) or sent was written under the name of what refers to it, so it came back empty, or opened a file of that name in the reader's app. Now it is opened and written as its value, with the value's own type: `dict`, `list`, `image`, `table`.

## What was done

- v1, v2: content in place of the reference; a type that makes nothing of what it is handed says so (`v1/result.md`, `v2/result.md`).
- v3: the opening sits in plang's writer, `View` is as it was; an opened csv is a `table` with no kind; a signature that is a value reads back and is compared (`v3/result.md`).
- Tests: `KeptFileTests` (141), `MadeOfNothingTests`, `GateContentWaitsTests`, `PlangAddressTests`, `SentIdentityTests`.

The core's surface is re-pinned by two overrides: `table`'s `Write(plang.Writer)` (decision 15) and `signature`'s `Order` (16).

## What's left

- `APathComesBack` and `ACultureComesBack` ask for the type before anything has opened `%back%`, so they get `file`.
- The full gate.

## Code example

```csharp
// a dump and a run at rest keep what refers to the content, and never read it
if (record.Error == null && record.Peek() is content.@this reference
    && !ReferenceEquals(View, View.Debug) && !ReferenceEquals(View, View.Snapshot))
{
    var opened = await Open(record, reference);
    (_content ??= new()).Push((record, opened));
    record = opened;
}
```
