## architect — identity — 2026-12-17
**Target:** /CLAUDE.md (Runtime2 Conventions)
**Why:** Ingi flagged `SignAsync` in the identity branch's expected code: "No need for Async in method names, just Sign, everything is pretty much async in the plang runtime". No doc says this, and the runtime still has `GetAsync`, `CreateAsync`, `ListAsync`, `SignAsync`, `VerifyAsync`, `ExistsAsync`, so an architect or coder copying today's code keeps the suffix.
**Proposed change:**
```
- **No `Async` in a name.** Nearly everything in the runtime is async, so the suffix says nothing: `Sign`, `Verify`, `Get`, never `SignAsync`. A file a branch touches drops it (the boy scout rule).
```

## architect — v109 — 2026-12-19
**Target:** /CLAUDE.md (Debugging)
**Why:** Decision 109: every command-line setting is a real path on the app, written through the set door. A module's setting is reached through the registry, so its name gains `module.` (`--llm.setting.cache` → `--module.llm.setting.cache`), and debug, build and test turn on through `enabled`. The Debugging section's examples and "Any setting from the command line" line would mislead.
**Proposed change:**
```
- Any setting from the command line: `--<path>=<value>`, `app.` optional: a path on the app, written as a `set` step writes it (`- set %!app.<path>% = <value>`). `--channel.setting.format=plang`, `--build.setting.cache=skip`, `--test.setting.parallel=1`; a module's setting goes through the registry: `--module.llm.setting.cache=skip`. A bare `--x` on an object is `--x.enabled=true` (`--debug`, `--build`, `--test`); a made debug or build is enabled by default, so `--debug.setting.goal=Start` alone debugs. A path no setting takes is refused.
```

## architect — v113 — 2026-12-19
**Target:** /CLAUDE.md (Running plang Tests)
**Why:** Decision 113: what's tested is handed to the test list (`app.test.list`), and the line's words map to the app tree only, so `plang --test module/math` (a goal word under `--test`) is refused. Bots run a folder's tests often; the old form would fail.
**Proposed change:** after the `cd test && ../PlangConsole/bin/Debug/net10.0/plang --test` block, add:
```
  To run some of them, hand the test list where they are: `--test.list=module/math`, or several, `'--test.list=["module/math","module/list"]'` (the same write as `--test={"list":[…]}`). A goal word under `--test` is refused.
```
