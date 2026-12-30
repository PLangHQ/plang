# tester v32: run 9 (code 7724b6c6f, judged at c036bf41e) — FAIL, tests only

planghost (i5-11300H, 8 cpus). No production fault found.

## Run

- db C# tests on a clean build: 916, 914 green, 10 times in a row (load 26 to 37), 0 new red. The 2 red are the stubs in the baseline.
- Full C# and plang suites not rerun: `coder/v32/gate-tests.md` on 7724b6c6f (12,926 C#, 3 red, all old; plang 582: 573 pass, 0 fail,
  1 skipped, 8 stale). Only `.bot/` changed since.
- No coverage.json: the mutations say more about what is guarded.
- No plang test: run 10's, by the brief. `plang build` not run with keys.

## Mutations: 74, of which 61 red

Red, among them every one the brief names: a `set` under an `if` taken as run; a table-in-two warning when the step names one; the kept
count after a delete and a name only read by; one of the 64 used since. Also the order, the setup-goal checks, saved steps, `like`, the
joins, the upsert's new id and its transaction, the row ids, and most of the build's refusals.

The 13 that stayed green:

| Break (`source/list/build/this.cs` unless said) | Finding |
|---|---|
| `Union` answers the first data source's touch alone | 1 |
| the `ISetup` outside refusal on a named source (a step of Setup creating on another) | 2 |
| `Setup` taken as a setup goal | 3 |
| `IsShown` for a data source's name | 4 |
| no exemption for a step with a body in a setup goal | 5 |
| `written.UnionWith(Bound(..))` gone | 6 |
| `_none` fixed to `plang_none` (`schema/this.cs`) | 7 |
| `Over`: `_over` not carried (`code/sqlite/list/this.cs`) | 8 |
| `_count++` also when another was first; `_count--` also when nothing was removed (same file) | 8 |
| `Made()` keeps refused data sources | none: only changes messages beside a build that already stops |
| `source.Database(..)` gone from `Validate(db.Source)` | none: an unknown kind still stops the build |
| `Table = null` gone for a database nobody made (`this.Build.cs`) | none: its table list is empty either way, by reading |

## Findings

1. **major, false green.** `OnTwo_ThePr_SaysWhatIsTouchedInEither` (point 11). `data`'s delete cascades into `orders`, so its touch alone
   is already the whole expected answer. Green with the union gone.
2. **major.** A step of `Setup` that says `create table …, in data source shop` is refused (point 5), and no test says so.
3. **minor.** `create data source shop, setup goal Setup` is refused, no test.
4. **minor.** Point 12, security's item: a data source name that isn't shown (over 64) has no test.
5. **minor.** A setup goal's `if` with a db step under it builds, no test: without the exemption the build would refuse it.
6. **minor.** In a setup goal, a variable an earlier action of the same step wrote is read: no test.
7. **minor.** Point 26 (`plang_none`) has no test.
8. **minor, no test written.** The open-databases count when two come first, or one is forgotten twice, and the carried `_over`:
   asserting `_count == Count` at the end of `ManyWhoComeFirst_SetItUpOnce` covers part of it.

Also **minor, older (run 8):** two timing tests went red while I ran two db suites at once (load about 80):
`WhenAllAreInUse_AllStay_…` (29 of 75 runs; it expects all three to be open 400 ms after they start; alone 100 of 100 green) and
`AfterTheCalledGoalIsCancelled_TheCallerIsOnItsOwn` (1). Neither red on the clean runs.

## The tests for 1 to 7

All green on the code, each red with its line broken. For `BuildSourceTests` (`Sale` is its own).

```csharp
// 1: what the other data source alone touches is in the .pr too
[Test] public async Task OnTwo_ThePr_SaysWhatOnlyTheSecondTouches()
{
    var users = Built.Create("users", "create table users(id integer primary key)");
    await using var built = await new Built().Goal("/Setup.goal", users, Built.Source("shop", "ShopTables"))
        .Goal("/ShopTables.goal", users, Built.Create("log", "create table log(id integer primary key, user integer references users(id) on delete cascade)"))
        .Goal("/Start.goal", "delete the user %id% => " + Built.Db("delete", "delete from users where id = @id", "Value={id: %id%}")).Build();

    await Assert.That(built.Why("/Start.goal")).IsEqualTo("");
    await Assert.That(built.Touches("/Start.goal")).Contains("\"log\"");
}

// 2
[Test] public async Task ACreateOfSetup_OnAnotherDataSource_StopsTheBuild()
{
    await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "ShopTables"),
            "create table x, in data source shop => db.create(Sql=\"create table x(id integer primary key)\", Source=\"shop\")")
        .Goal("/ShopTables.goal", Sale).Build();

    await Assert.That(built.Why("/Setup.goal")).Contains("by a step of its own");
}

// 3
[Test] public async Task SetupAsASetupGoal_StopsTheBuild()
{
    await using var built = await new Built().Goal("/Setup.goal", Built.Source("shop", "Setup")).Build();

    await Assert.That(built.Why("/Setup.goal")).Contains("Setup can't be the setup goal");
}

// 4
[Test] public async Task ADataSourceNameTooLong_IsLeftOutOfWhatTheWriterIsShown()
{
    var name = string.Join("/", Enumerable.Repeat("abcdefghij", 7));
    await using var built = await new Built().Goal("/Setup.goal", [.. Built.Users, Built.Source(name, "ShopTables")]).Goal("/ShopTables.goal", Sale)
        .Goal("/Start.goal", Name).Build();

    await Assert.That(built.Why("/Setup.goal")).IsEqualTo("");
    await Assert.That(built.Message["/Start.goal"]).DoesNotContain("abcdefghij");
}

// 5
[Test] public async Task AnIfWithADbStepUnderIt_InASetupGoal_IsTaken()
{
    await using var built = await Built.Shop("users/%user.id%", Sale, "if %user.id% is 1 => condition.if(Left=%user.id%, Operator=\"==\", Right=1)",
        "    add a sale => " + Built.Db("insert", "insert into sale(id) values (@id)")).Build();

    await Assert.That(built.Why("/ShopTables.goal")).IsEqualTo("");
}

// 6
[Test] public async Task WhatAnEarlierActionOfTheStepWrote_IsReadInASetupGoal()
{
    await using var built = await Built.Shop("shop", Sale, "read the ids to %rows%, add one with price %rows% => " + Built.Db("select", "select id from sale")
        + "; variable.set(Name=%rows%, Value=%!data%); " + Built.Db("insert", "insert into sale(id, price) values (@id, @price)", "Value={price: %rows%}")).Build();

    await Assert.That(built.Why("/ShopTables.goal")).IsEqualTo("");
}

// 7
[Test] public async Task AColumnNamedPlangNone_IsStillJudged()
{
    await using var built = await new Built().Goal("/Setup.goal", "t => db.create(Sql=\"create table t(id integer primary key, plang_none text, b text unique)\")")
        .Goal("/Start.goal", Built.Step("insert or update t, plang_none=%a%", "upsert",
            "insert into t(id, plang_none) values (@id, @plang_none) on conflict do update set plang_none = excluded.plang_none returning id", "Value={plang_none: %a%}")).Build();

    await Assert.That(built.Why("/Start.goal")).Contains("Nothing the SQL names is unique");
}
```

The brief's "What the developer sees" (`AddOrder` reading `products`) I ran as a probe: the build stops and says `in data source data`.
