# docs summary: two-answers

**Version:** v1. **Verdict:** pass, on the condition that decision 8 lands in code.

**What this is.** Eleven places where plang gave one answer and meant another, among them `append` replacing a file.

**Done.** `doc/` databases, modules; `docs/modules/` http, crypto, llm, list; `Documentation/v0.2/` bans, filesystem-permission, type-system.

**Open.** The 1 KB/s rule is still in `ReadLimitedBytes` (coder). Merge waits for the review, security, the tester's gate and the architect's word.

**Example**

```plang
- append line "done" to 'app.log'
```
