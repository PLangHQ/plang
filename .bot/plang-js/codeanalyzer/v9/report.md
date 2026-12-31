# codeanalyzer v9: plang.js stage 2a, the round on v8 — PASS, next: tester

Judged `1ac194996` (code `b4d32e67c`). Scope: `6f1eba6e7..b4d32e67c`, the five scripts and two test files, read whole.

Patterns: one question, one answer, on the element (12); "No runtime code for tests" (branch rule).

## Findings
None.

## v8's findings
1. **second answer, "is this this site's?"** — fixed. `Goal.isThisSites` (protocol and origin) is the one answer;
   `Element.isPlangs` and `Message.#send` ask it. The other reads of `origin` (`Goal.has`, `GoalPattern.has`) ask a
   different thing, whether two are the same goal. `Link` and `Form` both go through `isPlangs`, so a `blob:` link or
   form action stays the browser's.
2. **`Signature.under`** — gone; nothing reads it.
3. The nit: `Element.closest`, one caller, renamed.

## Mutation
`isThisSites` with the protocol half taken out: `SendTests.WhatIsTheBrowsers_StaysTheBrowsers` and the `blob:` row of
`GoalTests.AnAddressThatIsNotThisSites_…` go red, one each. So the row guards the taking and the refusal both. Reverted.

## Passes
| Smell | |
|---|---|
| second answer, fork, verb+noun, glued name, creative name, naked collection, middleman, cross-file lock, stored twice, split lifecycle, flat copy, raw hand-off, stray helper, broken seal, opened box, clr leak, late stamp, envelope, eager placement | no |

`isThisSites` is an `is` boolean, so no verb+noun. No C# production file changed, so no locked-core surface. Guards
return early. No comment narrates history. Nothing to simplify.

## Gate
Not rerun: the coder's `./dev.sh full` on `b4d32e67c`, one red (`ATeachingFileThatCantBeRead_…`, the container runs as
root).

## Bench
planghost (i5-11300H), `BENCH_SKIP="build birth request"` (the diff's C# is tests only). Row in `Tools/Bench/record.md`.

| | `cb018a5b8` (v8) | `1ac194996` | lowest on record for the branch |
|---|---|---|---|
| sweep | 130.0 s | 145.7 s (red: Modules, the same one) | 102.6 s |
| `plang --test` | 7.2 s, 587 pass | 7.0 s, 587 pass | 4.4 s |

The sweep is 15.7 s up, past its ±7 s band, and **the number is not to be trusted**: the machine's 1-minute load was 39
before the run and 43 after it, on 8 cpus, and the suites took up to five times their expected time (Modules 2m13
against 43 s, Wire 2m09 against 25 s). The row's load column (2.65) is only what was read where the measurement started.
The diff adds one row to one test and takes an assertion out, so it has no part that could cost that. Not a finding.
`plang --test`'s growth over the older rows is as v8 said: it came with the merge of runtime2.
