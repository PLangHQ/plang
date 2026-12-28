# tester v1 — FAIL: reads in parallel still run out of memory (c15c00334)

## Full gate: clean but for the known
C# 11,082 run (Modules 6436, Types 1112, Wire 698, Data 986, Generator 205, Runtime 1645), 1 red:
`ATeachingFileThatCantBeRead…` (root). plang 437: 436 pass, 1 skipped.

## 400 reads of a 1 MB file, looked into, 1 GB cap
- One at a time: fixed. Done, peak 133 MB.
- In parallel (cpu 8, `program/Start.goal`): **out of memory**. Peak at 100 / 200 / 300 reads: 558 / 989 / 1,091 MB,
  about 4.5 MB a read, as before the fix. 300 finished, 400 did not.
- The same with each task setting `%seen%` to 0 before it ends: 557 / 961 MB / out of memory at 400. So the program's
  variables don't hold it.
- 400 in parallel never looked into: 82 MB.
What holds it was not found.

## Reads beside appends, saves and copies
3 runs of 1,000 reads: 0 bad, 0 errors. Speed as `json-append`, run alternately: 3.1, 3.1, 4.6 s there; 3.1, 4.2,
3.5 s here (loaded machine).

## Not run
Live llm, faults, coverage.
