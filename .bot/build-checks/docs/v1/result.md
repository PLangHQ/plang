# docs v1 — result

## CHANGELOG

- A build asks the decider about an action before it refuses an answer because of it.
- A build warns about a call to a goal that isn't there.
- `clear %x%` and `empty %x%` set the variable to null.
- `add` and a write on a field work on a variable that holds null.
- A query with no destination and no variable to write back to is no longer refused; its answer is in `%!data%`.
- A query's write-back runs in a condition's body and in a recovery too.
- A loop's item runs the actions after the loop through the step's own chain.

## The code against the plan

- The architect's list says an action held inside another is asked about. The code asks for the main work and a recovery only, and refuses one in a condition's body, a callback or an event, as `plan/start.md` says.

## Noticed, not changed

- `architecture.md` waits for Ingi (a short map). It still has the old modifier-era text.
- `building_plang_tests.md`, `os/system/modules/catalog.md` ("Modifier classification") and `code-modules.md` still describe `error.handle`, `cache.wrap` and `timeout.after`. `catalog.md` is under `os/system/modules/`, so editing it re-runs the decider fixtures and page goldens.
- `docs/modules/list.md` and `variable.md` are older hand-written pages; only the parts this branch touches are corrected. `list.md` still describes `range` and `split` parameters without a check against the code.
