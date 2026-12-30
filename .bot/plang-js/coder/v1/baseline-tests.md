# Baseline, commit 1976ce7ad, machine planghost

`./dev.sh test`: Modules 7231 / 1 failed, Types 1311 / 0, Wire 771 / 53 failed, Data 978 / 0, Generator 207 / 0, Runtime 1679 / 1 failed. No build errors.

- Modules: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`
- Runtime: `ALink_IsLeftAsItIs` (its own `msbuild failed`, with no message)
- Wire: the 53 of `PLang.Tests/Wire/js/plang/`

`./dev.sh ptest`: 567 total, 566 pass, 0 fail, 1 skipped.
