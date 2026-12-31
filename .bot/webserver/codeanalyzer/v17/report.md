# codeanalyzer v17: webserver stage 7, second round

**Verdict: PASS**, with one item for the architect. Nothing for the coder or the builder.
**Next:** the brief's chain has security after this; then the architect.

Judged `1fc75ea2ef` (code `c6c2738bfc`) against my v16 (`5878df1170`) and the stage against `3741d1fd5`.

## v16's findings

| v16 | Now | Pattern |
|---|---|---|
| 1, a replaced route is held | closed at the root: `type/route/place` owns what is counted, `_next` and the lock are gone. No old route is referenced. Its test is `ARouteWhosePlaceWasTaken_IsLetGo` | the value answers, on the element |
| 2, `["/order"]` gives the POST | closed: one lookup over both lists, the running one first at one method | one question, one answer |
| 3, a broken read ahead loses bytes | closed: the body keeps the failure and throws it to whoever reads that far. Not letting it out of `Refused` is right, since `after request` must run | one door |
| small: percentiles over 6 min, `metric.Now`, `turn.list.Limit`, `named` | all closed | |

## The brief's three questions, after the fix

- **A part of a new setup:** none seen. `next.Route.Follow` runs before the one volatile write that puts it in place, and
  nobody can reach `next`'s routes before that.
- **Who owns the old app:** unchanged, the count in `setup`. `HeldMemory_DoesntGrowWithChanges` holds 200 changes under
  17 KB each.
- **Held per request and not given back when it throws:** nothing found.

## Smells (Pass 1b, the fix diff and the files it touched)

| Smell | |
|---|---|
| flat copy | looked at: a route keeps `Method` and its segments beside `Place`, which has both. No: they never change, and a route's segments carry its own value names, which the place's needn't |
| glued name, creative name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, raw hand-off, stray helper | no |
| broken seal, opened box, clr leak, late stamp, envelope | no |
| fork, eager placement, second answer, verb+noun | no |

Locked core: nothing added; the golden's one change is the module's own `named` → `name.list`. No nested-`if` form.

## Tests

- `plang --test`, `plan/webserver`: **46 of 46**, 0 stale.
- I did not run the C# tests. The coder's gate is on `c6c2738bfc`, the code judged here. The v16 mutations (rows 112,
  113, 132, 134, 139, 141) went red on the code before the fix and were not repeated.

## Bench (planghost, i5-11300H, 8 cpus; rows in `record.md`, `ca-v17`)

| | v15, stage 6 | v16 | now |
|---|---|---|---|
| Sub birth / sub request | 35 KB / 180 KB | 35 KB / 180 KB | 35 KB / 180 KB |
| Root birth | 11.51 ms, 2397 KB | 11.87 ms, 2445 KB | 11.59 ms, 2446 KB |
| Root request | 16.67 ms, 3532 KB | 17.01 ms, 3591 KB | 17.12 ms, 3590 KB |

Held memory is flat (sub 2.3, root 2.2 MB). Rests not repeated: the fix touches neither the store nor its pool.

**Load test**, at load 1.7, no request but a 200:

- `text`, `page` and `post` match the coder's rows.
- `file` over http at 1 / 16 / 64 / 256: 5038 / 14715 / 15418 / 15560, against 4969 / 18650 / 19199 / 16768. v16's
  half figure was the loaded machine. Over https mine are higher than the coder's (13049 against 7958 at 16). No file's
  path changed since, so I read both gaps as run to run.
- Silent connections: 9999 held, a page answered beside them.
- `page` peaks at 16 visitors (1025 a second) and is 750 at 64, as the coder found. That supports reading 16 from the
  rule. Whether an app whose goals wait should have it is the coder's open question to you.

## For the architect

**Root birth is 48 KB over stage 6, and root request 58 KB, both outside their bands (±25, ±3), and no decision says
so yet.** By reading, not measured: it is stage 7's new types (`webserver.route`, `route.list`, `metric`,
`metric.span`), born once in each root app. That is the mechanism decision 136 accepted for stage 6. The rule wants the
number in the decisions, so it needs a line like 136. It is no code for the coder, so it doesn't fail the stage.
