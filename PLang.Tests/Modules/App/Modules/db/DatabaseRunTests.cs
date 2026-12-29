namespace PLang.Tests.App.Modules.db;

/// <summary>What a step on a database does when it is slow, wrong, large or many at once.</summary>
public class DatabaseRunTests
{
    // an endless query under a step's time limit: it stops on time, and the next step on that database works
    [Test] public void AnEndlessQuery_UnderATimeLimit_Stops_AndTheNextStepWorks() => Assert.Fail("Not implemented");

    [Test] public void AnEndlessQuery_Cancelled_Stops_AndTheNextStepWorks() => Assert.Fail("Not implemented");

    // plang's own key for each, and no value of the row in the message
    [Test] public void AUniqueValueTwice_IsPlangsOwnError_WithNoRowValue() => Assert.Fail("Not implemented");
    [Test] public void AMissingRequiredValue_IsPlangsOwnError_WithNoRowValue() => Assert.Fail("Not implemented");
    [Test] public void AForeignKeyToNothing_IsPlangsOwnError_WithNoRowValue() => Assert.Fail("Not implemented");

    [Test] public void AWholeList_WithNoColumnNamed_Stops() => Assert.Fail("Not implemented");

    // the third of five has no field the table needs: the step stops, names the field, and no row is saved
    [Test] public void ARowWithoutARequiredField_SavesNoRow() => Assert.Fail("Not implemented");

    // 40,000 ids in `where id in %ids%`, more than the database takes
    [Test] public void AListLongerThanTheDatabaseTakes_StopsInPlangsWords() => Assert.Fail("Not implemented");

    // 100,000 ids made from eight threads
    [Test] public void IdsFromManyThreads_NeverRepeat() => Assert.Fail("Not implemented");

    // a whole list and an insert … select: each row its own id
    [Test] public void EachRowOfAListAndOfAnInsertSelect_GetsItsOwnId() => Assert.Fail("Not implemented");

    // a secret given by itself is saved whole
    [Test] public void ASecretByItself_IsSavedWhole() => Assert.Fail("Not implemented");

    // a secret inside a dict: the step stops and names it
    [Test] public void ASecretInsideADict_Stops_AndNamesIt() => Assert.Fail("Not implemented");

    // 200 steps writing to one database at once: all saved, and no thread stands waiting
    [Test] public void ManyWritersAtOnce_AreAllSaved_AndNoThreadStandsWaiting() => Assert.Fail("Not implemented");
}
