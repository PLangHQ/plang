## architect — v1 — 2026-12-29
**Target:** /CLAUDE.md, under "Build", after "A step builds wrong: read the whole prompt first"
**Why:** on `file-in-text`, `variable.exists` and `variable.defined` were told apart in four rounds of counting. `defined`'s examples were all on `%x%` and `exists`' all on `%report%`, so the llm learned the name with the words. With one name in both, `if %x% does not exist` went from 4 to 10 of 10 and `if %order% does not exist` from 3 to 8 (`.bot/file-in-text/builder/counts.md`).
**Proposed change:**
```
- **Two actions told apart by their examples use the same variable name in both** (`if %report% exists` beside `if %report% is set`), so only the words differ. A name that stands in one action's examples alone is learned as a sign of that action. And a teaching is counted on names its examples don't use.
```
