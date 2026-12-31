# no-reflection: first measurement, 049bd2972 against runtime2 1bfe7885f

Release, this box (i7-8665U), both trees built side by side, runs alternating, no key set.

| What | Base | Tip | Plan says |
|---|---|---|---|
| root app cold start (`cold`, fresh process to the end of the first goal, 30 runs, median) | 575.7 ms (jit 355.8) | 576.1 ms (jit 355.8) | not up: **met** |
| CLI, `SetTrue.goal`, process start to exit, 30 runs | 641 ms (min 610) | 635 ms (min 607) | not up: **met** |
| CLI, `Condition.test.goal`, 40 runs | 690 ms (min 655) | 699 ms (min 646) | **met** (inside the noise) |
| root request bytes | 3,605 / 3,600 KB | 3,464 / 3,463 KB | about 90 less: **140 less** |
| root birth bytes | 2,151 / 2,150 KB | 2,101 / 2,100 KB | |
| sub request, sub birth bytes | 209/211, 39 KB | 211/209, 39 KB | flat |
| held after 3,000 root requests | 2.1 MB | 2.0 MB | flat |
| whole catalog, first app in a fresh process (140 actions, 381 options, 20 runs) | 36.0 ms (jit 15.9), 2,654 KB | 90.3 ms (jit 73.4), 668 KB | not slower: **missed, +54 ms** |
| whole catalog, a second app | 8.9 ms, 2,008 KB | 19.2 ms (jit 6.4), 629 KB | +10 ms |

- **The CLI's two folders:** run from its own tree's `test/`, the tip read 28 ms slower. Both binaries in one folder are equal (above), and in the other folder equal too (706 and 712 ms): the folder, not the code. Cold-start times of two trees are compared in one folder.
- **The second app in the cold run** is born 4.6 ms slower (34.2 to 38.8 ms, 169 to 197 methods) and runs its goal 1.1 ms faster.
- **The whole catalog** was asked by a temporary bench mode (every action's `Property.Count`), since `plang build` needs a key. The cost is JIT, once per process; how much of a real build that is, beside its LLM calls, wasn't measured.

The review comes at the end; no code was read for findings.
