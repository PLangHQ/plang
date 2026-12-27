## architect — v1 — 2026-12-27
**Target:** /CLAUDE.md
**Why:** `path.AuthGate` is removed on this branch (decision 10, Ingi's yes). The rule "No `System.IO.*` reaches in production C#" names it as the only thing that stops out-of-root reads and writes, and says that a manual `Authorize` is for take-over APIs. After the branch, `Authorize` is the one door, and its answer is read one way.
**Proposed change:** in that rule, replace the sentence that starts "Every verb passes through `path.AuthGate(verb)`" with:

```
Every verb asks `path.Authorize(verb, context)` first (`type/item/path/this.Authorize.cs`), the only thing stopping out-of-root reads/writes. It answers null when the app may, else the answer to hand back whole (a refusal, or a question that still waits): `if (await Authorize(Verb.read, context) is { } refused) return …From(refused);`. Never read its `Success` alone.
```
