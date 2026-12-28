# tester v2 — PASS (3a3302a61)

400 reads of a 1 MB file side by side, `%seen%` and `%c%` left as they are, 1 GB cap: peak 181 / 223 / 254 MB at
100 / 200 / 400. One at a time, 400: 134 MB.

`./dev.sh full`: C# 11,085 run (Modules 6439, Types 1112, Wire 698, Data 986, Generator 205, Runtime 1645), 1 red:
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root). plang 437: 436 pass, 1 skipped.
llm live: 437, 436 pass, 1 skipped. The key is in neither log.

Not run: faults, coverage.
