# kept-values v1 — what happened before, and now

"Before" was run on 228955cf0's code.

| | Before | Now |
|---|---|---|
| The four steps under "Why" | There, but not silent: `%back.total%` stopped with `VariableNotFound … %back% is empty`; the file held the content under the type `file` | The total |
| A json, text or image file nobody opened, kept in a `.plang` file, the store, or sent | Read back empty; inside a dict or list it was written as its path | Its value, with the content's own type |
| `{"path": "private-notes.txt"}` in an unopened json file, or from an address | By itself it opened the app's own `private-notes.txt` on the read | The dict; nothing is opened, in either app |
| A value whose type makes nothing of it | Silently empty (`file`, `url`, `directory`, `bool`, `number`, `code.dll`, `app.call` …), or a raw .NET exception (`process`, `window`, `identity` …) | An error naming the type, 400 |
| `DataHashMismatch` (point 2) | **Gone already.** Identity, goal, file, path, url and directory sent by themselves between two apps all pass, with real signing too | Nothing built; row 7's test was green from the start |
| An address ending in `.plang` (point 3) | There: `cannot make a 'wire<plang>' from a dict value` | Answers its value |

## Decided while building

- **A snapshot keeps the reference** (`{path}`): a run goes on in the app it stopped in. The plan's row 6 holds there as it did.
- **Content that can't be read stops the write** with its own error (a file that is gone: `NotFound`), and nothing is written.
- **A content whose read waits for a permission answer** is refused as `PermissionDenied`; it was a .NET null reference. By reading, no test.
- **A template file** is written with its variables filled in, in a `.plang` file and when sent.
- **A secret inside a file the step names** stops the save, named from the step's own name (`form.v`).
- **A bare `setting`** still reads as empty: it is a node that holds no record.
- **Null, and an empty text for `bool` and `number`,** are still empty.

## Found, not built (in `.bot/architect/backlog.md`)

- Any value that holds variables put in plang's store reads back as `DataHashMismatch`, a literal one too. A template file kept in the store now meets it; before it was read back empty.
- A csv table once opened can't be read back after it is saved or sent.
- A goal that holds `%x%` can't be sent or saved.
- An identity kept in a snapshot by itself can't be read back.
- Point 4, json lines: a file of them nobody opened now comes back as its records from a `.plang` file, sent, and from the store. The value unread under another reference is still point 4's.
