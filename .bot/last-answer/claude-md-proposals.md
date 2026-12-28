
## architect — v1 — 2026-12-28
**Target:** /CLAUDE.md, under "Build"
**Why:** Ingi, 2026-12-28: the builder should look critically at the prompts it sends when it runs into trouble. The decider had been told since September that error handling is the module `error`'s, while `on.error` lives in `on`; nobody had read the whole prompt while its scores were measured.
**Proposed change:**
```
- **A step builds wrong: read the whole prompt first.** Before a sentence of teaching is added, read everything the decider or the writer was sent for that step, as rendered: is something in it wrong, out of date, against something else in it, or said twice? Fix that first, and say in the report what was found.
```
