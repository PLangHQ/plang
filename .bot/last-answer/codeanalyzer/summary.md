# codeanalyzer: last-answer

**Version:** v1

**What this is:** `%!data%` becomes the last data given to the goal you're in. Plan: `.bot/last-answer/architect/plan/start.md`.

**Done**
- `v1/suite-cost.md`: where the C# suite's time goes (Modules), and the 63 slow tests.
- `v1/report.md`: review of stages 1 (5858f17e0) and 2 (ee78a0338). **FAIL** → coder: `%!data%` for a before-event is built even when nothing reads it and is read twice; `stream/this.cs:72` has no test.

**Still to do**
- Review stage 3 (9b0f9a6ec).
- Modules before and after the slow-test cuts (5858f17e0 against 18ac1fab7), then 4-5 settings runs. Ask coder, builder and test designer before starting.
