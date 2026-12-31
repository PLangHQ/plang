# signature-bytes: the architect's log

## 2026-12-31: planned

The plan is [plan/start.md](plan/start.md). Written by `ph-architect-webserver` at runtime2 d5846d1e7 by reading; nothing is run and nothing is built. `architect` runs the build, on Ingi's yes. Ingi has said yes to all that was asked (10, 14, 15, 24, 25). Stage 2 was reshaped the same day at 7ee7e6c02, to 14 and 15 (16 to 23), and security passes it. Nothing is open with Ingi.

| Stage | What | Status |
|---|---|---|
| 0 | security reads the design | passed, with five changes; its probes are run. Stage 2 as reshaped is passed too (`../security/v4/design.md`), its one change a pin |
| first | a `variable` from outside is refused (12), `plan/brief-variable.md` | built (ab5c38ab5), passed by the codeanalyzer and security; merged into runtime2 alone (c37cb067b, 2026-12-31) |
| 1 | the bytes, and first the two rules they must not land without | complete (279c24d59a); codeanalyzer and security pass |
| 2 | what plang keeps, in four commits | complete (1db022e2cd): codeanalyzer (v5) and security (v8) pass, after a leak of `!` (v3) and a forged signature (v4) that the reviews found and the coder closed |
| 3 | the signer's words | tests pushed (0c88d25a0c, 9 red), the coder builds |
| after | P-384, a branch of its own (8) | not planned |

**`architect` read the plan against the code (seven points); each is in it.** 1, the template hole isn't there: `source`'s constructor gives a value from outside no variables, and `LoadVarsTests` pins it. I had missed it, and had told Ingi it was a danger; corrected in the plan and to Ingi. 2, a value made into another type kept its signature: now a rule (9). 3, the field is for everyone who signed, the app's own `sign` too. 4, the field asks the read's own view, and what a stranger's run may bring is said. 5, `Secret.Open`, `Secret.Opens` and `snapshot.Refusal` lean on the row's own signature: said. 6, the limit of 256 inside a record: a rule and a test. 7, P-384 waits (8).

**Security passes the design with five changes** (`../security/v1/design.md`, read at 61ac5c5c7, by reading). `architect` read each against the code, and so did I:

| # | Security's | In the plan |
|---|---|---|
| 1 | the table isn't whole: values no writer would write, `schema`, a type whose name is a file | the last two are in the table, refused today too. The values arrive today (security, run: an unopened value is pasted into the hash), so they are pins |
| 2 | a key twice: refused in the record, its type, every dict and the unopened slice | the record and its type. In a dict it is older than this branch: the backlog |
| 3 | bytes nobody read go on: utf-8, depth, size | utf-8 once, in `Wire.ReadBuffered`; depth where the bytes land; no new size cap; a line in the docs |
| 4 | bind the bytes to the item | another way (11): one member replaces the value and drops the signature. Security says yes. Its ask to limit `Keep` to a `source` isn't taken: a file and a url narrow too, and `Cacheable` says it |
| 5 | a stranger's run: one test | as it says |

Of its answers: `verify` and `Order` ask the bytes, `Reuse` keeps no signature a value arrived in from somebody else (one made for the row, a setting's or a permission's, stays as it is), the signature holds a copy of its own record's bytes, and `p384` is refused by its name.

**Found while reading its first point: the type `variable`** (12). A message that says its value is a `variable` gives a live one, that reads ours. Security ran it on runtime2: at the top it arrives today, and `set %x% = %answer%` puts our `%password%` in `%x%`; in a text it stays the name. In a dict it does too, by reading. So it is older than this branch, and `from-outside`'s plan has it (part 2, which waits for Ingi). In a program's own property only the hash refuses it, and that this branch would open. I had told Ingi that a text from outside gets none of our variables. That is so for a text, and not the whole answer.

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A signature covers the bytes as sent, for C# and the browser alike. A signed Data keeps its bytes; changing the value drops the signature | Ingi, 2026-12-30 (`plang-js` 15, `encryption` 62) |
| 2 | The bytes live on the signature next to the data, so what drops the signature drops them | mine |
| 3 | What plang keeps for itself is the app's own record, whole, with the layer others signed in a `signature` field. The value is there twice: as the app holds it, and as they signed it | replaced by 14: Ingi said no to two copies |
| 4 | What a record from outside says that plang never sends is skipped, not refused, as `properties` is (`encryption` 60). A field said twice is refused | mine, security reads it |
| 5 | The key signs the signer's words, each after its length, as their characters were sent; no json | mine |
| 6 | A signature made for a row of the store never leaves it: what is sent of that row is signed anew. Today it goes along when both forms are the same. The same for a normal file's record (18) | mine |
| 7 | Nothing reads an old signature: stores and `.plang` files made between the two merges start fresh, as `encryption` asked | mine, by the standing rule that nothing is kept for old versions. Ingi is told |
| 8 | plang learns to check P-384, by the name in the signature; it signs with Ed25519 itself. On a branch of its own after this one, since it adds and changes nothing | Ingi (`plang-js` 17); the branch of its own is `architect`'s, and I agree |
| 9 | Whoever puts another value in a Data drops its signature: `Declare` when it makes another value; `As<T>(answer)` is called only by tests, and goes | `architect`'s finding |
| 10 | A name inside what somebody signed goes on in the bytes that are sent on. Nobody reads it, here or further on. A name inside the value is data like any other | Ingi, 2026-12-31: "Ok", to: is it OK that we ignore a name that arrives? Told first: it can't be prevented, refusing would mean searching every value, and somebody's key is named in one's own app, beside the public key |
| 11 | After its birth a Data's value is replaced through one private member, which drops the signature. `Keep` is the exception, and a copy takes the value first and the signature after | `architect`'s, in place of security's pair of bytes and item; security agrees |
| 12 | `variable`'s own reader refuses one that came in, told by whose bytes it reads (`reader.Source`), never by the view. No mark on types, and nothing new in the core. `file` and `goal` stay with `from-outside`, where Ingi hasn't decided | mine, and how it is told is `architect`'s; security ran the danger. Built first and alone ([plan/brief-variable.md](plan/brief-variable.md)), since it touches nothing in the core. As built: it stays unread where it stands, and the first step that opens it stops (`CreateItemDeclined`), so the rest of a dict or a list still reads |
| 13 | A message that holds a `variable` can't be sent on, saved or stored: the look for secrets opens it. Of what plang keeps, only `%!app.variable.list%` puts variables there: the run goes on, and those can't be read after it | `architect` |
| 14 | **One copy.** What plang keeps (a row, a value closed with the app's own key, a normal `.plang` file) is the app's own record, under the app's signature, and its value is the layer Bob signed, untouched. What is about the value (`!`) lies in the app's record; one set on something inside lies there too, with its path, and is back where it was after the read. No `signature` field | Ingi, 2026-12-31: "I don't like 2 copies", with the shape: "signed / ! properties / value - signed by Bob" |
| 15 | **A normal `.plang` file keeps `!` again**, under the app's signature, and it is read only when the signature on top is the app's own. A message still never has it | Ingi, 2026-12-31: "Yes", to "Should a normal `.plang` file keep `!` again, as in your picture?" Told: anyone who is given the file can read the notes in it |
| 16 | The app's signature is over its own record, never over Bob's. Only the record right under the outermost signature may hold somebody's layer as its value, in any view, since a file may be given to another app. What is in the layer is read in `Out`, whatever the record around it is read in | mine |
| 17 | A record that has nothing to say isn't written, as for a closed value today: a normal file of what Bob signed, with nothing about it, stays the layers over each other, as a message | mine |
| 18 | A normal file is written in a view of its own, `View.File` (what `Out` shows, and `!`), which the file's channel asks for by `View.Saved`. It is read in `Out` and checked, and only then, not sent and under the app's own signature, is its record read again with its `!`, from the bytes that were checked. The llm module's `message` and `tool.call` get `[Out]`, else a file keeps empty objects | mine; the two on `View` are the locked core, Ingi's yes (25) |
| 19 | What is about something inside a signed value lies in `inside`: a row for each, with its path as a variable's own steps. Found by one walk of the opened value at the save; put on by the read before the signature is set. In a row whose value nobody signed it lies in its place, as today | mine, for 14 |
| 20 | A `!` set on something inside goes on up as any other write does, and keeps the signature (`Keep`). By reading it is lost today: it lands on a copy of the row, and nothing says so. A commit of its own, first in stage 2 | mine; 14 can't hold without it |
| 21 | In a value the app signed with `sign`, what is read back is what was signed. Not kept: an identity's `Name`, `Created` and `Secret`; an encryption key's `Name`, `Id`, `Lock`, `Created`, `Secret` and `PrivateKey`; the schema a value was made by. Their own rows lose nothing | mine. `architect` tells Ingi |
| 22 | In a normal file with a `!` the value is always a signed layer: the app's own when nobody else signed it. So `!` is never sent, not by a friend who was given the file either, and a file with a `!` has one form. A row stays as it is, since it never leaves | `architect`; I had weighed it and left it |
| 23 | The two signatures such a save makes are one act: the same nonce and time. What is read from one's own file is then sent as a value nobody signed, under one signature, and the layer taken out of the file is a replay to whoever read the file | mine, for 22; security asked for the same (v4, A) |
| 24 | On `!`, the credentials of an http answer are `****`: the answer's `Set-Cookie`, and the request's `Authorization`, `Proxy-Authorization` and `Cookie`. A commit of its own, before a file keeps `!` | Ingi, 2026-12-31: "Ok", with 25, to: a normal file keeps every `!`, also the address and the headers, with login headers as `****`? Told first: a token typed straight into an address or another header is in the file as it was typed; security's word. A step that reads the cookie off `!headers` can't any more |
| 25 | **The locked core's list is a yes.** New: the shape of what plang keeps (a signed value exactly as it came, and `inside`), `View.File` and `View.Saved`, `Raw` that takes bytes. Gone: `Data.Digest`, `Data.As<T>(answer)`, `View.Arrived`, `View.Signed` | Ingi, 2026-12-31: "Ok", to the list as it stands in the plan. The surface golden is re-pinned with this number |
| 26 | A signature `type` is read when it is `ed25519` or the type of the app's own signer; any other is refused by its name | the coder's, taken by me: a replaced default signer must read what it signed |
| 27 | A `properties` a sender signs at the top of their own record goes on in their bytes and is read by nobody, as a name does (10) | mine; asked of security with stage 1's review |
| 28 | A `!` keeps the signature only where the signature does not cover it: a run's covers its notes, and so does one made for a row, also for a note on something inside | mine, on the test designer's question |
| 29 | `variable.list.Replace` (locked: variable memory) takes the Data in place of the bare value, so a write that was only about the value keeps its signature. No new member. The golden is re-pinned with this number | Ingi, 2026-12-31, through `plang-orchestrator`: "Ok on replace" |
| 30 | A signature over a signature signs the one under it as its raw bytes, not its base64: it is a number, and no spelling has to be kept | the test designer's choice, taken by me |

## Weighed and left

- (Taken after all, as 14: the note inside lies beside them with its path.) **Only the signed bytes in the store, with the name and the notes on the layer around them.** One copy in place of two. But a note set on a row inside a signed value (`%order.lines[0]!note%`) keeps the signature and has no place in those bytes: it would be lost at the save, and nothing would say so.
- (Taken after all, as 22.) **In a normal file, a signature of the app's own around the value alone, under the record with the notes,** when nobody else signed it. I left it for the one more signature in each such file.
- **The schema kept beside a signed value,** as `!` is. More to keep and to believe, for a check that a message and a file never had.
- **Refusing what plang never sends**, in place of skipping it. Stricter, but the check would have to open every value to find it, and a newer plang.js with one more field would be refused by every older plang.

## Replaced decisions

| What | By | What changed |
|---|---|---|
| what I told `architect` first: the Data keeps the bytes | 2 | the signature keeps them |
| my first shape: the name on the signature's layer | 3 | the name is in the app's own record, under its signature |
| P-384 as a part of stage 4 | 8 | a branch of its own |
| 9, how it is done: `Declare` drops it when it makes another value | 11 | one member for every writer, `Declare` among them |
| 3, the value kept twice, with a `signature` field | 14 | the value is Bob's layer itself, once |
| what 6 said: of a row of the store | 18 | a normal file's record too: what is sent of it is signed anew |
| in 30a7afe0f: in a file, the notes on a value nobody signed lie in the bytes the app signs, and go along from a friend's app | 22 | the value has its own layer, and the notes are around it |
| what 11 said: `Keep` is asked by a read alone | 20 | a `!` set on something inside asks it too |
| `encryption` 60, its half on files: a normal `.plang` file holds no `!` | 15 | it does, and is believed only under the app's own signature. The other half stands: `!` is never sent |
