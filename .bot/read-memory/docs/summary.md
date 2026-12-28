# docs summary: read-memory

**Version:** v1. **Verdict:** pass.

**What this is.** A read json file and a finished parallel item are let go instead of being held.

**Done.** `Documentation/v0.2/type-system.md` (a parse is kept while held), `good_to_know.md` (an answer holds its context). No user-facing page changes: no syntax or member is new.

**Open.** Merge waits for the architect's word on the full run.

**Example**

```plang
- read orders.json, write to %orders%
- write out %orders.id%
```
