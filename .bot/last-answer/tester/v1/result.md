# tester v1 — FAIL on one false green (head 2038edf47)

The architect's three checks. Not the whole gate.

## 1. plang suite
420 tests: 419 passed, 0 failed, 1 skipped (recorded llm answers, 10 s).

## 2. Guards removed (all reverted)

| Guard removed | Red |
|---|---|
| row 35: the look before sqlite, a DLL load, the browser, the screen, the sandbox | 5 of 5, each its own test |
| rows 36 to 39 | 4 of 4, each its own test |
| the goal frame keeps `!data` (`call/goal/this.cs`, `Keeper`) | 3 (Modules); plang suite stays green |
| the private slot (`call/this.cs`, `IsAnswer`) | 7 (Modules) |
| a write reads before it holds the stream | 1 (`StreamWriteTests`), and row 25's app hangs |
| build: `%!data%` first in a block | 5 |
| build: a calculation nothing uses | 6 |
| build: assert of a written value (all four) | **0** |

Row 35's five were removed in one build, rows 36 to 38 in another, and the write and build faults in one: each has a
test of its own.

## 3. Row 25 for real
A copy of `output/write/asked/A`, run with `plang Start`: it asks, the handler writes its line, `true`, exit 0.

## Finding 1 (major, false green)
`AnAssertOfAValueWrittenInTheStep_IsRefused` passes with every assert's `Build()` answering Ok. Its fake decider picks
`assert.equals`, so the first answer is refused for disagreeing with the pick, not by `Unvarying`.
Fix, in `DataBuildTests.cs` after the `IsFalse`: `await Assert.That(_requests[1]).Contains("written in the step");`
Tried: green on the code as it is, red with `isTrue`'s check removed.

## Finding 2 (minor)
The plang tests of `test/plan/last-answer` leave untracked files after every run: `a.txt`, `b.txt`, `answered.txt`,
`properties.txt`, `kept.txt`, `written.txt`, `failure.txt`, `retry/`. None makes a test pass falsely (each test deletes
or writes its file first).

## Not run
The whole C# gate, live llm, coverage: after Ingi's three answers. Known red seen: three `Key` rows and
`ATeachingFileThatCantBeRead` (root).
