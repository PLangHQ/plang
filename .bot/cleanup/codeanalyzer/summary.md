# cleanup — codeanalyzer v1

**What this is:** the branch's one review of `a7c3f11fd..089d5443f`: a cache or timeout held by `on.event` now runs
whole (`goal/step/action/attempt/`), counting inside an `if` builds, and code only tests called is removed.

**What was done:** read, mutated, probed and benched. Full findings in `v1/report.md`; first verdict fail on small things, all four closed by 1fce42375 (pass),
nothing blocking.

- Three lines in the attempt turn no test red: the early return on a cache hit, the fresh attempt on retry, the cut
  kept in `Begin`.
- `clause/this.cs:38` looks actions up by name again where `module.Actions` holds them.
- Bytes are flat; an action with no clause allocates 88 bytes less than on the parent.

**Next:** nothing for codeanalyzer; the coder's full run is the gate.

**Example** (the pattern of finding 1): remove `if (result.Handled) return result;` in `attempt/this.cs` and every
clause test stays green.
