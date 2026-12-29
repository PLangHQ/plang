# security summary: db-stage1

**Version:** v1 (read of the plan at 9bf967f1a, nothing built).

**What this is:** The plan for plang's database module (SQLite first, data sources, a setup goal that runs in the middle of a step, authorizer lists for what each action may do). Security reads it before the coder starts.

**What was done:** `v1/result.md` answers the architect's six points, worst first, with conditions C1–C7. `v1/verdict.json` is a pass (no critical or high open). One medium to change before build: decision 51 (a called goal inherits the caller's data source: a goal written for `data` can end in a database the user writes). Three medium conditions: the authorizer set per statement on a pooled connection and never a statement cached across actions; the setup goal's five rules (whole paths, own database only, no recursion, written parts, source of the value); a length cap on a variable in a data source's name, device names, and `max_page_count`.

**Next:** the coder runs the authorizer from C# on a pool first (decision 53). Security reads the diff of each stage. Stage 2 (SQL from a variable) leans hardest on F2.

```text
authorizer, per statement:  set(list of this action)  →  prepare  →  run  →  set(refuse everything)
```
