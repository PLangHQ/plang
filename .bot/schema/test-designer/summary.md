# test-designer — schema — v2

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are the tests that
say what "done" is, written before the code. C# in `PLang.Tests/Modules/App/Modules/schema/` (classes `Schema*`),
`.../http/` and `.../builder/`; plang in `test/plan/schema/`. Stage 1's history: `tests.md`; stage 4's old tests:
`stage4.md`.

**State (6709ed342):** every row of `test.md` is written up to decision 162, except 34.

**Stage 5:** `SchemaStoredTests` 343/0 on d7a2e2640, row 31's two long runs green. Stages 6 and 7 had red rows at
the last full namespace run (not run since).

**Row 34 is not written:** a value made of a schema drops a signature, never kept too.

**Row 41 (163):** `Modules/.../variable/TypedListAsTests`, 55/55 on c0fcec0bd. Wrong rows after the store are not
asked: the read fails with "Data hash does not match signed hash" (backlog).

**Row 42 (166):** `Modules/.../variable/GoalListVisibilityTests`, 4 of 5 red on 0e2a2af56. The plang test
`test/plan/schema/app/goal/list/SetVisibilityIsReadBack.test.goal` is not built yet (no TypeSafe key in this
container; asked plang-builder). A program lists goals by the setting with `%!app.goal.list.all%`.

**A test that keeps a value in the store** needs `[Before(Test)] => AsOneTest()`, or `Another()` opens a different,
empty store and every read is empty. I left it out of row 41 and reported two faults plang doesn't have.

**Row 35, taken at 05f650885** (bytes a row / ms of 10,000, load ~18, so the ms are rough): list of dict once
18008/1196, twice 32894/1459, [0].id+note 3128/193, sort 13840/653, json 6937/349; list of order 22076/1252,
43133/3011, 1032/172, 17524/2346, 10371/1265.

**Stages 6, 7 and 8 (to decision 178).**
- Stages 6 and 7: `SchemaLlmTests`, 95 cases, 12 red at the last run: stage 7 (S713-S715, S717) and S619.
  `SchemaEventTests`, 10 cases, 7 red until the coder builds decision 175.
- Stage 8: `builder/SchemaBuildTests` (rows 1-13, 19 of 36 red) and `schema/SchemaBuiltGoalTests` (row 15, 4 of 7
  red, its controls green). P33 is `condition/if/IsItsSchemaInACalledGoal`.
- Row 14 has no test: it measures what a real model answers over 20 builds (asked of the architect).
- Row 53 (schema names shown to the LLM that builds) waits for Ingi.
- Plang tests whose `.pr` was asked of the builder: `app/type/dict/on/create/AReviewIsADict`,
  `module/llm/query/ASecretsAllowedValueIsNotSent` and `ATypeMisspeltIsNotFreeWords`.

**Stage 5 rows 43, 44 (180).** `SchemaSelfAskingTests` (S543) and `SchemaRuleOverRandomTests` (S544). A stack
overflow ends a process, so each runs through `SchemaFixture.Alone<T>`: the outer test is run, the inner is Explicit.

**Still without a test (stage 5):** row 30's "a row nobody reads isn't opened".

**Parts off, seen red:** row 29 with both caches off (the schema's `_opened` and the holder's `_type`; either alone
stays green); row 38 with `then` off (16/16); row 37 with the holder keeping the value read from its slice (4/4). Row
37 does not see a second copy of a value, only the value held (the architect knows, 161).

**Time limits (162):** a limit sits well between what a right run takes in a loaded full run and what the fault takes,
never near either.

**Rows 45 to 47** (`SchemaSharedTests`): a file's type says the same after a value was checked, 50 checks at once
answer as one does alone, and a tree too deep is refused as too deep, as values and as the json text a request brings
(64 levels read, 65 not). A refused file is never an answer unless the row expects it; random runs whose files name
themselves count the refused ones (16 to 19 of 60) and fail at half. A type that is directly a list of itself is refused
(81), so row 43's lists are fields. Row 46's random half sees the old fault (before `2eb8bb5dc`) only as "Collection
was modified", not as a changed type; the coder's two-deep shape didn't write either.

**Stage 8, rows 16 to 19** (`builder/SchemaBuildTests`, `SchemaErrorWordsTests`, 189): red until stage 8 is built, apart
from row 16's two ifs and schema set from another variable, row 17's option case, and the plain dict of row 19. A step
that starts with spaces in `Goals` is written indented.

**Stage 8, rows 20 to 22** (`SchemaBuildTests`, `SchemaNamesTests`): row 20 green as written, row 21's "builds" and row
22 red until built. Owed to the architect: once the schema-names line is in, diff the writer's whole request (both
messages) of an app with no schema file, before and after; the pinned test covers only the user message.

**Rows 24 to 27** (`SchemaDataTests`, 197): a step's inner work leaves `%!data%`. Red when written, but for the signed
request. In a test, `/…` is the app's root and `//…` the machine's path.

**Reported, not ruled:** a text holding a json array, made `list` of `dict`, succeeds with one row that is the error; a
step literal `{type: {name: "number"}, value: "1"}` inside a list fails to be read.

**Random tests** (`SchemaRuleOverRandomTests`): 8o, 8p, 12z, 12aa, 31. The four `*_Long` ones are Explicit; to ask other
files change `LongSeed`, and don't commit it. They let through a `SchemaInvalid`, a `ValidationError` and, for a write,
a `VariableNotFound`; any other error is red. `Stops` in `SchemaFixture` refuses a `ServiceError` too.

**Example of a row:**
```csharp
await Made("{card: {number: \"4\"}}", "pay.schema.json");
await Kept(place);                       // the store, or a snapshot
await ReadsEmpty("back.holder");
```

**What I got wrong, to not repeat:** tests green for nothing (a part that never applied, a `DoesNotContain` that could
not fail, a value refused and counted as nothing wrong); a plang bug reported that was my helper's `ToString()`
(`Text` asks `Letters` now). See each new row red once, pair a negative assert with a positive one, and see a finding
at a real output. No test pins the whole
process's memory: pin that the thing is let go, with a weak reference.

**Stage 8, rows 22 to 37 (to decision 222), at b7e3220e8.**
- Files: `builder/SchemaBuildTests` (rows 29, 31-33: S829, S831-S833), `builder/SchemaNamesTests` (22),
  `builder/SchemaChainBuildTests` + `schema/SchemaChainTests` (34), `Runtime .../MatchTests` (35),
  `Runtime .../ScopeTests` (30, 36), `schema/SchemaSelfTests` (37), `builder/BuiltGoalWalkTests` (the walk, from
  codeanalyzer v32), plang `test/module/variable/set/AddATextToAText.test.goal` (35).
- Green: 29, 30, 33-36, the walk. Red: 31 and 32 (5 cases), 37 (not/if/anyOf end the process, allOf takes the
  value), 22's seven names that aren't to be told (the builder's template).
- A case that can end the process runs in its own through `SchemaFixture.Alone<T>(..., which:)`; `Case` names it.
- Row 37: 55 `anyOf`/`allOf` in each other can't be written in a file (two json levels each), so those use 30.
  A schema names itself by its file name (`"$ref": "#"` is refused).
- Don't name a test's file for the word the test looks for in the error (`deep.schema.json` / "deep").

**Row 38 (225-227), at 680c1c10a.** `schema/SchemaUncheckedTests` (23, 4 red: the two fields a part names, out of
stack, take a deep value and a wrong deep one) and the llm's three in `SchemaLlmTests` (green, not seen red). "Out of
stack" is made certain with a 512 KB thread, each case in its own process. Reading a file goes on on another thread, so
a small stack doesn't reach its check. Row 22's escape, U+200B and tag names wait for the builder's filter.

**Rows 40, 38's sweep, S219 (230-233), at 8253ee6b8.** All green.
- A test on running out of stack hangs on the frames of the build (Debug or Release). What guards the parted write is
  `SchemaUncheckedTests.S838_Sweep_Inside` (nine shapes, none taken); the small-stack cases show the process lives.
- Row 40: not seen red with any part off: (e), and `Index.Of`'s list check (no path found where it changes the answer).
  `Hop.Field`'s `IsAddress` has no case: the build's walk is a new context holding only what the steps set.

**The cuts and mends (241, 242), at 16d6702a6.** Before, after, seen red with what.

| What | Before | After | Red with |
|---|---|---|---|
| S525a depths | ~25 s a case, ~591 s of test time | 12 depths, one app each, ~6 s wall | `Pasted` 64 and 1000 in `kind/json/source.cs` (24/24, before and after). The writer's `Nesting` reds nothing, even at all 70 depths |
| S834 | 39 s alone, 30 child processes | 16 s, 4 processes; all ways at 100, a few at 2,000 | `Reach` guard off in `serializer/Reader.cs` (39 cases) |
| S822 | 11 + 2 cases | one test, one app | the template's hidden+size filter off; the character filter off |
| S529 | 10,000 kept orders | 1,000 | address `_opened ??=` made `_opened =` |
| S239 | | http body carries `%form!type%` | |
| S308o, S308p | 150 files | 60 | with S531, S212aa, S544: "not looked at again with parts" (5 fail, the same after); S308p: "a write takes the first answer" |
| S531 options, S531 read back | 150 files, 60 files | 60, and 25 plus numbers 50 and 54 | the same two |
| S219a whole numbers | least 0.25, timed out under load | least 2.5 | the long's own hash in `number/this.Equality.cs` |
| S219b dates | one hash, ~11,000 | two hashes' worth, ~22,000 each | `HashCode.Combine` in `datetime/this.cs` |
| S59 | +24 on measured bytes | 772, 4044, 3507 (Debug), between the two states | one object a field: read 784, write 4056, rows 3530 |
| S838 sweep | 34/44/54 `not` by 30/45/58 | 40..55 by 45/58, and the refusal says too deep or names the bottom | 221's answer back in `Fit`: 3 of 3 in Debug and Release, at (40, 45), which says `f.next is what it may not be` |
| Time limits that never finish | 5 to 20 s | 60 s | not re-run red: only the room changed |

S212z, S212aa, S546, S544, S531_EachTypeAValueHas stay at 150: fewer files lost a mutation (S212aa's first is at 119).
The four kept-and-sent tests are in `test/plan/schema/start.goal`; the builder built it, 46/46 (91442c27c).

**Open:** the schema tests alone are to take 45 to 50 s. Measured 126 s and 123 s with the tester's gate on the
machine (load up to 42), so not yet measured fairly.
