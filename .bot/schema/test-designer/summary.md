# test-designer — schema — v2

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are the tests that
say what "done" is, written before the code. C# in `PLang.Tests/Modules/App/Modules/schema/` (classes `Schema*`),
`.../http/` and `.../builder/`; plang in `test/plan/schema/`. Stage 1's history: `tests.md`; stage 4's old tests:
`stage4.md`.

**State (bb4e8a3d6):** every row of `test.md` is written up to decision 153, except 34.

**Red in stage 5:** S516 and S537 (a row holds its whole list), waiting for the third commit; S531_OverRandomFiles
(seeds 20261248, 20261276, 20261280: a kept value goes on at a name the never-kept one stops on; sent to the
architect). Stages 6 to 8 are red too.

**Row 34 is not written:** a value made of a schema drops a signature, never kept too.

**Still to do:** run stage 5 again when the third commit is in, and the two long runs of row 31 once it is green. Row
30's "a row nobody reads isn't opened" has no test. Row 29's once-only is seen red only with both caches off: the
address's `_opened` and the holder's `_type`.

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
at a real output.
