# coder v2 — plan (read-memory)

All five points of the review, no change of behaviour.
1. `OpenedInTwoContextsForNoWrite_IsLetGo`, watching the opened values; seen red without the line.
2. `_read`'s comment says the value is held strongly, until when, and why.
3. `AskedWhetherItIsEmptyThenRead_IsParsedOnce` replaces the old guard: truth first, then the read; seen red when the
   parse isn't kept.
4. The parse's summary moves to `Value`; the comment without a field goes.
5. The backlog line.
