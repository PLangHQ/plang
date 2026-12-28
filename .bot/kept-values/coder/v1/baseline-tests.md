# Baseline (on 228955cf0's production code, the new tests in the tree)

The task asks for the touched classes and those around them, never the full run, so this is no full baseline and `plang --test` was not run.

| Suite (neighbouring classes) | Total | Failed before | Failed after | Skipped |
|---|---|---|---|---|
| Modules | 4150 before, 4156 after | 94, all new tests | 0 | 0 |
| Wire (with `SurfaceTests`) | 281 | 0 | 0 | 4 |
| Types | 335 | 0 | 0 | 1 |
| Data | 215 | 0 | 0 | 3 |
| Runtime | 199 | 0 | 0 | 3 |

The new classes: 118 tests, 94 red before the change. The 24 green from the start: json after one field was read (9), a null is still empty (5), `{path}` through a snapshot (6), a `.json` address still told at build (1), both identity cases (2), a `.plang` save of a file that is gone (1).
Six were added after the change (a template file, a secret in a `.plang` file), so they were not seen red first. 124 in all, all green.
