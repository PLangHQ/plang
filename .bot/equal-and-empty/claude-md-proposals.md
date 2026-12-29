## architect — v1 — 2026-12-29
**Target:** /CLAUDE.md
**Why:** Until this branch `is empty` was "not truthy", so 0 was empty. They are two questions now, and a new type has to answer both. The Truthiness bullet speaks only of one.
**Proposed change:** add after the bullet "Truthiness — `IBooleanResolvable`" under "Runtime2 Conventions":
```
- **Empty and equal are the value's own answers.** `is empty` asks `data.IsEmpty()`, which asks the value it holds; a type that can hold nothing (no characters, no rows, no bytes) overrides `item.IsEmpty`, every other never is. 0 and false are never empty, so emptiness is not "not truthy". A type compares itself in one private place, which both `Order` (what a step asks) and `Equals` (what .NET asks) ask, and its hash agrees with its `Equals`. A new type gets its row in `EveryTypeTests`.
```
