# docs — build-checks

**Version:** v1

**What this is:** a build now asks the decider before refusing an answer over one action, warns about a call to a missing goal, and treats a null variable as never set for `add` and field writes, so `clear %cart%` is a set to null. This pass documents it.

**What was done:** `Documentation/v0.2/build-checks.md` rewritten; `builder-runtime.md`, `execution-flow.md`, `goals-steps.md` rewritten to what the code does; `debug.md`'s call table; `os/system/builder/{builder,bootstrap}.code.md`; `doc/variables.md`, `doc/calling-goals.md`, `docs/modules/{list,variable}.md`; `good_to_know.md`'s index. No production code, no teaching markdown, no pins.

**Checked:** read against the code; the missing-goal warning's text came from a real build of a formal step. The other plang examples come from the branch's own tests and the builder's live runs; I did not build them again. The C# and plang suites were not run by me (nothing they read changed).

**Example:**

```plang
- clear %cart%
- add "apple" to %cart%
```

**Left:** see `v1/result.md`, "Noticed, not changed".
