# json-append: the log

Cut from `two-answers`. The plan is `plan/start.md`.

| # | Decision | From |
|---|---|---|
| 1 | **`append` to a `.json` file always leaves a valid list.** A file with one value becomes a list with it first; a list has its last `]` written over. The architect wanted an error for the one value, since a step that reads it as one would break; that was wrong, a list's `%order.id%` is its first row's | Ingi, 2026-12-28: "it's just one item, so that's very cheap. But as soon as we have the array, we can just append"; read in the code |
| 2 | **One writer at a time for each file,** held by plang's own file system | Ingi, 2026-12-28: "a dictionary or something that kind of says, now I'm locked and now I'm released" |
| 3 | **A branch of its own, right after `two-answers`,** with the three additions to the locked core the plan names | Ingi, 2026-12-28: "Okay, let's go for it." |
| 4 | `save` takes the lock as `append` does, and so does every other write that lands in a file; reading doesn't. An appended list adds its rows, as in `.jsonl` | the architect; `save` told to Ingi |
