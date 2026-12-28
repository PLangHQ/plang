# Baseline, f72be030e (clean tree, run as root)

C# (`./dev.sh test --force`): Modules 6697, 1 failed; Types 1112, Wire 698, Data 987, Generator 205, Runtime 1650, all green.
Red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red as root, known).

PLang (`./dev.sh ptest`): 467 total, 466 pass, 0 fail, 0 timeout, 0 stale, 1 skipped (`/app/type/duration/DurationPartsAndCompare`).
