# tester — never-set

**Version:** v1. **Verdict:** PASS on fdfafb6b9, two small findings (`v1/result.md`).

## What this is
A step that reads a variable never set stops with `VariableNotFound`. I tested for wrong stops, ways past, the error's words and its suggestion, clauses, and mutations.

## What was done
Gate green but for the known root test. Probes in `v1/probe/`. No production or test file changed.

Open: (1) `set default %x% to empty` doesn't work for list actions, math, indexes; (2) no test for `IsName`'s `_isMoment`.

## Code example
```
- set default %rows% to empty
- count %rows%          → NotA: 'rows' is a null, not a list
```
