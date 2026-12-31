# signature-bytes v2 — two probes on runtime2 (d5846d1e7), then change 4

Probe test written, run and removed (copy kept in the scratchpad, not committed). A stranger's app signs for real (its own key); made-up values only. Unopened value pasted into the hash, read in `Out` by the other app.

## Probe 1: what arrives today
| value | arrives | read gives |
|---|---|---|
| json: a key twice `{"a":1,"a":2}` | yes | `{a: 2}` (the last) |
| json: unknown field in the value | yes | kept: `{a:1, zzz:{deep:true}}` |
| json: other spaces and field order | yes | read as written |
| json: `1e999` | yes | `Infinity` |
| json: `007` | yes | read fails (`MaterializeFailed`) |
| json: bytes that aren't utf-8 | yes | `{a: ��}`, no failure |
| json: lone surrogate escape | yes | read fails (`MaterializeFailed`) |
| path `a/../../b` | yes | normalised to a place outside the app's root (`/tmp/b`); the gate is `Authorize` |
| path `a//b\c/./d` | yes | `/a/b/c/d` |
| number typed `1e999` / `007` / `-0` | yes | `Infinity` / `7` / `0` |
| datetime `2026-12-31 00:00:00Z` | yes | read fails |
| datetime `2026-12-31` | yes | read as midnight UTC |
So the architect's reading holds: the unopened slot is pasted. The non-canonical forms are pins, not new with the bytes. Key twice arrives with the last counted today, and goes to the backlog (agreed). The utf-8 row is real today: a reader gets replacement characters.

## Probe 2: the type `variable` — a finding on runtime2 today
`{"type":{"name":"variable"},"value":"%password%"}` at the top of a message signed by a stranger: **arrives**, and a step that uses it as a value (`variable.set(Value=%answer%)` after `answer = got`) **gets the reader's own `%password%`** (the made-up one). In a text (`"[%answer%]"`) it stays `%password%`, so only a use of the value itself resolves. A `variable` that is a dict's entry, built by a sender, was not made: the sender's own writer resolves it first (`VariableNotFound`); by a json-kind slot the entry is a plain dict and doesn't resolve. `property` and the body of a run: by reading only.
Rating: high where a goal passes a received value on (an answer, a log, a send, an echo), since `password`, `apiKey` and `token` are names a stranger guesses; medium where it can't. A sensitive variable is stopped by the send view, a plain one is not. It is today's runtime2, before the bytes. The refusal in `variable`'s own reader on this branch closes it for every position, so pin all four (top, dict entry, `property`, a run's body), and say whether runtime2 gets the one-line door before the merge.

## Change 4, the other way
Yes. One private member replaces the value and drops the signature; a copy and a face take the value first, the signature after; this stops a row from saying it too, which a check at the paste would not. Two asks: (a) `Keep` is the one exception, so let it replace only when the old item is a `source` the answer was parsed from (or the same item), anything else is a replacement; (b) a test per write of a structure that changes where it stands, and per `_item =` site (`data/this.cs`: 304-313, 332, 344, 365, 426, 507, 668). What my pair would catch that this does not: only a fault inside `Keep`, and (a) covers it.
