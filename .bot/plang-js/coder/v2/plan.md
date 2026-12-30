# coder v2: plang-js, the review's fixes

Patterns: saved and read back by one rule (1); one question, one answer (5); a value is whole at birth (6); an error answers whole (8).

1. `property/list`: read by the data reader, a bare null is not there; written as its record.
2. `store`: option (a), a database that is there but silent, or that errors, fails the ask; the open goes on, so a late answer serves the next ask. `open` that throws keeps today's memory key. For the architect to confirm.
3. `Store.add` keeps the first, in memory too.
4. `plang.js.targets`: the list of sources is an input.
5. "itself when it is one" moves to `TypeList.create`.
6. `Error` takes everything at birth, readonly.
7. The two names.
8. `cdp` throws `AppException`. The review says nothing else moves; it does: `Browser.Stop` and the cursor's ask swallow `InvalidOperationException` from this path, so their filters take `AppException` too.
9. Nits: depth, `data.signature` refuses another Data's signature, the no-op in `Page`. Left: base64, number grammar, `Identity`.

Each behaviour gets its test, seen red first.
