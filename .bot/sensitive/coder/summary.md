# sensitive: the coder's summary

**Covers:** stage 0. Plan: `../architect/plan/start.md`; tests: `../test-designer/tests.md`.

## What this is

A secret (`sensitive`) kept in plang's store came out with its real characters when it was written on before anything opened it: its unread bytes were pasted into whatever was being written.

## What was done (stage 0)

- `PLang/app/type/item/wire/this.cs`: `Stands(view)` says whether an unread slice is pasted: only into a write for the view its bytes were written for. Otherwise it is read and the value writes itself. A type with a view of its own (a snapshot) is written in that view, whoever the write is for. A slice that doesn't read as its type fails the write with `MaterializeFailed`.
- `wire/text.cs`: formal writes the characters only of the build's own text; any other text is read first.
- `wire/template.cs`: a template is always written as written; the view renders it where it is used.
- `goal/this.Item.cs`, `goal/step/action/formal/reader.cs`: a `.pr`'s bytes, and the build's own answer, are read as the store's (`View.Store`); they were labelled as written for others.

```csharp
else if (Stands(writer.View)) writer.Raw((string)Raw);
else await Write((global::app.type.format.IWriter)writer);
```

## Found, not fixed

A dict or list read from the store holds the signature the store made over its own bytes. Sent on to another plang unopened, it was accepted before; now it is refused (`DataHashMismatch`), as it already was when opened first. The receiver refuses, so it fails closed. The architect decides (sign again for the new view?).

## Left

1a, 1d, 1c, each on its red tests. 1b and stage 2 wait for Ingi.
