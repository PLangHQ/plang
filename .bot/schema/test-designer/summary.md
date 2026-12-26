# test-designer — schema — v2

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are the tests that
say what "done" is, written before the code. C# in `PLang.Tests/Modules/App/Modules/schema/` (classes `Schema*`),
`.../http/` and `.../builder/`; plang in `test/plan/schema/`. Stage 1's history: `tests.md`; stage 4's old tests:
`stage4.md`.

**State (277bda710, coder at f8deac430):** every row of `test.md` is written, up to decision 150.

**Red in stage 5, waiting for the third commit:** S516, S529's 10,000 orders, S531's two seeds of `list<dict>`,
S526a (26a, 12 cases), S526's third case (26), S533 (33, 36 cases), S532 `as image` (32), S514 `UnderAnyOf` and S308w
(8w). Stages 6 to 8 are red too.

**Still to do:** when the third commit is in, run stage 5 again and switch the once-only part off for row 29's
`S529_WhichPartsApply...` (green today, since a kept row doesn't ask the whole yet). Row 30's "a row nobody reads isn't
opened" has no test.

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
