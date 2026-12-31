# Build record

Is what the builder builds what the step says? One row per build checked, appended and never edited. Every build the
builder bot makes is checked against its goal, its `.pr` read step by step — no special runs, only the builds already made.

| Column | Meaning |
|---|---|
| date | the day of the build |
| branch | the branch the tree was on |
| commit | the commit the tree stood on (`+` means uncommitted edits to `os/system/`, named in `what`) |
| goal | the goal built, with a short name for a probe goal |
| steps | the steps judged (a build may judge only the steps it was made to measure; `what` says which) |
| wrong | steps whose `.pr` does not do what the step says: an action missing, extra or wrong; a property missing, extra or with the wrong value |
| caught | the wrong ones the build itself refused and rebuilt |
| silent | the wrong ones that built cleanly and are still wrong (`wrong − caught`) |
| what | per silent step, what is wrong, briefly (`[4] Signature left out`) |

A step I am unsure of is marked `?` with a word on why, never a guess, and is not counted in `wrong`. A measure's 5 builds
of one goal are 5 rows.

| date | branch | commit | goal | steps | wrong | caught | silent | what |
|---|---|---|---|---|---|---|---|---|
| 2026-12-21 | identity | 97eb67a9f+ | m2 (2 steps: ignore-nonce read, plain read) | 2 | 0 | 0 | 0 | measure 3 run 1; ? [0],[1] `variable.set` carries `Type={file, plang}` the step did not say (the build's result typing) |
| 2026-12-21 | identity | 97eb67a9f+ | m2 | 2 | 0 | 0 | 0 | measure 3 run 2; same ? |
| 2026-12-21 | identity | 97eb67a9f+ | m2 | 2 | 0 | 0 | 0 | measure 3 run 3; same ? |
| 2026-12-21 | identity | 97eb67a9f+ | m2 | 2 | 0 | 0 | 0 | measure 3 run 4; same ? |
| 2026-12-21 | identity | 97eb67a9f+ | m2 | 2 | 0 | 0 | 0 | measure 3 run 5; same ? |
| 2026-12-21 | identity | 97eb67a9f+ | m4 (4 steps: save, 2 ignore-nonce reads, plain read) | 4 | 2 | 0 | 2 | measure 3 run 1; [1] and [2] Signature left out; same ? Type on the reads |
| 2026-12-21 | identity | 97eb67a9f+ | m4 | 4 | 2 | 0 | 2 | measure 3 run 2; [1],[2] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m4 | 4 | 2 | 0 | 2 | measure 3 run 3; [1],[2] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m4 | 4 | 2 | 0 | 2 | measure 3 run 4; [1],[2] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m4 | 4 | 2 | 0 | 2 | measure 3 run 5; [1],[2] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m10 (the IgnoreNonce test goal, 10 steps) | 10 | 2 | 0 | 2 | measure 3 run 1; [2],[4] Signature left out; steps [0],[1],[3],[5],[6],[8],[9] read right on run 5's `.pr`, the other runs not read beyond the Signature steps |
| 2026-12-21 | identity | 97eb67a9f+ | m10 | 10 | 2 | 0 | 2 | measure 3 run 2; [2],[4] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m10 | 10 | 2 | 0 | 2 | measure 3 run 3; [2],[4] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m10 | 10 | 2 | 0 | 2 | measure 3 run 4; [2],[4] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | m10 | 10 | 2 | 0 | 2 | measure 3 run 5; [2],[4] Signature left out |
| 2026-12-21 | identity | 97eb67a9f+ | WeeklyReport (8-goal regression set, step [6] `if %files% is a list` only) | 1 | 1 | 0 | 1 | with the 184 rule, run 1: Operator and Right left out |
| 2026-12-21 | identity | 97eb67a9f+ | WeeklyReport | 1 | 1 | 0 | 1 | with the 184 rule, run 2: Operator and Right left out |
| 2026-12-21 | identity | 97eb67a9f+ | WeeklyReport | 1 | 0 | 0 | 0 | with the 184 rule, run 3: `Operator=is, Right=list` |
| 2026-12-21 | identity | 97eb67a9f+ | WeeklyReport | 1 | 1 | 0 | 1 | with the 184 rule, run 4: `Operator=isnotempty` (wrong operator, Right left out) |
| 2026-12-21 | identity | 97eb67a9f+ | WeeklyReport | 1 | 1 | 0 | 1 | with the 184 rule, run 5: Operator and Right left out |
| 2026-12-21 | identity | 97eb67a9f | WeeklyReport | 1 | 1 | 0 | 1 | without the 184 rule, run 1: Operator and Right left out |
| 2026-12-21 | identity | 97eb67a9f | WeeklyReport | 1 | 1 | 0 | 1 | without the rule, run 2: Operator and Right left out |
| 2026-12-21 | identity | 97eb67a9f | WeeklyReport | 1 | 0 | 0 | 0 | without the rule, run 3: right |
| 2026-12-21 | identity | 97eb67a9f | WeeklyReport | 1 | 0 | 0 | 0 | without the rule, run 4: right |
| 2026-12-21 | identity | 97eb67a9f | WeeklyReport | 1 | 0 | 0 | 0 | without the rule, run 5: right |
| 2026-12-21 | identity | b1350e288+ | m2, arm B (no `=> formal:` line) | 2 | 0 | 0 | 0 | measure 4B run 1; Signature right; the write-to variable.set and Path hold; same ? Type |
| 2026-12-21 | identity | b1350e288+ | m2, arm B | 2 | 0 | 0 | 0 | 4B run 2 |
| 2026-12-21 | identity | b1350e288+ | m2, arm B | 2 | 0 | 0 | 0 | 4B run 3 |
| 2026-12-21 | identity | b1350e288+ | m2, arm B | 2 | 0 | 0 | 0 | 4B run 4 |
| 2026-12-21 | identity | b1350e288+ | m2, arm B | 2 | 0 | 0 | 0 | 4B run 5 |
| 2026-12-21 | identity | b1350e288+ | m4, arm B | 4 | 0 | 0 | 0 | 4B run 1; both ignore steps have Signature |
| 2026-12-21 | identity | b1350e288+ | m4, arm B | 4 | 0 | 0 | 0 | 4B run 2 |
| 2026-12-21 | identity | b1350e288+ | m4, arm B | 4 | 2 | 0 | 2 | 4B run 3; [1],[2] Signature left out |
| 2026-12-21 | identity | b1350e288+ | m4, arm B | 4 | 0 | 0 | 0 | 4B run 4 |
| 2026-12-21 | identity | b1350e288+ | m4, arm B | 4 | 0 | 0 | 0 | 4B run 5 |
| 2026-12-21 | identity | b1350e288+ | m10, arm B | 10 | 2 | 0 | 2 | 4B run 1; [2],[4] Signature left out |
| 2026-12-21 | identity | b1350e288+ | m10, arm B | 10 | 2 | 0 | 2 | 4B run 2; [2],[4] Signature left out |
| 2026-12-21 | identity | b1350e288+ | m10, arm B | 10 | 0 | 0 | 0 | 4B run 3; both ignore steps have Signature; plain reads clean |
| 2026-12-21 | identity | b1350e288+ | m10, arm B | 10 | 2 | 0 | 2 | 4B run 4; [2],[4] Signature left out |
| 2026-12-21 | identity | b1350e288+ | m10, arm B | 10 | 2 | 0 | 2 | 4B run 5; [2],[4] Signature left out; the other 8 steps read right |
| 2026-12-21 | identity | b1350e288+ | WeeklyReport step [6], arm B | 1 | 1 | 0 | 1 | 4B run 1; `Operator=isnotempty`, Right left out |
| 2026-12-21 | identity | b1350e288+ | WeeklyReport, arm B | 1 | 0 | 0 | 0 | 4B run 3; right |
| 2026-12-21 | identity | b1350e288+ | WeeklyReport, arm B | 1 | 0 | 0 | 0 | 4B run 4; right |
| 2026-12-21 | identity | b1350e288+ | WeeklyReport, arm B | 1 | 0 | 0 | 0 | 4B run 5; right |
| 2026-12-21 | identity | b1350e288+ | WeeklyReport, arm B | 1 | 0 | 0 | 0 | 4B run 2: build wrote no `.pr` (refused; cause not read). Not counted |
| 2026-12-21 | identity | b1350e288+ | WeeklyReport (whole goal), arm B, 3 more builds | 1 | 1 | 1 | 0 | each of 3 builds: the writer's first answer for [3] `if %errors% is empty` held a `{ }` body, the build refused it and retried ("Properties rejected"); final [6] right. Arm A baseline: 0 refusals in the one whole-goal build |
| 2026-12-21 | identity | 8ab767e52+ | m2, arm A (starting line with optionals) | 2 | 0 | 0 | 0 | 4A run 1; Signature right |
| 2026-12-21 | identity | 8ab767e52+ | m2, arm A (starting line with optionals) | 2 | 0 | 0 | 0 | 4A run 2; Signature right |
| 2026-12-21 | identity | 8ab767e52+ | m2, arm A (starting line with optionals) | 2 | 0 | 0 | 0 | 4A run 3; Signature right |
| 2026-12-21 | identity | 8ab767e52+ | m2, arm A (starting line with optionals) | 2 | 0 | 0 | 0 | 4A run 4; Signature right |
| 2026-12-21 | identity | 8ab767e52+ | m2, arm A (starting line with optionals) | 2 | 0 | 0 | 0 | 4A run 5; Signature right |
| 2026-12-21 | identity | 8ab767e52+ | m4, arm A | 4 | 2 | 0 | 2 | 4A run 1; [1],[2] Signature left out although the starting line shows `Signature?` |
| 2026-12-21 | identity | 8ab767e52+ | m4, arm A | 4 | 2 | 0 | 2 | 4A run 2; [1],[2] Signature left out although the starting line shows `Signature?` |
| 2026-12-21 | identity | 8ab767e52+ | m4, arm A | 4 | 2 | 0 | 2 | 4A run 3; [1],[2] Signature left out although the starting line shows `Signature?` |
| 2026-12-21 | identity | 8ab767e52+ | m4, arm A | 4 | 2 | 0 | 2 | 4A run 4; [1],[2] Signature left out although the starting line shows `Signature?` |
| 2026-12-21 | identity | 8ab767e52+ | m4, arm A | 4 | 2 | 0 | 2 | 4A run 5; [1],[2] Signature left out although the starting line shows `Signature?` |
| 2026-12-21 | identity | 8ab767e52+ | m10, arm A | 10 | 2 | 0 | 2 | 4A run 1; [2],[4] Signature left out (starting line shows `Signature?`) |
| 2026-12-21 | identity | 8ab767e52+ | m10, arm A | 10 | 2 | 0 | 2 | 4A run 2; [2],[4] Signature left out (starting line shows `Signature?`) |
| 2026-12-21 | identity | 8ab767e52+ | m10, arm A | 10 | 2 | 0 | 2 | 4A run 3; [2],[4] Signature left out (starting line shows `Signature?`) |
| 2026-12-21 | identity | 8ab767e52+ | m10, arm A | 10 | 2 | 0 | 2 | 4A run 4; [2],[4] Signature left out (starting line shows `Signature?`) |
| 2026-12-21 | identity | 8ab767e52+ | m10, arm A | 10 | 2 | 0 | 2 | 4A run 5; [2],[4] Signature left out (starting line shows `Signature?`) |
| 2026-12-21 | identity | 8ab767e52+ | WeeklyReport step [6], arm A | 1 | 0 | 0 | 0 | 4A run 1; Operator=is, Right=list |
| 2026-12-21 | identity | 8ab767e52+ | WeeklyReport step [6], arm A | 1 | 0 | 0 | 0 | 4A run 2; Operator=is, Right=list |
| 2026-12-21 | identity | 8ab767e52+ | WeeklyReport step [6], arm A | 1 | 0 | 0 | 0 | 4A run 3; Operator=is, Right=list |
| 2026-12-21 | identity | 8ab767e52+ | WeeklyReport step [6], arm A | 1 | 0 | 0 | 0 | 4A run 4; Operator=is, Right=list |
| 2026-12-21 | identity | 8ab767e52+ | WeeklyReport step [6], arm A | 1 | 1 | 0 | 1 | 4A run 5; Operator and Right left out |
| 2026-12-21 | identity | 5bc738c12+ | m2, arm C (gpt-6-luna, arm A prompt) | 2 | 0 | 0 | 0 | writer 1896 ms; Signature right; same ? Type |
| 2026-12-21 | identity | 5bc738c12+ | m2, arm C (gpt-6-luna, arm A prompt) | 2 | 0 | 0 | 0 | writer 1750 ms; Signature right; same ? Type |
| 2026-12-21 | identity | 5bc738c12+ | m2, arm C (gpt-6-luna, arm A prompt) | 2 | 0 | 0 | 0 | writer 2176 ms; Signature right; same ? Type |
| 2026-12-21 | identity | 5bc738c12+ | m2, arm C (gpt-6-luna, arm A prompt) | 2 | 0 | 0 | 0 | writer 1706 ms; Signature right; same ? Type |
| 2026-12-21 | identity | 5bc738c12+ | m2, arm C (gpt-6-luna, arm A prompt) | 2 | 0 | 0 | 0 | writer 2011 ms; Signature right; same ? Type |
| 2026-12-21 | identity | 5bc738c12+ | m4, arm C | 4 | 0 | 0 | 0 | writer 1791 ms; both ignore steps have Signature |
| 2026-12-21 | identity | 5bc738c12+ | m4, arm C | 4 | 0 | 0 | 0 | writer 1667 ms; both ignore steps have Signature |
| 2026-12-21 | identity | 5bc738c12+ | m4, arm C | 4 | 0 | 0 | 0 | writer 2223 ms; both ignore steps have Signature |
| 2026-12-21 | identity | 5bc738c12+ | m4, arm C | 4 | 0 | 0 | 0 | writer 1945 ms; both ignore steps have Signature |
| 2026-12-21 | identity | 5bc738c12+ | m4, arm C | 4 | 0 | 0 | 0 | writer 2781 ms; both ignore steps have Signature |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm C | 10 | 0 | 0 | 0 | writer 10218 ms; both ignore steps have Signature, plain reads clean; shape of the other 8 steps right |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm C | 10 | 0 | 0 | 0 | writer 15590 ms; both ignore steps have Signature, plain reads clean; shape of the other 8 steps right |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm C | 10 | 0 | 0 | 0 | writer 10285 ms; both ignore steps have Signature, plain reads clean; shape of the other 8 steps right |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm C | 10 | 0 | 0 | 0 | writer 11859 ms; both ignore steps have Signature, plain reads clean; shape of the other 8 steps right |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm C | 10 | 0 | 0 | 0 | writer 9816 ms; both ignore steps have Signature, plain reads clean; shape of the other 8 steps right |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm C | 1 | 0 | 0 | 0 | writer 6821 ms; Operator=is, Right=list; no refusals |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm C | 1 | 0 | 0 | 0 | writer 4945 ms; Operator=is, Right=list; no refusals |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm C | 1 | 0 | 0 | 0 | writer 14063 ms; Operator=is, Right=list; no refusals |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm C | 1 | 0 | 0 | 0 | writer 7027 ms; Operator=is, Right=list; no refusals |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm C | 1 | 0 | 0 | 0 | writer 7026 ms; Operator=is, Right=list; no refusals |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm A (gpt-5.4-nano) | 10 | 2 | 0 | 2 | writer 2561 ms; [2],[4] Signature left out |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm A (gpt-5.4-nano) | 10 | 2 | 0 | 2 | writer 2338 ms; [2],[4] Signature left out |
| 2026-12-21 | identity | 5bc738c12+ | m10, arm A (gpt-5.4-nano) | 10 | 2 | 0 | 2 | writer 2184 ms; [2],[4] Signature left out |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm A (nano) | 1 | 0 | 1 | 0 | writer 2543 ms; right; the first answer for [3] was refused (a { } body) and retried |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm A (nano) | 1 | 0 | 1 | 0 | writer 2570 ms; right; the first answer for [3] was refused (a { } body) and retried |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport step [6], arm A (nano) | 1 | 0 | 1 | 0 | writer 2764 ms; right; the first answer for [3] was refused (a { } body) and retried |
| 2026-12-21 | identity | 5bc738c12+ | Checkout (10 steps), arm C | 10 | 0 | 0 | 0 | regression set on Luna; [2] if/elseif/else with an output.write each, [6] if/else with a variable.set each; every step read |
| 2026-12-21 | identity | 5bc738c12+ | WeeklyReport (12 steps), arm C | 12 | 0 | 0 | 0 | regression set; all read, [3] and [6] bodies right |
| 2026-12-21 | identity | 5bc738c12+ | HandlePermissionDenied (7 steps), arm C | 7 | 0 | 0 | 0 | regression set; [5] Expires=%days%d ? (a duration of days from `expires in %days% days`) |
| 2026-12-21 | identity | 5bc738c12+ | Decide (15 steps), arm C | 15 | 0 | 0 | 0 | regression set; [1] read carries Type={file, json} ?; [14] body holds llm.decider, variable.set, build.pick |
| 2026-12-21 | identity | 5bc738c12+ | EmitBuildEvent (2), BuilderChannel (1), Show (3), arm C | 6 | 0 | 0 | 0 | regression set; Show.goal's Guard, Compare and Page goals were not built (one goal per file here) |
| 2026-12-21 | identity | ad6cdce4d+ | on-error probe (read, on error write to %error%; then write out), arm C Luna | 2 | 0 | 0 | 0 | run 1; recovery `variable.set(Name=%error%, Value=%!error%)`, the write-back after it `%!data%`; with the new on/error example |
| 2026-12-21 | identity | ad6cdce4d+ | on-error probe (read, on error write to %error%; then write out), arm C Luna | 2 | 0 | 0 | 0 | run 2; recovery `variable.set(Name=%error%, Value=%!error%)`, the write-back after it `%!data%`; with the new on/error example |
| 2026-12-21 | identity | ad6cdce4d+ | on-error probe (read, on error write to %error%; then write out), arm C Luna | 2 | 0 | 0 | 0 | run 3; recovery `variable.set(Name=%error%, Value=%!error%)`, the write-back after it `%!data%`; with the new on/error example |
| 2026-12-21 | identity | ad6cdce4d+ | on-error probe (read, on error write to %error%; then write out), arm C Luna | 2 | 0 | 0 | 0 | run 4; recovery `variable.set(Name=%error%, Value=%!error%)`, the write-back after it `%!data%`; with the new on/error example |
| 2026-12-21 | identity | ad6cdce4d+ | on-error probe (read, on error write to %error%; then write out), arm C Luna | 2 | 0 | 0 | 0 | run 5; recovery `variable.set(Name=%error%, Value=%!error%)`, the write-back after it `%!data%`; with the new on/error example |
| 2026-12-21 | identity | ad6cdce4d+ | m10 = IgnoreNonce.test, arm C Luna, rebuilt | 10 | 0 | 0 | 0 | Signature on both ignore reads, none on the plain reads; [7] recovery now writes %!error% |
| 2026-12-21 | identity | b39725270+ | m10 = IgnoreNonce.test, arm C Luna, [8] `%error.key%` | 10 | 0 | 0 | 0 | Signature on both ignore reads, none on the plain; [7] recovery `%!error%`; the test runs and passes |
| 2026-12-22 | identity | 130aeb1f8+ | m10 (Tools/Build/measure.sh), committed Luna builder | 10 | 0 | 0 | 0 | writer 4208 ms; both ignore steps Signature={nonce: ignore}, plain reads none, shape of the other 8 right |
| 2026-12-22 | identity | 130aeb1f8+ | m10 (Tools/Build/measure.sh), committed Luna builder | 10 | 0 | 0 | 0 | writer 3860 ms; both ignore steps Signature={nonce: ignore}, plain reads none, shape of the other 8 right |
| 2026-12-22 | identity | 130aeb1f8+ | m10 (Tools/Build/measure.sh), committed Luna builder | 10 | 0 | 0 | 0 | writer 4152 ms; both ignore steps Signature={nonce: ignore}, plain reads none, shape of the other 8 right |
| 2026-12-22 | identity | 130aeb1f8+ | m10 (Tools/Build/measure.sh), committed Luna builder | 10 | 0 | 0 | 0 | writer 4429 ms; both ignore steps Signature={nonce: ignore}, plain reads none, shape of the other 8 right |
| 2026-12-22 | identity | 130aeb1f8+ | m10 (Tools/Build/measure.sh), committed Luna builder | 10 | 0 | 0 | 0 | writer 5216 ms; both ignore steps Signature={nonce: ignore}, plain reads none, shape of the other 8 right |
| 2026-12-22 | identity | 130aeb1f8+ | WeeklyReport step [6] (measure.sh's reconstruction of the goal), committed Luna builder | 1 | 0 | 0 | 0 | writer 5635 ms; Left=%files%, Operator=is, Right=list; [3] Operator=isempty |
| 2026-12-22 | identity | 130aeb1f8+ | WeeklyReport step [6] (measure.sh's reconstruction of the goal), committed Luna builder | 1 | 0 | 0 | 0 | writer 11572 ms; Left=%files%, Operator=is, Right=list; [3] Operator=isempty |
| 2026-12-22 | identity | 130aeb1f8+ | WeeklyReport step [6] (measure.sh's reconstruction of the goal), committed Luna builder | 1 | 0 | 0 | 0 | writer 10836 ms; Left=%files%, Operator=is, Right=list; [3] Operator=isempty |
| 2026-12-22 | identity | 130aeb1f8+ | WeeklyReport step [6] (measure.sh's reconstruction of the goal), committed Luna builder | 1 | 0 | 0 | 0 | writer 9861 ms; Left=%files%, Operator=is, Right=list; [3] Operator=isempty |
| 2026-12-22 | identity | 130aeb1f8+ | WeeklyReport step [6] (measure.sh's reconstruction of the goal), committed Luna builder | 1 | 0 | 0 | 0 | writer 5713 ms; Left=%files%, Operator=is, Right=list; [3] Operator=isempty |
| 2026-12-22 | identity | 130aeb1f8+ | m4/m2/regression set | ? | ? | ? | ? | not re-measured after the restart: the scratch goals were lost; measure.sh now holds m2, m4, m10 and a reconstructed WeeklyReport |
| 2026-12-22 | identity | e0ebe2342+ | m2 (measure.sh), committed Luna builder | 2 | 0 | 0 | 0 | writer 1743 ms; completion tokens 91, prompt 4916; Signature on the ignore read only |
| 2026-12-22 | identity | e0ebe2342+ | m2 (measure.sh), committed Luna builder | 2 | 0 | 0 | 0 | writer 1730 ms; completion tokens 87, prompt 4916; Signature on the ignore read only |
| 2026-12-22 | identity | e0ebe2342+ | m2 (measure.sh), committed Luna builder | 2 | 0 | 0 | 0 | writer 2488 ms; completion tokens 128, prompt 4916; Signature on the ignore read only |
| 2026-12-22 | identity | e0ebe2342+ | m2 (measure.sh), committed Luna builder | 2 | 0 | 0 | 0 | writer 1645 ms; completion tokens 104, prompt 4916; Signature on the ignore read only |
| 2026-12-22 | identity | e0ebe2342+ | m2 (measure.sh), committed Luna builder | 2 | 0 | 0 | 0 | writer 2046 ms; completion tokens 108, prompt 4916; Signature on the ignore read only |
| 2026-12-22 | identity | e0ebe2342+ | m4, committed Luna builder | 4 | 0 | 0 | 0 | writer 2110 ms; completion tokens 192, prompt 5117; Signature on both ignore reads only |
| 2026-12-22 | identity | e0ebe2342+ | m4, committed Luna builder | 4 | 0 | 0 | 0 | writer 1910 ms; completion tokens 161, prompt 5117; Signature on both ignore reads only |
| 2026-12-22 | identity | e0ebe2342+ | m4, committed Luna builder | 4 | 0 | 0 | 0 | writer 1684 ms; completion tokens 156, prompt 5117; Signature on both ignore reads only |
| 2026-12-22 | identity | e0ebe2342+ | m4, committed Luna builder | 4 | 0 | 0 | 0 | writer 2073 ms; completion tokens 173, prompt 5117; Signature on both ignore reads only |
| 2026-12-22 | identity | e0ebe2342+ | m4, committed Luna builder | 4 | 0 | 0 | 0 | writer 1863 ms; completion tokens 162, prompt 5117; Signature on both ignore reads only |
| 2026-12-22 | identity | e0ebe2342+ | m10, committed Luna builder | 10 | 0 | 0 | 0 | writer 5382 ms; completion tokens 579, prompt 9906; 5/5 as before |
| 2026-12-22 | identity | e0ebe2342+ | m10, committed Luna builder | 10 | 0 | 0 | 0 | writer 5937 ms; completion tokens 569, prompt 9906; 5/5 as before |
| 2026-12-22 | identity | e0ebe2342+ | m10, committed Luna builder | 10 | 0 | 0 | 0 | writer 3879 ms; completion tokens 453, prompt 9906; 5/5 as before |
| 2026-12-22 | identity | e0ebe2342+ | m10, committed Luna builder | 10 | 0 | 0 | 0 | writer 4617 ms; completion tokens 540, prompt 9906; 5/5 as before |
| 2026-12-22 | identity | e0ebe2342+ | m10, committed Luna builder | 10 | 0 | 0 | 0 | writer 3925 ms; completion tokens 468, prompt 9906; 5/5 as before |
| 2026-12-22 | identity | e0ebe2342+ | WeeklyReport from the fixture, committed Luna builder | 12 | 0 | 0 | 0 | writer 9804 ms; completion tokens 993, prompt 12630; if [6] Operator=is Right=list, [3] isempty; judged below in the regression rows |
| 2026-12-22 | identity | e0ebe2342+ | WeeklyReport from the fixture, committed Luna builder | 12 | 0 | 0 | 0 | writer 17882 ms; completion tokens 2299, prompt 12630; if [6] Operator=is Right=list, [3] isempty; judged below in the regression rows |
| 2026-12-22 | identity | e0ebe2342+ | WeeklyReport from the fixture, committed Luna builder | 12 | 0 | 0 | 0 | writer 5790 ms; completion tokens 554, prompt 12630; if [6] Operator=is Right=list, [3] isempty; judged below in the regression rows |
| 2026-12-22 | identity | e0ebe2342+ | WeeklyReport from the fixture, committed Luna builder | 12 | 0 | 0 | 0 | writer 6486 ms; completion tokens 682, prompt 12630; if [6] Operator=is Right=list, [3] isempty; judged below in the regression rows |
| 2026-12-22 | identity | e0ebe2342+ | WeeklyReport from the fixture, committed Luna builder | 12 | 0 | 0 | 0 | writer 7940 ms; completion tokens 739, prompt 12630; if [6] Operator=is Right=list, [3] isempty; judged below in the regression rows |
| 2026-12-22 | identity | e0ebe2342+ | Checkout (10 steps, fixture), regression set | 10 | 0 | 0 | 0 | every step judged: read+set, count+set, if/elseif/else with a write each, notcontains+throw, isnotempty+call, isnot number+throw, if/else with a set each, multiply+set, notstartswith+list.add, write |
| 2026-12-22 | identity | e0ebe2342+ | WeeklyReport (12 steps, fixture), regression set | 12 | 0 | 0 | 0 | all 9 top-level steps judged: list+set, set, foreach+call, if isempty {write; return}, if is list {write}, render+set, save, call+on.error ? (recovery goal and its arguments not read), write to log channel |
| 2026-12-22 | identity | e0ebe2342+ | Show (3, fixture), regression set | 3 | 0 | 0 | 0 | set; render with on.error Status=404 RetryCount=1 GoalFirst Recovery=call; write to error channel |
| 2026-12-22 | identity | e0ebe2342+ | Guard (3), Compare (3), Page (3), regression set | 9 | 0 | 0 | 0 | if with the bare variable, return; `is`/`equals` ==, `is not` !=; foreach with call, `as %product%` sets Item |
| 2026-12-22 | identity | e0ebe2342+ | Decide (os file, 15 steps), regression set | 15 | 0 | 0 | 0 | sets, renders, llm.decider+set, build.pick; if [14] holds both the llm.decider+set and the build.pick of its two indented steps; call EmitBuildEvent |
| 2026-12-22 | identity | e0ebe2342+ | EmitBuildEvent (2), BuilderChannel (1), regression set | 3 | 0 | 0 | 0 | render+set, write to channel builder; condition isnotempty with the write |
| 2026-12-22 | identity | e0ebe2342+ | HandlePermissionDenied (7, os file), regression set | 7 | 0 | 0 | 0 | n → throw key PermissionDenied status 403; y → permission.give Run=true + return; a → give with no Expires/Run + return; words → llm.query as number, give Expires=%days%d ? (a duration of days: the unit letter is the writer's), return; [0] output.ask ? (its y/a/n option words not read) |
| 2026-12-22 | identity | 56b804d86 | HandlePermissionDenied as shipped (os/system/permission/.build/handlepermissiondenied.pr, built by nano) | 7 | 1 | 0 | 1 | [5] Expires=%days% (a number; a duration refuses it: "for a week" fails); no test runs the goal; found by reading the .pr |
| 2026-12-22 | identity | 56b804d86+ | HandlePermissionDenied [0] and [5], regression build on Luna (settles the ? rows) | 2 | 0 | 0 | 0 | [0] output.ask Question is the step's text whole, %identity% %verb% %path% kept, then variable.set %answer%; [5] Expires=%days%d |
| 2026-12-22 | identity | 56b804d86+ | WeeklyReport [10], regression build on Luna (settles the ? row) | 1 | 0 | 0 | 0 | goal.call Name=SendReport, Parameter to="ops@example.com" and subject="Weekly report"; on.error Recovery=goal.call Name=LogFailure |
| 2026-12-22 | identity | 16b4ddf47+ | HandlePermissionDenied rebuilt (Luna, after 186) | 7 | 0 | 0 | 0 | every step judged: ask+set; n → throw PermissionDenied 403; y → give Run=true + return; a → give, no Expires, + return; llm.query with no temperature, as number; give Expires=%days%d; return; StepBroken 0 |
| 2026-12-22 | identity | 94242ad11+ | AfterEachLlmQuery.test rebuilt on Luna, answers recorded | 1 | 0 | 0 | 0 | StepBroken 0, no Temperature in the .pr; recording model gpt-6-luna, no temperature in the request; passes |
| 2026-12-22 | identity | 94242ad11+ | LlmQuery.test rebuilt on Luna, answers recorded | 1 | 0 | 0 | 0 | StepBroken 0, no Temperature in the .pr; recording model gpt-6-luna, no temperature in the request; passes |
| 2026-12-22 | identity | 94242ad11+ | LlmFormat.test rebuilt on Luna, answers recorded | 1 | 0 | 0 | 0 | StepBroken 0, no Temperature in the .pr; recording model gpt-6-luna, no temperature in the request; passes |
| 2026-12-22 | identity | 94242ad11+ | LlmSchema.test rebuilt on Luna, answers recorded | 1 | 0 | 0 | 0 | StepBroken 0, no Temperature in the .pr; recording model gpt-6-luna, no temperature in the request; passes |
| 2026-12-22 | identity | 94242ad11+ | LlmContinue.test rebuilt on Luna, answers recorded | 1 | 0 | 0 | 0 | StepBroken 0, no Temperature in the .pr; recording model gpt-6-luna, no temperature in the request; passes |
| 2026-12-22 | identity | 94242ad11+ | LlmCache.test rebuilt on Luna, answers recorded | 1 | 0 | 0 | 0 | StepBroken 0, no Temperature in the .pr; recording model gpt-6-luna, no temperature in the request; passes |
| 2026-12-22 | identity | 94242ad11+ | LlmProperties.test rebuilt (temperature: 1, maxTokens: 2000), recorded | 1 | 0 | 0 | 0 | the step gives both, both in the .pr and in the recorded request (temperature 1); passes |
| 2026-12-22 | identity | 228f922e1^ | LlmCache.test as shipped (test/module/llm/.build/llmcache.test.pr, built by nano) | 5 | 2 | 2 | 0 | steps 0 and 1 each held an on.cache Duration=PT0S the step never asked for (`cache: true` is the llm's own option); caught only as "Unsure" warnings (0.89); the Luna rebuild has none |
| 2026-12-22 | identity | 5a635ab1d+ | HandlePermissionDenied rebuilt after 189 (llm asks a length of time, "no" refuses; Expires=%time%) | 8 | 0 | 0 | 0 | all 8 steps read from the .pr: n/y/a as before; llm.query writes %time%, no number type, no Temperature; if %time% == no -> error.throw Key=PermissionDenied Status=403; give Expires type duration value %time% (no d, not left out); StepBroken 0 |
| 2026-12-22 | identity | 67e1082b3+ | HandlePermissionDenied rebuilt after 191 (user confirms the length: ask %sure%, throw unless y) | 10 | 0 | 0 | 0 | all 10 steps read from the .pr incl. condition bodies: new if is Left=%sure% Operator != Right y, throw PermissionDenied 403; ask writes %sure% with %time% in its question; give Expires duration %time%; llm step has no Temperature or number type; steps 0-3,5 as before; StepBroken 0 |
| 2026-12-22 | identity-folder | fca6ce942+ | HandlePermissionDenied rebuilt after 199 (ask names the path and the app folder, each in quotes) | 10 | 0 | 0 | 0 | first build (before fca6ce942) was refused: the writer answered step 0 right, byte-identical twice, and the check refused it (a right answer refused by the check, not a wrong step). After the fix: step 0 Question whole with \"%path%\" and \"%folder%\" quoted, writes %answer%; writer slipped once on step 8 (left %verb% out), caught by the check and fixed on retry; steps 1-5,7-9 identical to the 191 build; step 6 same actions, now carries an Unsure warning (variable.set 0.89); StepBroken 0 |
| 2026-12-22 | runtime2 | e2d4485ee | action-event-path, A–I x3 (`before/after action M.A call X`), Luna writer, no branch teaching | 27 | 1 | 0 | 1 | A run 3: Event right (`%!app.module.output.write.on.start%`), When `after` for a `before` step; silent (no warning); did not repeat in 12 more A builds; B–I 24/24; November nano 6/27 |
| 2026-12-22 | runtime2 | e2d4485ee | action-event-path, Mark (doc/events.md example) x5, Luna | 5 | 0 | 0 | 0 | all 5: variable.set, on.event(Event=%!app.module.output.write.on.start%, When=before, goal.call Mark), three output.write; November nano 0/5 |
| 2026-12-22 | runtime2 | e2d4485ee | action-event-path, J/K/L x3 (after step, before each goal, before the app starts), Luna | 9 | 0 | 0 | 0 | J step.on.start, K goal.on.start, L app.on.start, all 9 right; K was 0/3 in November |
| 2026-12-23 | cleanup-errors | 3d83537f3 | bare `remove %x%`, Luna | 1 | 0 | 0 | 0 | 5/5 variable.remove (decider variable.remove 0.97, file.delete 0.25); nano 5/5 file.delete |
| 2026-12-23 | cleanup-errors | 3d83537f3 | `set %x% = [1, 2, 3]`, `clear %x%, write to %y%` (list), Luna | 2 | 8 | 3 | 5 | 0/8 right: list.remove(ListName=%x%, Value=null) x3, list.query x1, StepBroken x3 (caught), 1 not built; the decider never lists variable.clear (list.query/list.remove 0.93–0.96); no output.write any more; nano built variable.clear+output.write 3/3 |
| 2026-12-23 | cleanup-errors | 3d83537f3 | `set %x% = "hello"`, `clear %x%, write to %y%` (text), Luna | 2 | 0 | 0 | 0 | 3/3 variable.set(Name=%x%, Value=""\|null) + variable.set(Name=%y%); judged by what it does |
| 2026-12-23 | cleanup-errors | 3d83537f3 | BareLiteralJudgedByForm.test, Luna | 6 | 0 | 0 | 3 | 3/3 add Type=date / Type=duration to the quoted standard-form literals the step gave no type (writer; decider gave variable.set 0.99 only); the committed .pr has none; whether it fails the run is unchecked; marked 3 silent as the step is built the same way each time |
| 2026-12-23 | cleanup-errors | 3d83537f3 | 14 other backlog steps (return it, os PermissionDenied, as system, AfterEachLlmQuery, EachFileAction, NamesAFolder, echo, Early done=true, two on-error, ask the model, tools/Shout, drop the empty ones, DurationPartsAndCompare step 0, quoted variable), Luna, 3 builds each | 42 | 0 | 0 | 0 | all 42 right (event tests equal to their committed .pr; NamesAFolder differs only by the app-root prefix of its two calls); see .bot/cleanup-errors/builder/misbuilds-luna.md |
| 2026-12-23 | cleanup-errors | 21cf4b0e2 | `set %cart% = ["apple", "pear"]`, plain `clear %cart%`, Luna | 2 | 0 | 0 | 0 | 5/5 variable.set(Name=%cart%, Value=[]); decider list.remove 0.90 (module 0.88) possible, variable.set 0.63; no retry |
| 2026-12-23 | cleanup-errors | 21cf4b0e2 | `set %cart% = {...}`, plain `clear %cart%`, Luna | 2 | 2 | 2 | 0 | 3 built (variable.set null x1, variable.remove x2), 2 StepBroken (caught): the decider offers variable.clear 0.96–0.98 (module 0.74–0.81 possible), the writer writes variable.clear() and Cover refuses it (%cart% not in the answer); the retry variable.clear(Name=%cart%) does not read (no Name) |
| 2026-12-23 | cleanup-errors | 21cf4b0e2 | goal `Empty` with plain `clear %cart%` (a parameter), Luna | 1 | 0 | 0 | 0 | 4 variable.remove(Name=%cart%), 1 variable.set(Name=%cart%, Value=[]); decider variable.clear 0.90 (module list 0.52, variable 0.48), variable.set 0.62; what clear means on a value of unknown type is Ingi's |
| 2026-12-23 | cleanup-errors | 21cf4b0e2 | BareLiteralJudgedByForm.test rebuilt on Luna in the tree | 6 | 0 | 0 | 0 | Type={"name":"date"} and duration added to the two standard-form literals; the built test passes; StepBroken 0 |
| 2026-12-23 | cleanup-errors | 21cf4b0e2 | EachGoalHasItsAnswer.test and EachValueHasItsAnswer.test built | 8 | 0 | 0 | 0 | every step read from the .pr (cached steps: goal.call + on.cache(Duration=10m) + variable.set; Find call holds Parameter id=%id%); StepBroken 0; EachGoal passes, EachValue fails at run (second id answered "user 1") |
| 2026-12-23 | cleanup-errors | 21cf4b0e2 | os PermissionDenied event (CORRECTS the row for 3/3: my SAME check cut nested values at 80 characters) | 1 | 1 | 0 | 1 | build 1 of 3 is wrong: the writer's first answer held permission.request (right); Agree-family check refused it ("holds permission.request, which is not listed; only goal.call may be held without being listed", the decider listed on.event 0.97 and on.error 0.84 only); the retry wrote goal.call(Name="RequestPermission") and it built; builds 2 and 3 equal the committed .pr; so 2/3, was 3/5 on nano |
| 2026-12-23 | cleanup-errors | d2a75e90c | ErrorVarIsNullOutsideHandler.test and errorcallbackoutsidehandler/Start.test rebuilt after bbaf1a0f0 | 5 | 0 | 0 | 0 | each: set %check%/%callbackOutsideScope% = %!error%/%!error.callback%, on error call Caught, assert equals VariableNotFound, set %caught% = %!error.Key%; StepBroken 0, no warning; a step naming %!error% builds in a goal with no error current; suite 334 total, 333 pass, 0 fail, 1 skipped |
| 2026-12-23 | cleanup-errors | e328b249d | tester probes2: ChannelKeys, EachListHasItsAnswer, EmptyMessage, Shapes (scratch app, cache skip) | 66 | 0 | 0 | 0 | every step maps to its words; StepBroken 0; ChannelKeys writes Encryption=%key% / Signing=%key% on channel.set; EachListHasItsAnswer = list.join + on.cache(10m); Shapes: cached goal.call with Parameter on all three; not run |
| 2026-12-23 | build-checks | 45dfb1863 | identity plan tests moved into the concept tree (11 tests, 3 run-app paths, plan/start.goal), rebuilt cache skip | 11 | 0 | 0 | 0 | whole .pr compared with the old: only paths/hashes differ, except Always and No now hold Goal=Start (the words say goal=Start; the old .pr left it out), CheckPermission property order only, plan start.pr gains an Unsure warning on step 2 (goal.call 0.96); 11 pass, suite 335 total 334 pass 1 skipped |
| 2026-12-23 | build-checks | 0af925723 | clearall probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearall probe, build 2 (clear/empty teaching) | 1 | 1 | 1 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearall probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearall probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearall probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | cleardict probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | cleardict probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | cleardict probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | cleardict probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | cleardict probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearlist probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearlist probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearlist probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearparam probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearparam probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearparam probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearparam probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clearparam probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptydict probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptydict probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptydict probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptydict probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptydict probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptylist probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptylist probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptylist probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptylist probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptylist probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptyparam probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptyparam probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptyparam probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptyparam probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | emptyparam probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removecart probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removecart probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removecart probe, build 3 (clear/empty teaching) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removecart probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removecart probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | temalist probe, build 1 (clear/empty teaching) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | temalist probe, build 2 (clear/empty teaching) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | temalist probe, build 3 (clear/empty teaching) | 1 | 1 | 1 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clear probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clear probe, build 4 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clear probe, build 5 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clear probe, build 6 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clear probe, build 7 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | clear probe, build 8 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | additem probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | additem probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | additem probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removeitem probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removeitem probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | removeitem probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | sortpeople probe, build 1 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | sortpeople probe, build 2 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723 | sortpeople probe, build 3 (clear/empty teaching) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | clearall probe, build 1 (old teaching of ea1baf201, baseline) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | clearall probe, build 2 (old teaching of ea1baf201, baseline) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | clearall probe, build 3 (old teaching of ea1baf201, baseline) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | clearall probe, build 4 (old teaching of ea1baf201, baseline) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | clearall probe, build 5 (old teaching of ea1baf201, baseline) | 1 | 0 | 0 | 0 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | removecart probe, build 1 (old teaching of ea1baf201, baseline) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | removecart probe, build 2 (old teaching of ea1baf201, baseline) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | removecart probe, build 3 (old teaching of ea1baf201, baseline) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | removecart probe, build 4 (old teaching of ea1baf201, baseline) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | removecart probe, build 5 (old teaching of ea1baf201, baseline) | 1 | 1 | 0 | 1 | the last step only; |
| 2026-12-23 | build-checks | 0af925723+ | removecart probe, the 5 baseline builds (CORRECTS nothing counted; adds setup and kind) | 0 | 0 | 0 | 0 | setup `set %cart% = ["apple","pear"]` then `remove %cart%`; with the old teaching all 5 built list.remove(ListName=%cart%, Value=%cart%) with nothing said, no broken step |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 1 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 10 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 2 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 3 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 4 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 5 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 6 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 7 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 8 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c318f9d98 | clearall probe, build 9 (teaching of e0be2488c, lasting apps) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 1 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 10 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 2 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 3 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 4 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 5 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 6 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 7 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 8 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removecart probe, build 9 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 1 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 10 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 2 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 3 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 4 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 5 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 6 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 7 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 8 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 9 (remove.description rewritten; removecart = set to a list first, removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 1 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; refused and retried |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 2 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; refused and retried |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 3 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 4 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 5 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | temalist probe, build 1 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | temalist probe, build 2 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | temalist probe, build 3 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | temalist probe, build 4 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | temalist probe, build 5 (old teaching of ea1baf201, baseline; removeunset = nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | d0 teaching before the narrowed true | temalist probe, build 1 (temalist on the current words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | d0 teaching before the narrowed true | temalist probe, build 2 (temalist on the current words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | d0 teaching before the narrowed true | temalist probe, build 3 (temalist on the current words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 1 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 10 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 2 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 3 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 4 (variable.set true narrowed; nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 5 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 6 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 7 (variable.set true narrowed; nothing set before) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 8 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | dd8b63db7+ | removeunset probe, build 9 (variable.set true narrowed; nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | 0af925723..dd8b63db7 | removeunset and temalist probes: what the silent rows built | 0 | 0 | 0 | 0 | removeunset silent builds: variable.set(Name=%cart%, Value=null) instead of variable.remove; temalist silent builds: list.count(ListName=%karfa%), list.reverse(ListName=%karfa%) or output.write(Data=%karfa%) instead of variable.set null |
| 2026-12-23 | build-checks | 80ddc9ba5 | CORRECTS the commit column of the rows reading "d0 teaching before the narrowed true": their commit is dd8b63db7+ | 0 | 0 | 0 | 0 | temalist probe, variable.set true still with "leaves one variable holding nothing" |
| 2026-12-23 | build-checks | a6aef859b | clearall probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearall probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearall probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearall probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearall probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | cleardict probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | cleardict probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | cleardict probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | cleardict probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | cleardict probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearlist probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearlist probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearlist probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearlist probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearlist probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearparam probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearparam probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearparam probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearparam probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clearparam probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptydict probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptydict probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptydict probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptydict probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptydict probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptylist probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptylist probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptylist probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptylist probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptylist probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptyparam probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptyparam probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptyparam probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptyparam probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | emptyparam probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removecart probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removecart probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removecart probe, build 3 (final words) | 1 | 1 | 0 | 1 | last step only; refused and retried |
| 2026-12-23 | build-checks | a6aef859b | removecart probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removecart probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | temalist probe, build 1 (final words) | 1 | 1 | 1 | 0 | last step only; refused and retried |
| 2026-12-23 | build-checks | a6aef859b | temalist probe, build 2 (final words) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | temalist probe, build 3 (final words) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | temalist probe, build 4 (final words) | 1 | 1 | 1 | 0 | last step only; refused and retried |
| 2026-12-23 | build-checks | a6aef859b | temalist probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 1 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 2 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 3 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 4 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 5 (final words) | 1 | 0 | 0 | 0 | last step only; refused and retried |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 6 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 7 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | clear probe, build 8 (final words) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | actor probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | actor probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | actor probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | additem probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | additem probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | additem probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | askmodel probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | askmodel probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | askmodel probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | bareliteral probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | bareliteral probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | bareliteral probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | dropempty probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | dropempty probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | dropempty probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | duration probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | duration probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | duration probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | eachfile probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | eachfile probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | eachfile probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | early probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | early probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | early probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | echo probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | echo probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | echo probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | folder probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | folder probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | folder probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | folderpath probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | folderpath probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | folderpath probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | llmquery probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | llmquery probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | llmquery probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | differs from the committed .pr only in form (property order, A and B of a sum, a relative goal path); first answer stood |
| 2026-12-23 | build-checks | a6aef859b | onerror2 probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | onerror2 probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | onerror2 probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | quotedvar probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | quotedvar probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | quotedvar probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removeitem probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removeitem probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | removeitem probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | returnit probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | returnit probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | returnit probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | sortpeople probe, build 1 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | sortpeople probe, build 2 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | sortpeople probe, build 3 (final words, the other cases; whole .pr judged for the SAME ones) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 1 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 10 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 11 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 12 (final words, the permission step, one step goal, whole .pr compared) | 1 | 1 | 0 | 1 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 13 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 14 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 15 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 16 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 17 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 18 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 19 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 2 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 20 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 3 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 4 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 5 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 6 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 7 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 8 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | permevent probe, build 9 (final words, the permission step, one step goal, whole .pr compared) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | a6aef859b | what the silent rows of the final-words runs built | 0 | 0 | 0 | 0 | removecart 3: variable.set(Name=%cart%, Value=null); variable.remove(Name=%cart%), an extra action; temalist 2, 3: list.count(ListName=%karfa%); permevent 12: permission.request(Error=%!error%); on.error(...) with the on.event on permission.check left out |
| 2026-12-23 | build-checks | d520d32ca | remove probe, build 1 (final words, remove %x% with nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | d520d32ca | remove probe, build 2 (final words, remove %x% with nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | d520d32ca | remove probe, build 3 (final words, remove %x% with nothing set before) | 1 | 0 | 0 | 0 | last step only; first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, build 1 (must ask: the retry count is not a digit; debug filtered to Confirm) | 1 | 0 | 0 | 0 | http.request; on.error(RetryCount=1); first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, build 2 (must ask: the retry count is not a digit; debug filtered to Confirm) | 1 | 0 | 0 | 0 | http.request; on.error(RetryCount=1); first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, build 3 (must ask: the retry count is not a digit; debug filtered to Confirm) | 1 | 0 | 0 | 0 | http.request; on.error(RetryCount=1); first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, build 4 (must ask: the retry count is not a digit; debug filtered to Confirm) | 1 | 0 | 0 | 0 | http.request; on.error(RetryCount=1); first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, build 5 (must ask: the retry count is not a digit; debug filtered to Confirm) | 1 | 0 | 0 | 0 | http.request; on.error(RetryCount=1); first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 1 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 1 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 2 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 2 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 3 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 3 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 4 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 4 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 5 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 5 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 6 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 6 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 7 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 7 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry once, timing build 8 | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | c17a1f651 | get %url%, on error retry 1 times, control build 8 (nothing to ask) | 1 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | fc3ef7ec5+ | ClearThenAdd.test with exists asserted after each clear | 21 | 0 | 0 | 0 | every step read from the .pr |
| 2026-12-23 | build-checks | fc3ef7ec5+ | scratch Red.test: test 15 with `remove` in place of `clear`, to see it red | 5 | 0 | 0 | 0 | remove %cart% built variable.remove |
| 2026-12-23 | build-checks | 3e8281f43+ | BuildGoal/Start.goal rebuilt for the StepsRefused clause | 1 | 0 | 0 | 0 | whole .pr compared with the committed one: the new Key, the comment, line numbers and decider scores only |
| 2026-12-23 | build-checks | 3e8281f43+ | sort [3, 1, 2] by size, no destination, build 1 | 1 | 1 | 1 | 0 | refused (no destination), written again with variable.set(Name=%result%), refused again (NotCovered, PickDisagrees), step broken |
| 2026-12-23 | build-checks | 3e8281f43+ | sort [3, 1, 2] by size, no destination, build 2 | 1 | 1 | 1 | 0 | refused (no destination), written again with variable.set(Name=%result%), refused again (NotCovered, PickDisagrees), step broken |
| 2026-12-23 | build-checks | 3e8281f43+ | sort [3, 1, 2] by size, no destination, build 3 | 1 | 1 | 1 | 0 | refused (no destination), written again with variable.set(Name=%result%), refused again (NotCovered, PickDisagrees), step broken |
| 2026-12-23 | build-checks | d9d5eecb1 | sortback probe, build 1 (today's-words) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortback probe, build 2 (today's-words) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortback probe, build 3 (today's-words) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortif probe, build 1 (today's-words) | 1 | 0 | 0 | 0 | every step read; refused and retried |
| 2026-12-23 | build-checks | d9d5eecb1 | sortif probe, build 2 (today's-words) | 1 | 0 | 0 | 0 | every step read; refused and retried |
| 2026-12-23 | build-checks | d9d5eecb1 | sortif probe, build 3 (today's-words) | 1 | 0 | 0 | 0 | every step read; refused and retried |
| 2026-12-23 | build-checks | d9d5eecb1 | sortlit probe, build 1 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortlit probe, build 2 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortlit probe, build 3 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortwrite probe, build 1 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortwrite probe, build 2 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortwrite probe, build 3 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortwrite probe, build 4 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1 | sortwrite probe, build 5 (today's-words) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortback probe, build 1 (notes-sentence-corrected) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortback probe, build 2 (notes-sentence-corrected) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortback probe, build 3 (notes-sentence-corrected) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortif probe, build 1 (notes-sentence-corrected) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortif probe, build 2 (notes-sentence-corrected) | 1 | 0 | 0 | 0 | every step read; refused and retried |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortif probe, build 3 (notes-sentence-corrected) | 1 | 0 | 0 | 0 | every step read; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortlit probe, build 1 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortlit probe, build 2 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortlit probe, build 3 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortwrite probe, build 1 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortwrite probe, build 2 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortwrite probe, build 3 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortwrite probe, build 4 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1+ | sortwrite probe, build 5 (notes-sentence-corrected) | 1 | 1 | 0 | 1 | order=size on a written list of numbers: builds, fails at run with FieldNotFound; first answer stood |
| 2026-12-23 | build-checks | d9d5eecb1..fcf15c74e | ADDS to the sortlit and sortwrite rows counted silent wrong: what the step was | 0 | 0 | 0 | 0 | `sort [3, 1, 2] by size` was the architect's probe, not a user's step; it builds as a field sort and fails at run by name (FieldNotFound) |
| 2026-12-23 | build-checks | fcf15c74e | sort [3, 1, 2] then write out %!data%, build 1 (plain1 run: printed [1,2,3]) | 2 | 0 | 0 | 0 | list.query, output.write; first answer stood |
| 2026-12-23 | build-checks | fcf15c74e | sort [3, 1, 2] then write out %!data%, build 2 (plain1 run: printed [1,2,3]) | 2 | 0 | 0 | 0 | list.query, output.write; first answer stood |
| 2026-12-23 | build-checks | fcf15c74e | sort [3, 1, 2] then write out %!data%, build 3 (plain1 run: printed [1,2,3]) | 2 | 0 | 0 | 0 | list.query, output.write; first answer stood |
| 2026-12-23 | build-checks | fcf15c74e | sort %people% by age, then write out %people% (run: age 2, 9) | 3 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | fcf15c74e | if %x%, sort %people% by age, write to %sorted%, then write out %sorted% (run: age 2, 9) | 4 | 0 | 0 | 0 | first answer stood |
| 2026-12-23 | build-checks | 687e919d9+ | ClearThenAdd.test with the empty %cart% case added (run: passes) | 28 | 0 | 0 | 0 | the 7 new steps read from the .pr, empty %cart% is variable.set null; first answer stood; the 21 earlier steps unchanged |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set/start, build 1 | 8 | 2 | 1 | 1 | isNull path call also got assert.isNull (silent); the DefaultThenAsk path call got variable.set with no name after a retry on the certain check (StepBroken) |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set/start, builds 2-5 | 32 | ? | ? | ? | 4 builds: path 'assert/isNull' added assert.isNull 4 of 4 (silent); 'output/write' added output.write in 2 of 4 (builds 2, 3; silent); build 2 also broke step 4. ? = per-kind counts in this row, not summed. No build right, .pr not committed |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set NeverSetStops (if), builds 1-3 | 15 | 2 | 0 | 2 | builds 1, 2 put on.error inside the if body, so the if's own error isn't caught; build 3 right, committed; first answer stood each time |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set NeverSetStops (isNull) | 3 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set NeverSetParameterStops | 6 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set NoErrorPrintsNothing | 4 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | plan/never-set DefaultThenAsk (e2761d329 words) | 5 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | app/actor/OneDoorToAnActor, builds 1-5 | 20 | 5 | 0 | 5 | 'check if variable %!app.system% exists' built condition.compare != null, 5 of 5; .pr left at HEAD |
| 2026-12-24 | never-set | e2761d329+ | app/callstack/ErrorVarIsNullOutsideHandler | 2 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | app/data/operator/IsType | 11 | 0 | 0 | 0 | formal, no llm |
| 2026-12-24 | never-set | e2761d329+ | module/callback/errorcallbackoutsidehandler | 2 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | module/channel/set/CallbackWriteReachesTheCaller, builds 1-2 | 10 | 1 | 0 | 1 | build 1 (retried) wrapped the set of %messageThere% in condition.if on %!data%; build 2 right, first answer |
| 2026-12-24 | never-set | e2761d329+ | module/channel/set/explicitactor | 4 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | module/condition/if/MissingIsEmpty | 21 | 0 | 0 | 0 | formal, no llm |
| 2026-12-24 | never-set | e2761d329+ | module/file/exists/IfExists, builds 1-2 | 16 | 1 | 0 | 1 | build 1: 'check if variable %missing% exists' built condition.compare isnotempty; build 2 right |
| 2026-12-24 | never-set | e2761d329+ | module/goal/call/ParameterEndsWithTheCall | 7 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | module/loop/foreach/LoopItemEndsWithTheLoop | 6 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | module/math/OverflowPromoteWidens, builds 1-5 | 20 | 5 | 0 | 5 | Overflow=Promote left out 5 of 5, as in the .pr before; committed, the other steps right |
| 2026-12-24 | never-set | e2761d329+ | module/test/run BIsolationProbe.fixture | 2 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | e2761d329+ | module/variable/scoping/VariableScoping, builds 1-3 | 39 | 2 | 0 | 2 | builds 1, 2: 'check if variable %id% exists' built condition.compare isnotempty; build 3 right |
| 2026-12-24 | never-set | e2761d329+ | plan/kind-is-type JsonIsItemsKind | 7 | 1 | 0 | 1 | formal: assert.equals(Expected=null) is written with no Expected (the .pr before had it); the test still passes |
| 2026-12-24 | never-set | e2761d329+ | app/type/text/TextForEachDoesNotIterateChars | 5 | 1 | 0 | 1 | foreach ... item=%word% built no loop item, item=%word% as the call's parameter; .pr left at HEAD |
| 2026-12-24 | never-set | e2761d329+ | module/loop/foreach/dictionary | 5 | 1 | 0 | 1 | foreach ... item=%entry%, key=%key% built no loop item or key, both as call parameters; the .pr is unchanged |
| 2026-12-24 | never-set | e2761d329+ | module/variable/op/VariableOps | 11 | 0 | 0 | 0 | first answer stood; variable.exists 3 of 3 |
| 2026-12-24 | never-set | 05f426771+ | correction: module/math/OverflowPromoteWidens (part A row) | 0 | 0 | 0 | 0 | not wrong: a value equal to its default is dropped and stands in the .pr's defaults (architect) |
| 2026-12-24 | never-set | 05f426771+ | correction: plan/kind-is-type JsonIsItemsKind (part A row) | 0 | 0 | 0 | 0 | not wrong: a null on an option that may be left out is dropped (architect) |
| 2026-12-24 | never-set | 05f426771+ | B: plan/never-set/start | 8 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | 05f426771+ | B: plan/never-set NeverSetStops (if, AskIt) | 7 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | 05f426771+ | B: plan/never-set DefaultThenAsk (empty words) | 5 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | 05f426771+ | B: plan/never-set AsksFromTheWords, 5 builds | 40 | 3 | 1 | 2 | step 2: Default=true on 'is not set, set %notSet%' in 2 builds (silent); 1 build refused (retry after the forced Default broke step 5); build 3 of the last round right, committed |
| 2026-12-24 | never-set | 05f426771+ | B: app/actor/OneDoorToAnActor | 4 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | 05f426771+ | B: app/type/text/TextForEachDoesNotIterateChars | 5 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | 05f426771+ | B: module/loop/foreach/dictionary | 5 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: if variable %x% exists / %x% is set / is not set / is defined / nobody gave a %x% / Icelandic er ekki skilgreint, 5 each | 30 | 0 | 0 | 0 | old teaching: 5, 0, 2, 1, 3, 5 of 5 |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: check if %x% exists; check if variable %!app.system% exists; assert %x% does not exist, 5 each | 15 | 0 | 0 | 0 | variable.exists all |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: if 'a.txt' exists; if %path% exists, 5 each | 10 | 0 | 0 | 0 | stay file.exists |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: if %x% is empty / is blank / Icelandic er tómt, 5 each | 15 | 0 | 0 | 0 | isempty |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: if %x% has not been filled in | 5 | 5 | 0 | 5 | builds as never set (variable.exists); was isempty 5 of 5 before; reads either way |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: if there's no phone on %user% | 5 | 4 | 0 | 4 | Left=%user% notcontains "phone"; reads either way |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: if there's no phone (no variable) | 5 | 5 | 0 | 5 | no variable to ask: Left is the words or true |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: set default %cc% to empty / set %x% to empty / Icelandic stilltu á ekkert / call Save phone=empty, 5 each | 20 | 0 | 0 | 0 | Value=null |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: foreach item=%word%; item=%entry%, key=%key%; with key %sku%, call X code=%sku%, 5 each | 15 | 0 | 0 | 0 | item and key named, the call keeps its arguments |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: guards: set %seen% = %item%; call X item=%item%; customer=%customer% set before the loop, 5 each | 15 | 0 | 0 | 0 | no item named by the guards |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: foreach %orders%, call Ship order=%order% (not taught) | 5 | 0 | 0 | 0 | loop.foreach Item=%order%, the call keeps order=%order% |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: call by path (assert/isNull, output/write in the name), 10 builds of each of 2 cases | 20 | 0 | 0 | 0 | goal.call alone; before: 8 of 10 wrong |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: tæma %karfa% | 5 | 2 | 0 | 2 | was 1 of 5 right before; list.reverse or list.count in the misses |
| 2026-12-24 | never-set | 05f426771+ | never-set wording: older cases (clear, empty, remove, sort, add, return, early), 3 each, without tæma | 63 | 0 | 0 | 0 | all as before |
| 2026-12-24 | never-set | 283446802+ | never-set: if %x% is not set, set %y% = true, 10 builds (rounds 1 and 2, 10 each) | 20 | 0 | 0 | 0 | Default never true (was true in 2 of 5) |
| 2026-12-24 | never-set | 283446802+ | never-set: if %x% has not been filled in, round 1, 10 builds | 10 | 6 | 0 | 6 | builds as never set; decider variable.exists 0.85-0.87, the writer took it |
| 2026-12-24 | never-set | 283446802+ | never-set: if %x% has not been filled in, round 2, 10 builds | 10 | 0 | 0 | 0 | isempty; decider still 0.78-0.90, the writer leaves it out; was 0 of 5 |
| 2026-12-24 | never-set | 283446802+ | never-set: exists, is set, is not set, is defined, nobody gave, er ekki skilgreint, check if exists, 10 builds each | 70 | 0 | 0 | 0 | after round 2 |
| 2026-12-24 | never-set | 283446802+ | never-set guards: set default, the words goal, is empty, is blank, er tómt, the two file ones, 10 builds each | 70 | 0 | 0 | 0 | after round 2 |
| 2026-12-24 | never-set | 283446802+ | never-set and older cases, 5 builds each (18 cases, after round 2) | 90 | 0 | 0 | 0 | all right; the script printed one emptylist MISS that is only argument order |
| 2026-12-24 | never-set | eaa736e3b | new scratch app as a developer writes it (orders: Start, AddOrder, CountNote, Summarize), untaught words, one first build | 17 | 0 | 0 | 0 | first answer stood, no retry; ran twice, both as meant; the set-before branch was only run unset |
| 2026-12-24 | runtime2 | d200c5ae4 | scratch app: a query whose tools are written `Greet %name%, %title%` | 5 | 1 | 0 | 1 | Tool built as that one text, not a goal call; the build saved it, the run stopped VariableNotFound on %name% |
| 2026-12-24 | runtime2 | d200c5ae4 | scratch app: tools written `call Greet, which takes name and title` | 5 | 1 | 0 | 1 | Tool built as the text "Greet"; the run skipped it without a word and the model answered "done" with no tool call |
| 2026-12-24 | runtime2 | d200c5ae4 | scratch app: the query written in formal with Tool=[goal.call(...)] | 5 | 1 | 1 | 0 | refused, twice asked: an action can't be a value here |
| 2026-12-24 | sensitive | e8693216f | plan/sensitive: the four formal test goals, first build | 31 | 0 | 0 | 0 | read from their own text, no retry; all four run red on their claim |
| 2026-12-24 | sensitive | e8693216f | plan/sensitive/start.goal (plain words), first build | 6 | 0 | 0 | 0 | first answer stood |
| 2026-12-24 | runtime2 | d200c5ae4 | scratch app setting %!llm.setting.key%, prompt says `key: text`, 11 builds | 55 | 0 | 0 | 0 | five steps each; all 11 .pr code alike, no retry |
| 2026-12-24 | sensitive | 122897829 | the same app, prompt says `key: sensitive`, 11 builds | 55 | 0 | 0 | 0 | same .pr code as runtime2's, no retry |
| 2026-12-24 | sensitive | aa16a85b7 | scratch app: an llm call, then an http get with `Bearer %!llm.setting.key%`, two builds | 13 | 0 | 0 | 0 | first answer stood both times |
| 2026-12-24 | sensitive | 56e93333d | .bot/sensitive/tester/v1/person/Start.goal, from its words | 21 | 1 | 0 | 1 | step 11: header "Authorization: Bearer %password%" built as that one text, not a name and value; after a retry ("copy it exactly"); at run a text header with a secret throws InvalidCastException (scratch probe) |
| 2026-12-24 | sensitive | 56e93333d | scratch copies of the tester's person goal, 5 builds, answers printed | 105 | 5 | 2 | 3 | step 11 each time: first answer was name and value (right) and was refused; retry made the one text (3, saved) or held the dict and was broken (2). Build 5's first answer also wrapped step 7's indented body in { } (refused) |
| 2026-12-24 | sensitive | 171639b7a | scratch copies, 5 builds: header "Authorization: Bearer %password%", header "X-Probe: made-up", headers Authorization: "Bearer %key%", environment "TOKEN=%password%" | 30 | 0 | 0 | 0 | 6 steps each; all right on the first answer, no retry |
| 2026-12-24 | sensitive | 171639b7a | .bot/sensitive/tester/v1/person/Start.goal again | 21 | 0 | 0 | 0 | first answer stood; step 11 is now name and value |
| 2026-12-24 | sensitive | 171639b7a | scratch app: an llm call, then an http get with the llm key | 6 | 0 | 0 | 0 | first answer stood |
| 2026-12-25 | sensitive | cc27a4a07 | scratch app: llm key set by a step from a secret ask, then an llm call; default headers with a %key% in them; set %x% = %got% as text | 11 | 0 | 0 | 0 | first answers stood; all three goals ran as written |
| 2026-12-25 | schema | e1133a1fe | schema probes before teaching: taught forms, held-out wordings, near steps | 20 | 13 | ? | 13 | 12 schema steps built as file.read and a compare, assert.isTrue, or a set with no or half a Type; `if %form% is createUser` built as ==; 2 retries, not traced to steps |
| 2026-12-25 | schema | e1133a1fe | the same probes with the teaching, three builds (t1, t2, t3; near steps grew in t2 and t3) | 68 | 4 | 0 | 4 | 39/39 schema steps right, no retry. Wrong: `if %form% is createUser` == (3); `set %x% = %request% as json` with no kind (1, t3; same before the teaching) |
| 2026-12-25 | schema | e1133a1fe | condition probes with a line on schema names (t4) | 8 | 2 | 0 | 2 | `is createUser` right where the goal shows the schema; `if %line% is order` and `is not order` ==/!= with no schema in the goal |
| 2026-12-25 | schema | e1133a1fe | test/plan/schema, 7 test goals and start.goal | 44 | 0 | 0 | 0 | formal; all first answers. 5 of 7 tests pass |
| 2026-12-25 | schema | f5bc30f7d | as json / type=json / as yaml, one goal of 4 steps built 10 times, before the change | 40 | 9 | 0 | 9 | json 30/30 right; `as yaml`: {item, yaml} (8) and bare item (1), yaml being a format of text; 1 gave {text, yaml} |
| 2026-12-25 | schema | f5bc30f7d | the same, with json and the other text formats taught one way | 40 | 0 | 0 | 0 | 10 builds, no retry; `as yaml` {text, yml} 10/10 |
| 2026-12-25 | schema | f5bc30f7d | correction of the row two above: `as yaml` is {item, yaml} (Ingi, decision 25) | 40 | 2 | 0 | 2 | the 8 {item, yaml} were right; wrong were bare item (1) and {text, yaml} (1) |
| 2026-12-25 | schema | c2386b624 | correction of the row two above: the same 40 with the other formats taught as text | 40 | 10 | 0 | 10 | `as yaml` {text, yml} 10/10, wrong by decision 25 |
| 2026-12-26 | schema | c2386b624 | 5 steps (the four and `as md`) 10 times, json and yaml taught as item with that kind | 50 | 0 | 0 | 0 | first answers, no retry; `as md` {text, md} |
| 2026-12-26 | schema | ec58e29c5 | set %form% as createUser.schema.json, then %form!type% = / is / equals "createUser" and is createUser, 5 builds | 25 | 0 | 0 | 0 | first answers, no retry; the quoted three are ==, the bare `is createUser` is `is` |
| 2026-12-26 | schema | 65cad7ad6 | test/plan/schema in words, P1 to P19: 19 test goals and start.goal, each built alone | 184 | 1 | 0 | 1 | no retry. ARefusedSetIsOneError `foreach …, call WriteProblem item=%problem%` left the loop's Item out (5 rebuilds in scratch all had it; rebuilt). Not counted: `set %x% = false` twice with Type="bool" nobody asked for (same at run) |
| 2026-12-26 | schema | 9d5ad6484 | test/plan/schema, the changed and new tests (P7, P11a, P15, P16, P18a, P20) and start.goal | 97 | 2 | 0 | 2 | no retry. AWrongRowIsToldByItsPlace `… as list of order.schema.json, on error call Told` built Type="order.schema.json", the list lost; EachRowIsAnOrder `if %order% is order` in a sub goal built ==. Not counted: Type="bool" on three `set %x% = false`. P20's three wordings right |
| 2026-12-26 | schema | d023d2580 | scratch goals, 5 builds, no teaching change: the four `is` steps of decision 73, `as list of` with and without on error, `is order` in a sub goal, plain flag sets | 95 | 15 | 0 | 15 | no retry. `is createUser.schema.json` / `is event.schema.json` / `is not message.schema.json` cut to the bare word 4 of 5 each; a lone `set … as list of order.schema.json` lost the list 3 of 5. `is event`, `is order`, flags right |
| 2026-12-26 | schema | 28cf2a134 | P21 ASchemaNamedAsATypeGoesByItsFileName | 8 | 0 | 0 | 0 | first answer; `is event.schema.json` kept the whole name here |
| 2026-12-26 | schema | 4578e4eee | scratch goals, 10 builds, after the `is` line and a `list of` example: the decision-73 steps, `as list of` alone and with on error, near steps | 180 | 5 | 0 | 5 | no retry. `is` 50/50, near steps 40/40. `as list of order.schema.json` lost the list 5 of 20 (3 alone, 2 with on error): the starting line holds no Type, the writer drops it |
| 2026-12-26 | schema | 4578e4eee | AWrongRowIsToldByItsPlace and EachRowIsAnOrder rebuilt | 11 | 2 | 0 | 2 | EachRowIsAnOrder, first answer: the list lost, and `if %order% is order` in its sub goal ==. Left as built |
| 2026-12-26 | schema | 263c3ae15 | try 1 on the lost list: the Type ask says a list or dict of a schema is list or dict. The two `as list of order.schema.json` steps 20 times | 60 | 2 | 0 | 2 | no retry. 38/40 right; kind="dict" once, kind="type" once (the follow-up's element kept instead of the file) |
| 2026-12-26 | schema | 263c3ae15 | try 1, near steps 10 times: as a schema, list of path, dict of number, list of text, written fields, dict of a schema, is dict, = "createUser" | 80 | 0 | 0 | 0 | first answers |
| 2026-12-26 | schema | 1ba275597 | EachRowIsAnOrder rebuilt | 7 | 1 | 0 | 1 | first answer; the list right, `if %order% is order` in the sub goal == (decision 53, stage 8) |
| 2026-12-26 | schema | d235bf805 | try 3 (a sentence on schema elements in the element question; not committed): the two list steps 20 times | 60 | 0 | 0 | 0 | 40/40 lists right, no retry |
| 2026-12-26 | schema | d235bf805 | try 3, near steps 10 times: list of path, list of text, dict of number, dict of invoice.schema.json, list of {name: text, price: number} | 50 | 9 | 0 | 9 | dict of a schema file lost the dict 6 of 10; list of fields lost the list 3 of 10; 1 more gave {list, kind "dict", schema}, ? not run. Sentence taken out |
| 2026-12-26 | schema | d235bf805 | the same five near steps without the sentence | 50 | 5 | 0 | 5 | dict of a schema file lost the dict 4 of 10; list of fields 1 as {list, schema}, which stops at run with SchemaInvalid |
| 2026-12-26 | schema | d48ecb1b5 | the Type line's steps, two scratch goals, 10 builds, line as it was | 380 | 31 | 0 | 31 | 2 retries. dict of fields lost the outer dict or the schema's place 8; list of fields 4; dict of a file 1; `as decimal` without kind 5; "must be a list of" assert 4; "every value" as list 3 (? could be meant); json array given kind number 4; Icelandic "put X into Y" swapped 2 |
| 2026-12-26 | schema | d48ecb1b5 | version 1 of the rewritten line, with a sentence in the element question (not committed), same 10 builds | 380 | 27 | 1 | 26 | dict of fields as {dict, schema} 8; json array kind number 8; `(duration)` given kind iso 3 |
| 2026-12-26 | schema | d48ecb1b5 | version 2 of the line, with the sentence (not committed), same 10 builds | 380 | 14 | 0 | 14 | json array kind number 7; assert 3; dict of fields 2 |
| 2026-12-26 | schema | d48ecb1b5 | version 2 of the line, element question as before, 10 builds | 380 | 16 | 0 | 16 | swapped 5; json array 5; assert 4; "every value" as list 2 |
| 2026-12-26 | schema | d48ecb1b5 | the same again, 10 builds | 380 | 11 | 0 | 11 | json array 4; swapped 3; "every value" 3; assert 1; no dict or list of a schema lost in either run |
| 2026-12-26 | schema | d48ecb1b5 | the line as it was again, 10 builds, to compare | 380 | 27 | 0 | 27 | `as decimal` 7; "every value" 6; dict of fields 6; json array 3; assert 3; swapped 2 |
| 2026-12-26 | schema | 617107033 | "put X into Y" wordings, each alone, 40 builds: settu, put, store, vistaðu, German lege, and settu with no schema | 240 | 0 | 0 | 0 | first answers. The decider picked the source for lege 40/40 and the writer put it right |
| 2026-12-26 | schema | 617107033 | the long goal, 20 builds, the settu step only | 20 | 7 | 0 | 7 | Name and Value swapped: the decider picks the source, the writer keeps it. 1 build failed on another step |
| 2026-12-26 | schema | 617107033 | the new Name line: the long goal and a goal of plain sets, 30 builds; Name and Value only | 780 | 9 | 0 | 9 | settu 30/30, plain sets 30/30. All 9 wrong are "must be a list of" as assert, as before. 6 builds had a retry, 1 failed |
| 2026-12-26 | schema | 90163407c | the plang tests of stages 3, 4, 5, 7: seven goals, first answers | 57 | 1 | 0 | 1 | wrong: `if %form% is createUser` in a sub goal ==. AMissingFieldStops and ASecretTooShort refused though the answer was right: `call X, on error call Y` is read as a recovery running its own action (C#); their .pr not committed |
| 2026-12-26 | schema | f0ec8fafb | AKeptUserIsStillOne rebuilt on its new words | 14 | 0 | 0 | 0 | one retry: the `if` step's first answer wrote its indented body in { } |
| 2026-12-26 | schema | 4b0313b71 | AMissingFieldStops and ASecretTooShort, after the recovery check's fix | 16 | 0 | 0 | 0 | first answers. ? one unasked `Order="GoalFirst"` on an on.error with no retry, where it changes nothing |
| 2026-12-26 | schema | ba645d64d | MissingIsEmpty and on/cache/basic/Start rebuilt on their new words | 35 | 0 | 0 | 0 | no retry; MissingIsEmpty is formal, so read and not asked |
| 2026-12-26 | schema | 368886c38 | AMisspeltFieldDoesntExist (new) and NavigationOnTypeUnknown | 14 | 1 | 0 | 1 | no retry. `if variable %form.phnoe% exists, set %phnoe% = true` built the set's Value as "%!data%", not true. The same words in steps 5 and 9 built true |
| 2026-12-26 | schema | 368886c38 | AMisspeltFieldDoesntExist built again, replacing that .pr | 11 | 0 | 0 | 0 | first answer. 10 more scratch builds had all three sets true (1 of them after a retry) |
| 2026-12-26 | schema | 368886c38 | test/plan/schema/start.goal, 38 steps | 38 | ? | 0 | 0 | ? not built: the decider answered 400 max_tokens_exceeded, so no answer to check. .pr left at its 25 steps |
| 2026-12-26 | schema | 090bd81ed | size measurement, scratch: the schema index cut to 31 steps (today's teaching and runtime2's) and 32 steps (runtime2's) | 94 | 0 | 0 | 0 | every step a goal.call of the goal it names. 32 steps on today's teaching, 38 steps, and ListOps.test (34) were refused: no answer |
| 2026-12-26 | schema | 090bd81ed | size measurement, scratch: ClearThenAdd, Math.test, AValueIsAValue, EditedStopPoint | 83 | 0 | 0 | 0 | ? actions compared with the committed .pr, step by step, and they match; values not compared |
| 2026-12-26 | schema | 090bd81ed | size measurement, scratch: ListOps' first 28 steps | 28 | 0 | 0 | 0 | read against the words |
| 2026-12-26 | schema | 090bd81ed | looked back over every committed .pr for a `= true` / `to false` the step says and the answer doesn't hold | 953 | 4 | 0 | 4 | `set … = true` inside an if or an error handler built as "%!data%": 2 in module/file/exists/ifexists.test (in the tree since 6aef76aab), 1 in an older audit.test (since rebuilt right), and AMisspeltFieldDoesntExist's first build above |
| 2026-12-26 | schema | 600a6466d | module/file/exists/IfExists.test rebuilt | 8 | 0 | 0 | 0 | first answer. Both `set … = true` steps hold true now |
| 2026-12-26 | schema | 600a6466d | every committed .pr again: %!data% in the first action of a block, not named by the step | 856 | 4 | 0 | 4 | 4 hits, none right: the 2 old IfExists steps, IgnoreNonce `on error write to %error%` (should be %!error%), DoublePlusDecimal_Errors `on error call CaughtIt` (the write-back copied into the recovery, the call lost). 856 = 237 inline bodies + 438 recoveries + 181 indented bodies |
| 2026-12-26 | schema | 600a6466d | correction to the `= true` look-back row | 0 | 0 | 0 | 0 | the old audit.test build is wrong, but its `set … %!data%` is after the handler, not inside it. So 3 of that shape are inside an if or a handler, not 4 |
| 2026-12-26 | schema | 3f8b77c0f | test/plan/schema/start.goal, all 38 steps, on 108 (stage 1 refused once, then halves) | 38 | 0 | 0 | 0 | first answer. Built twice, both without a retry; the second is in the tree |
| 2026-12-26 | schema | 3f8b77c0f | ListOps.test once, to see it goes through (34 steps) | 34 | 0 | 0 | 0 | one retry: `get unique items …, write to %uniq%` first left %uniq% out. Same actions as the committed .pr, so not committed |
| 2026-12-26 | schema | 3f8b77c0f | ClearThenAdd in scratch, a goal that fits: one request a stage | 28 | 0 | 0 | 0 | ? actions compared with the committed .pr; values not compared |
| 2026-12-26 | schema | 3f8b77c0f | by my mistake, a build of the whole test tree (a script lost a space and with it the file filter) | ? | ? | ? | ? | ? not checked: the 4 .pr it changed were restored and the 16 it made deleted |
| 2026-12-26 | schema | 08ac3047b | decision 115 (3), before: 8 wordings in if steps, scratch, 10 builds | 80 | 40 | 0 | 40 | all four checks of a value's type built is/isnot, all 10 times. Type against type == and the three value checks right. No retry |
| 2026-12-26 | schema | 08ac3047b+ | the same after the rule in if.notes and compare.notes, 10 builds | 80 | 0 | 0 | 0 | first answers |
| 2026-12-26 | schema | 08ac3047b+ | ItsTypeEqualsItsName rebuilt on its two new cases | 20 | 0 | 0 | 0 | first answer, passes. Not counted: Type="bool" nobody asked on 4 `set … = false` |
| 2026-12-26 | schema | 08ac3047b+ | the same checks as compare (`check if …, write to %r%`), 6 wordings, 10 builds | 60 | 4 | 0 | 4 | operators all right. 4 retries forced Type="number" onto the write-to of `is number`'s answer, a bool: the decider reads the check's type word as the set's Type. In an `if` with `set %r% = true` inside, the same word failed 9 of 10 first tries at build |
| 2026-12-26 | schema | 5251bfb0a | stray Type, five steps with a type word in the condition, scratch, 10 builds, runtime2's teaching (a9fe0e380) | 80 | 0 | 0 | 0 | the decider gave no stray Type; no retry; every .pr saved |
| 2026-12-26 | schema | 5251bfb0a | the same 10 builds, today's teaching | 80 | 10 | 10 | 0 | none saved: each build refused. Decider gave Type="number" (5 builds on `%n% is a number`, 10 on `%n!type% is number`) and "date" (3 builds, `%d% is a date … as text`, not forced). The retry forced "number" onto `set %ok% = true` |
| 2026-12-26 | schema | 5251bfb0a | ran one saved wrong .pr (`check if %n!type% is number, write to %r3%`) | 1 | 1 | 1 | 0 | at run: NumberConversionFailed (400) "Cannot convert bool to number", on that line |
| 2026-12-26 | schema | 2a38ca98e | before the Type edit: keep-the-Type steps and both-at-once steps, scratch, 10 builds each | 120 | 1 | 0 | 1 | all saved, no retry. `as list of invoice.schema.json` built list of dict once. The decider picked "number" for `if %n% is a number, set %n% = %n% as text` 9 of 10; the writer wrote text and nothing refused it |
| 2026-12-26 | schema | 2a38ca98e+ | the Type ask "into which type does this set make its own value?" (not committed), three goals, 10 builds each | 200 | ? | 0 | ? | no number or date from a condition, every build saved. But plain sets got the value's own type, asked for by nobody: `set %n% = 5` number, `= "text"` text, `= %now%` datetime 10 of 10, `set %ok% = true` bool 6 and 10 of 10. ? wrong or only noise. 2 retries |
| 2026-12-26 | schema | 2a38ca98e | how often build.pick turned a right first answer into a wrong or unasked one (`leaves out Type`), over the runs above | ? | ? | ? | ? | today's teaching, stray steps: 10 of 10 builds (all then refused). The not-committed wording: 2 of 30 builds (an unasked Type on a plain set) |
| 2026-12-26 | schema | 08b0715c3+ | Type ask, third wording (not committed): stray, plain, keep and both-at-once goals, 10 builds each | 250 | 5 | 0 | 5 | every build saved, no retry. Unasked: Type="bool" on `set %ok% = true` inside an if 4, dict of text on `{name: "Ann"}` 1. Keep: list of dict once for list of invoice.schema.json (known, as before the edit) |
| 2026-12-26 | schema | 08b0715c3+ | the third wording on the written shapes, 20 builds | 160 | 12 | 0 | 12 | dict of fields lost the outer dict 3 of 20; dict of a file lost the dict 9 of 20 |
| 2026-12-26 | schema | 08b0715c3+ | runtime2's ask with the edited Type line (not committed): stray, plain, keep, both, 10 builds each | 250 | 0 | 0 | 0 | no stray or unasked Type, no retry, all saved, keep group whole |
| 2026-12-26 | schema | 08b0715c3+ | the same pairing on the written shapes, 10 builds | 80 | 6 | 0 | 6 | dict of fields lost 2, dict of a file 3, list of path became path 1 |
| 2026-12-26 | schema | 08b0715c3+ | the same plus one sentence, "a list or a dict the value is made into is list or dict…" (not committed), 10 builds each | 330 | 24 | 6 | 18 | the sentence opened the leak: number back on %n!type% is number (6 builds refused), bool on a plain set 9; dicts still lost (fields 4, file 5) |
| 2026-12-26 | schema | 08b0715c3+ | runtime2's ask with today's Type line (not committed), 10 builds each | 330 | 9 | 1 | 8 | number leak 1 build (refused), %now% given datetime unasked 2, dict of fields lost 1, dict of a file 5 |
| 2026-12-26 | schema | 08b0715c3 | control: the committed wording on the written shapes, 20 builds | 160 | 4 | 0 | 4 | dict of fields kept 20 of 20; dict of a file lost 4 of 20 (0 of 60 when 70a5db912 was measured, ? why) |
| 2026-12-26 | schema | f712f257a+ | decision 124: ACheckOfWhatAValueIs built on runtime2's ask with the new Type line | 16 | 0 | 0 | 0 | first answer. Red at run for a runtime reason: `set %d% = %d% as text` on a date is TypeConversionFailed "a date … has no textual form" |
| 2026-12-26 | schema | f712f257a+ | the live decider's answers for the pin in pick_golden (goal `types`, 8 steps), 1 build | 8 | 0 | 0 | 0 | Type none on the plain sets and the checks, text on the `as text` step |
| 2026-12-26 | schema-error-detail | c511dc83e+ | the rename's one step in BuildGoal/Start (%!error.detail.steps%), rebuilt with the renamed plang | 1 | 0 | 0 | 0 | first answer |
| 2026-12-26 | schema-error-detail | c511dc83e+ | scratch: a get the service refuses, to see the error page | 1 | 0 | 0 | 0 | first answer |
| 2026-12-26 | schema | 5c9b20e8f+ | the test designer's four plang tests in module/file/read | 20 | 0 | 0 | 0 | all first answer; not run (red until the coder's json fix) |
| 2026-12-26 | schema | 4a8213a63+ | two `dict of` examples: written shapes, 20 builds (decider picked dict every time) | 160 | 8 | 0 | 8 | dict of fields lost 0 of 20; dict of a file lost 7 of 20 (no better); list of path became path 1. All silent |
| 2026-12-26 | schema | 4a8213a63+ | with the examples: stray 30 builds, plain 10, keep 10 | 290 | 1 | 1 | 0 | 1 stray build: decider picked number on %n!type% is number, the retry's right answer was refused by build.pick. plain and keep clean |
| 2026-12-26 | schema | 4a8213a63 | control for the one leak: stray without the examples, 20 builds | 160 | 0 | 0 | 0 | first answers |
| 2026-12-26 | schema | 4a8213a63+ | ACheckOfWhatAValueIs with the number steps, rebuilt | 16 | 0 | 0 | 0 | first answer; passes |
| 2026-12-26 | schema | 7b7751642+ | the two file/read tests the test designer changed, rebuilt | 14 | 0 | 0 | 0 | first answer; all four file/read tests pass |
| 2026-12-26 | schema | aaaa5772a+ | row 42's plang test and the plan's index with its new call | 52 | 0 | 0 | 0 | first answer; the test is red at its run as said (the choice list is not read back) |
| 2026-12-26 | schema | 6d311f00f | the plan's index after its comment changed | 39 | 1 | 1 | 0 | step 38's first answer left a quote unclosed and did not parse; the retry stood |
| 2026-12-26 | schema | 37f256e89+ | stage 6's six llm/query tests and AReviewIsADict, on the llm schema teaching | 31 | 1 | 1 | 1 | silent: "is greater than or equal to 0" built as assert.greaterThan, there is no "or equal" among the asserts. caught: a dropped 1 in `%born% + 1`, the retry stood. ? "is not empty" built as notEquals "" |
| 2026-12-26 | schema | 37f256e89+ | other wordings of an llm's schema (one step Icelandic), 9 steps, 10 builds | 90 | 3 | 2 | 1 | silent: the Icelandic step went to llm.decider once. caught, then silent: retry 0 refused by the number check, dropped on the retry, 2 |
| 2026-12-26 | schema | 37f256e89+ | stray and plain groups on the same teaching, 10 builds each | 130 | 0 | 0 | 0 | first answers |
| 2026-12-26 | schema | 37f256e89+ | two no-second-try steps, 20 builds, confirm wording as it was | 40 | 2 | 2 | 0 | the check refused a right retry 0 twice; once the retry dropped it (in the row below's count) |
| 2026-12-26 | schema | 37f256e89+ | correction to the row above: one of those two refusals ended silently wrong | 0 | 0 | 0 | 1 | step 1 saved without retry 0 once |
| 2026-12-26 | schema | 37f256e89+ | the same with "not to happen at all gives 0" in the confirm question, 20 builds | 40 | 0 | 0 | 0 | 40 of 40 keep retry 0, no refusal |
| 2026-12-26 | schema | dd3d1f2ec+ | AShortFormAnswer rebuilt with its reworded assert | 9 | 0 | 0 | 0 | first answer; the six query tests pass |
| 2026-12-26 | schema | d0d4f77b7 | baseline: the nine-step wording goal, 20 builds, decider's description as it was | 180 | 4 | 0 | 4 | silent: the Icelandic step built as llm.decider 4 of 20 (alone in its goal: 0 of 20). The other steps' actions not counted for values |
| 2026-12-26 | schema | d0d4f77b7+ | the same with "no language model…" in llm.decider's description, 20 builds | 180 | 0 | 0 | 0 | actions only; the Icelandic step is llm.query 20 of 20 |
| 2026-12-26 | schema | d0d4f77b7+ | three steps that want the decision service (one Icelandic), 10 builds | 30 | 0 | 0 | 0 | llm.decider 30 of 30, actions only |
| 2026-12-26 | schema | 386baf137 | decision 189, first try at a base: 30 steps with something between, 20 builds (replaced by the goal below; "add 2 days" has no action) | 600 | ? | 7 | ? | 7 builds with a broken step (the date step). Not judged step by step |
| 2026-12-26 | schema | 386baf137 | 189 base: 40 steps, every read after its own barrier, 20 builds (same build as 5cca67a0d) | 800 | 33 | 0 | 33 | math.add written with no set after it, so the sum is lost (run: 10 + 5 stays 10): 33 of 100 add steps. Every other read's action the same 20 of 20 |
| 2026-12-26 | schema | 386baf137 | 189 base: 8 steps with nothing between, 20 builds | 160 | 2 | 0 | 2 | the same lone math.add |
| 2026-12-26 | schema | d23203af7 | 189 after: the 40 steps, 20 builds | 800 | 49 | 0 | 49 | lone math.add 49 of 100; it rose as much on steps whose type line did not change. Every other read's action unchanged |
| 2026-12-26 | schema | d23203af7 | 189 after: the 8 steps, 20 builds | 160 | 0 | 0 | 0 | |
| 2026-12-27 | schema | 6a375c59d | lost sum, base: the 40-step goal (100 add steps in 20 builds) and a must-not-set goal (noset), 20 builds each | 1120 | 88 | 0 | 88 | silent: 28 of 100 sums lost, and subtract/multiply with no write-to 60 of 60. ? multiply %price% by 2 counted apart (20) |
| 2026-12-27 | schema | 6a375c59d+ | whole-step examples in math add and in set, two set notes (not committed) | 1120 | ? | 2 | ? | 100 of 100 sums kept; subtract kept 57 of 60; `add " world" to %note%` saved " world" alone 18 of 20 (silent) |
| 2026-12-27 | schema | 6a375c59d+ | variants (not committed): +multiply/subtract examples; one more sentence; examples only; math examples only | 4480 | ? | 7 | ? | with set's example: sums 100 of 100, the text step " world" alone 10 to 15 of 20. Without it: text step right (1 of 20) but bættu lost 19 of 20. Cause: the check refused "%note% world" (219) |
| 2026-12-27 | schema | 4b50409ec+ | the builder's Properties goal with the schema files listed (194, 210) | 6 | 0 | 0 | 0 | formal and cached steps; row 22's three cases pass |
| 2026-12-27 | schema | efa1d2ff0 | the five tests of 212 (IsItsSchemaInACalledGoal for the first time) | 33 | 0 | 0 | 0 | first answers; all pass. ? `set %is% = false` got Type="bool" unasked, harmless |
| 2026-12-27 | schema | c1e24cfa6 | row 23 (8 comparisons, EN+IS) with the names line, before the if rule, 20 builds | 160 | 20 | 0 | 40 | silent: the text `%status% is order` became a type check 20 of 20 (and its Icelandic twin), 17 of 20 == without the line. First answers |
| 2026-12-27 | schema | c1e24cfa6 | row 23 with the if rule (223), 20 builds | 160 | 0 | 0 | 0 | first answers |
| 2026-12-27 | schema | c1e24cfa6 | 223's two beside it: nothing known of %row%, %form% set as a schema, 20 builds | 100 | 0 | 0 | 0 | first answers |
| 2026-12-27 | schema | c1e24cfa6 | row 14: `dict of invoice.schema.json`, 20 builds | 20 | 0 | 0 | 0 | dict with the file as kind 20 of 20 (was lost 4 to 7) |
| 2026-12-27 | schema | 6ae6db388+ | lost sum, both forms side by side in set's examples (+ math examples), 20 builds of the 40-step goal and the must-not goal | 1140 | 30 | 0 | 30 | sums 100 of 100, subtract 40 of 40, `add " world" to %note%` "%note% world" 20 of 20, list adds no set. Silent: multiply with no write-to (20 of 20 and 10 of 20), saved after a retry |
| 2026-12-27 | schema | 6ae6db388+ | the same plus a multiply example in set's examples (not committed) | 1140 | 4 | 2 | 2 | multiply 40 of 40 kept, but `add 1 to %count%` 2 broken and 2 saved `set %count% = 1` |
| 2026-12-27 | schema | c08dce157 | calculations no teaching names, after an add and its write out, 20 builds (no rule) | 180 | 24 | 0 | 24 | divide lost 4, deildu 18, round 2; alone, the same verbs keep the set 20 of 20 (round 19) |
| 2026-12-27 | schema | c08dce157+ | the rule in set's description, v1 (not committed): verbs in context, must-not, long goal, must-not goal | 1600 | ? | 3 | ? | verbs 18 to 20 of 20; `add 1 to %count%` 7 silent `set %count% = 1`, 3 broken |
| 2026-12-27 | schema | c08dce157+ | the same, v2 "set calculates nothing" (not committed, stashed) | 1620 | ? | 1 | ? | verbs deildu 17, round 18, others 20; count 1 broken 1 silent. Broken 5 are inline `%price% * 2`, there before the rule. All first answers or one retry |
| 2026-12-27 | schema | 3b7599a9d | ACalculationOnAVariableChangesIt (236) | 8 | 0 | 0 | 0 | first answer; passes |
| 2026-12-27 | schema | 4ee1e9ad6 | branch's end: EachRowIsAnOrder, AddATextToAText, the seven changed tests, the plan's index | 154 | 0 | 0 | 0 | first answers. ? three properties no step states, none changes what runs: Order="GoalFirst" on an on-error with no retry (1), Type="number" on two `set %form.age% = …` (2) |
| 2026-12-27 | schema | 8f05e1ddf | the plan's index with four more calls (239) | 46 | 1 | 1 | 0 | first build: the decider certain (0.92) that `call …/ADefaultOfEmptyThenIsEmpty` also needs variable.set; refused, the retry didn't recover. The second build right |
| 2026-12-27 | permission-gate | de4ad55d1 | the plan's plang tests (without AGiveForGoodCountsInANewRun and its app) | 64 | 1 | 0 | 1 | first answers but one. Silent: `assert file '/workspace/asked.txt' exists` built as assert.isTrue on the path as text, which always passes; same after a cache:skip rebuild (its first answer refused there, the retry gave the same actions). Left as built |
| 2026-12-27 | permission-gate | f15a458b2 | ignored/A Start, rebuilt after each teaching edit (isTrue example; file.exists description; file.exists example) | 7 | 0 | 0 | 0 | the first two edits left `assert file … exists` as assert.isTrue on the text (decider listed assert only); with the file.exists example it lists both and the step is file.exists + assert.isTrue(%!data%) |
| 2026-12-27 | permission-gate | - (scratch app, not committed) | four wordings of "the file is there" outside the teaching, with the edits | 4 | 4 | 0 | 4 | make sure … is on disk: file.save of the message (writes over the file), once followed by the right pair. verify there is a file called …, and the Icelandic one: file.exists alone, nothing asserted. assert that 'x' was created: assert.isTrue on the text. Without the edits no better (the third was isFalse on the text) |
| 2026-12-27 | permission-gate | - (scratch app, not committed) | assert exists / doesn't exist / if exists / assert true / equals, 5 times each | 25 | 1 | 0 | 1 | once the path '/notes/asked.txt' lost its leading slash (? which folder it then means); the rest right every time |
| 2026-12-27 | permission-gate | e8d259291 | stage 3: the shipped HandlePermissionDenied, request/always and yes handlers, give/good and its test | 30 | 0 | 0 | 0 | first answers; y and the no-period give carry no Always/Expires/Run, a and for good Always=true |
| 2026-12-27 | permission-gate | - (scratch app, not committed) | six wordings of give (always, two hours, until I say stop, two with no period, one Icelandic), 5 times each | 30 | 0 | 0 | 0 | no step without a period got Always. "until I say stop" built Always=true every time. Verbs=["read"] sometimes left out where read is the default |
| 2026-12-27 | permission-gate | 96734e21f | stage 5: TheAppsFoldersAreRead, the two move tests, APackKeepsAnEmptyFolder, with their apps | 28 | 1 | 0 | 1 | silent: `delete …, recursive, ignore if not found` built on.error(Ignore=true) with no Key, so every error is ignored. The first answer had Key="NotFound" and was refused ("the step doesn't"); the retry dropped it |
| 2026-12-27 | permission-gate | 53bc43be1 | the three changed tests: stores/A Start, APackKeepsAnEmptyFolder, the folders app | 29 | 1 | 0 | 1 | the same silent miss as on 96734e21f: `ignore if not found` is on.error(Ignore=true) with no Key (step unchanged, kept from before). The rest right |
| 2026-12-27 | permission-gate | b6e1047f6 | the folders app again (the folder asked inside a text) | 10 | 0 | 0 | 0 | first answer; passes |
| 2026-12-27 | permission-gate | 601d15948 | row 80: AFolderThatIsLinkedIsListedOnce, the linked app, the plan's start.goal | 15 | 0 | 0 | 0 | first answers. start.pr was five calls behind its goal and has them now. The test is red as expected (2 files, by shortcut and by real) until the listing change |
| 2026-12-28 | permission-gate | - (scratch app, not committed) | probe: one step that sets several variables (two, two literals, three, and one set plus write out), 5 builds each | 20 | 0 | 0 | 0 | first answers, no retry. One variable.set per variable, in order, each its own value; nothing added to the one-set step |
| 2026-12-28 | last-answer | fffac0c62 | the last-answer tests (13 test files, their sub apps, the index) and the changed steps of three channel tests | 107 | 6 | 1 | 5 | silent: `append %!data% to file 'written.log'` is file.save, which overwrites (no action appends to a file); `assert %asked% starts with "read "` is assert.equals; three `ignore if not found` are on.error(Ignore=true) with no Key (first answer had Key="NotFound", refused, the retry dropped it). Caught: `call CreateUser name="Ann", age=5` retried once and is right |
| 2026-12-28 | last-answer | ce695fa70 | the three reworded goals: WhatIsWrittenComesIn, asked/A Start and its handler | 4 | 0 | 0 | 0 | the changed steps, first answers. The unchanged `ignore if not found` steps keep on.error(Ignore=true) with no Key |
| 2026-12-28 | last-answer | 4a82d5e9e | os/system/builder/BuilderChannel.goal (the coder's new step 0) | 2 | 0 | 0 | 0 | both written in formal, no llm answer; the condition unchanged |
| 2026-12-28 | last-answer | - (scratch app, not committed) | probe: three ways to say append to a file, 5 builds each | 15 | 14 | 0 | 14 | silent: 14 are file.save of the new value alone, which wipes what the file held; no warning, no refusal. One `keep what is there` build of five was file.read then file.save(Value=%!data%%line%), counted right, with an Unsure warning on file.read (0.59) |
| 2026-12-28 | last-answer | d15b8324f | the three goals with changes: WhatIsWrittenComesIn, AnEventBeforeASave, ARetry (first builds through after the coder's fix) | 5 | 3 | 3 | 0 | caught and retried, then silent in the .pr: the three `ignore if not found` steps had Key="NotFound", were refused, and built on.error(Ignore=true) with no Key, so every error is ignored |
| 2026-12-28 | last-answer | 454f35fc0 (scratch app) | calc probe: `divide %price% by 2` after a kept calculation (own set), 20 builds | 20 | 0 | 0 | 0 | first answers, all divide + set of %price% |
| 2026-12-28 | last-answer | 454f35fc0 (scratch app) | calc probe after `add 5 and 3` / `write out %!data%`: `divide %price% by 2` 20 builds, `deildu %price% með 2` 12 builds | 32 | 22 | 22 | 0 | broken, each `variable.set isn't one of step 4's actions` (divide 10 of 20, deildu 12 of 12) |
| 2026-12-28 | last-answer | 328304335 (scratch app) | the same hard place: divide, deildu, double, 20 builds each | 60 | 30 | 30 | 0 | broken on variable.set not listed: divide 10, deildu 20, double 0. double was right on the first answer 20 of 20 |
| 2026-12-28 | last-answer | 328304335 (scratch app) | the hard place: `add %price% and %tax%` then `write out %!data%` (20), then `write out "done"` (2, stopped) | 22 | 0 | 0 | 0 | with write out %!data%: nothing refused, no set added, 20 of 20. with write out done: both refused, broken as they should be; the second answer set neither %price% nor %tax% |
| 2026-12-28 | last-answer | 7f2b68f8f (scratch app) | the hard place: divide (15 builds), `add %price% and %tax%` then `write out "done"` (4 builds); stopped for decision 19 | 19 | 0 | 0 | 0 | divide built 15 of 15, 13 on the second answer. add was refused 4 of 4, no second answer set %price% or %tax% |
| 2026-12-28 | last-answer | 7f2b68f8f (scratch app) | the decider asked by hand whether a step changes the variable, the words now in confirm.template, 18 steps 20 times each | 360 | 9 | 0 | 0 | no builds, decider scores. changes: 0.56-0.99 (lowest `deildu %price% með 2`). only reads: 0.02-0.36, but `multiply %price% by %quantity%` 0.54-0.66 (?, the words allow both) |
| 2026-12-28 | last-answer | d42861b10 | correction to the row above with 360 asks: its `wrong` is not 9 | - | ? | - | - | ?, no bar is set yet, so no score is right or wrong. At 0.5 the only step on the doubtful side is `multiply %price% by %quantity%` |
| 2026-12-28 | last-answer | 425b57f0a (scratch app) | path of 19, hard place: `divide %price% by 2`, `deildu %price% með 2`, `multiply %price% by 2`, 20 builds each | 60 | 1 | 1 | 0 | 59 built divide/multiply + set of %price% (divide on the second answer 18 of 20, deildu 20 of 20, multiply 0). one divide not built: the writer answered math.divide alone twice |
| 2026-12-28 | last-answer | 425b57f0a (scratch app) | path of 19: `add %price% and %tax%` then `write out "done"`, 20 builds | 20 | 0 | 0 | 0 | all 20 refused, which is right. no set of %price% or %tax%. one second answer set a new %result%: refused, its message says the step only reads %result%, which the step does not name |
| 2026-12-28 | last-answer | 425b57f0a (scratch app) | path of 19: ListOps and Math copied to the scratch app, 20 builds each | 1200 | 0 | 1 | 0 | all 40 builds through. caught: once `get unique items … write to %uniq%` left out the set, the retry was right. no set overwrites a variable a step only reads |
| 2026-12-28 | last-answer | 425b57f0a (scratch app) | the plan's four on.event steps with the new event.notes.md, 10 builds each | 40 | 0 | 0 | 0 | first answers, same code as the committed test .pr |
| 2026-12-28 | last-answer | 6cf4d6bed | test/plan/last-answer/module/file/save/TheSaveWritesWhatTheEventSaw.test.goal | 6 | 0 | 1 | 0 | caught: `ignore if not found` came with Key="NotFound" first, refused; the retry was right |
| 2026-12-28 | last-answer | 6cf4d6bed | test/plan/last-answer/module/file/save/AnEventSettingTheVariableDoesNotReachTheSave.test.goal | 8 | 0 | 1 | 0 | caught: the same Key="NotFound" on `ignore if not found`; the retry was right |
| 2026-12-28 | last-answer | 6cf4d6bed | test/plan/last-answer/start.goal | 15 | 0 | 0 | 0 | two steps added, first answer |
| 2026-12-28 | last-answer | 4f56a97af (scratch app) | `before splitting a list, call Check`, goal with that step alone, 5 builds | 5 | 5 | 0 | 5 | silent: all five built a plain goal.call(Check), "before" lost, no warning. the decider listed only goal.call (0.96-0.98), never on.event. first answers |
| 2026-12-28 | last-answer | 4f56a97af (scratch app) | the same step followed by a `split … on ","` step, 5 builds | 15 | 5 | 0 | 5 | silent: the same plain goal.call in all five. the other two steps right |
| 2026-12-28 | last-answer | 4f56a97af (scratch app) | control: `before saving a file, call Check` alone, 5 builds | 5 | 0 | 0 | 0 | all on.event on %!app.module.file.save.on.start%, first answers |
| 2026-12-28 | last-answer | 4f56a97af (scratch app) | formal `on.event(Event=%!app.module.list.split.on.start%, …)`, 1 build | 1 | 0 | 0 | 0 | what the step says, so not wrong for the builder; the build lets through a path that reaches nothing: no refusal, no warning |
| 2026-12-28 | last-answer | cf013dccc | test/plan/last-answer/module/file/save/AGuidIsNewForTheEventAndForTheSave.test.goal | 8 | 0 | 1 | 0 | caught: Key="NotFound" on `ignore if not found`, the retry was right. the test fails on `assert %seen% contains "-"`: %seen% is a guid, built as worded |
| 2026-12-28 | last-answer | cf013dccc | test/plan/last-answer/module/file/save/AnEventSettingTheVariableReachesTheSave.test.goal | 8 | 0 | 1 | 0 | caught: the same Key="NotFound", the retry was right. passes |
| 2026-12-28 | last-answer | cf013dccc | test/plan/last-answer/start.goal | 15 | 0 | 0 | 0 | two call steps changed, first answer |
| 2026-12-28 | last-answer | 9a6c679e3 | test/plan/last-answer/module/file/save/AGuidIsNewForTheEventAndForTheSave.test.goal | 1 | 0 | 0 | 0 | rebuild of the reworded Check step: `set %seen% = "%!data.value%"` built with Value text, first answer. the test still fails on `assert %seen% contains "-"`: at run %seen% is still the guid |
| 2026-12-28 | last-answer | a79bd214f | test/plan/last-answer/module/file/save/AGuidIsNewForTheEventAndForTheSave.test.goal | 1 | 0 | 0 | 0 | rebuild of `set %seen% = %!data.value% as text`: variable.set with Type text, first answer. the test fails at run: "Cannot bind a guid to text — it has no textual form" |
| 2026-12-28 | last-answer | 91be1e346 | test/plan/last-answer/module/file/save/AGuidIsNewForTheEventAndForTheSave.test.goal | 2 | 0 | 0 | 0 | rebuild of the two "saw …" steps, first answers. the test passes |
| 2026-12-28 | last-answer | d474c0a66 | test/plan/last-answer (8 goals, rebuild with cache=skip for the Key mark) | 46 | 0 | 0 | 0 | the seven `ignore if not found` steps that kept on.error now hold Key="NotFound"; row 71's new goal too. first answers |
| 2026-12-28 | last-answer | d474c0a66 | test/plan/last-answer/module/on/error/ARetrySavesWhatTheFirstTryWould.test.goal | 11 | 1 | 0 | 1 | silent: `delete folder 'retry', recursive, ignore if not found` built file.delete alone. the decider listed only file.delete (1.00), not on.error. first answer. .pr restored to the committed one |
| 2026-12-28 | last-answer | d474c0a66 | test/plan/permission-gate/module/archive/pack/APackKeepsAnEmptyFolder.test.goal | 8 | 1 | 0 | 1 | silent: the same on `delete 'workspace', recursive, ignore if not found`: on.error not listed, the first answer wrote it and was refused, the retry left it out. .pr restored |
| 2026-12-28 | last-answer | d474c0a66 | test/plan/last-answer/start.goal | 16 | 0 | 0 | 0 | row 71's call added, first answer |
| 2026-12-28 | last-answer | 2cddb63ce (scratch app) | Key "before": 5 kinds of step in English and Icelandic (EN.goal, IS.goal), 20 builds each | 240 | ? | ? | ? | ?, counted by key and clause, not as wrong steps. writer wrote the key in every first answer that had on.error; the decider refused it and the retry dropped Key (recursive IS 20/20, permission EN 19/19, IS 20/20). timeout: no on.error in EN 8, IS 18, silent. no Key on the two no-key steps, 0 of 80 |
| 2026-12-28 | last-answer | 2cddb63ce (scratch app) | listing "before": 3 `ignore if not found` steps and 3 that must not get on.error, EN and IS, 20 builds each | 240 | 39 | 0 | 39 | silent: `ignore if not found` built a bare file.delete (on.error listed 2/19 to 20/20, scores 0.50-0.64). none of the 120 must-not steps got on.error |
| 2026-12-28 | last-answer | 2cddb63ce (scratch app) | 59 on error steps naming no key, EN and IS, 3 builds each, first answers | 354 | 6 | 0 | 6 | 0 of 354 wrote a Key. silent: 6 Icelandic answers had no on.error (`ef villa kemur upp kastaðu …` 3, `… vistaðu …` 2, `… spurðu …` 1) |
| 2026-12-28 | last-answer | b89a5efc4 (scratch app) | correction to the listing "before" row: wrong and silent are 38, not 39 | - | 38 | 0 | 38 | bare file.delete: EN 8 + 9, IS 18 + 2 + 1 |
| 2026-12-28 | last-answer | 0079408e8 + on.error teaching (scratch app) | the listing steps again: new on.error description and module line, the decider state names module `on` (not `error`) for error handling; 20 builds each, EN and IS | 240 | 0 | 0 | 0 | 120 of 120 `ignore if not found` steps got on.error with Key="NotFound" (38 bare before), 0 of 120 where it must not. first answers |
| 2026-12-28 | last-answer | 0079408e8 + on.error teaching (scratch app) | 3 `on error <do something>` steps, EN and IS, 20 builds each | 120 | 51 | 6 | 45 | on.error listed 120/120 (IS throw step: 4 builds refused, not built). silent: the recovery's own action is wrong, it is not listed: `ask user` built as variable.set, output.write or a goal call (39); IS `kastaðu villunni` built a goal call or a Message filter (7). the same failures in the wide run before today's change |
| 2026-12-28 | last-answer | d284640a2 | test/plan/last-answer/module/on/error/ARetrySavesWhatTheFirstTryWould.test.goal | 11 | 0 | 0 | 0 | rebuild: the recursive delete has on.error with Key="NotFound" again. first answer |
| 2026-12-28 | last-answer | d284640a2 | test/plan/permission-gate/module/archive/pack/APackKeepsAnEmptyFolder.test.goal | 8 | 0 | 0 | 0 | the same, first answer |
| 2026-12-28 | two-answers | 64ff20d2c (scratch app) | file.append's teaching: 8 append/save steps in English and Icelandic (AEN, AIS), 20 builds each | 320 | 0 | 0 | 0 | plain append (also of %line%, to orders.jsonl) got neither Prefix nor Postfix; append line got Postfix="\n"; the dash got Prefix=" - "; save stayed file.save. first round |
| 2026-12-28 | two-answers | 64ff20d2c | test/plan/two-answers/module/file/append (7 goals) | 35 | 0 | 0 | 0 | all seven built as worded and pass |
| 2026-12-28 | two-answers | 64ff20d2c | test/plan/two-answers/start.goal | 7 | 0 | 0 | 0 | first answers |
| 2026-12-28 | json-append | 3b89ff3f4 | test/plan/json-append/module/file/append (7 goals), built before the coder's work | 54 | 0 | 0 | 0 | all built as worded, first answers. the run: 7 of 7 red, as expected |
| 2026-12-28 | json-append | 3b89ff3f4 | test/plan/json-append/start.goal | 7 | 0 | 0 | 0 | first answers |
| 2026-12-28 | json-append | 01d01ea7c (scratch app) | append's .json teaching: 5 add/append steps in English and Icelandic (JEN, JIS), 20 builds each | 200 | 0 | 0 | 0 | first round. .jsonl "append line": no Postfix 40/40; .json "append line": no Postfix 36/40, Postfix="\n" 4/40 (not wrong, decision 6); "add to the list in x.json" file.append 40/40; "add to %list%" list.add 40/40 |
| 2026-12-28 | json-append | 584002724 (scratch app) | .txt and .jsonl after the .json teaching: AEN and AIS again, 20 builds each | 320 | 0 | 0 | 0 | as before: append line Postfix="\n", plain append neither, dash Prefix, save stayed file.save |
| 2026-12-28 | loop-once | 4851158c5 | test/plan/loop-once (5 goals and start), built before the code | ? | 0 | 2 | 0 | caught: 'if ... then' with an indented body was first answered with { }; 'on error foreach ..., call X' first answered with ; inside Recovery, which does not parse. ? Order="GoalFirst" on 'on error call X' in 3 of the goals though no step retries; without a retry it changes nothing. steps not counted |
| 2026-12-28 | as-decimal | 3c74cd416 | test/plan/as-decimal (7 goals and start), built before the code | 37 | 0 | 0 | 0 | all as worded, first answers; 3.10 and 12345678901234567.89 are in the .pr as written |
| 2026-12-28 | as-decimal | f8e7debc6 | multiply test, DecimalsAddExactly, DoublePlusDecimal_IsDecimal and start, before the code | ? | 1 | 0 | 1 | ? steps not counted; "set %vat% = %price% * 0.24" first built with Precision="Decimal", which no word of the step says; a rebuild without cache left it out, and that is what is committed |
| 2026-12-28 | kept-values | 6c6bed540 | test/plan/kept-values, rows 1, 3, 8 (24 goals) |  | 1 | 0 | 1 | "read file 'binary.plang'" built file.read with Type="binary", taken from the file's name; same with cache skipped. the test passes all the same |
| 2026-12-28 | kept-values | 6c6bed540 | test/plan/kept-values/start.goal | 24 | 0 | 0 | 0 | first answers |
| 2026-12-28 | kept-values | 70e06d70a | correction: the steps column of the 24-goals row above was left empty | 152 | 1 | 0 | 1 | it is 152 steps; wrong and silent as written there |
| 2026-12-28 | kept-values | afecfc008 | the 8 changed kept-values goals and start, rebuilt | ? | 2 | 0 | 2 | ? culture and path: the step compares "%back%" (quoted, to compare its text) and the writer built Actual=%back%, the value itself; steps not counted |
| 2026-12-28 | kept-values | 6e2e0490e | signature, culture and path tests rebuilt | ? | 0 | 0 | 0 | ? steps not counted; built as worded, first answers |
| 2026-12-28 | kept-values | c0dc27607 | culture and path tests with an if before the type is asked | ? | 0 | 0 | 0 | ? steps not counted; as worded, first answers |
| 2026-12-28 | allow-list | 2fe3e5220 (scratch app) | goal.call Allow: 10 call steps in English and Icelandic (LEN, LIS), 20 builds each, after the teaching | 400 | 0 | 0 | 0 | allow / only / one of / a folder: the list as written; call %name%: no Allow 40/40; allow %names%: Allow=%names% 40/40; only if: a condition. before the teaching, 2 builds each, also all right |
| 2026-12-28 | allow-list | 2fe3e5220 | test/plan/allow-list (8 goals), module/goal/dynamic (2), ASentGoal_IsNotRun | ? | 0 | 0 | 0 | ? steps not counted; built as worded, first answers |
| 2026-12-28 | as-decimal | 7238db7d1 | DoublePlusDecimal_IsDecimal, ADecimalTimesADoubleIsADecimal (cache skipped), ANumberDeclaredDecimalIsADecimal, start | ? | 0 | 0 | 0 | ? steps not counted; first answers; the two math .pr changed only the recorded default, Error to Decimal |
| 2026-12-28 | add-to-list | a69153378 | 10 probe goals x20 (list: set in the goal / nothing shown; file: named / shown as path; EN, IS) | 960 | ? | 0 | 0 | every step built the right action, first answers or the builder's own retry (not told apart); ? 1 of 20 'append line %order% to orders.json' got Postfix="\n"; 2 of 40 'add … to %log%' carried a redundant variable.set |
| 2026-12-28 | loop-once | d9769b84e | correction of the earlier loop-once row | ? | 5 | 0 | 5 | the 'add … to %log%' step in all 5 goals built as file.append, not list.add; found by the test designer, not by me (I checked only the foreach and if steps) |
| 2026-12-28 | loop-once | fadc76824 | test/plan/loop-once (5 goals and start), rebuilt with the cache skipped on runtime2 9e9dcd63a | 44 | 0 | 2 | 0 | every step right, every 'add … to %log%' list.add. caught: 'if … then' with its body answered with { } first; 'add "noted" to %log%' first answered as list.add alone, refused because the decider was certain of variable.set (0.92), so it carries a redundant variable.set %log%=%!data% (same result). ? Order=GoalFirst on 'on error call X' though no step retries |
| 2026-12-28 | read-signature | 707fbf840 | test/plan/read-signature (3 goals and start), built before the code | 25 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-28 | read-signature | c5c3cc1ec | AChangedFile_NamesNobody rebuilt: its check is now 'is empty' | 7 | ? | 0 | ? | ? 'assert %config!signature% is empty' built assert.equals(Expected=""), as the assert teaching says; the signature is null, and null does not equal "", so the test fails. first answer |
| 2026-12-28 | read-signature | b221ad15d | AChangedFile_NamesNobody back to 'is null', .goal and .pr taken from d11e64591 (not rebuilt); 3 of 3 pass | 0 | 0 | 0 | 0 | nothing built |
| 2026-12-28 | own-names | 94fccfb98 | test/plan/own-names (4 goals and start), built before the code | 31 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-28 | own-names | ca4e93198 | APlangNameIsNotWritten rebuilt: the path goes into a text before contains; 4 of 4 pass | 12 | 0 | 0 | 0 | as worded, first answer |
| 2026-12-29 | equal-and-empty | 7b16160a3 | 5 one-step probe goals with a \% or \\% (S2–S5 x10, S1 x1), a measurement before the code | 41 | 2 | 2 | 0 | first answers: 38 of 40 wrote the backslashes as the step has them; 2 of 40 doubled them (the single-quoted step), refused by the check, the retry copied them. Only S4 (C:\\%name%) builds today: the other 31 builds fail in C# on JsonException, since \% is no json escape (S1 before the writer is asked) |
| 2026-12-29 | equal-and-empty | 7b16160a3 | probe Replay (sends S1's writer prompt as it would be sent; its 10 answers are not builds) | 5 | 0 | 0 | 0 | as worded, first answer |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/module/variable/set/APercentIsWritten | 4 | 0 | 0 | 0 | as worded, first answers; a \% text with no variable is kept as the plain %, as the plan says |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/module/variable/set/APercentBesideAVariable | 5 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/module/output/write/HundredPercentSure | 9 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/module/variable/set/ABackslashBeforeAVariable | 4 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/module/variable/set/AValuesOwnPercent | 3 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/module/file/read/AFilledInFileIsWrittenOut | 12 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f30917860 | test/plan/equal-and-empty/start | 7 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f30917860 | the same 5 one-step probe goals with a \% or \\% x10, the count again on the coder's code | 50 | 0 | 0 | 0 | 50 of 50 first answers wrote the backslashes as the step has them (none doubled, so the check was not put to work); all 50 save with no retry. .pr: a \% text with no variable is kept as the plain %, one with a variable as written, marked plang |
| 2026-12-29 | equal-and-empty | d8824a28e | 5 one-step probe goals (is null, is not null, is empty, has nothing in it, er tómt) x10, today's teaching | 50 | 0 | 0 | 0 | first answers, as today's table says: is null → == null and is not null → != null (10 of 10 each); the other three → isempty (30 of 30). The plan wants isempty / isnotempty for the null two |
| 2026-12-29 | equal-and-empty | d8824a28e+ | the same 5 x10 with is null / is not null moved to the is empty row in condition's if.notes.md and compare.notes.md (not committed) | 50 | 0 | 0 | 0 | first answers: isempty 40 of 40, isnotempty 10 of 10 for is not null |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/condition/if/ZeroAndFalseAreNotEmpty | 14 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/condition/if/NothingInItIsEmpty | 16 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/app/type/directory/AnEmptyFolder | 15 | 1 | 0 | 1 | silent: 'read 'bare'' built as file.list, not file.read ('read 'full'' beside it is file.read); first answer; the test passes on the empty list and never asks the empty folder |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/app/type/file/AnEmptyJson | 12 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/condition/if/IsNullAsIsEmpty | 16 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/condition/if/ANameNeverSet | 12 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/app/type/path/APathEqualsItsPlace | 10 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/app/type/list/AListOfPathsHoldsOne | 10 | 0 | 0 | 0 | as worded and as taught, first answers (Type="list<path>"); the test is red at run: Unknown type 'list<path>' |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/app/type/image/TwoImagesWithTheSameBytes | 9 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/app/type/path/APathAndAGuidContainTheirLetters | 11 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/on/error/AKeyInAnotherCase | 7 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/file/read/AFilledInFileIsWrittenOut, its .goal changed | 14 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/module/output/write/HundredPercentSure, its .goal changed | 10 | 1 | 1 | 0 | first answer put on.error (ignore NotFound) on the last delete, which says no such thing; refused, the retry right |
| 2026-12-29 | equal-and-empty | ad1cad49c | test/plan/equal-and-empty/start | 19 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | ad1cad49c | probe copy of AnEmptyFolder x10, steps 'read 'bare'' and 'read 'full'' judged | 20 | 6 | 0 | 6 | 'read 'bare'' file.list 6 of 10, file.read 4; the decider splits the same way. 'read 'full'' file.read 10 of 10 |
| 2026-12-29 | equal-and-empty | 544d4bd7a | test/plan/equal-and-empty/module/http/ARequestToAServerHere | 5 | 0 | 0 | 0 | as worded, first answers; passes 11 of 11 runs. The decider was split on 'wait for %server%' (task.wait 0.64, terminal.wait 0.64), the writer took terminal.wait |
| 2026-12-29 | equal-and-empty | 544d4bd7a | probes 'set %files% as list of path = […]' and 'set %files% = […] as list of path' x10 each, today's teaching | 20 | 19 | 0 | 19 | first answers: Type="list<path>", the form set's example taught, which plang doesn't read as a type (fails at run); 1 of 20 wrote {name: "list", kind: "path"} |
| 2026-12-29 | equal-and-empty | dd09e4c60+ | the same two probes x10 with the list form taught as {name, kind} (set.examples.md, set.notes.md) | 20 | 0 | 0 | 0 | first answers {name: "list", kind: "path"} 20 of 20. In the second wording the starting line held Type="path" (the element) in 7 of 10; the writer put it right each time |
| 2026-12-29 | equal-and-empty | 7c3fead90 | test/plan/equal-and-empty/app/type/list/AListOfPathsHoldsOne, rebuilt with the cache skipped; correction of its earlier row | 10 | 0 | 0 | 0 | as worded, first answers; passes. The earlier build's Type="list<path>" was wrong and silent: 10 steps, 1 wrong |
| 2026-12-29 | equal-and-empty | 7c3fead90 | test/plan/equal-and-empty/start, with the calls to Part2B and Part3 | 45 | 0 | 0 | 0 | as worded |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | correction of the row above: that start.pr holds 46 steps, not 45 | 0 | 0 | 0 | 0 | nothing built |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/code/ARemovedProviderIsGone | 5 | 1 | 0 | 1 | 'list signing providers' built code.list() with no Type="signing", first answer; the run fails: 'type' has no value (C#: list-all errors) |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/code/LoadedCodeBringsItsProvider | 3 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/code/ProvidersAreListedByName | 2 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/code/TheDefaultProviderIsTheOneSet | 5 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/http/ADownloadIsSavedToTheFileNamed | 7 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/http/AnUploadSendsTheFile | 4 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/module/AShippedModuleStaysInASubApp | 5 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/screen/AClosedScreenSaysSo | 3 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/screen/ADrawnFrameIsCounted | 9 | 0 | 0 | 0 | as worded, first answers; fails 3 of 3: a screen opened without frames to output is a view and takes no draw |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/screen/AnOpenedScreenHasTheSizeAsked | 4 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/screen/InputIsSentToPlangOsScreen | 5 | 1 | 0 | 1 | 'assert %screen% is display': first answer compared %screen!type.kind% and was refused, the retry built equals "display" against the screen itself (assert has no 'is' yet); fails 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/terminal/AStoppedProgramIsOver | 7 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/terminal/StartingAProgramAnswersWhatItSaid | 2 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/terminal/WaitingForAProgramGivesItsExitCode | 3 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/terminal/WhatIsSentReachesTheProgram | 5 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/terminal/AnOpenProgramsLinesCallAGoal | 4 | 1 | 1 | 0 | 'wait for %program%': first answer task.wait (decider certain, 0.91) refused; the right retry terminal.wait refused for leaving out task.wait. Not built, its broken .pr not kept |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | probe of the same goal x10, the wait step judged | 10 | 9 | 9 | 0 | first answer task.wait 9 of 10, all refused; retry right 7 (decider under 0.90), 2 wrote terminal.wait(Container=) and failed |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/timer/ATimerSaysHowLongItRan | 4 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/timer/EndingATimerNeverStarted | 3 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | equal-and-empty | fcf3cfcc8 | part 3 module/timer/SleepWaitsAtLeastThatLong | 4 | 0 | 0 | 0 | as worded, first answers; passes 3 of 3 |
| 2026-12-29 | option-read | dae15e16e | test/plan/option-read (7 tests and start), built before the C# | 57 | 0 | 1 | 0 | first answers but one: 'set %tries% = %tries% + 1' first left the 1 out, refused and rebuilt. not counted as wrong: ATimeoutThatCantBeReadIsTakenByOnError step 1 was mapped to nothing wrong but the build refuses %wait% = "soon" set in the same goal (PropertyType); its .pr is not committed |
| 2026-12-29 | option-read | f07d868da | ATimeoutThatCantBeReadIsTakenByOnError, reworded (Fill sets %wait%) | 4 | 0 | 0 | 0 | first answers |
| 2026-12-29 | option-read | 66cec5b05 | list/split/AnEmptySeparatorIsTheComma and test/plan/option-read/start.goal | 14 | 0 | 0 | 0 | first answers |
| 2026-12-29 | option-read | 4f126be51 | on/error/AnEmptyStatusTakesNoError and test/plan/option-read/start.goal | 16 | 0 | 0 | 0 | first answers |
| 2026-12-29 | option-read | e1e70d476 | the two AParallelThatCantBeReadStops, AnIgnoreThatCantBeReadKeepsTheError and test/plan/option-read/start.goal | 36 | 0 | 0 | 0 | first answers as worded. not counted as wrong: 'on error ignore=%t%' first answered right (on.error(Ignore=%t%)) and on.error.Validate refused it as doing nothing; the retry wrote Ignore=true, refused for the missing %t%. its .pr is not committed |
| 2026-12-29 | option-read | 80bdb8cfb | AnIgnoreThatCantBeReadKeepsTheError, rebuilt after on.error's check was fixed (decision 52) | 8 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B test/plan/equal-and-empty/module/assert/APathsOwnTruth | 8 | 1 | 0 | 1 | [Gone 0] 'assert %gone% exists' built variable.exists + compare, so it holds for a path with no file (the set 'as path' one step up built the same way); the test fails |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B test/plan/equal-and-empty/module/assert/AnAssertThatDoesNotHoldStops | 9 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B test/plan/equal-and-empty/module/assert/AtLeastAndAtMost | 9 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B test/plan/equal-and-empty/module/assert/IsEmptyAnswersAsAnIfDoes | 12 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B test/plan/equal-and-empty/module/assert/StartsEndsIsInAndIsANumber | 19 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B test/plan/equal-and-empty/module/screen/InputIsSentToPlangOsScreen | 5 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/assert/Assert | 10 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/assert/AssertComplete | 8 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/test/run/_fail/failing.fixture | 2 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/math/Math2 | 4 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/file/read/Cut6 | 7 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/app/callstack/HandledFlagSetWhenRecoverySucceeds | 3 | 1 | 1 | 0 | 'assert %!error% is null' first answer == with no Right, refused; retry isempty |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/variable/scoping/VariableScoping | 13 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/app/start/RunAppStartsASubApp | 3 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/on/error/RetryFirstReturnsRecoveryValue | 3 | 1 | 1 | 0 | 'assert %!error% is null' first answer == with no Right, refused; retry isempty |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/app/type/null/ExplicitNullIsAPresentNullValue | 3 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/app/type/kind/strict/SetAsTextWithMdExtension | 3 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/app/setting/UnknownSettingIsAnError | 3 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/app/data/DataTypeReadsEntity | 3 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e | 2B rebuild test/module/variable/contextvars/system/SystemVariables | 7 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 9ae10f10e+ | probe codep (list providers) x10, before code.list's note: the list step judged | 10 | 0 | 0 | 0 | Type=signing 10 of 10 |
| 2026-12-29 | equal-and-empty | 9ae10f10e+ | probe codep x10, after the note: the list step judged | 10 | 1 | 0 | 1 | 1 of 10 code.list() with no Type |
| 2026-12-29 | equal-and-empty | 9ae10f10e+ | probe waitp x10, after terminal's clause: the wait step judged | 10 | 8 | 8 | 0 | first answer task.wait 8 of 10, all refused, all right on the retry |
| 2026-12-29 | equal-and-empty | c25373dce | rebuild test/plan/equal-and-empty/module/code/ARemovedProviderIsGone | 5 | 0 | 0 | 0 | as worded, first answers; Type=signing now |
| 2026-12-29 | equal-and-empty | c25373dce | test/plan/equal-and-empty/module/terminal/AnOpenProgramsLinesCallAGoal | 4 | 1 | 1 | 0 | 'wait for %program%' first answer task.wait, refused; retry terminal.wait |
| 2026-12-29 | equal-and-empty | c25373dce | test/plan/equal-and-empty/app/type/table/ACsvWithOnlyItsHeader | 8 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | f41fa5ffa | rebuild test/plan/equal-and-empty/module/assert/APathsOwnTruth (reworded by the test designer) | 8 | 0 | 0 | 0 | as worded, first answers |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/archive/CompressRoundTrip.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/assert/containsoperands/ContainsOperands.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/build/BuilderSanity.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/build/goals/BuilderParseGoal.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/callback/errorcallbackoutsidehandler/Start.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/callback/errorcallbacksurface/Start.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/callback/inprocessresume/Start.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/callback/runcallbackverb/Start.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/event/addbeforewrite/Start.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/event/addonask/Start.test.goal | 2 | 1 | 0 | 1 | left out, old .pr kept: [0] "on ask on "input" channel call CaptchaGoal": When was after, now before; the step says neither |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/goalchannelrecursion/Start.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/remove/custom/Start.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/remove/rolechannelrefused/Start.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/set/CallbackWriteReachesTheCaller.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/set/contextactor/Start.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/set/explicitactor/Start.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/set/replaceoutputwithgoal/Start.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/set/withconfig/Start.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/writetocustomchannel/Start.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/channel/writetounknownchannel/Start.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Cut1.test.goal | 13 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Cut5.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Failure_DictEqNumber.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Failure_DictOrderDict.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Failure_DictOrderNumber.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Plane_MembershipNeverErrors.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 106af474c | assert rebuild test/module/condition/compare/Plane_NullComparisonsWork.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/compound/and/ConditionCompoundAnd.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/compound/or/ConditionCompoundOr.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/file/fileexistssubsteps/ConditionFileExistsSubSteps.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/file/filenotexists/ConditionFileNotExists.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/ACheckOfWhatAValueIs_SetsWhatTheStepSays.test.goal | 16 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/IfReturnReturns.test.goal | 6 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/MissingIsEmpty.test.goal | 21 | 1 | 0 | 1 | left out, old .pr kept: written in formal (assert.equals(…) is the step), so it keeps its build |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/basic/Condition.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/elsebranch/ConditionElseBranch.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/nested/ConditionNested.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/substepsfalse/ConditionSubStepsFalse.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/if/substepstrue/ConditionSubStepsTrue.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/contains/ConditionContains.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/endswith/ConditionEndsWith.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/equals/ConditionEquals.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/falsy/ConditionFalsy.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/greaterthan/ConditionGreaterThan.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/gte/ConditionGTE.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/lessthan/ConditionLessThan.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/lte/ConditionLTE.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/not/ConditionNot.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 9ddec077b | assert rebuild test/module/condition/operator/notequals/ConditionNotEquals.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/condition/operator/startswith/ConditionStartsWith.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/condition/operator/truthy/ConditionTruthy.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/crypto/hashdefault/HashDefault.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/crypto/hashobject/HashObject.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/crypto/hashsha256/HashSHA256.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/crypto/providerswap/ProviderSwap.test.goal | 4 | 1 | 0 | 1 | left out, old .pr kept: [0] "set the crypto provider as default": Name was "default", came "crypto" (no such provider; the test fails) |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/crypto/verifywronghash/VerifyWrongHash.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/debug/tag/TagBareLabelWritesTrue.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/debug/tag/TagWritesPairsOntoCurrentCall.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/error/ThrowAttachesData.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/file/File.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/file/exists/IfExists.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/file/list/Cut3.test.goal | 10 | 1 | 0 | 1 | left out, old .pr kept: [3] "assert %dir% is directory": was isTrue, came the type check is "directory" (a listing is a list; the test fails). The words are unclear |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/file/read/IgnoreNonce.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/goal/call/ParameterEndsWithTheCall.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/goal/call/SubGoalCallResolves.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/goal/dynamic/GoalCallDynamic.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3a1290407 | assert rebuild test/module/goal/missing/GoalCallMissing.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/goal/return/GoalCallReturn.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/identity/autocreate/IdentityAutoCreate.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/ListOps.test.goal | 34 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/ListOps2.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/add/AddInACalledGoalIsAList.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/query/Cut4.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/query/Failure_SortMixedIncomparable.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/query/build/HighestFirst.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/query/build/ManyPart.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/query/build/OnePart.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 4284c1707 | assert rebuild test/module/list/query/build/WriteBack.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/llm/LlmCache.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/llm/LlmContinue.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/llm/LlmFormat.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/llm/LlmProperties.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/llm/LlmQuery.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/llm/LlmSchema.test.goal | 3 | 1 | 0 | 1 | left out, old .pr kept: [0] "[llm] … scheme: {sentiment:string, score:number}": Schema came {name: dict, schema: …} (was {type: json, …}), so the test asks the LLM a question with no recorded answer |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/loop/Loop.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/loop/foreach/BodyWritesReachTheCaller.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/loop/foreach/LoopItemEndsWithTheLoop.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/loop/foreach/dictionary/ForeachDictionary.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/loop/foreach/empty/ForeachEmpty.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/ACalculationOnAVariableChangesIt.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/AddRoundTripDecimal.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/BigIntegerSumOverflowsUInt_LandsCorrect.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/Cut1_LiteralKindArithmeticOutput.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/DivideSevenByTwoIsThreeHalves.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/DoublePlusDecimal_IsDecimal.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/IntDivSevenByTwoIsThree.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/Math.test.goal | 26 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/OverflowPromoteWidens.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/math/OverflowThrowSettingHonored.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/on/ClausesCompose.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d9a771f90 | assert rebuild test/module/on/DataIsLeftAloneAfterAClause.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/UnbindTakesTheEvent/UnbindTakesTheEvent.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/cache/EachGoalHasItsAnswer.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/cache/EachListHasItsAnswer.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/cache/EachValueHasItsAnswer.test.goal | 11 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/cache/RecoveryIsNeverCached.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/cache/basic/Cache.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/GoalFirstReturnsRecoveryValue.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/MultiActionRecoveryLastActionPropagates.test.goal | 5 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/OnErrorRetry.test.goal | 5 | 2 | 1 | 1 | left out, old .pr kept: [1] "on error retry 3 times / on error ignore": two on.error where there was one (RetryCount, Ignore); the test fails |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/PerActionErrorScope.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/RetryOnceMeansOneRetry.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/chain/ErrorChain.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/goalfirst/ErrorGoalFirst.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/inhandler/ErrorInHandler.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/mixed/ErrorMixed.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/multilingual/OnErrorMultilingual.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/nested/ErrorNested.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/prop/ErrorProps.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/error/retry/Retry.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/event/afteraction/EventAfterAction.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/event/afterstep/EventAfterStep.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 68a715fe7 | assert rebuild test/module/on/event/basic/Events.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/on/timeout/RetryGetsAFreshDeadline.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/on/timeout/TimeoutProducesCancellation.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/output/Output.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/permission/CheckPermission.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/permission/request/always/A/Start.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/permission/request/no/A/Start.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/permission/request/yes/A/Start.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/setting/settingscrud/Start.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/ASignatureHoldsTheValueItSigned.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/RoundTripAfterRawSignatureDeletion.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/SignAndVerifyRoundTrip.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/SignedDataSurvivesInList.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/contractmismatch/SigningContractMismatch.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/expired/SigningExpired.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/tamper/ContentChangedAfterSigningFailsVerify.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/tamper/PropertyAddedAfterSigningFailsVerify.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 2fc3f5bf2 | assert rebuild test/module/signing/verifyunsigned/SigningVerifyUnsigned.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/assert/TestAssertFailureSnapshotsVariables.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/assert/_fixtures/failsvar.fixture.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/discover/TestDiscoverFindsTestGoals.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/discover/TestDiscoverReportsStaleWhenPrMissing.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/edgecase/TestDiscoverHandlesIcelandicGoalNames.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/integration/TestSystemTestGoalDoesNotUseForeach.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/integration/TestSystemTestGoalReportsTimeoutViaTestStart.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/integration/TestSystemTestGoalRespectsTagFilter.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/TestReportMasksSensitiveVariables.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/TestReportMasksSensitiveVariablesJunit.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/TestReportRendersFailureWithVariables.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/TestReportWritesJunitXml.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/TestReportWritesTheRunAsJson.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/_fixtures_fail/failsvar.fixture.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/_fixtures_sensitive/identityfail.fixture.goal | 1 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/report/_fixtures_sensitive/sensitivefail.fixture.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/run/TestRunEnforcesTimeout.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/run/TestRunIsolatesMemoryStackBetweenTests.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/run/TestRunReportsAssertionFailure.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/run/_isolation/AIsolationPollute.fixture.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/run/_isolation/BIsolationProbe.fixture.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b77d480b2 | assert rebuild test/module/test/tag/TestTagAccumulatesUserTagsOnRun.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/ui/render/RenderTakesNamedArguments.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/ui/renderfile/RenderFile.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/ui/renderinclude/RenderInclude.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/ui/renderinline/RenderInline.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/variable/basic/Variables.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/variable/contextvars/advanced/ContextVars2.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/variable/indexing/VariableIndexing.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/variable/op/VariableOps.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | da15da5ba | assert rebuild test/module/variable/set/AddATextToAText.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/AppFactsArePlangValues.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/actor/OneDoorToAnActor.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/actor/switch/ActorSwitch.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/Audit.test.goal | 9 | 1 | 0 | 1 | left out, old .pr kept: [1] "foreach %items%, call ThrowItem item=%item%, on error set %finalCaught% = true": on.error moved from the call (each item) to loop.foreach (the whole loop); the test still passes |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/CrossFileChain.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/DepthIncreasesOnGoalCall.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/DepthRestoresAfterCall.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/DirectGoalCycleThrows.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/ErrorVarIsNullOutsideHandler.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/HandledFlagFalseWhenRecoveryFails.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/IndirectGoalCycleThrows.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/InnerErrorVarShadowsOuter.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/callstack/OuterErrorVarVisibleAfterInnerHandlerCloses.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/channel/ChannelIndexMissThrows.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/AsJson_ResolvesTypeUnknown.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/Cut2.test.goal | 18 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/Narrow_ChainWideBangBothBranches.test.goal | 17 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/NavigationOnTypeUnknown_AsksForAsType.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/Plane_DataKeyVsProperty.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/PropertiesBangChainedNavigation.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/PropertiesBangNavigation.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/ReadConfigJson_NavigateMaterialisesField.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/ReadConfigJson_UntouchedIsJsonString.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/ReadCsv_LandsAsTable.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 568c77534 | assert rebuild test/app/data/VariableRendersValueOnly.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/deepnavigation/DeepNavigation.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/AfterEachLlmQuery/AfterEachLlmQuery.test.goal | 6 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/AfterInBindOrder/AfterInBindOrder.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/BindOrder/BindOrder.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/LateEventJoins/LateEventJoins.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/ListsTheActorsEvents/ListsTheActorsEvents.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/OtherActorDoesntSee/OtherActorDoesntSee.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/event/SystemGoalsLeftAlone/SystemGoalsLeftAlone.test.goal | 17 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/goal/pattern/NamesAFolder/NamesAFolder.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/module/EachFileAction/EachFileAction.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/setting/AppNameIsItsSetting.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/stepresult/StepResult.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/AppListsItsTypes.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/OneNameOneType.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/PluginTypeJoinsTheApp.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/bool/BoolBareOnJson.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/bool/BoolBornNative.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/bool/IfBoolTruthy.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/date/DateBareIsoOnJson.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/date/DateDatetimeSortFamiliesSeparate.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/date/DateIsDateNotDatetime.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 41f34f807 | assert rebuild test/app/type/date/DateReturnsDateOnly.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/datetime/DatetimeAcceptsClrDateTime.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/datetime/DatetimeBornNative.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/dict/DictIsItemKeepsNoOrder.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/duration/DurationPartsAndCompare.test.goal | 7 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/duration/DurationRoundTrip.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/file/CreateFiresOnBirth.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/image/ReadPhotoStampsImage.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/item/BareLiteralJudgedByForm.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/item/JsonReadIsItemUntilTouch.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/item/SetChildOnAValueIsAnError.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsImageGifStrictMatching.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsImageGifStrictMismatch.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsImageStrictNoKind.test.goal | 4 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsTextDefaultNoValidation.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsTextSlashMarkdownNormalises.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsTextSlashMarkdownStrictUnverifiable.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetAsTextUppercase.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/kind/strict/SetIntLiteralIsNumberInt.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/list/ListIsItemSortsAsBefore.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 086f4b606 | assert rebuild test/app/type/list/TypedListHoldsItsType.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/null/NullBareOnJson.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/null/NullsSortLast.test.goal | 5 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/path/AsPathIsABirth.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/path/OutsidePermissionDenied.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/path/OwnFolderNeedsNoAccess.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/path/PathRoundTripAfterNormalize.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/path/PhotoPathExistsMissingFile.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/path/PhotoPathExistsNavigation.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/text/TextBareOnJson.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/text/TextBornNative.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/text/TextEmptyIsFalsy.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/text/TextForEachDoesNotIterateChars.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/text/TextLengthOp.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/time/TimeIsTimeNotUnhandled.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/type/time/TimeReturnsTimeOnly.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/variable/AValueIsAValue.test.goal | 24 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/variable/NowIsReadFresh.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/variable/ValueSaysWhoSignedIt.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/variable/SetRunsItsEvent/SetRunsItsEvent.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6e890dbba | assert rebuild test/app/variable/system/IdentityIsNoneLocally.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 36bf410e3 | assert rebuild test/channel/goal/EachWriteSeesItsOwnMessage.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 36bf410e3 | assert rebuild test/channel/goal/ParallelWritesSeeTheirOwn.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/allow-list/module/goal/call/AGoalWrittenInTheStepNeedsNoList.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/allow-list/module/goal/call/AListedFolderHoldsItsGoals.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/allow-list/module/goal/call/AListedNameRuns.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/allow-list/module/goal/call/ANameOffTheListStops.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/allow-list/module/goal/call/ANameWithNoListStops.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/allow-list/module/goal/call/EachNameInALoopHasToBeListed.test.goal | 18 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/math/multiply/ADecimalTimesADoubleIsADecimal.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/AFractionIsNoInt.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/ALargeDecimalKeepsEveryDigit.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/ANumberDeclaredDecimalIsADecimal.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/AStandardAskedForIsTheOneWritten.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/AVariablesNumberBecomesDecimal.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/AWholeNumberCanBeDecimal.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/as-decimal/module/variable/set/DecimalsAddExactly.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/build-checks/module/variable/set/ClearThenAdd.test.goal | 28 | 1 | 0 | 1 | left out, old .pr kept: [19] "add "apple" to %cart%": list.add became variable.set "%cart%apple" (adding to a text); the test fails |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/app/type/directory/AnEmptyFolder.test.goal | 15 | 1 | 0 | 1 | left out, old .pr kept: [5] "read 'bare'": file.list became file.read (the known split of 10 probes: file.list 6, file.read 4) |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/app/type/file/AnEmptyJson.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/app/type/image/TwoImagesWithTheSameBytes.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/app/type/list/AListOfPathsHoldsOne.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/app/type/path/APathAndAGuidContainTheirLetters.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/app/type/path/APathEqualsItsPlace.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/module/code/LoadedCodeBringsItsProvider.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/module/code/ProvidersAreListedByName.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8c3feeaa6 | assert rebuild test/plan/equal-and-empty/module/code/TheDefaultProviderIsTheOneSet.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/condition/if/ANameNeverSet.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/condition/if/IsNullAsIsEmpty.test.goal | 16 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/condition/if/NothingInItIsEmpty.test.goal | 16 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/condition/if/ZeroAndFalseAreNotEmpty.test.goal | 14 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/file/read/AFilledInFileIsWrittenOut.test.goal | 14 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/http/ADownloadIsSavedToTheFileNamed.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/http/ARequestToAServerHere.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/http/AnUploadSendsTheFile.test.goal | 4 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/module/AShippedModuleStaysInASubApp.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/on/error/AKeyInAnotherCase.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/output/write/HundredPercentSure.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/screen/AClosedScreenSaysSo.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/screen/ADrawnFrameIsCounted.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/screen/AnOpenedScreenHasTheSizeAsked.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/terminal/AStoppedProgramIsOver.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/terminal/StartingAProgramAnswersWhatItSaid.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/terminal/WaitingForAProgramGivesItsExitCode.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/terminal/WhatIsSentReachesTheProgram.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/timer/ATimerSaysHowLongItRan.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/timer/EndingATimerNeverStarted.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/timer/SleepWaitsAtLeastThatLong.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/variable/set/ABackslashBeforeAVariable.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/variable/set/APercentBesideAVariable.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/variable/set/APercentIsWritten.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cfa910e6 | assert rebuild test/plan/equal-and-empty/module/variable/set/AValuesOwnPercent.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/fast-apps/app/event/BindingStaysInItsTest.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/fast-apps/app/event/SiblingDoesNotSeeTheBinding.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/fast-apps/app/type/plugin/PluginTypeJoinsOnlyItsApp.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/fast-apps/app/type/plugin/SiblingDoesNotSeeThePluginType.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/item-doors/app/goal/AppGoalListIsTheGoals.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/item-doors/app/type/dict/key/KeyIsTheFirstKey.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/item-doors/app/type/image/BytesKnowItsMime.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/item-doors/app/type/text/NamedTypeIsRegistered.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/item-doors/app/type/text/TextKindIsText.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/AFileThatIsNotValidJsonIsLeftAsItWas.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/AFileWithOneOrderBecomesAList.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/AListGrows.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/AppendingAListAddsItsRows.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/AppendsInParallelAllLand.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/TheFirstAppendMakesAList.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-append/module/file/append/TheIdIsStillTheFirstOrders.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-lines/app/type/json/LayoutSetting.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-lines/app/type/jsonl/ReadsItsLines.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 622bf7932 | assert rebuild test/plan/json-lines/app/type/jsonl/RoundTrip.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/base64/Base64ComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/binary/BytesComeBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/bool/ABoolComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/culture/ACultureComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/date/ADateComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/datetime/ADatetimeComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/dict/ADictComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/duration/ADurationComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/guid/AGuidComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/identity/AnIdentityComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/list/AListComesBack.test.goal | 7 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/null/NullComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/number/ADecimalComesBack.test.goal | 7 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/number/AWholeNumberComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/path/APathComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/signature/ASignatureComesBack.test.goal | 8 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/size/ASizeComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/text/TextComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/time/ATimeComesBack.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/app/type/type/ATypeComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/module/file/save/AReadImageIsKept.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/module/file/save/AReadJsonFileIsKept.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 60368ea99 | assert rebuild test/plan/kept-values/module/file/save/AReadTextFileIsKept.test.goal | 7 | 1 | 0 | 1 | left out, old .pr kept: "assert %back!type.name% …" after "assert %back% equals …": assert.compare leaves the read file unopened, so the type says file (C#); the test fails |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/kind-is-type/app/type/ShortNameFindsTheType.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/last-answer/module/channel/set/TheErrorChannelGetsTheFailure.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/last-answer/module/channel/set/WhatIsWrittenComesIn.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/last-answer/module/file/delete/AMissingFileIsIgnored.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/last-answer/module/file/save/AGuidIsNewForTheEventAndForTheSave.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/last-answer/module/file/save/AnEventBeforeASaveDoesNotChangeWhatIsSaved.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0cd5708ed | assert rebuild test/plan/last-answer/module/file/save/AnEventSettingTheVariableReachesTheSave.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/math/add/ATotalAddedToIsWritten.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/on/error/ARetrySavesWhatTheFirstTryWould.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/on/event/ASavesPropertiesComeIn.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/on/event/AfterAnActionItsAnswerComesIn.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/on/event/WhatAGoalWasCalledWithComesIn.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/output/write/asked/A/Start.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/output/write/noted/A/Start.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/permission/request/asked/A/Start.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/variable/set/TwoVariablesInOneStep.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/last-answer/module/variable/set/WhatCameInIsKeptFirst.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/loop-once/module/loop/foreach/AFailingItemIgnored_RunsNothingAfter.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/loop-once/module/loop/foreach/AFailingItemRecovered_RunsNothingAfter.test.goal | 7 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/loop-once/module/loop/foreach/ALoopInARecovery_RunsOncePerItem.test.goal | 6 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/loop-once/module/loop/foreach/ARecoveredLoop_KeepsTheRecoverysAnswer.test.goal | 8 | 2 | 1 | 1 | left out, old .pr kept: [Ship 0] "add %order% to %log%": list.add became variable.set %log% = %order% (%log% unknown in the sub goal); the test fails |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/loop-once/module/loop/foreach/TheItemBeforeTheLoop_IsNotShippedAfterIt.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/never-set/module/assert/isNull/NeverSetStops.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/never-set/module/condition/if/NeverSetStops.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/never-set/module/goal/call/NeverSetParameterStops.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/never-set/module/output/write/NoErrorPrintsNothing.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/never-set/module/variable/exists/AsksFromTheWords.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/never-set/module/variable/set/DefaultThenAsk.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/option-read/module/goal/call/AParallelThatCantBeReadStops.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 52f713da1 | assert rebuild test/plan/option-read/module/goal/call/AVariableALaterGoalSetsBuilds.test.goal | 13 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/base64/Base64ComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/bool/ABoolComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/date/ADateComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/datetime/ADatetimeComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/duration/ADurationComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/guid/AGuidComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/list/AListComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/number/ADecimalComesBack.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/number/AWholeNumberComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/signature/ASignatureComesBack.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/size/ASizeComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/text/TextComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/app/type/time/ATimeComesBack.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/kept-values/module/file/save/AReadTextFileIsKept.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/build-checks/module/variable/set/ClearThenAdd.test.goal | 28 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | a816f186f | assert rebuild test/plan/loop-once/module/loop/foreach/ARecoveredLoop_KeepsTheRecoverysAnswer.test.goal | 8 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/list/split/AnEmptySeparatorIsTheComma.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/loop/foreach/AParallelThatCantBeReadStops.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/on/error/AStatusThatCantBeReadKeepsTheError.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/on/error/AnEmptyStatusTakesNoError.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/on/error/AnIgnoreThatCantBeReadKeepsTheError.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/on/timeout/ATimeoutThatCantBeReadIsTakenByOnError.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/timer/start/ANameThatIsThereIsUsed.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/timer/start/ANameThatIsntThereStops.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/timer/start/AnEmptyNameIsDefault.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/option-read/module/timer/start/AskingWhetherItIsThereStopsNothing.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/own-names/app/data/APlangNameIsNotWritten.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/own-names/app/type/file/ANoteOnAFile_NamesNobody.test.goal | 8 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/own-names/app/variable/APropertyOnANumber_IsKept.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/own-names/app/variable/APropertyOnAText_IsKept.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/app/filesystem/folder/app/Start.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/archive/pack/APackKeepsAnEmptyFolder.test.goal | 10 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/file/list/AListingWithNothingSkippedSaysSo.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/file/list/linked/Start.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/file/move/AMoveOverAFolderOfTheAppsOwnGoesThrough.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/file/move/stores/A/Start.goal | 9 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/permission/check/cancelled/A/Start.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 0386f3aa0 | assert rebuild test/plan/permission-gate/module/permission/give/day/A/Start.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/permission-gate/module/permission/give/good/A/Start.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/permission-gate/module/permission/give/once/A/Start.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/permission-gate/module/permission/give/once/A/B/Start.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/permission-gate/module/permission/give/run/A/Start.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/permission-gate/module/permission/request/ignored/A/Start.goal | 7 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/read-signature/app/type/file/AChangedFile_NamesNobody.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/read-signature/app/type/file/ACopyOfAFileJustRead_SaysWhoSignedIt.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/read-signature/app/type/file/AFileJustRead_SaysWhoSignedIt.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/app/goal/list/SetVisibilityIsReadBack.test.goal | 13 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/app/type/dict/on/create/AReviewIsADict.test.goal | 8 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/condition/if/AMissingFieldStops.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/condition/if/ASchemaNamedAsATypeGoesByItsFileName.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/condition/if/AnEmployeeIsAPerson.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/condition/if/IsItsSchema.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/condition/if/IsItsSchemaInACalledGoal.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/condition/if/ItsTypeEqualsItsName.test.goal | 20 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/file/read/ADictReadFromAPlangFile_IsStillADict.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/file/read/ADictWithATypeAndAValue_StaysADict.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/file/read/ASentFile_GoesOutAsItCame.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/file/read/ASentGoal_IsNotRun.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/file/save/WrittenAsPlainData.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ab1bc9c9e | assert rebuild test/plan/schema/module/list/add/ALineAddedIsChecked.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/llm/query/AReviewOfAFilesShape.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/llm/query/ASecretsAllowedValueIsNotSent.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/llm/query/AShapeSaidInWords.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/llm/query/AShortFormAnswer.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/llm/query/ATypeMisspeltIsNotFreeWords.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/llm/query/WriteToAsASchema.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/loop/foreach/EachRowIsAnOrder.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/output/write/AFieldTheSchemaDoesntHave.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/output/write/ASecretTooShort.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/output/write/ASensitiveFieldIsASecret.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/output/write/AnAddressNotSent.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/snapshot/resume/AKeptUserIsStillOne.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/exists/AFieldNotSent.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/exists/AMisspeltFieldDoesntExist.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ABrokenRuleIsAProblem.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ADefaultFillsAFieldNotSent.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ADefaultOfEmptyThenIsEmpty.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ADictOfNumberMakesNumbers.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/AFieldRequiredWhenItApplies.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ALaterWriteIsChecked.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ARefusedSetIsOneError.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/AWrongRowIsToldByItsPlace.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/AnEmployeeMadeAPerson.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/AnExtraFieldStops.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/AnotherFieldIsKept.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/DefaultWritesAFieldNotSent.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/TheFieldsAreMade.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/TheShapeSaidInOtherWords.test.goal | 18 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/TheShortFormMakesTheFields.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7ae72716b | assert rebuild test/plan/schema/module/variable/set/ValidateMakesItASchema.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/schema/module/variable/set/ValidateRefusedCallsTheHandler.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/schema/module/variable/set/ValidateSaidInOtherWords.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/snapshot/module/snapshot/resume/EditLeavesTheProgram/EditLeavesTheProgram.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/snapshot/module/snapshot/resume/EditedStopPoint/EditedStopPoint.test.goal | 19 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/snapshot/module/snapshot/resume/EventComesBack/EventComesBack.test.goal | 16 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/snapshot/module/snapshot/resume/FreshAppGoesOn/FreshAppGoesOn.test.goal | 17 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/snapshot/module/snapshot/resume/ResumeTakesInTheBinding/ResumeTakesInTheBinding.test.goal | 13 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/snapshot/module/snapshot/save/SavesTheRun/SavesTheRun.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/ADashBeforeWhatIsAdded.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/AddToTheEndOfAFile.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/AddedAfterWhatIsThere.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/AppendLineTwiceIsTwoLines.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/SaveStillReplacesWhatIsThere.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/TheFileIsMadeWhenItIsNotThere.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/two-answers/module/file/append/TwiceInARowIsOneWord.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 7c444bdea | assert rebuild test/plan/windows/app/event/EachGoalIsTheAppsOwn.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/app/data/operator/IsType.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/app/type/duration/KeepsItsKind.test.goal | 6 | 1 | 0 | 1 | left out, old .pr kept: [2] the set of "PT5M" as duration builds its Value as a duration (the old .pr: text), so %iso!type.kind% is empty; same with assert.equals; the test fails |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/app/type/item/json/JsonFileIsEmptyAsItsValue.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/condition/if/MissingIsEmpty.test.goal | 21 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/file/delete/MissingIsNotFoundIgnored.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/goal/call/ParallelAnswersATask.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/goal/call/PlainCallWaits.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/goal/call/TaskListedWhileRunning.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/Distinct.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/GroupThenOrder.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/InputUnchanged.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/OrderBy.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/OrderUnknownField.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/OrderUnsetVariable.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/PartialFieldFilters.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/SqlOrder.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/UnknownField.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/WhereAnd.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/WhereOr.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/WhereUnsetVariableIsNotFound.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/WhereVariable.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/WrittenOrder.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/build/WriteBackConsumed.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/list/query/build/WriteBackInsertPosition.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/task/cancel/CancelAnswer.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/task/cancel/CancelStops.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/task/cancel/WaitOnCancelledFails.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/task/wait/FailedTaskFailsWait.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 3bf2193da | assert rebuild test/module/task/wait/LateWaitGetsFailure.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6ef48d927 | assert rebuild test/module/task/wait/WaitAnswersResult.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6ef48d927 | assert rebuild test/module/task/wait/WaitForList.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 6ef48d927 | assert rebuild test/module/task/wait/WaitForSeveral.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/item-doors/app/goal/GoalIsOfTypeGoal.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/item-doors/app/goal/RunningGoalIsAppGoal.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/item-doors/app/type/AppTypeIndexesByName.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/item-doors/app/type/AppTypeIsTheTypeSystem.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/SettingClassIsAType.test.goal | 1 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/csv/ReadIntoIsATable.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/item/JsonIsItemsKind.test.goal | 7 | 1 | 0 | 1 | left out, old .pr kept: [5] assert.compare(… Operator="==", Right=null) is refused, "Right is missing"; does not build |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/json/ArrayIsAList.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/json/PassedOnUnread.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/json/ReadIntoIsADict.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/kind/SameKindNameUnderTwoTypes.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/list/ListKnowsItsElement.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/number/DecimalIsANumber.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/app/type/separator/NamedValuesBelongToTheType.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/file/read/AsTextKeepsText.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/file/read/AsTextLandsTextUncaptured.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/variable/set/AsDecimalKeepsDecimal.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/variable/set/AsIsoDurationKeepsIso.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/variable/set/AsJsonKeepsJson.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/variable/set/AsListOfPathKeepsTheElement.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/kind-is-type/module/variable/set/NoAsNoType.test.goal | 4 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/sensitive/module/condition/if/AskedTwiceIsTheSame.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/sensitive/module/condition/if/ContainsStops.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/sensitive/module/crypto/hash/ADictHoldingOneStops.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | b716272b6 | assert rebuild test/plan/sensitive/module/crypto/verify/TheRightPasswordOnly.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d99affd98 | assert rebuild test/app/callstack/Audit.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d99affd98 | assert rebuild test/plan/equal-and-empty/app/type/directory/AnEmptyFolder.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | d99affd98 | assert rebuild test/module/llm/LlmSchema.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8390c4a9b | assert rebuild test/module/channel/event/addonask/Start.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 8390c4a9b | assert rebuild test/module/crypto/providerswap/ProviderSwap.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 569abdc7d | assert rebuild test/module/on/error/OnErrorRetry.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 569abdc7d | assert rebuild test/plan/kind-is-type/app/type/item/JsonIsItemsKind.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | 569abdc7d | assert rebuild test/module/file/list/Cut3.test.goal | 10 | 1 | 0 | 1 | left out, old .pr kept: step "read file 'cut3dir', write to %dir%" builds as file.list, so "%dir% is directory" is false; the assert step is right now |
| 2026-12-29 | equal-and-empty | 6630fd644 | assert rebuild test/app/type/duration/KeepsItsKind.test.goal | 6 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | ff366c015 | assert rebuild test/module/file/list/Cut3.test.goal | 10 | 1 | 0 | 1 | left out, old .pr kept: with read built file.read the is-directory check holds, but "listing: %dir%" writes the folder's path, no file names; the goal expects a listing |
| 2026-12-29 | equal-and-empty | ff366c015 | assert rebuild test/plan/equal-and-empty/app/type/directory/AnEmptyFolder.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | bb8468f4a | assert rebuild test/module/file/list/Cut3.test.goal | 13 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/directory/AnEmptyFolder.test.goal | 15 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/file/AnEmptyJson.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/image/TwoImagesWithTheSameBytes.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/list/AListOfPathsHoldsOne.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/path/APathAndAGuidContainTheirLetters.test.goal | 11 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/path/APathEqualsItsPlace.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/table/ACsvWithOnlyItsHeader.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/app/type/text/TextEmptyIsFalsy.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/APathsOwnTruth.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/AnAssertThatDoesNotHoldStops.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/Assert.test.goal | 10 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/AssertComplete.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/AtLeastAndAtMost.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/IsEmptyAnswersAsAnIfDoes.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/assert/StartsEndsIsInAndIsANumber.test.goal | 19 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/code/ARemovedProviderIsGone.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/code/LoadedCodeBringsItsProvider.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/code/ProvidersAreListedByName.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/code/TheDefaultProviderIsTheOneSet.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/condition/if/ANameNeverSet.test.goal | 12 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/condition/if/IsNullAsIsEmpty.test.goal | 16 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/condition/if/NothingInItIsEmpty.test.goal | 16 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/condition/if/ZeroAndFalseAreNotEmpty.test.goal | 14 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/file/read/AFilledInFileIsWrittenOut.test.goal | 14 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/http/ADownloadIsSavedToTheFileNamed.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/http/ARequestToAServerHere.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/http/AnUploadSendsTheFile.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/module/AShippedModuleStaysInASubApp.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/on/error/AKeyInAnotherCase.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/output/write/HundredPercentSure.test.goal | 10 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/screen/AClosedScreenSaysSo.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/screen/ADrawnFrameIsCounted.test.goal | 9 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/screen/AnOpenedScreenHasTheSizeAsked.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/screen/InputIsSentToPlangOsScreen.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/terminal/AStoppedProgramIsOver.test.goal | 7 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/terminal/AnOpenProgramsLinesCallAGoal.test.goal | 4 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/terminal/StartingAProgramAnswersWhatItSaid.test.goal | 2 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/terminal/WaitingForAProgramGivesItsExitCode.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/terminal/WhatIsSentReachesTheProgram.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/timer/ATimerSaysHowLongItRan.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/timer/EndingATimerNeverStarted.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/timer/SleepWaitsAtLeastThatLong.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/variable/set/ABackslashBeforeAVariable.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/variable/set/APercentBesideAVariable.test.goal | 5 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/variable/set/APercentIsWritten.test.goal | 4 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/module/variable/set/AValuesOwnPercent.test.goal | 3 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | equal-and-empty | e15028589 | assert rebuild test/plan/equal-and-empty/start.goal | 47 | 1 | 1 | 0 | rebuild, old and new alike after a refused first answer |
| 2026-12-29 | equal-and-empty | b5e93b5c8 | assert rebuild test/module/assert/APathsOwnTruth.test.goal | 8 | 0 | 0 | 0 | rebuild, old and new alike |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/assert/compare/APathExists.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/condition/if/AFolderThatIsGone.test.goal | 6 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/condition/if/APathExistsWhenItsFileDoes.test.goal | 18 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/condition/if/AValueThatIsThereExists.test.goal | 10 | 4 | 4 | 0 | steps 5-8 refused: the body is %count% + 1; the formal offered variable.set(Value=%!data%) outside the if, and no math.add; .pr not committed |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/condition/if/IsSetAsksTheVariable.test.goal | 10 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/condition/if/NeverSetDoesntExist.test.goal | 6 | 1 | 0 | 1 | step 4 'if %neverSet% does not exist' built variable.defined: the decider offered only it (0.87), the writer's first answer said exists and was refused; same answer at run |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/file/copy/AFolderInAVariableIsCopied.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/file/delete/AFolderInAVariableIsDeleted.test.goal | 7 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/file/list/TheFilesOfAFolderInAVariable.test.goal | 10 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/file/save/AFolderIsItsPath.test.goal | 13 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/file/save/AFolderSavedToPlangIsTheFolder.test.goal | 9 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/file/save/IntoAFolderInAVariable.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/output/write/AFileInATextWrittenOut.test.goal | 7 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/output/write/AFolderWrittenOut.test.goal | 11 | 0 | 0 | 0 | builds as written; red at run: the channel's goal gets the folder, not its text |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/variable/set/AFileInATextIsItsContent.test.goal | 5 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/variable/set/AFolderInATextIsItsPath.test.goal | 9 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/variable/set/AMissingFileInAText.test.goal | 9 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/variable/set/TheFilesPathInAText.test.goal | 7 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/variable/set/TheImagesPathInAText.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/module/variable/set/TheSameLineTwice.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/plan/file-in-text/start.goal | 23 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-29 | file-in-text | 5b399447b | test/module/file/list/Cut3.test.goal | 14 | 0 | 0 | 0 | rebuild, every step as written |
| 2026-12-29 | file-in-text | 5aa0da037 | test/plan/file-in-text/module/condition/if/AValueThatIsThereExists.test.goal | 16 | 0 | 0 | 0 | reworded, every step as written |
| 2026-12-29 | file-in-text | 5aa0da037 | test/plan/file-in-text/module/output/write/AFolderWrittenOut.test.goal | 11 | 0 | 0 | 0 | reworded, every step as written |
| 2026-12-29 | no-reflection | 1310731dd | test/module/assert/compare/APathExists.test.goal | 8 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/condition/if/AFolderThatIsGone.test.goal | 6 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/condition/if/APathExistsWhenItsFileDoes.test.goal | 18 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/condition/if/AValueThatIsThereExists.test.goal | 16 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/condition/if/IsSetAsksTheVariable.test.goal | 10 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/condition/if/NeverSetDoesntExist.test.goal | 6 | 0 | 0 | 0 | moved, rebuilt; 'does not exist' now builds variable.exists (was variable.defined) |
| 2026-12-29 | no-reflection | 1310731dd | test/module/file/copy/AFolderInAVariableIsCopied.test.goal | 8 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/file/delete/AFolderInAVariableIsDeleted.test.goal | 7 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/file/list/TheFilesOfAFolderInAVariable.test.goal | 10 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/file/save/AFolderIsItsPath.test.goal | 13 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/file/save/AFolderSavedToPlangIsTheFolder.test.goal | 9 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/file/save/IntoAFolderInAVariable.test.goal | 8 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/output/write/AFileInATextWrittenOut.test.goal | 7 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/output/write/AFolderWrittenOut.test.goal | 11 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/variable/set/AFileInATextIsItsContent.test.goal | 5 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/variable/set/AFolderInATextIsItsPath.test.goal | 9 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/variable/set/AMissingFileInAText.test.goal | 9 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/variable/set/TheFilesPathInAText.test.goal | 7 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/variable/set/TheImagesPathInAText.test.goal | 8 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/module/variable/set/TheSameLineTwice.test.goal | 8 | 0 | 0 | 0 | moved, rebuilt; old and new do the same |
| 2026-12-29 | no-reflection | 1310731dd | test/plan/file-in-text/start.goal | 23 | 0 | 0 | 0 | rebuilt; only the called paths changed |
| 2026-12-29 | cleanup | 5b2d7cf85 | os/system/builder/Build.goal | 12 | 0 | 0 | 0 | rebuild: build.load's path gone; goal calls now as written |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/module/math/IntDivSevenByTwoIsThree.test.goal | 2 | 0 | 0 | 0 | rebuild: intdiv's precision gone |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/module/on/event/basic/Start.goal | 6 | 0 | 0 | 0 | rebuild: on.event's scope gone, every step as written |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/module/on/event/override/Start.goal | 3 | 0 | 0 | 0 | rebuild: step 0 now binds file.read as written (old .pr bound type.step) |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/plan/permission-gate/module/permission/give/day/A/system/permission/HandlePermissionDenied.goal | 4 | 0 | 0 | 0 | rebuild: permission.give's run gone |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/plan/permission-gate/module/permission/give/once/A/system/permission/HandlePermissionDenied.goal | 4 | 0 | 0 | 0 | rebuild: permission.give's run gone |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/plan/permission-gate/module/permission/give/run/A/system/permission/HandlePermissionDenied.goal | 4 | 0 | 0 | 0 | rebuild: permission.give's run gone |
| 2026-12-29 | cleanup | 5b2d7cf85 | test/plan/cleanup/app/type/text/GrepCountsTheMatchingLines.test.goal | 3 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | cleanup | 17ebacd34 | test/plan/cleanup/module/condition/if/CountingAsTheBodyOfAnIf.test.goal | 7 | 0 | 0 | 0 | every step as written, after a refused first answer |
| 2026-12-30 | cleanup | 17ebacd34 | test/plan/cleanup/module/on/cache/EveryReadIsCached.test.goal | 8 | 0 | 0 | 0 | builds as written; red at run: the second read isn't the cached one |
| 2026-12-30 | cleanup | 17ebacd34 | test/plan/cleanup/module/on/timeout/EverySleepHasItsOwnDeadline.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | cleanup | 17ebacd34 | test/plan/cleanup/module/on/unbind/AnUnboundCacheReadsTheDisk.test.goal | 11 | 0 | 0 | 0 | builds as written; red at run: the second read isn't the cached one |
| 2026-12-30 | cleanup | 17ebacd34 | test/plan/cleanup/start.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | cleanup | 16da9baba | test/plan/cleanup/module/on/cache/EveryReadIsCached.test.goal | 10 | 0 | 0 | 0 | rewritten test, every step as written |
| 2026-12-30 | cleanup | 16da9baba | test/plan/cleanup/module/on/unbind/AnUnboundCacheReadsTheDisk.test.goal | 13 | 0 | 0 | 0 | rewritten test, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/archive/AnArchivedKeyIsNotListed.test.goal | 6 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/create/AKeyIsCreatedUnderItsName.test.goal | 4 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/get/MyKeySavedForAFriend.test.goal | 6 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/list/TheAppsKeysAreListed.test.goal | 6 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/rename/ARenamedKeyIsTheSameKey.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/setDefault/TheKeySetIsTheDefault.test.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/module/key/unarchive/AnUnarchivedKeyIsListedAgain.test.goal | 7 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | 682d9f129 | test/plan/encryption/start.goal | 8 | 0 | 0 | 0 | new build, every step as written |
| 2026-12-30 | encryption | b16d71490 | test/plan/kept-values/app/type/identity/AnIdentityComesBack.test.goal | 7 | 0 | 0 | 0 | one step changed, every step as written |
| 2026-12-30 | encryption | b2bfccc27 | test/plan/encryption/module/key/get/MyKeySavedForAFriend.test.goal | 7 | 0 | 0 | 0 | a delete step added, every step as written |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/decrypt/ReadTheOrder.goal | 2 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/decrypt/AReadValueSaysItWasEncrypted.test.goal | 8 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/decrypt/AnAnswerFromAGoalSaysSo.test.goal | 7 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/decrypt/SavedAndReadBackOpen.test.goal | 6 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/decrypt/SavedToJsonItIsPlain.test.goal | 10 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/encrypt/ADecimalComesBack.test.goal | 5 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/encrypt/AnOrderComesBack.test.goal | 5 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/encrypt/AnotherAlgorithmBySetting.test.goal | 6 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/encrypt/AnotherAlgorithmOnTheStep.test.goal | 5 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/module/crypto/encrypt/WithAKeyNamed.test.goal | 6 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 0a74f17fb | test/plan/encryption/start.goal | 18 | 0 | 0 | 0 | stage 2a, every step as written at the first answer |
| 2026-12-30 | encryption | 5467f8611 | test/plan/encryption/module/crypto/encrypt/ForAKey.test.goal | 9 | 0 | 0 | 0 | stage 3, every step as written at the first answer |
| 2026-12-30 | encryption | 5467f8611 | test/plan/encryption/start.goal | 20 | 0 | 0 | 0 | stage 3, every step as written at the first answer |
| 2026-12-30 | encryption | 2d906339b | test/plan/encryption/module/crypto/encrypt/WithAPassword.test.goal | 7 | 0 | 0 | 0 | stage 4, every step as written at the first answer |
| 2026-12-30 | encryption | 2d906339b | test/plan/encryption/module/crypto/decrypt/AWrongPassword.test.goal | 8 | 0 | 0 | 0 | stage 4, every step as written at the first answer |
| 2026-12-30 | encryption | 2d906339b | test/plan/encryption/module/crypto/decrypt/AfterTheSettingChanged.test.goal | 8 | 0 | 0 | 0 | stage 4, every step as written at the first answer |
| 2026-12-30 | encryption | 2d906339b | test/plan/encryption/start.goal | 24 | 0 | 0 | 0 | stage 4, every step as written at the first answer |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/file/save/AChangedOrderStaysEncrypted.test.goal | 10 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/file/save/AReportHoldingAnEncryptedOrderIsOpen.test.goal | 12 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/file/save/UseEncryption.test.goal | 6 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/file/save/UseEncryptionWithAKey.test.goal | 8 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/file/save/UseEncryptionWithAPassword.test.goal | 9 | 1 | 1 | 0 | stage 2b; the step with a quoted password answered right and refused ("is in the step but not in your answer"), .pr not kept |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/file/save/EncryptionAskedOfAJsonStops.test.goal | 10 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/crypto/encrypt/WithAPassword.test.goal | 7 | 1 | 1 | 0 | stage 2b; the step with a quoted password answered right and refused ("is in the step but not in your answer"), .pr not kept |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/crypto/decrypt/AWrongPassword.test.goal | 8 | 1 | 1 | 0 | stage 2b; the step with a quoted password answered right and refused ("is in the step but not in your answer"), .pr not kept |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/crypto/decrypt/AfterTheSettingChanged.test.goal | 8 | 1 | 1 | 0 | stage 2b; the step with a quoted password answered right and refused ("is in the step but not in your answer"), .pr not kept |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/crypto/encrypt/WithAKeyNamed.test.goal | 6 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/crypto/encrypt/ForAKey.test.goal | 9 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/module/crypto/encrypt/AnotherAlgorithmOnTheStep.test.goal | 5 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 5bc603aee | test/plan/encryption/start.goal | 31 | 0 | 0 | 0 | stage 2b, every step as written |
| 2026-12-30 | encryption-shape | 1885b3d30 | test/plan/encryption/module/crypto/encrypt/AnotherAlgorithmBySetting.test.goal | 6 | 0 | 0 | 0 | stage 2b, every step as written at the first answer |
| 2026-12-30 | encryption-shape | fa96a8ca1 | test/plan/encryption/module/file/save/UseEncryptionWithAPassword.test.goal | 9 | 0 | 0 | 0 | stage 2b; as written after one retry (see the report to the architect) |
| 2026-12-30 | encryption-shape | fa96a8ca1 | test/plan/encryption/module/crypto/encrypt/WithAPassword.test.goal | 7 | 0 | 0 | 0 | stage 2b, every step as written at the first answer |
| 2026-12-30 | encryption-shape | fa96a8ca1 | test/plan/encryption/module/crypto/decrypt/AWrongPassword.test.goal | 8 | 0 | 0 | 0 | stage 2b, every step as written at the first answer |
| 2026-12-30 | encryption-shape | fa96a8ca1 | test/plan/encryption/module/crypto/decrypt/AfterTheSettingChanged.test.goal | 8 | 0 | 0 | 0 | stage 2b, every step as written at the first answer |
| 2026-12-30 | encryption-shape | af950caf1 | test/plan/encryption/module/crypto/decrypt/AReadOrderSaysWhoSignedIt.test.goal | 8 | 0 | 0 | 0 | arrival tests, every step as written at the first answer |
| 2026-12-30 | encryption-shape | af950caf1 | test/plan/encryption/module/crypto/decrypt/AMessageSeenBeforeIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | arrival tests, every step as written at the first answer |
| 2026-12-30 | encryption-shape | af950caf1 | test/plan/encryption/module/crypto/decrypt/seenbob/Send.goal | 5 | 0 | 0 | 0 | arrival tests, every step as written at the first answer |
| 2026-12-30 | encryption-shape | af950caf1 | test/plan/encryption/module/crypto/decrypt/ALateMessageIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | arrival tests, every step as written at the first answer |
| 2026-12-30 | encryption-shape | af950caf1 | test/plan/encryption/module/crypto/decrypt/latebob/Send.goal | 5 | 0 | 0 | 0 | arrival tests, every step as written at the first answer |
| 2026-12-30 | encryption-shape | 2c97629c2 | test/plan/encryption/module/crypto/decrypt/AMessageSeenBeforeIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | arrival test rebuilt, asserts moved; every step as written at the first answer |
| 2026-12-30 | encryption-shape | 2c97629c2 | test/plan/encryption/module/crypto/decrypt/ALateMessageIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | arrival test rebuilt, asserts moved; every step as written at the first answer |
| 2026-12-30 | encryption-shape | 17b0ddcd5 | test/plan/encryption/module/crypto/decrypt/ALateMessageIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | the expiry written as "2s"; every step as written at the first answer |
| 2026-12-30 | encryption-shape | 010889c0e | test/module/signing/contractmismatch/SigningContractMismatch.test.goal | 5 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/module/signing/verifyunsigned/SigningVerifyUnsigned.test.goal | 4 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/crypto/decrypt/AReadOrderSaysWhoSignedIt.test.goal | 8 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/bob/Send.goal | 3 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/bob/SendEnding.goal | 7 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/bob/SendSigned.goal | 4 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/carol/Change.goal | 4 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/carol/Forward.goal | 3 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/signers/anna/Sign.goal | 4 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/signers/bob/Sign.goal | 4 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/signers/carol/Sign.goal | 4 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/AChangedMessageSentOnSaysOnlyWhoSentIt.test.goal | 12 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/AMessageSentOnSaysWhoWroteItAndWhoSentIt.test.goal | 12 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/ASignStepsContractAndEndArrive.test.goal | 13 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/AnOrderReadPastItsEndIsExpired.test.goal | 15 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/module/signing/sign/ThreePeopleSignOnePaper.test.goal | 23 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | 010889c0e | test/plan/encryption/start.goal | 39 | 0 | 0 | 0 | the signature layers' goals; every step as written |
| 2026-12-30 | encryption-shape | cdf86b74d | test/module/signing/tamper/PropertyAddedAfterSigningFailsVerify.test.goal | 6 | 0 | 0 | 0 | `%signed.note%` where it said `!`; every step as written |
| 2026-12-30 | encryption-shape | 6e1a281ec | test/plan/own-names/app/type/file/ANoteOnAFile_NamesNobody.test.goal | 11 | 0 | 0 | 0 | a note about a file beside one put on it; every step as written |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/ALateMessageIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/AMessageSeenBeforeIsDecryptedOnError.test.goal | 22 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/AReadOrderSaysWhoSignedIt.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/AReadValueSaysItWasEncrypted.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/AWrongPassword.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/AfterTheSettingChanged.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/AnAnswerFromAGoalSaysSo.test.goal | 7 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/ReadTheOrder.goal | 2 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/SavedAndReadBackOpen.test.goal | 6 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/SavedToJsonItIsPlain.test.goal | 10 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/latebob/Send.goal | 5 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/decrypt/seenbob/Send.goal | 5 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/ADecimalComesBack.test.goal | 5 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/AnOrderComesBack.test.goal | 5 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/AnotherAlgorithmBySetting.test.goal | 6 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/AnotherAlgorithmOnTheStep.test.goal | 5 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/ForAKey.test.goal | 9 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/WithAKeyNamed.test.goal | 6 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/crypto/encrypt/WithAPassword.test.goal | 7 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/file/save/AChangedOrderStaysEncrypted.test.goal | 10 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/file/save/AReportHoldingAnEncryptedOrderIsOpen.test.goal | 12 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/file/save/EncryptionAskedOfAJsonStops.test.goal | 10 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/file/save/UseEncryption.test.goal | 6 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/file/save/UseEncryptionWithAKey.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/file/save/UseEncryptionWithAPassword.test.goal | 9 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/archive/AnArchivedKeyIsNotListed.test.goal | 6 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/create/AKeyIsCreatedUnderItsName.test.goal | 4 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/get/MyKeySavedForAFriend.test.goal | 7 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/list/TheAppsKeysAreListed.test.goal | 6 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/rename/ARenamedKeyIsTheSameKey.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/setDefault/TheKeySetIsTheDefault.test.goal | 8 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/key/unarchive/AnUnarchivedKeyIsListedAgain.test.goal | 7 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/AChangedMessageSentOnSaysOnlyWhoSentIt.test.goal | 12 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/AMessageSentOnSaysWhoWroteItAndWhoSentIt.test.goal | 12 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/ASignStepsContractAndEndArrive.test.goal | 13 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/AnOrderReadPastItsEndIsExpired.test.goal | 15 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/ThreePeopleSignOnePaper.test.goal | 23 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/bob/Send.goal | 3 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/bob/SendEnding.goal | 7 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/bob/SendSigned.goal | 4 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/carol/Change.goal | 4 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/carol/Forward.goal | 3 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/signers/anna/Sign.goal | 4 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/signers/bob/Sign.goal | 4 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/module/signing/sign/signers/carol/Sign.goal | 4 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | encryption | 68ef3fc39 | test/plan/encryption/start.goal | 39 | 0 | 0 | 0 | moved to the concept tree; the same actions as before at every step |
| 2026-12-31 | signature-bytes | 8aae416c5 | test/plan/signature-bytes/module/file/save/ASignedOrderKeepsItsNotes.test.goal | 11 | 0 | 0 | 0 | every step as written |
| 2026-12-31 | signature-bytes | 8aae416c5 | test/plan/signature-bytes/module/crypto/encrypt/ASignedOrderSavedEncryptedStillVerifies.test.goal | 8 | 0 | 0 | 0 | every step as written |
| 2026-12-31 | signature-bytes | 8aae416c5 | test/plan/signature-bytes/module/variable/set/ANoteOnALine.test.goal | 3 | 0 | 0 | 0 | every step as written |
| 2026-12-31 | signature-bytes | 8aae416c5 | test/plan/signature-bytes/start.goal | 3 | 0 | 0 | 0 | every step as written |
