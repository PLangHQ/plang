## architect — identity — 2026-12-17
**Target:** /CLAUDE.md (Runtime2 Conventions)
**Why:** Ingi flagged `SignAsync` in the identity branch's expected code: "No need for Async in method names, just Sign, everything is pretty much async in the plang runtime". No doc says this, and the runtime still has `GetAsync`, `CreateAsync`, `ListAsync`, `SignAsync`, `VerifyAsync`, `ExistsAsync`, so an architect or coder copying today's code keeps the suffix.
**Proposed change:**
```
- **No `Async` in a name.** Nearly everything in the runtime is async, so the suffix says nothing: `Sign`, `Verify`, `Get`, never `SignAsync`. A file a branch touches drops it (the boy scout rule).
```
