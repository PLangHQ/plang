# tester v1 — FAIL: 8 new reds (4ffbb758d)

## Full gate
C# 11,126 run (Modules 6475, Types 1112, Wire 698, Data 986, Generator 205, Runtime 1650), 10 red.
plang 443: 442 pass, 1 skipped. llm live: the same. The key is in neither log.

New against runtime2 (288a7d819, whose tree passed the gate as read-memory):
- `SensitiveLeavingTests.ACallToAStartedPlang_WithASecret_Stops_AndSendsNothing` x4: `AllowMissing` for
  `call %container.goal["Question"]%`.
- `PlatformStoryProbeTests.H1_ACallByVariable_NamesOnlyWhatTheMakersListFinds` and `H2_…UploadsFolder…`: `AllowMissing`.
- `ItemsHoldNoContextTests.NoItem_DeclaresAContextFieldOrProperty`: `app.goal.pattern.this._context` (dad2141c7).

The first six are tests that call by a variable with no list. Whether the test or the rule is wrong for them
(a parent picking a goal of its own container) is the coder's and architect's call.

Also red, not the branch: `ATeachingFileThatCantBeRead…` (root); `S212ad_Twelve…` and `S219b_Doubles…` (time limits,
load 37-66; alone 12/12 and 27/27).

## The developer's three cases (built and run; formal steps)
- no list: the build warns `AllowMissing`, the run stops with it, and it says what to write. Holds.
- `allow /shop/*`: the goal in the folder runs; a private goal in the same file and a goal off the list stop with
  `GoalNotAllowed`. Holds.
- `allow %names%`: the build warns `AllowNotWritten`, the run stops with it. Holds.

Not run: steps written in words (the builder needs a TypeSafe decider key I don't have). Faults, coverage.
