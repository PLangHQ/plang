## coder — v1 — 2026-12-30
**Target:** /CLAUDE.md
**Why:** A module's type named with a common word (`address`) took that word from every app: an app's own `address.schema.json` then lost to it. Two schema tests caught it.
**Proposed change:** Under "Runtime2 Conventions":
```
- **A module's type leaves common words to the program.** A type's name is a word every app's steps and schema files share, so a module's own type that no step names is written with its module (`route.address`, `tool.call`) and says `Internal => true`.
```
