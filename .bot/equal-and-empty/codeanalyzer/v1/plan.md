# codeanalyzer v1: equal-and-empty, the one review of the whole branch (d52dc4bf2, against origin/runtime2)

1. Read start.md and the architect's decisions 1 to 62.
2. OBP by pattern, every touched production file read whole; older findings with their commit.
3. Locked core: each member added or removed, against the decision that has Ingi's yes.
4. Order / Equals / CompareTo / hash; IsEmpty against the table; the `\%` rule in its five places; Cover/Meant; assert.compare beside `if`.
5. Who still hands path.Equals a string through object (tell the architect at once).
6. Probes and mutations (announced, reverted): IsEmpty, the escape, Order on path and image, AssertUnvarying, Reduce keeping a written null.
7. Bench for the parts the diff touches; record.md's three items.
