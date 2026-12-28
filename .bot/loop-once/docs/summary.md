# docs summary: loop-once

**Version:** v1. **Verdict:** pass.

**What this is.** A loop alone runs what follows it.

**Done.** `doc/loops.md`, `docs/modules/error.md`, `Documentation/v0.2/execution-flow.md`.

**Open.** Merge waits for the gate and the architect.

**Example**

```plang
- foreach %orders%, call Ship order=%item%, on error call Noted
```
