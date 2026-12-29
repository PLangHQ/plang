namespace PLang.Tests.App.Modules.db;

/// <summary>
/// A select's rows are read when somebody asks for them, and the answer is what was there when the step ran. One
/// connection for each data source in a run, shared by its open answers. The rows handed out are counted by a small
/// database class of the test's own: the runtime gets no member for a test to count them with.
/// </summary>
public class SelectReadingTests
{
    // a select of 1,000 rows
    [Test] public void AfterTheStep_OneRowIsRead() => Assert.Fail("Not implemented");
    [Test] public void AfterADotAndAnIf_StillOne() => Assert.Fail("Not implemented");
    [Test] public void AfterTheThirdRow_Three() => Assert.Fail("Not implemented");
    [Test] public void AfterCount_AllAreRead_AndASecondCountReadsNoMore() => Assert.Fail("Not implemented");

    // half read, then what changes underneath: every row is as it was when the step ran
    [Test] public void AnotherConnectionUpdatesAll_TheRowsAreAsTheyWere() => Assert.Fail("Not implemented");
    [Test] public void TheSameTransactionUpdatesAll_TheRowsAreAsTheyWere() => Assert.Fail("Not implemented");
    [Test] public void TheSameTransactionDeletesAll_EveryRowIsStillThere() => Assert.Fail("Not implemented");

    // nobody read them and the goal ends: the connection is back in the pool
    [Test] public void UnreadRows_AtTheGoalsEnd_TheConnectionGoesBack() => Assert.Fail("Not implemented");

    // the variable lives on in the caller
    [Test] public void UnreadRows_ReadByTheCaller_AreAllThere() => Assert.Fail("Not implemented");

    [Test] public void ACancelInTheMiddle_ClosesTheReading() => Assert.Fail("Not implemented");

    // SQL that fails when it runs: the select step's own on error is asked, never a later step's
    [Test] public void SqlThatFailsWhenItRuns_FailsInItsOwnStep() => Assert.Fail("Not implemented");

    // more open selects in one goal than the pool has connections
    [Test] public void MoreOpenSelectsThanConnections_AreAllRead() => Assert.Fail("Not implemented");

    // every connection held by others: the step stops with an error after a time, and doesn't hang
    [Test] public void APoolHeldByOthers_StopsWithAnError() => Assert.Fail("Not implemented");

    // a select half read, then an ask that waits
    [Test] public void BeforeAnAskThatWaits_TheConnectionGoesBack_AndEveryRowIsThereAfter() => Assert.Fail("Not implemented");
}
