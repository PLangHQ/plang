# schema v4: what a sender reaches by naming a plang type inside plain json

Branch `schema` at 4755e88b4 (123 not built, the coder's snapshot fix not pushed). Run in plang, built from that commit, with
made-up secrets and local servers. A sent field is `{"type": {"name": X}, "value": …}`. Not run on runtime2.

**Verdict: FAIL.** A request body can carry a whole goal, and `call %form.a%` runs it with the app's full rights.

## The worst, all run

| Sender writes | The program's ordinary step | What happened |
|---|---|---|
| `goal`, a whole goal with steps | `call %form.a%` | its steps ran: wrote a file, read the app's file and sent it, deleted it, sent a program variable, and sent the program's `as sensitive` secret **whole** |
| `variable`, `"%s%"` or `"s"` | in a text, or http body | the program's own variable is shown or sent. `write out` alone prints `%s%` |
| `file`, `url` or `directory`, `{"path": "private-notes.txt"}` | http body, also `%form%` whole | the app's file is sent (a directory: its listing) |
| `error`, `{"key", "message"}` | any step that touches it | the step fails with the sender's key and text |
| `path` or `url`, a path outside the app or an address | `if %form.a% is empty` (http body too for the object forms) | the person is asked to allow the sender's path or address |

A field and a list's row behave the same.

## What held

- A secret named by a sent `variable` (`%key%`, `%holder%`, `%holder.key%`, `%!llm.setting.key%`): http stops with
  `SecretInside`, a text shows `****`. (A sent goal gets around this: it is the program's own step then.)
- `.data` is refused (`no permission gives`). Outside the app asks first; answered `n`, nothing was read or fetched.
- **Question 3:** a sent text, item, dict or list with `"template": "plang"` holds no variables, with or without a
  `variable` list. `%s%` stays `%s%`.
- **123 point 2 closes the goal:** the same goal sent without the `type` wrapper stays a dict, and `call` refuses it
  (`a goal is read from its .pr`).

## Which names plain json takes

- With a text value: `archive bool code code.dll conversation directory file goal item list number path sensitive tag text
  type url variable`.
- With an object value: `ask dict error identity message process setting snapshot window` (and `file url directory` above;
  `goal` with a real goal). `image`, `binary` take their base64 only, so they open nothing.
- `action step module warning channel permission signature screen browser task …` are refused.
- A made `process` and `window` came out empty (`id` 0 / -1): inert as far as run.
- A sent `sensitive` shows `****`, and sending `%form%` whole then fails (`SecretInside`).

## The other ways in

| Way | variable | file | goal | error |
|---|---|---|---|---|
| http answer | yes | yes | yes | yes |
| `.json` file | yes | yes | yes | yes |
| `.jsonl` line | yes | yes | yes | yes |
| llm answer (`format json`, local stand-in endpoint) | yes | yes | yes | yes |
| signed `application/plang`, another app, the row inside a dict | by the goal's body | yes | yes | yes |

The signed one: a second app signed `{"g": {goal row}}`, the first took it, `call %dg.g%` ran it and sent the receiver's
variable; `{"f": {file row}}` sent the receiver's `private-notes.txt`. **The signature says who wrote it, and any key is
accepted**, so it is no protection here.

## Question 5: what a plang answer should be allowed to bring

My ruling: from another actor, a row may only be a type **whose value is all of it**, a closed list like 31:
`text number bool date datetime time duration guid binary base64 image list dict item null hash size status tag culture
sensitive identity error`.

- `path` arrives as a text: a path from another machine names this one's file.
- Refused: `goal`, `variable`, `file`, `url`, `directory`, `archive`, `code`, `code.dll`, `setting`, `permission`,
  `process`, `window`, `channel`, `step`, `action`, and any name not on the list.
- `snapshot`: only when the signer is the app itself (a callback coming home). By reading; I ran no callback.
- `identity` is what the sender says, not who signed. `error` is meant to fail the step: keep it, but know it.
- The list is for the row at every depth, since the rows that got through were inside a dict.

Plang's store and `.pr` reads are not "from another actor" and keep every type.

## Seen on the way

- An honest plang app sending a `goal`, `file` or `identity` row **at the top** gets `DataHashMismatch` at the receiver:
  the value read back isn't what was signed. Inside a plain dict it passes. A `path` written `a.txt` passes only as `/a.txt`
  or inside a dict. Not analysed.
- `http.request` of an address ending `.plang` failed with `cannot make a 'wire' from a text value`. Not analysed.

## Rows for tests

1. Plain json (body, http answer, `.json`, `.jsonl`, llm): a `goal` row then `call` is refused; a `variable` row is a
   dict; a `file` row then an http send sends the dict; an `error` row fails nothing; `@schema: data` the same.
2. The same as a list's row and three dicts deep.
3. Plang from another actor: the refused names above, at the top and inside a dict.

Probes: scratchpad `rows/gen1.py`, `gen2.py`, `gen3.py`, `gen5.py`, `gen9.py`, `gen10.py` (not kept in the repo).

## "What this app signed keeps every type": holes (by reasoning, not run)

The app's signature says its key signed those bytes, not that the app chose the types in them.

1. **Signing sent bytes.** A send signs by itself, and a value not yet read is written as it came: the signed goal in
   the probe above went out exactly as the json file had it (seen). After 123 a sent dict shaped like a row, written
   that way and read back, is a row under our own signature. The fix needs a test: plain json in, plang out (a `.plang`
   file, a send), read again, still a dict, read and unread both.
2. **Sent back.** Any peer we send plang to holds a message this app signed. It can return it as a request: every type
   kept, and the peer picks which message and where. A `file` row we once sent comes back naming our file. The signature
   binds no recipient and no purpose.
3. "Signed by me" is a key. Apps or machines sharing an identity are all "me".

So: decide by the door, not the signer. The app's own stores (`.pr`, sqlite, snapshots) keep every type; what arrives
from outside gets the closed list whoever signed it; a callback coming home is its own door. A `.plang` file read from
the app's disk may keep every type only if (1) is closed.
