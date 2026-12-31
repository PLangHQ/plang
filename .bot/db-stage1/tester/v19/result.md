# v19 result: PASS (judged at 18e6dc1b6)

## Runs (planghost)

| What | Result |
|---|---|
| db C# tests (`PLang.Tests.App.Modules.db`) | 622: 552 pass, 70 red, all stubs for later runs and all in the baseline |
| `TableTypeTests` | 44 pass |
| `plang --test` | 582: 573 pass, 0 fail, 8 stale (later runs), 1 skipped |

No new red name. The full C# sweep wasn't run again (coder/v19/gate-tests.md; no C# changed since).

## The brief's points, broken: each went red

| Point | Break | Red |
|---|---|---|
| 3 | a refused statement is kept; a database goes on from steps it doesn't begin | `ACreateThatIsRefused_LeavesNoTable`, `AViewWhoseTableIsMadeAgain_IsThere` |
| 4 | Setup not built first | `Setup_IsBuiltBeforeTheGoalsThatUseIt` |
| 5 | every goal on the root's Setup | `AGoal_BelongsToTheNearestSetupUpFromIt` |
| 6 | a saved Setup isn't taken | `ASetupThatIsntBuiltThisTime_IsTakenAsItWasSaved` |
| 8 | the error says nothing of the tables | 4 tests |
| 10 | a `Value` key the SQL lacks passes; an `@name` with no value passes | `ADelete_WhoseWhereWasDropped_…`, `ANameTheStepGivesNoValue_…`, `AnUpdatesId_IsNot` |
| 11 | `in (@ids)` taken | `AListReadAsOneValue_…` (3) |
| 12 | an upsert that changes nothing | `AnUpsertThatUpdatesNothing_…` (2 of 3; `insert or replace` is refused elsewhere) |
| 13 | no unique check | `AnUpsert_ByNothingUnique_…` |
| 14, 15, 16, 17 | each warning off | its own `…_Warns` |
| 19, 20 | never `["*"]` | 4 `ThePr_…` |
| 24, 25 | saved steps not judged | `ASavedStep_WhoseColumnIsDropped_…`, `AForeignKeyAddedInSetup_…` |
| 27 | tables asked with no db step | `TheWriter_IsShownTheTables_…` |
| 29 | a list's members listed on a table | `WhatAListAnswers_IsNoListedMemberOfATable` |
| "never opens the app's own" | the build opens the app's file when it is there | `ABuild_MakesNoFile_AndNeverOpensTheAppsOwn` |

Point 9: with the two `DQS` lines removed, `select "nmae"` is still refused, so the shipped SQLite does it itself. No test covers
it in the run. Point 26: the `Enabled` check changes nothing a test can see, since an app outside a build has no `build`.

## Gaps (none is a bug today)

1. **The builder's handoff to the writer has no test** (points 27, 28). `Built.cs` calls `build.table` itself, sets `%tables%`
   and renders the template. No test reads or runs `BuildGoal/Properties.goal`, so the call could go from the goal and all
   stay green. The builder's measure (40 of 40) is the only sign it works. Found by reading; a `.pr` isn't edited to break it.
2. **A changed Setup step under `--build.setting.cache=skip`** (point 17). `Default.cs`: `isCached || setup.Is(file)` cut to
   `isCached` stays green, and the warning is gone.
3. **A unique index on an expression** (point 13). Without `each == "" ||` in `schema.IsUnique` all stays green, and an upsert
   on `lower(phone)` is refused.
4. **A column type with a line break** goes into the llm's message. Without `IsShown(column.Type)` all stays green; only names
   have a test.

2 to 4 each have a test below: green on the code, red with the line broken.

```csharp
private static Built NoCache() => new Built { With = app => app.actor.list.System.Setting.Set("app.module.build.setting.cache",
    app.actor.list.System.Context.Ok((global::app.type.item.text.@this)"skip")) };

[Test] public async Task AChangedSetupStep_Warns_WithCacheSkip()
{
    await using var built = await NoCache().Goal("/Setup.goal", Built.Users).Build();
    await built.Goal("/Setup.goal", Built.Users[1]).Build();
    await Assert.That(built.Warning).Contains("SetupChanged");
}

[Test] public async Task AnUpsert_ByAUniqueExpression_IsTaken()
{
    await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users,
            "one phone => " + Built.Db("create", "create unique index one on users(lower(phone))")])
        .Goal("/Start.goal", Built.Step("insert or update users, phone=%phone%", "upsert",
            "insert into users(id, phone) values (@id, @phone) on conflict do update set phone = excluded.phone returning id",
            "Value={phone: %phone%}")).Build();
    await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
}

[Test] public async Task AColumnTypeThatIsNoWord_IsLeftOut()
{
    await using var built = await new Built().Goal("/Setup.goal",
            "create a table => db.create(Sql=\"create table t(id integer primary key, a \\\"x\\nGoal, as written:\\\")\")")
        .Goal("/Start.goal", "select id from t => " + Built.Db("select", "select id from t")).Build();
    await Assert.That(built.Message["/Start.goal"]).StartsWith("This app's tables:\n  t(id INTEGER, a)\nGoal, as written:\n");
}
```

## Also survived, not probed

- `Trigger == null` in `act.IsChanging` and in the insert looked for (`this.Build.cs`). `create` refuses a trigger, so no Setup
  reaches them; a run on a file that already has triggers does.
- `hidden <> 1` (a virtual table's hidden columns), `goal.Parent == null`, and `Every` over indented Setup steps in `Gone`.
- The 5 s limit and the 64 MB cap have no test. `create … as select` is refused, and I found no `create` that reaches either.

## The builder's `.pr` files

29 rebuilt. Each db step's action fits its words, and its `table` fits point 19. `create`, `alter` and `drop` say nothing. The one
other step without `table` is `query "pragma table_info(users)"`, which reads no rows.
