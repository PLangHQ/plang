## architect — v1 — 2026-12-27
**Target:** /CLAUDE.md
**Why:** `path.AuthGate` is removed on this branch (decision 10, Ingi's yes). The rule "No `System.IO.*` reaches in production C#" names it as the only thing that stops out-of-root reads and writes, and says that a manual `Authorize` is for take-over APIs. After the branch, `Authorize` is the one door, and its answer is read one way.
**Proposed change:** in that rule, replace the sentence that starts "Every verb passes through `path.AuthGate(verb)`" with:

```
Every verb asks `path.Authorize(verb, context)` first (`type/item/path/this.Authorize.cs`), the only thing stopping out-of-root reads/writes. It answers null when the app may, else the answer to hand back whole (a refusal, or a question that still waits): `if (await Authorize(Verb.read, context) is { } refused) return …From(refused);`. Never read its `Success` alone.
```

## architect — v2 — 2026-12-27
**Target:** /CLAUDE.md
**Why:** replaces v1 above, which was right until decision 52 (Ingi's yes): `Authorize` no longer answers null for a yes. It answers the place it judged, and the disk's methods take only that, so what is touched is what was judged. Two build errors hold it (PLNG007, PLNG008).
**Proposed change:** in the rule "No `System.IO.*` reaches in production C#":

(a) replace the sentence that starts "Every verb passes through `path.AuthGate(verb)`" with:

```
Every verb asks `path.Authorize(verb, context)` first (`type/item/path/this.Authorize.cs`), the only thing stopping out-of-root reads/writes. It answers the place it judged (`path.file.place`), or the answer to hand back whole: a refusal, or a question that still waits. Open it with `.Use<Place>(place => …)`, never by its `Success` alone. The disk's methods take a place and nothing else; only the path calls them (PLNG007), and only the gate makes a place (PLNG008), both build errors.
```

(b) replace the sentence that starts "`.Absolute` discipline:" with:

```
`.Absolute` discipline: what opens by a name itself (sqlite, `Assembly.LoadFrom`, a program's start, Chromium) asks `path.Authorize(verb, context)`, takes the `Absolute` of the place it answers, and calls `filesystem.Look(place)` right before the name is used.
```
