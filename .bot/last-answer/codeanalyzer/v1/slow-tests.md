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

## Peak memory (Modules at 0a4014d11, one run each, RSS sampled 4 times a second)

| run | test process's high-water | its whole process tree, at once | secs |
|---|---|---|---|
| default | 2.86 GB | 3.73 GB | 138 |
| server GC | 3.05 GB | 4.87 GB | 96 |
| gen0 256 MB | 3.18 GB | 3.97 GB | 107 |

The load was 11 to 28 (other bots), so the times are not comparable with the table above. The tree's figure adds each process's RSS, so shared pages count twice; its peaks depend on which child processes happen to overlap. Server GC was switched on in the built `runtimeconfig.json` (what the project line writes; restored after).

**The gen0 size can't be set from a project.** A small program allocating 2 GB: 408 gen0 collections by default, 19 with `DOTNET_GCgen0size`, 408 with `System.GC.Gen0Size` or `GCgen0size` in `runtimeconfig.json`. Only the environment variable works.
