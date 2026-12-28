# docs summary: json-append

**Version:** v1. **Verdict:** pass, at 12b1d52a0 (review still running).

**What this is.** `append` to a `.json` file adds to the list in it, and one file is written by one step at a time.

**Done.** `doc/databases.md`, `Documentation/v0.2/type-system.md`, `filesystem-permission.md`, CLAUDE.md "How a branch is worked".

**Open.** Anything the review changes. Merge waits for the architect.

**Example**

```plang
- append %order% to 'orders.json'
```
