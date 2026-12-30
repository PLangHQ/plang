# cleanup review, plan

Written after the review began (the plan step was skipped at the start).

Scope: `a7c3f11fd..089d5443f`, as the architect asked. Later commits (a test row, teaching, `.pr`, docs) are not reviewed.

1. Part 1 (attempt, cache, timeout, event, clause): read, then mutate order, hit, retry, cut, fault.
2. The `item.Has` walk at a bind: probe what it builds and costs.
3. The pick: read and mutate its two rules.
4. Parts 3 and 4: what went, and whether a test of real behaviour went with it.
5. Bench: birth and request; bytes per action against the parent.
