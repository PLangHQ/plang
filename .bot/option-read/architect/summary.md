# option-read: the log

The plan is `plan/start.md`. It says only what holds now.

## Replaced decisions

| Replaced | By | What changed |
|---|---|---|
| 8: overriding `Given()` is the one place | 13 | an option that has failed stops every read of it, not only the first |
| 10: the option overrides `Value()` | 13 | it can't: `data<T>` hides the virtual `Value()` with one that isn't. A failed `data` goes through `Fail` again instead |

## 2026-12-28: the coder's question on part 1, answered

The coder stopped before it wrote any code (02225e73d, `../coder/v1/plan.md`): decision 10 doesn't compile. It compared the shapes in a small program of the same form, and its answer A stands, with the same line in `Held()`. It is a change inside two bodies of the locked core and no addition to its surface, so it is the architect's to rule. The coder now has an open session, `ph-coder-option-read`, which the architect messages directly.

## 2026-12-28: read against the code on planghost, and corrected

The architect on planghost has the branch now. Part 1's chain had just started and was stopped before the coder changed any code. The shape stands. Corrected: a second read of a failed option was silent, `Parse` opens a selected option past `Given()`, the build's `Scope` reads options too, and seven of part 1's tests are guards that can't be red first. All of it is from reading; nothing was run.

Seen beside it, not this branch's: `data.As<T>()` is internal and the generated code calls it, so by reading, a module in a DLL of its own can't be built with the generator today.

## 2026-12-28: brought up to date and sent to planghost

The plan is from 2026-12-26 and was read against runtime2 d26355f4e. Its shape holds. What moved: 19 places ask an option without reading it (12 were counted then), `Given()` needs an override on the option, `%!data%` in a `before` event reads options too, and an internal class has taken the name `option`. The work is in two parts with a review after each.

| Part | Status |
|---|---|
| 1: the type, and those who ask quietly | with the coder on planghost, its question answered |
| 2: the reads that don't read, and reading before acting | waits for part 1 |

## Decisions

| # | Decision | Whose |
|---|---|---|
| 1 | The generated code never reads an option. The action reads it when it needs it, and the error belongs there | Ingi: "very important because plang is lazy and should only read when needed" |
| 2 | The read stops the step, by an exception | Ingi: "Yes let's do this" |
| 3 | A type of its own, `data.option<T>` | Ingi, after the trial: "Yes on . option" |
| 4 | Whoever checks a step asks quietly; the option doesn't ask whether it's in a build | the architect, on the trial of Ingi's idea |
| 5 | `ToBooleanAsync` on an option becomes a read of its value (corrects what the architect first told Ingi) | the architect, on the trial |
| 6 | It's built on planghost | Ingi, 2026-12-28: "sure on the option-read" |
| 7 | Two parts, a review after each. Every action's options go through part 1, so a mistake there would be built on | the architect, 2026-12-28 |
| 8 | The option overrides `Given()`, the one place that takes its stop | the architect, by reading, 2026-12-28 |
| 9 | The internal class that holds all the options of one run becomes `option.list`, so one name doesn't mean two things | the architect, 2026-12-28 |
| 10 | An option that holds an error throws it at every read: it overrides `Value()` beside `Fail` and `Given()`. An action's first run judges its literals on the handler that then runs, so the error can be there before the action reads | the architect, by reading, 2026-12-28 |
| 11 | `Scope` asks quietly as `Validate` and `Build` do, and `Parse` reads a selected option through its `Copy()` | the architect, by reading, 2026-12-28 |
| 12 | A test of what stays as today is a guard. It is seen red against the bare type, not against runtime2 | the architect, 2026-12-28 |
| 13 | A read of a failed `data` goes through `Fail` again with the error it holds, in `Value()` and in `Held()`. A plain `data` answers as today; an option throws at every read. The option is two overrides, `Fail` and `Given()` | the coder's proposal, ruled by the architect, 2026-12-28 |
| 14 | The coder on planghost works in an open session and the architect messages it directly | Ingi, 2026-12-28: "You should send to ph-* coder" |

## Checked against what has been merged since 2026-12-26

| Branch | What it could have changed here | Found |
|---|---|---|
| `permission-gate` | an option that names a file the person is asked about | the question is a value, not a failed read, so it doesn't stop as an error. Test 14 |
| `last-answer`, `two-answers` | `%!data%` in a `before` event holds the options | new row in stage 1, test 13 |
| `sensitive` | the `****` in an http url | in the plan already, test 9 |
| `loop-once` | how a loop takes its options | nothing |
| `own-names` (not merged yet) | reading a `!` name | nothing: it changes what a name answers, not what a failed read does |
