# json-append: the log

Cut from `two-answers`. The plan is `plan/start.md`.

| # | Decision | From |
|---|---|---|
| 1 | **`append` to a `.json` file always leaves a valid list.** A file with one value becomes a list with it first; a list has its last `]` written over. The architect wanted an error for the one value, since a step that reads it as one would break; that was wrong, a list's `%order.id%` is its first row's | Ingi, 2026-12-28: "it's just one item, so that's very cheap. But as soon as we have the array, we can just append"; read in the code |
| 2 | **One writer at a time for each file,** held by plang's own file system | Ingi, 2026-12-28: "a dictionary or something that kind of says, now I'm locked and now I'm released" |
| 3 | **A branch of its own, right after `two-answers`,** with the three additions to the locked core the plan names | Ingi, 2026-12-28: "Okay, let's go for it." |
| 4 | `save` takes the lock as `append` does, and so does every other write that lands in a file; reading doesn't. An appended list adds its rows, as in `.jsonl` | the architect; `save` told to Ingi |
| 5 | **The disk's `Append` is the method that writes over a file's end,** `Append(Place p, byte[] end, long? from = null)`, in place of the one that took a text: no second one beside it. The lock comes to a sub app's file system through its maker, by an internal constructor. Both are within Ingi's yes (3) | the coder's proposal; the architect, 2026-12-28 |
| 6 | **json refuses a `Prefix` or a `Postfix` only when what's added isn't one JSON value with it.** A line break is a space there. Replaces the plan's "they're an error there" | the coder's proposal; the architect, 2026-12-28 |
| 7 | **Every kind gets `Append`: how a value is added to a file of that format.** The base answers "at the end"; json has its own answer, inside the list. Nobody asks whether a file is json. It answers what goes where, and the disk writes. One name all the way down: `file.append`, `path.Append`, `kind.Append` (the coder had `Added`). A new virtual on the locked core | Ingi, 2026-12-28: "There should be no if JSON. JSON knows how to write itself", then "Okay, so every kind gets append. That's fine. That's how it's supposed to be. Yes." |
| 8 | **A list is judged by how it begins and ends, no more.** One that is broken earlier on (`[{bad]`, `[1,]`) is added to and stays broken; nothing in it is lost, and the next read says so. Checking it all would read the whole file at every append, which decision 1 is there to avoid. The plan's table said any invalid JSON is an error; it now says which | found by plang-docs; the architect, 2026-12-28 |
