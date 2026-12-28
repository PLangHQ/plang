# docs summary — last-answer

**Version:** v1. **Verdict:** pass.

**What this is.** `%!data%` is the last data given to the goal you're in. The docs now say what each kind of goal is first handed, that an event leaves the program's value alone, that it is never saved, and what the build newly refuses.

**Done.** `Documentation/v0.2/` events, io-channels, build-checks, build, snapshots, callbacks, goals-steps, execution-flow, variables; `doc/` events, variables, errors; `docs/modules/` error, http, llm, permission.

**Open.** `on.error`'s `Key` docs wait for the builder's measuring. Merge waits for Ingi's go.

**Example**

```plang
- before saving a file, call Check

Check
- set %file% = %!data%
- write out "%file.path% holds %file.value%"
```
