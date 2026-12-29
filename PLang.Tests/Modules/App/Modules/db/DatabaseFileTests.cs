namespace PLang.Tests.App.Modules.db;

/// <summary>
/// Where a database lies and when it is made. These run on disk, not in a test's memory: an app kept on disk, in a
/// folder of its own.
/// </summary>
public class DatabaseFileTests
{
    // a given path may never reach plang's own stores or a user's database
    [Test] public void APathToTheSystemStore_IsRefused() => Assert.Fail("Not implemented");
    [Test] public void APathIntoAUsersFolder_IsRefused() => Assert.Fail("Not implemented");
    [Test] public void APathThroughALink_IsRefused() => Assert.Fail("Not implemented");
    [Test] public void APathThroughDotDot_IsRefused() => Assert.Fail("Not implemented");

    // a row in the system database's list whose kind is ../x.dll: the step stops, and nothing is loaded
    [Test] public void AKindThatIsAPath_StopsTheStep_AndLoadsNothing() => Assert.Fail("Not implemented");

    // two ids that differ only in capitals are two folders, also where the file system says they're one
    [Test] public void IdsThatDifferInCapitals_AreTwoFolders() => Assert.Fail("Not implemented");

    // 5 as a number and as a text is one folder, users/5
    [Test] public void ANumberAndTheSameAsText_AreOneFolder() => Assert.Fail("Not implemented");

    // each its own folder, inside .data/.db/users; an Icelandic letter composed and decomposed are two ids
    [Test]
    [Arguments("5/")]
    [Arguments("../7")]
    [Arguments("a b")]
    [Arguments("\u00F3")]
    [Arguments("o\u0301")]
    public void AnyOtherCharacter_IsWrittenAsItsCode_InsideTheDataSourcesFolder(string id)
        => Assert.Fail("Not implemented: " + id);

    [Test]
    [Arguments("con")]
    [Arguments("com1")]
    [Arguments("nul")]
    public void ADeviceName_IsWrittenInTheCodeForm(string id)
        => Assert.Fail("Not implemented: " + id);

    // 64 characters, all in the code form
    [Test] public void AnIdOf64Characters_HasItsOwnFolder() => Assert.Fail("Not implemented");

    // stops, and no folder is made
    [Test]
    [Arguments(65)]
    [Arguments(10_000)]
    public void ALongerId_Stops(int length)
        => Assert.Fail("Not implemented: " + length);

    [Test] public void ADataSourceName_IsLowerCase() => Assert.Fail("Not implemented");
    [Test] public void AGivenPath_IsMadeLowerCase() => Assert.Fail("Not implemented");

    // Old.sqlite is there and old.sqlite is not: the step stops, says to rename it, and nothing is made
    [Test] public void AFileWithACapital_Stops_SaysToRenameIt_AndNothingIsMade() => Assert.Fail("Not implemented");

    // a variable in a name is a text, a whole number or a guid: anything else stops, and no folder is made. A secret
    // would give every user the folder ****.
    [Test]
    [Arguments("empty")]
    [Arguments("never set")]
    [Arguments("secret")]
    [Arguments("yes/no")]
    [Arguments("date")]
    [Arguments("list")]
    [Arguments("dict")]
    public void AnIdThatIsNoName_Stops_AndMakesNoFolder(string what)
        => Assert.Fail("Not implemented: " + what);

    // one user's folder is a link to another's, there before the first use
    [Test] public void AUsersFolderThatIsALink_IsRefused() => Assert.Fail("Not implemented");

    // swapped for a link while the database is in use
    [Test] public void AUsersFolderSwappedForALinkInUse_IsRefused() => Assert.Fail("Not implemented");

    // 1,000 selects on ids nobody has: nothing new on disk. Then one insert: one database. Then a select: the row.
    [Test] public void Reading_MakesNoFile_TheFirstWriteDoes() => Assert.Fail("Not implemented");

    // two selects at once for two users nobody has written for, with insert into settings, owner=%user.id% in the
    // setup goal: each finds its own id, never the other's
    [Test] public void TwoReadsAtOnce_OfDatabasesThatArentThere_EachFindsItsOwn() => Assert.Fail("Not implemented");

    // signed in as 1, set data source users/%customer.id% with 5, then a first write: in users/5, and the setup
    // goal's %user.id% was 5
    [Test] public void TheSetupGoalsVariable_IsTheNamesValue_NeverTheSignedInUsers() => Assert.Fail("Not implemented");

    // the same with users/5 written out
    [Test] public void ANameWrittenOut_GivesTheSetupGoalItsValue() => Assert.Fail("Not implemented");
}
