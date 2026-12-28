# docs summary: kept-values

**Version:** v1. **Verdict:** pass.

**What this is.** A file or url that is kept or sent is opened and written as its value.

**Done.** `doc/databases.md`, `docs/modules/signing.md`, `Documentation/v0.2/` wire-serialization and type-system.

**Open.** Merge waits for the full run and the architect.

**Example**

```plang
- read file 'order.json', write to %order%
- save %order% to 'kept.plang'
```
