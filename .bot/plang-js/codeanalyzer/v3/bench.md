# Bench, stage 2a (planghost, i5-11300H, 8 cpus)

`BENCH_SKIP="build birth request"`: the diff is `js/plang` and C# tests, no runtime code.

| | this run, `d067359e8` | nearest planghost row (2026-12-28, `decider-model`, `ea027a1cc`) |
|---|---|---|
| `plang --test` | 4.4 s, 553 pass, 0 fail | 3.9 s, 453 pass |
| C# sweep | 104.3 s, red: Modules | 104.4 s, red: Modules |

The sweep didn't grow with the stage's Chromium tests. `plang --test` took 0.5 s more with 100 more tests, and this
diff touches nothing it runs. The one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in
the baseline. No finding. `build` was not run: stage 2a changes no project or targets file.
