# The slow-test cuts, before and after (5858f17e0 → 18ac1fab7)

Modules, `nice -n 10`, in turn on the shared 4-core machine with the other bots holding; each run started at load under 3.

| run | tests | wall s | CPU s (user + sys) |
|---|---|---|---|
| before 1 | 6290 | 178 | 713 |
| after 1 | 6281 | 133 | 572 |
| before 2 | 6290 | 156 | 670 |
| after 2 | 6281 | 129 | 554 |
| **mean** | | **167 → 131 (−36 s, −22%)** | **691 → 563 (−129, −19%)** |

The two `before` runs differ by 22 s, the two `after` runs by 4 s; each `after` is below each `before`.

The same 8 failures in all four runs, none from the cuts: rows for work not yet built at those commits (stage 2's and stage 3's) and the known `ModulePageTests.ATeachingFileThatCantBeRead…`.

The settings runs (parallel cap, GC settings) are not done: stopped so the coder could build.
