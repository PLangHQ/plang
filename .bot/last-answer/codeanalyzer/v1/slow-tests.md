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

## The settings runs (Modules at 993659b91, 05:2x–05:41)

Same machine and `nice -n 10`, one after another, each started at load under 3. 6,321 tests, the same 4 failures in all five (`ATeachingFileThatCantBeRead…` and the three key rows).

| run | setting | wall s | CPU s |
|---|---|---|---|
| default, first | none | 132 | 558 |
| cap 8 | `--maximum-parallel-tests 8` | 122 | 441 |
| server GC | `DOTNET_gcServer=1` | 91 | 547 |
| gen0 size | `DOTNET_GCgen0size=0x10000000` (256 MB) | 99 | 528 |
| default, last | none | 129 | 562 |

Against the mean default (131 s, 560 CPU-s): server GC −31% wall, gen0 −24% wall, cap 8 −7% wall and −21% CPU.

Each setting ran once; the two default runs differ by 3 s. No combination was tried, and memory use was not measured (server GC takes more of it, on a machine five bots share).
