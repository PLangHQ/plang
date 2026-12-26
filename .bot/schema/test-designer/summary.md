# test-designer — schema — v2

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are the tests that
say what "done" is, written before the code. C# in `PLang.Tests/Modules/App/Modules/schema/` (classes `Schema*`),
`.../http/` and `.../builder/`; plang in `test/plan/schema/`. Stage 1's history: `tests.md`; stage 4's old tests:
`stage4.md`.

**State (7eab30bff, coder at f91328532):** every row of `test.md` is written, up to decision 143.

**Red, waiting for code:** stage 5 rows 23, 26, 27, 29 (kept), 30's null list, 31 (a kept value is a `dict` today);
stages 6 to 8; `S207a_ADefsName_AskedOfAKeptValue...`.

**Still to do:** when stage 5's second commit is in, run 23 to 31 and switch the part off once for 26 and 27 (they
apply parts; the architect asks every such row be seen red with the part off). Row 30's "a row nobody reads isn't
opened" has no test. Row 29 sees "looked at once" by changing the file, there being no count of looks.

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
not fail, a value refused and counted as nothing wrong). See each new row red once, and pair a negative assert with a
positive one.
