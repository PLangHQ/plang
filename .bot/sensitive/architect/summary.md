# sensitive: the architect's log

Cut from runtime2 d200c5ae4, 2026-12-24, while the schema branch was being talked through with Ingi. The plan is `plan/start.md`, security's run is `../security/v1/result.md` (copied from the branch `schema`, 548846d8b).

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | A step that uses a secret gets its characters or stops; only a showing gives `****` | the architect (security delegated), from security's report |
| 2 | `hash` and `verify` read a secret's characters. A value holding one stops the step and names the field: json text with `****` in it is nobody's digest, and one with the characters needs a view of its own (locked) | the architect |
| 3 | A secret is compared by its characters, exactly as written (a text ignores capitals, a password must not), in constant time, with another secret or a text. `contains` and `starts with` the same. It has no order | the architect |
| 4 | `sign` of a value that is or holds a secret stops. The signature plang puts on what it sends stays: it covers what the other side gets, `****` | the architect; security asked to refuse everything that crosses, which would have stopped an ordinary send that only shows the mask |
| 5 | What a request, a file and a built text do with a secret is Ingi's (stage 2). Until he says, they are as today | open |
