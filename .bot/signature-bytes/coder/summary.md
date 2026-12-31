# signature-bytes: coder's summary

**Version:** v1, the first piece only: a `variable` that came from outside never reads ours. The brief is `../architect/plan/brief-variable.md`.

## What this is

A `variable` names a variable of whoever reads it. A stranger could sign `{"type":{"name":"variable"},"value":"%password%"}`, and a step that used the value then held the reader's own `%password%`, and could send or show it.

## What was done

- **The reader of `variable`** (`PLang/app/type/item/variable/serializer/Reader.cs`) asks whose bytes it reads (`reader.Source`). The program's own and a step's row are read as before. Any other name stays unread where it stands, so what is around it still reads; the step that uses it gets `CreateItemDeclined`.
- **An added property that can't be read says why** (`PLang/app/type/item/variable/code/Property.cs`). Its error was dropped, and it read as null.
- Nothing is added to the locked core: `ITypeReader`, `IReader`, the views and `data`'s members are as they were.

```csharp
if (reader.Source is not { IsBuilt: false } source)
    return variable.Resolve(reader.String(), reader.Context, reader.Source?.Variable);
// an unread slice is the source only when it is opened, which is a use
if (source is wire) throw new DeclinedException(…);
return new wire.text(…);   // left unread where it stands
```

## What it changes beside that

- A look for secrets reads the value too, so a message that holds such a variable can't be sent on or saved: that step stops with the same error.
- What plang kept itself is refused as well. A step that puts a variable in a variable stores what it reads to, so nothing of that kind is kept. `set %held% = %!app.variable.list%` does keep variables: saved in a run or a store row, they are not read again after. The run itself goes on.

## What is left

The rest of `plan/start.md`, which waits for Ingi.
