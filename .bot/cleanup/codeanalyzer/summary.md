# cleanup — codeanalyzer v1

**What this is:** the branch's one review of `a7c3f11fd..089d5443f`: a cache or timeout held by `on.event` now runs
whole (`goal/step/action/attempt/`), counting inside an `if` builds, and code only tests called is removed.

**What was done:** read, mutated, probed and benched. Full findings in `v1/report.md`; first verdict fail on small things, all four closed by 1fce42375 (pass),
nothing blocking.

- Found at first: three lines in the attempt that turned no test red (the early return on a cache hit, the fresh
  attempt on retry, the cut kept in `Begin`), and a lookup of actions by name in `clause/this.cs`.
- 1fce42375 adds a test for each line, seen red with the line removed, and asks `module.Actions`.
- Bytes are flat; an action with no clause allocates 88 bytes less than on the parent.

**Next:** nothing for codeanalyzer; the coder's full run is the gate.

**Example** (finding 1): without `if (result.Handled) return result;` in `attempt/this.cs`,
`AClauseInsideACacheThatHits_NeverBegins` now fails.
