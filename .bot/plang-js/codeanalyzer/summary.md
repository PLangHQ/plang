# codeanalyzer, plang-js

**Version:** v17

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`,
before/after). A click with a `before` that waits is held by the browser and done again after.

**What was done:** v16 failed it. Coder v17 (`c3a51f8a64`) fixed all three findings: the held click is of the button or link,
not of what was hit in it; a signed entry is read as its value; four guards pinned. v17 judged `830d230f26`:
**FAIL, next coder** (`v17/report.md`).
1. major: a `before` that disables a named button sends the form without its `name=value` (probed).
2. minor: `input`, `area`, `label`, `summary` in the click's selector are held by no test.

**Open for the architect:** C# reads no signed entry (before 3b); coder's N2, N3 in `coder/v17/result.md`.

**Code example** (finding 1's fix): the submitter counts whatever its `disabled` says.

```ts
if (input !== this.#submitter && input.matches(':disabled')) continue;
```
