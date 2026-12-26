# schema v5: past the json fix (e80ec117d, decisions 126 and 129)

At 247fcba78, built. Run in plang with made-up secrets and local servers.

## The fix holds for what it covers

- All 128 type names, six value shapes each: every one arrives as a `dict` (768 of 768).
- Http answer, `.jsonl`, `.json`, llm answer, a sent goal: `call` refuses a dict; variable, file and error rows are dicts.
- `@schema` rows: `ReservedKey`.
- A sender's json text taken `as dict` stays dicts. (`as item` leaves it a text.)
- An unsigned `.plang` file is refused (`UnsignedPlang`).
- A json file that was opened, an http answer, and a dict around one, saved or sent as plang and read back: all dicts.

## Open: a json file nobody opened still picks what is opened (high)

A file holding `{"path": "private-notes.txt"}`, read but not looked into, then saved as `.plang` or sent as
`application/plang`, is written as `{"type": {"name": "file", "kind": "json"}, "value": <the sender's object>}`. Read back,
that is a `file`, and the file takes its `path` from the sender's object.

| What the program did | What happened |
|---|---|
| save it as `.plang`, read it, look into it, `write out` or send it | **the app's `private-notes.txt` was shown and sent** |
| **send it to a second app** as `application/plang` | the second app showed and sent **its own** `private-notes.txt` |
| the same with `path` = `.data/data.sqlite` | refused |
| with a path outside the app, or an address | the person is asked (answered `n`) |

The sender names no type, as the coder said. The source's type does (`file`), and the sender names the path. The second
row needs no look into the value first; the first does (without one, the signed document itself is shown).

Only json with a `path` was shown to open. `.txt`, `.jsonl`, `.csv`, `.yaml` sources were saved and read back without
being looked into, so what they open was **not** established. `.bin` was refused. A `file.read` of an address asked the
person at the save. Not checked whether this is older than e80ec117d or on runtime2.

**Rule I'd give:** a file row's `value` is a location only as a file writes its own. A content nobody opened is written as
its location or as what it holds, never as its bytes under `file`. Test: `{"path": x}` in a `.json` nobody opens, saved and
sent, read back and looked into: the dict `{path: x}`, nothing opened.

## Still open, as decided

A plang answer signed by another app names any type (v4). Ingi's, in the backlog.

Probes: scratchpad `rows/gen11.py` to `gen14.py` (not kept in the repo).
