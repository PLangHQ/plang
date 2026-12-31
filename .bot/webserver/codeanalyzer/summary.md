# webserver, codeanalyzer

**Version:** v4, stage 2 run 1, round 2. **Verdict: FAIL, next: coder** (builder has nothing to fix). Details in
`v4/report.md`.

**What this is.** A web server that starts, answers a GET by running a goal, and stops.

**What was done.** Re-reviewed the coder's fixes for v3's 11 findings: all answered. Probed with a throwaway C# test,
ran two announced mutations, benched birth and request (row added to `Tools/Bench/record.md`).

**Flagged this round**

- `ParameterUnnamed` from a held call prints the value, not `%x%` (`module/goal/call.cs:66`).
- `type/list/Code.cs` pre-sizes every app's class table: sub birth 35 → 39 KB. Pre-size the scanned one only.

**Open for the architect:** `on start … in parallel`; the two new internal members; a decision line for the root bytes;
v3's five points.

**Example**

```
before:  [{<the name before =>: %x%}]: %x% alone is one value with no name
now:     [{<the name before =>: made-up-value}]: made-up-value alone is one value with no name
```
