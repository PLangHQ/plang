# security — schema

**Version:** v1. **FAIL** (on runtime2's code, d200c5ae4; the branch has no code yet).

**What this is:** the architect asked whether hashing a `sensitive` value hashes its mask, before the schema branch lets a form field be sensitive.

**What was done:** probed with made-up values. It does, and most other uses take `****` too. Details, table and proposed fix in `v1/result.md`; findings in `../security-report.json`.

**Open:** 1 and 2 High (hash/verify, signature), 3 and 4 Medium (comparisons, sends). The sends need Ingi's design call.

```
verify second-password against hash(first-password)  →  true
```

**Next:** architect rules, coder fixes, security re-runs the probes.
