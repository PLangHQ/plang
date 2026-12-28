# Where the Modules suite's time goes — first answer

On `runtime2` at `fd2306a4c` (after the permission-gate merge; 6230 tests). The 137 s figure was
`3911f1222`, before it. 4 cores, 8 threads. Numbers only, no changes.

## The whole run

| | wall | process CPU |
|---|---|---|
| as `dev.sh` runs it (parallel) | 159 s | **693 CPU-s** |
| one test at a time | 433 s | **317 CPU-s** |

**The same work costs 2.2× the CPU when run in parallel.** Some of that is two threads sharing a core; how much
is the runtime (GC, locks, too many tests at once) is not measured yet.

Of the 317 CPU-s, 224 were spent inside tests and 93 outside (start, discovery, class hooks, and whatever the
per-test recorder didn't see; not broken down). Everything below is from the one-at-a-time run.

## Classes by CPU seconds

| class | tests | CPU s | wall s |
|---|---|---|---|
| SchemaWholeTests | 50 | 16.8 | 19.5 |
| GateHeldFolderTests | 16 | 15.7 | 9.7 |
| SchemaUncheckedTests | 39 | 15.2 | 44.6 |
| SchemaStoredTests | 343 | 13.4 | 12.9 |
| SchemaRuleOverRandomTests | 15 | 11.5 | 17.7 |
| GatePlaceAnswerTests | 9 | 10.3 | 3.4 |
| GateNewFileTests | 5 | 9.9 | 11.5 |
| RefusedAnswerBuildTests | 31 | 9.9 | 9.2 |
| SchemaSharedTests | 44 | 8.4 | 38.6 |
| SchemaRefTests | 32 | 8.1 | 20.5 |
| SchemaChainTests | 45 | 6.2 | 17.4 |
| SchemaBuildTests | 112 | 5.4 | 9.8 |
| BuiltGoalWalkTests | 1 | 4.2 | 3.8 |
| SchemaAddressTests | 211 | 3.7 | 3.6 |
| SchemaSelfAskingTests | 14 | 3.4 | 16.1 |
| SchemaSelfTests | 17 | 3.1 | 12.5 |
| SchemaWriteTests | 97 | 3.0 | 7.3 |
| ProgramTests | 12 | 2.8 | 2.3 |
| PermissionCheckTests | 54 | 2.8 | 53.7 |
| GatePlaceTests | 33 | 2.8 | 12.2 |

* **Schema** (66 classes, by folder or name): 2715 tests, **122 CPU-s**, 55 % of the tests' CPU.
* **Gate** (17 classes): 248 tests, 47 CPU-s.
* Where wall is far above CPU (`PermissionCheck`, `SchemaUnchecked`, `SchemaShared`), the tests wait.

## One ordinary test

* **Median 5 ms CPU** (mean 36; 90th percentile 38).
* **63 tests (1 %) are half of all test CPU** (109 of 224 s); 5 % are three quarters.

| an app, born and disposed (200 of each) | CPU | allocated |
|---|---|---|
| `Root.App` | 14–24 ms | 2.2 MB |
| `Parent.App` (a sub app of the process's one root) | 0.1 ms | 43 KB |

* A test makes: 768 roots and 3228 sub apps over the run. **Births are 11–18 CPU-s, 5–8 % of the tests' CPU.**
* Types and catalog: listing the module catalog adds nothing measurable to either birth; System's identity adds
  0.5 ms to a sub app. (The catalog's teaching files and rendered pages were not measured apart.)
* The rest, about 200 CPU-s, is the tests themselves.
* **What could be shared** is shared already where a test uses `Parent.App`. A test on `Root.App` that doesn't
  need a root could use it; that is at most 11–18 of 317 CPU-s, and which of them need a root is not checked.

## What I'd change first

1. **How the suite runs in parallel** (693 against 317 CPU-s). A cap on tests at once and the GC settings need
   no code. **What it saves is not known**: those runs were stopped for the test designer. They are next.
2. **The 63 tests that are half the CPU.** Sweeps and race counts (`S838_Sweep_Inside` 8.3 s, the two
   four-reader races 5.7 and 4.5 s, `NoBuiltGoalIsRefused` 4.2 s, no-overwrite 3–4 s each). Saving not measured.
3. Not births: too small to be a third.

## Seen on the way

`TheNonce_IsRememberedForTheWindow` fails when the suite runs one test at a time and passes in parallel.
`ATeachingFileThatCantBeRead…` fails both ways. Causes not looked at.
