# option-read: the log

The plan is `plan/start.md`. It says only what holds now.

## 2026-12-28: brought up to date and sent to planghost

The plan is from 2026-12-26 and was read against runtime2 d26355f4e. Its shape holds. What moved: 19 places ask an option without reading it (12 were counted then), `Given()` needs an override on the option, `%!data%` in a `before` event reads options too, and an internal class has taken the name `option`. The work is in two parts with a review after each.

| Part | Status |
|---|---|
| 1: the type, and those who ask quietly | sent to planghost |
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

## Checked against what has been merged since 2026-12-26

| Branch | What it could have changed here | Found |
|---|---|---|
| `permission-gate` | an option that names a file the person is asked about | the question is a value, not a failed read, so it doesn't stop as an error. Test 14 |
| `last-answer`, `two-answers` | `%!data%` in a `before` event holds the options | new row in stage 1, test 13 |
| `sensitive` | the `****` in an http url | in the plan already, test 9 |
| `loop-once` | how a loop takes its options | nothing |
| `own-names` (not merged yet) | reading a `!` name | nothing: it changes what a name answers, not what a failed read does |
