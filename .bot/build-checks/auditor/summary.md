# build-checks — auditor

**Version:** v1, PASS at 2b8713349 (parent runtime2 0ea52f1b5). Next: docs.

**What this is:** the branch asks the decider about one action before a build refuses for it, warns on a call to a missing goal, lets `add` and member writes fill a null, writes a destination-less query back, and runs a loop's items through the step's chain.

**What was done:** read the seams between the builder's goals/templates and the C#, and the decision pairs 14–18 and 22–27; ran `plang --test` (335 of 336, 1 skipped) and the C# sweep (one known red). Probe tests were reverted. Details: `v1/report.md`.

**Open, not blocking:** a failed sort with a recovery leaves the recovery's answer in the list:

```
- sort %people%, on error set %note% = 'sort failed'     / %people% becomes "sort failed"
```

`empty %cart%` has no test from its words. Docs: `build-checks.md`'s "Agree" part.
