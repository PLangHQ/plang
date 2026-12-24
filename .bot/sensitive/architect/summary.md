# sensitive: the architect's log

Cut from runtime2 d200c5ae4, 2026-12-24, while the schema branch was being talked through with Ingi. The plan is `plan/start.md`, security's run is `../security/v1/result.md` (copied from the branch `schema`, 548846d8b).

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A step that uses a secret gets its characters or stops; only a showing gives `****` | the architect (security delegated), from security's report |
| 2 | `hash` and `verify` read a secret's characters. A value holding one stops the step and names the field: json text with `****` in it is nobody's digest, and one with the characters needs a view of its own (locked) | the architect |
| 3 | A secret is compared by its characters, exactly as written (a text ignores capitals, a password must not), in constant time, with another secret or a text. A secret answers only whether it is empty and whether it is equal: `contains`, `starts with` and `ends with` stop, on either side of it (first ruled: asked of its characters; the coder showed that the text on the other side reads it as `****` too, and a schema's `pattern` is where a password's rules belong). It has no order | the architect |
| 4 | `sign` of a value that is or holds a secret stops. The signature plang puts on what it sends stays: it covers what the other side gets, `****` | the architect; security asked to refuse everything that crosses, which would have stopped an ordinary send that only shows the mask |
| 5 | No writer of its own for finding a secret, and no walk over the rows: the walk misses a secret in a type's own member, and the writer writes each value twice. The difference between using and showing is a view's. Proposed to Ingi: one more view, where a secret stops the write. Until then only what `sensitive` answers by itself is built (1a) | the architect, on the coder's questions a and b |
| 6 | A snapshot that holds a secret can be signed: its own view leaves the secret out | the architect, on the coder's question c |
| 7 | A request sends the real value of a secret the step names (`header Authorization="Bearer %key%"`), and a text built from a secret is a secret itself: used whole, shown as `****`. One that is only carried inside something bigger (`%form%` with a password in it) stops the step, which names the field | Ingi, 2026-12-24: "yes when step defines it", to requests. Asked next: the same for a file, the terminal and an llm message, and the view it needs |
| 8 | Unread bytes are pasted only into a write for the view they were written for; else they are read and the value writes itself. Stage 0, before everything else. (First ruled: what was written for others may be pasted into a write for use too. Replaced by 10: it let a hidden secret be hashed or not by whether the value was read.) | the architect, from the leak the coder found |
| 9 | A value's letters, for `starts with`, `ends with` and `contains`, are one internal member of `item`, today's `ToString()` by default, where a secret stops. Not the json of the new view: it would change what lists and numbers answer | the architect; the member is on the locked core, so it goes to Ingi with the view |
| 10 | A secret whose characters are the mask was hidden by who sent it: `hash`, `verify`, `==` and any use stop, by itself (1a) and inside something bigger, read or unread (1b). Else a login that hashes a received message says yes to every password | the architect, on the coder's question |
| 11 | The llm key, the decider's key and an identity's private key are `sensitive` values, not texts tagged `[Sensitive]`: naming one shows `****`, using one works. Carries out app-systems 681; the attribute itself stays for now | the architect, from security's run; the direction was Ingi's list in 681 |
