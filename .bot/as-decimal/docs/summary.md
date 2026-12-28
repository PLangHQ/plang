# docs summary: as-decimal

**Version:** v1. **Verdict:** pass.

**What this is.** A value declared as a kind is that kind.

**Done.** `docs/modules/math.md`, `docs/modules/variable.md`, `Documentation/Runtime2/data-spec.md` section 19.

**Open.** Merge waits for the gate and the architect.

**Example**

```plang
- set %price% = 3.10 as decimal
- set %vat% = %price% * 0.24
```
