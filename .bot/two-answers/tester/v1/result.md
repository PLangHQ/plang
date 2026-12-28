# tester v1 — PASS, nothing blocking

| | 54bbe1310 | parent 27b9d542d |
|---|---|---|
| C# | 11,021 run, 3 red | 10,968 run, 1 red |
| plang | 430: 429 pass, 1 skipped | 423: 422 pass, 1 skipped |

Reds: `ATeachingFileThatCantBeRead…` (both sides, root). On the branch also `S212ad_TwelveFilesThatDouble_AreNoSchema`
(10.25 s, limit 10) and `S219b_WholeNumbers_TakeSeconds` (timeout), at load 46-69 on 8 cores. Rerun: `SchemaDepthTests`
12/12, `SchemaRefTests` 27/27. Load.

The seven `append` plang tests say what their names say, each `.pr` has the matching action, and each saves or deletes
its file first.

Backlog (not blocking): those two tests hold wall-clock limits that a loaded machine breaks.

Not run: live llm (the builder's), faults, coverage.
