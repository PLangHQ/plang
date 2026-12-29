namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Each database is a class that answers for itself. A small provider written in the test, beside SQLite in one app:
/// no action knows which one it has.
/// </summary>
public class ProviderTests
{
    [Test] public void TheActions_AskOnlyTheDataSourcesOwnDatabase() => Assert.Fail("Not implemented");

    [Test] public void ASqliteDataSourceInTheSameApp_StillGoesToSqlite() => Assert.Fail("Not implemented");

    // it can't say which columns a statement touches: the build says so, and the .pr has nothing made up
    [Test] public void ADatabaseThatCantNameColumns_TheBuildSaysSo() => Assert.Fail("Not implemented");

    // it can't say what a statement does: the step is refused
    [Test] public void ADatabaseThatCantSayWhatAStatementDoes_TheStepIsRefused() => Assert.Fail("Not implemented");
}
