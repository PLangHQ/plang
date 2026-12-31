# test-designer: webserver

**Version:** v4, the tests for stage 7 (long running). v1 was stage 2, v2 stage 4, v3 stage 6.

## What this is
A server that stays up: its `on start` goal is taken again when it changes, it counts what it answers, and only so many requests run at once (`brief-tests-7.md`).

## What was done
- Three plang tests: `metric/CountsAndTimes`, `setting/APageSeesIt`, `setting/Concurrent` (new in the index). No `.pr`: they are the builder's. `TwoRequestsOneRun` is left out, said so in the index.
- Rows 109 to 138 as stubs (`test-plan.md` says where). The four new classes were built and run: all 71 cases fail. No full sweep; the plang tests weren't run.

## To know
- `CountsAndTimes` waits 1 s before reading: a request is counted after its answer has left, and a plang goal has nothing to wait on for that.
- `Concurrent` asks its second request from the stream handler of the first, so the first is known to be running.

## Code example
```plang
- get http://127.0.0.1:%server.port%/slow, stream as bytes, on stream call PartArrived
- read 'second.txt', write to %second%
- assert %second% equals "503"
```

## Next
Coder for stage 7; then the builder builds the `.pr` files.
