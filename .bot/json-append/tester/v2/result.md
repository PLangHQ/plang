# tester v2 — PASS (228955cf0)

## Reads beside writes
3 runs of 1,000 reads beside 300 appends, 60 saves and 60 copies onto the file: 3,000 good reads, 0 errors. Peak 451 MB
under a 1 GB cap. The same program on 12b1d52a0 failed with 72, 49 and 105 errors.

## `./dev.sh full`
C# 11,065 run (Modules 6419, Types 1112, Wire 698, Data 986, Generator 205, Runtime 1645), 1 red:
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root). plang 437: 436 pass, 1 skipped.

## Not run
Live llm, faults, coverage.
