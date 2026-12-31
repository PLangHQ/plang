# tester v27: db-stage1 run 7, judged at 50605c741: FAIL (two missing tests, no bug)

planghost. The db C# namespace: 738 cases, 20 red, all stubs for run 8 and stage 3. The full suite was not rerun: the coder's
gate on 4d094ad1b stands (only `.bot/` after it), and its one non-stub red is in the baseline.

## Findings

The code does what the plan says in both. No test would notice if it stopped.

### 1. major, false green: a goal called in parallel on another actor (point 15)

`source/list/this.cs`, in `Of(context)`: `parent.Actor != context.Actor` removed. All tests stay green, with
`AGoalCalledOnAnotherActor_IsOnData` among them. A call that isn't parallel gets an empty call stack on the other actor, so the
walk ends before the guard. Only `in parallel` carries the caller's frames across. Without the guard system's `insert` goes to
user 1's database.

Test, in `DataSourceStackTests`, red without the guard and green with it:

```csharp
[Test] public async Task AGoalCalledInParallelOnAnotherActor_IsOnData()
{
    await using var program = await Program.WithUsers();
    await program.Goal("/Log.goal", Line("system"));

    await (await program.Run(Is(1), On(User), Order("hat"),
        Do("goal", "call", ("Name", "/Log"), ("Actor", "system"), ("Parallel", true)), Sleep(1000), Line("own"))).IsSuccess();

    await Assert.That(program.Ask(Lines)).IsEqualTo("system");
    await Assert.That(program.Ask("users/1", Lines)).IsEqualTo("own");
}
```

(A task to wait for would be better than the sleep.)

### 2. major, missing: a step under a setup that names the database being set up (point 24)

`Running` (`source/list/this.cs`) made to return `source` as it got it: all 738 as before. The one event test,
`AnEventsWriteWhileItIsSetUp_IsPartOfIt`, has a step that names nothing, which finds the setup's run on the stack by itself.
`Running` is only for a step that names it, and then:

- a setup goal's step `insert … in data source users/%user.id%` stops with `SetupOutside`
- an event's goal that names it stops with `DatabaseBusy` after 5 s

Tests, in `DataSourceSetupTests`, both red without `Running` and green with it:

```csharp
[Test, Timeout(30_000)] public async Task AnEventsWriteThatNamesIt_IsPartOfIt(CancellationToken stop)
{
    await using var program = await Program.WithUsers(Create(Log), Line("setup"));
    await program.Goal("/Log.goal", In("users/5", Line("event")));
    await program.AfterEachStep("/Log");

    await (await program.Run(In("users/5", Line("own")))).IsSuccess();
}

[Test] public async Task ASetupGoalsStep_MayNameItsOwnDatabase()
{
    await using var program = await Program.WithUsers(Create(Log), In("users/5", Line("setup")));
    await (await program.Run(In("users/5", Line("own")))).IsSuccess();
}
```

## Each point broken: red

| Point | Broken | Red (one of them) |
|---|---|---|
| 2 | made outside Setup | `CreateDataSource_OutsideSetup_IsRefused` |
| 3 | no `Meets` check | `TwoThatCouldBeOneDatabase_AreRefused` |
| 4 | the list not updated after `create` | 150 and more |
| 4 | a sub app always has its maker's | `ASubAppInItsOwnFolder_RunsItsSetup` |
| 5 | empty, `.` and `..` parts let in | `ANameThatIsNone_IsRefused` |
| 6 | written parts in their own case | `ADataSourceName_IsLowerCase` |
| 7 | 65 characters | `ALongerId_Stops(65)` |
| 8 | device names uncoded | `ADeviceName_IsWrittenInTheCodeForm` |
| 9 | a variable in the path | `ADataSourceThatCantBe_IsRefused` |
| 10 | what is set before what the step says | `AnEventsGoal_SayingInDataSourceData_WritesInTheMainOne` |
| 11 | `set` on the goal's frame alone | `ALoopSideBySide_EachItemIsOnItsOwn` |
| 12 | the place ignored | `AParallelCall_KeepsWhatItWasCalledWith` |
| 13 | the walk makes `property` | `LookingForOne_MakesNoPropertyOnAnyFrame` |
| 15 | no event's goal rule | 12 `AnEventsGoal…` |
| 16 | `set` in Setup | `SetDataSource_InSetup_IsRefused_AndSaysWhatToWrite` |
| 17 | the app alone as the key | 100 and more |
| 18 | a linked folder | `AUsersFolderThatIsALink_IsRefused` |
| 19 | a path as written, not lower case | `AFileWithACapital_Stops_…` |
| 20 | plang makes somebody else's | `WithNoSetupGoal_ItIsNeverMade_…` |
| 21 | no limit; one in use closed | `MoreUsersThanAreOpenAtOnce_AllRowsAreThere` |
| 22 | a select doesn't set up | `AStepAddedLater_RunsBeforeTheFirstThatUsesIt` |
| 23 | no transaction | `ItIsSavedWhole_WithADropInTheMiddle` |
| 25 | others create there | `OnlyItsOwnStepsMakeTables` |
| 26 | the caller's variables | `TheSetupGoalsVariable_IsTheNamesValue_NeverTheSignedInUsers` |
| 27 | waits 60 s; no look for the mark inside the transaction | `APoolHeldByOthers_StopsWithAnError`, `TwoFirstWritesAtOnce_MakeOneDatabase` |
| 28 | a failed setup counts as done | `AFailingStepInAUsersSetupGoal_SavesNothing_AndIsTriedAgain` |
| 29 | the database in memory kept | `TwoReadsAtOnce_OfDatabasesThatArentThere_EachFindsItsOwn` |
| 31 | the others never looked at | `ATableTheDataSourceDoesntHave_NamesThoseThatHaveIt` |
| 32 | 100 GB; 50 s | `AViewOfLargeValues_…`, `RowsWithNoEnd_NobodyReads_EndWithTheGoal` |
| 33 | the open answer not read first | `ASecondSelect_SeesWhatWasWrittenSinceTheFirst` |
| end 1 | never moved | `AUsersFileIsGone_…`, `ItGoes_InATransaction_…` |
| end 2 | the key without the error | `ACachedStep_WhoseDataSourceCantBeTold_HasNoKey` |
| end 3 | the earlier try's left on the frame | `AnEventsGoalAfterARetryWithNoName_IsNotOnTheFirstTrys` |

## Not broken, or nothing to hold

- **7, a secret:** the check removed, all green. A `sensitive` value is refused by the type switch after it, with the same key and
  no characters, so the line only words the message. Not a gap.
- **4, a program that names none never reads the list,** and **22, asked once while open:** costs, not answers. No test; the bench's.
- **1, 14, 30:** shape. **9** (`data` unmoved): the bench's.
- **plang tests:** none for `create`/`set data source`, by the brief (run 8, the builder).

## Coverage

`coverage.json` (db C# tests only). The run's new files are covered but for a few lines: `code/Sqlite.cs` 191/193,
`source/list` 230/233, `medium/file.cs` 87/87, `code/sqlite/this.cs` 235/235. A covered line isn't a held one: `Running` is
covered and unheld (finding 2).
