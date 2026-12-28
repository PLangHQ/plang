# docs summary: allow-list

**Version:** v1. **Verdict:** pass.

**What this is.** A step that calls a goal by a variable says which goals it may call.

**Done.** `doc/` calling-goals (rules, before and after, errors), start (pointer), goals-in-other-folders (example); `docs/modules/goal.md`; `Documentation/v0.2/build-checks.md`.

**Open.** Merge waits for the architect.

**Example**

```plang
- call %answer.goal%, allow ShowPrice, ShowStock
```
