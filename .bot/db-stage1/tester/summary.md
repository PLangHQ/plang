# tester summary: db-stage1

**Version:** v35 (run 10, the last of stage 1, judged at 4c2a67e92). **PASS.**

**What this is:** plang's database module. Run 10: `goal.IsCached` as one awaited member, a build that refuses what the
run refuses in `create data source`, the llm's words for data sources and `where`, and the last plang tests.

**What was done:** broke `IsCached` two ways (5 and 1 red), read the new plang tests and their `.pr`, took the coder's
and builder's counts (no new red name). No coverage run (187), no code changed. Details: `v35/result.md`.

**Next:** auditor, docs, merge. Open for the architect: security 20 (nothing in code holds `Source` to the step's words).

```plang
- select * from products where name does not contain apple, write to %without%   / (…) is not true
- assert %without!count% equals 2                                                / not (…) gives 1
```
