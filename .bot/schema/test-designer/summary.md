# test-designer — schema — v2

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are the tests that
say what "done" is, written before the code. C# in `PLang.Tests/Modules/App/Modules/schema/` (classes `Schema*`),
`.../http/` and `.../builder/`; plang in `test/plan/schema/`. Stage 1's history: `tests.md`; stage 4's old tests:
`stage4.md`.

**State (6709ed342):** every row of `test.md` is written up to decision 162, except 34.

**Stage 5:** `SchemaStoredTests` 343/0 on d7a2e2640, row 31's two long runs green. Stages 6 and 7 had red rows at
the last full namespace run (not run since).

**Row 34 is not written:** a value made of a schema drops a signature, never kept too.

**Row 41 (163):** `Modules/.../variable/TypedListAsTests`, 44 of 66 red on 70999e672 (waiting for the coder). The
codeanalyzer v25 one-line `Entry` fix makes rows read but drops the list's row kind, and the test catches that.

**Still to do:** row 35's numbers, when the machine's load is low (before the third commit, bytes a row / ms of
10,000: list of dict once 18835/2396, twice 34546/3082, [0].id+note 3131/378, sort 14261/1112, json 7344/1064; list of
order 33727/6975, 55122/5391, 12107/1713, 28647/3076, 21481/1906). Row 30's "a row nobody reads isn't opened" has no
test.

**Parts off, seen red:** row 29 with both caches off (the schema's `_opened` and the holder's `_type`; either alone
stays green); row 38 with `then` off (16/16); row 37 with the holder keeping the value read from its slice (4/4). Row
37 does not see a second copy of a value, only the value held (the architect knows, 161).

**Time limits (162):** a limit sits well between what a right run takes in a loaded full run and what the fault takes,
never near either.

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
