# tester v1 — FAIL: a read during appends sees half a row (head 12b1d52a0)

The architect's four checks, on the built binary, formal programs, no llm. The full suite was not run (the coder's stands).

## 1. Reading while others append — BLOCKING
`program/Start.goal` (600 parallel appends of a 2 KB row, 4,000 parallel reads; `pad.txt` holds 2,000 characters).
Reads that failed as bad JSON: 120 of 2,959; under a 2 GB cap 49 of 2,740 and 55 of 470. None of these runs reached
4,000 reads: memory (below). The error names no file (`failed to read %% as item/json`; not blocking).
The coder is making a whole read wait for the file's lock (decision 9). Rerun wanted: 0 bad reads.

## 2. A big file — holds
| orders.json | one append, whole program (3 runs) | peak memory |
|---|---|---|
| 928 B | 1.3 to 1.8 s | 71 MB |
| 204 MB | 1.6 to 2.2 s | 70 to 71 MB |

## 3. Two apps, one file
- App and sub app, the file by its name, a linked file and a linked folder, 4 x 300 appends, 5 runs: every row there,
  the link still a link. The two apps' rows alternate (280 and 341 switches), so they overlapped.
- A hard link (not blocking, backlog): two names, two locks. The file is left invalid JSON, 3 of 3 runs, and the next
  append says so.

## 4. The seven plang tests — hold
7 of 7 pass; each says what its name says and its `.pr` holds the step's action.

## Memory (not blocking, not this branch)
A read that looks inside a JSON file keeps about 4.5 MB per 1 MB file for the whole run. 1 GB cap, 100 / 400 reads:
parallel 544 MB / out of memory, one at a time 518 MB / out of memory; runtime2 4aee30b31 the same. Reads that never look
inside: 74 MB. Appends alone are flat (2,000 appends: 104 MB). What holds it was not found.

My first run had no memory limit and reached 10 GB on the shared machine. Runs since are capped.

## Not run
Faults, coverage, the parallel test with the lock removed, two names that differ only in case.
