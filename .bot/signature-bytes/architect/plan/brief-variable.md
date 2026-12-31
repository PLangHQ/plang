# A variable from outside is refused (12): the first piece

It stands alone: nothing in the locked core, and nothing of the bytes. So it's built before Ingi has answered on the core, and it can be merged alone if that answer takes long.

## What is wrong

Security ran it on runtime2 (`../../security/v2/design.md`, probe 2). A stranger signs this for real:

```json
{"@schema":"data","type":{"name":"variable"},"value":"%password%"}
```

It arrives, and a step that uses the value (`set %answer% = %got%`) holds the reader's own `%password%`. Whatever the program then sends or logs holds it too.

## What it shall do

The reader of the type `variable` asks whose bytes it reads (`reader.Source`), never the view:

| Source | Whose | |
|---|---|---|
| none | the program's own value, read where it is made | goes on |
| `IsBuilt` | a step's row | goes on |
| any other | what came in, or what plang kept | refused: `CreateItemDeclined`, 400, as an encryption key's reader refuses a name |

Why not the view: a run is read in a view that keeps, so a stranger's run would still bring a live one in its body.

## Tests first (plang-test-designer)

The stranger signs for real, with made-up values, and our app has a `%password%` of its own that is never in anything the program gets, sends or shows. Each asks what the program holds after, and not only that something failed.

1. At the top of a message. Red today.
2. An entry of a dict, and a row of a list. Security couldn't make one, since a sender's own writer resolves it first: sign the bytes as written.
3. In a program's own property (`property`). By reading, the hash refuses it today, so it may be green: then it's a pin, since the bytes will open it.
4. In the body of a run that a stranger sent.
5. In a `.plang` file somebody else made.
6. Still as before: a step's own row, a `variable` a program makes itself, and a run of our own that is saved and goes on.

Where a value is unread, the refusal comes when it is opened: then the step that uses it stops, and the rest of the message works. Say in the report which are red, which are pins, and which couldn't be made.

## Then the coder (plang-coder)

The change is in the reader of `variable`. What isn't settled: whether our own store or a run of ours ever holds a `variable` that has to come back. Run everything after the change, and if something of ours needs one, stop and tell me what, before working around it.

## Not here

`file` and `goal` from outside (`from-outside`, which waits for Ingi), a dict with a key twice (the backlog), and the check for utf-8 (it comes with the bytes).
