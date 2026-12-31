# webserver stage 2, run 1, round 3: review

**Verdict: PASS.** v4's two findings are fixed, and I found nothing new in them. The builder had nothing to do.

Judged `5f04d7b35` (code `c8c116565`), diff from `d984eb0b1`.

## v4's findings (patterns: the value answers; decided at birth)

1. **`ParameterUnnamed` printed the value** (`module/goal/call.cs:57`): fixed. It asks `Parameter.Peek()`. Probed
   directly and through an event: `%x%`'s value is in neither message. `%list%` prints `%list%`, and
   `[{"": %x%}]` prints `[%x%]`. `[%x%]`, `["%x%"]` and `"a %x% b"` don't read as formal at all. The probe is deleted.
2. **Every app had room for 512 classes** (`type/list/Code.cs`): fixed. Only the scanned list's `Code` does. A sub
   birth is 35 KB again.

## Bench

planghost (i5-11300H, 8 cpus), load 2.38. Row added to `Tools/Bench/record.md`.

| KB | parent `a53873144` | v4 | now | band |
|---|---|---|---|---|
| sub birth | 35 | 39 | 35 | ±2 |
| root birth | 2,040 | 2,068 | 2,050 | ±25 |
| sub request | 194 | 183 | 180 | ±3 |
| root request | 3,126 | 3,162 | **3,155** (+29) | ±3 |

Held memory is flat (sub 1.5, 2.0, 2.0, 2.0; root 0.1, 2.0, 2.0, 2.0).

**Root request is outside its band.** Its parts are in `coder/v4/result.md`: about 20 KB is four new item types a root
reads once (`webserver.path` and three settings classes), and about 6 KB has no single cause found. Nothing in the code
should change for it. It is still not in the branch's decisions, which is where the rule wants the reason.
**Architect:** record it (asked in v4 too).

## Passes

- **OBP and shape smells** on the changed lines: no new hit. **Locked core:** no added non-private member; `Code` is
  `internal` and nested, and its new constructor is its own.
- **Deletion test:** without the `call.cs` fix, `AParameterWithNoName_IsRefused_AsItWasWritten` fails (the coder saw it
  red; my v4 mutation showed the two texts). The pre-size has no test; the bench is what shows it.
- **Builder:** its report says nothing changed for it, and the diff agrees (no `.pr`, teaching or plang test).
- **Gate:** not run again. The coder's on `c8c116565`: Modules 70 red (68 run-2 stubs, one waiting for files, one old),
  other suites 0, plang 581 pass, 16 stale, 1 skipped.

## Older, in a file this round touched

For the coder's run 2 on this branch (boy scout rule; not a reason to send it back now):

- `type/list/this.cs:386-388`: the `<summary>` for `Property(...)` sits on the `_member` field, so `Property` (line 451)
  has none. The field went in between them in `963b65b5ae`. Move the three lines down.

For the backlog, since `type.list` is locked: `Kind(type, context)`, `Extension(string, context)` and
`this[type, context]` (lines 60, 172, 206) take a context they don't use. Changing them needs Ingi's yes.

## Still open for the architect (from v4)

`on start … in parallel` answers success although the setup fails; the two internal members; v3's `app.Settle`,
`origin.server`, route parameters read per request, `.query`, a page that starts a server; the `before` event on
`goal.call` seeing the whole goal as `%!data.name%`.
