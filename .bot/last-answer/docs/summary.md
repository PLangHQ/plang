# docs summary — last-answer

**Version:** v1. **Verdict:** pass.

**What this is.** `%!data%` is the last data given to the goal you're in. The docs now say what each kind of goal is first handed, that an event leaves the program's value alone, that it is never saved, and what the build newly refuses.

**Done.** `Documentation/v0.2/` events, io-channels, build-checks, build, snapshots, callbacks, goals-steps, execution-flow, variables; `doc/` events, variables, errors; `docs/modules/` error, http, llm, permission.

**`on.error`'s `Key`.** `docs/modules/error.md` and `doc/errors.md` say a step can name the error in its own words; `build-checks.md` says what `[Implied]` means and when a kept set is asked about. The architect's CLAUDE.md proposal (read the whole prompt first) is applied.

**Open.** Merge waits for the tester and Ingi's go.

**Example**

```plang
- before saving a file, call Check

Check
- set %file% = %!data%
- write out "%file.path% holds %file.value%"
```
