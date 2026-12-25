# sensitive stage 2 (senders, 45, 64, 41, 49, the look) at 4de304de1: MAJOR ISSUES

Left out as asked: `Judge`'s shape and the relay's cost.

## Run by me
- Sweep: 1 red of 2736 in Modules (the teaching file); the other suites green. No recorded llm answer changed.
- Each sender with `%forms.random%` (one of the two holds a secret), 60 sends, against a fake server and `sh`.
- Message content, received values and query specs on runtime2 and the branch.
- Mutation: `Use.Pastes` looking into a snapshot again, full sweep, reverted.
- `Tools/Bench/run.sh` (birth, request, ptest), row added.

## Findings

**1. High, 68 by run: a received dict written as plain json is plang's rows** (pattern 1).
```
%d% = {"a": {"n": 1, "t": ["x"]}}, sent as plang, received, file.save("o.json", %got%)
runtime2:  {"a":{"n":1,"t":["x"]}}
branch:    {"a":{"n":{"type":{"name":"number","kind":"long"},"value":1},"t":{"type":{"name":"list"},"value":[...
```
An unread slice is pasted into json as into plang: `wire.Write(json)` asks the view, never the format. That is what
a server or a file gets. runtime2 does it too for a nested part (`%got.a%`) and an unpacked archive, but its message
was bare, so a whole received dict came out clean. Fix: plang's bytes are pasted into plang only.

**2. For 66: every sender that judges and then reads again** (pattern 12). "out" is sends of 60 with the password in
clear.

| sender | where | out |
|---|---|---|
| request body | `channel/type/stream` (`Sends`) → `Encode` | 11 |
| form body | `http/code/Default.cs` `Fields`: `Judge`, then `Value()` | 15 |
| `Header=` as one variable (`DefaultHeaders` by reading) | `Headers`: `Judge(given)`, then `given.Value()` | 17 |
| upload content | `ResolveUploadContentAsync`: `Judge`, `Value()`, `Body()` | 3 |
| `file.save` | `channel/type/file` → `Encode` | 15 |
| `file.save` to a url | `path/http` `WriteText` → `Encode` | by reading (every round was refused) |
| program input | `program/this.Run.cs:79-89`: reads before it judges | 13 |
| `terminal.send` | `process/this.cs`: `Judge`, then `data.Value()` | 14 |
| `Environment=` as one variable | `program/this.cs:146` | 19 |
| `Parameter=` as one variable | `program/this.cs:116` | by reading |
| binary content | `binary/this.cs:138`: `Judge`, then `data.Value()` | by reading |

Safe: the url (settled, then judged: 0 of 60), a header, parameter or environment entry picked inside the written
container (each judged after it is read: 0), and everything in `View.Bare`, which stops at any secret whatever was
judged (archive, window, link, screen).

**3. Medium: a dict or list as a header, parameter or environment value goes as its C# type name** (pattern 8; 60).
`View.Text` lowers it with `Clr<object>()` and takes `ToString()`:
```
Header={"X-A": {"a": 1}}      ->  X-A=System.Collections.Generic.Dictionary`2[System.String,System.Object]
Parameter=[{"a": 1}, [1, 2]]  ->  the same two names
```
As on runtime2, by reading. 60 says it is written, never its type's name.

**4. Medium (71), half right: the table grows per check of a built record, but I got no arriving message to do it.**
10,000 direct digests of an identity in `View.Out.Arrived`: 3 → 10,003 entries, 2.7 MB held (about 280 bytes each).
A file: none. 3,100 arrivals each of a dict, an identity, an identity as a property, a signed value and a date:
3-4 entries, because the record arrives as unread bytes and is pasted. So the defect is real and 70's constant is
right; "every arriving record" is more than the runs show.

**5. Medium: an image as a message's content is sent to the llm as the words `[70 bytes]`, and answers ok** (49).
A binary answers `InvalidCastException: cannot lower a Byte[] into String`. runtime2 fails both, with an unrelated
`CreateItemDeclined %onstream%`. A dict written literally as content still throws `MissingMethodException` on both:
a message list with no variable returns before `Said` is reached.

**6. Medium (67 covers the relay, not this): the look costs as much as the write.** 10,000 rows as json: 57 MB and
about 350 ms in `Out`, 116 MB and about 700 ms in `Send`. A large text: no extra, the writer keeps nothing now.

**7. Low: nothing pins the snapshot loop's fix.** With `Use.Pastes` looking into a snapshot again, the sweep has the
same one red.

**8. Low, `http/code/Default.cs` read whole:** `OnStream.Value()` is asked twice on one path (lines 92, 101); line
781 tests `asChoice is { }` twice.

## The questions
- **The look, 1 (snapshot):** a slice is skipped only when written in its type's own view. One I built that calls
  itself a snapshot was pasted with the secret it held, unlooked, and the receiver refused it (`DataHashMismatch`).
  Its secret is its own sender's; I found no way to get one of ours into such a slice. A sender who computes the
  hash their own way: not tried.
- **2 (`Value(object?)`):** no caller. It should refuse, as jsonl's does; it is dead either way.
- **3 (depth):** lists, dicts and records all count. By reading.
- **4 (what is visited):** the value's write, a record's properties and an added property. Names are not looked,
  and are texts. By reading.
- **45:** an archive of a file round-trips; a dict or list holding a file and a secret stops and says what takes one.
- **65:** I don't disagree. The secret prints in the child, which 65 says.
- **A redirect (by reading, not run):** .NET drops `Authorization` and follows with the other headers, and resends a
  body on 307/308, as before the branch. Kept: a url that held a secret is kept as first shown; one that didn't is
  kept as the last address, so a server that echoes a secret header into `Location` would be kept in clear.
- **49, where it belongs:** with the message type. `query.Said` looks up `Content` in another type's record and
  builds the record again; a message's own birth should take its content as text, and then the literal path is
  covered too.
- **Without a secret** (a text uploaded as a form, an upload that can't be written): not run.

## Bench (4de304de1, load 20)
Birth 53 KB sub / 2206 KB root, request 243 KB / 4079 KB, held 2.2 MB: in band. `plang --test` 338 pass, 0 fail.
Times at this load say nothing.
