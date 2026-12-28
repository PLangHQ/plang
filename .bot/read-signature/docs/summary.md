# docs summary: read-signature

**Version:** v1. **Verdict:** pass.

**What this is.** Who signed a read file is answered at once, and only by the checked signature.

**Done.** `docs/modules/signing.md`, `Documentation/v0.2/variables.md`.

**Open.** Merge waits for the gate and the architect.

**Example**

```plang
- read file 'config.plang', write to %config%
- write out %config!signature.identity%
```
