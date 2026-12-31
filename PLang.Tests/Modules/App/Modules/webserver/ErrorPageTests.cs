namespace PLang.Tests.App.Modules.webserver;

/// <summary>The page a browser gets for an error: what it says, what it keeps back, and whose template it is.</summary>
public class ErrorPageTests : ServerFixture
{
    // the app's own /system/error/<status>.html, else its 400 or 500 by family, else the built-in one of the family
    [Test]
    [Arguments(404, "own 404")]
    [Arguments(403, "own 400")]
    [Arguments(503, "own 500")]
    [Arguments(403, "built-in")]
    [Arguments(503, "built-in")]
    public async Task TheAppsPageFirst_ThenTheBuiltIn_ByStatusThenFamily(int status, string whose) => Assert.Fail("Not implemented");

    // the app's own page has the layout around it; the built-in ones stand alone
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task OnlyTheAppsOwnPage_HasTheLayout(bool own) => Assert.Fail("Not implemented");

    // the app's page fails: the built-in one, without the layout
    [Test]
    [Arguments("its template is bad")]
    [Arguments("its layout is bad")]
    public async Task AnOwnPageThatFails_GivesTheBuiltIn(string broken) => Assert.Fail("Not implemented");

    // the page of any other error names no goal, file, step, setting or variable, and no key or message of the error
    [Test]
    public async Task AnErrorsPage_SaysItsNumberAndNothingElse() => Assert.Fail("Not implemented");

    // the message and the path are written as text in every page, the developer's too
    [Test]
    [Arguments("a thrown message")]
    [Arguments("the path")]
    [Arguments("a variable on the developer's page")]
    [Arguments("a request header on the developer's page")]
    public async Task WhatAVisitorCouldWrite_IsText(string what) => Assert.Fail("Not implemented");

    // the developer's page: key, number, goal and step with the line marked, the fix, how it got there, the variables, the
    // request
    [Test]
    public async Task TheDevelopersPage_SaysAllOfIt() => Assert.Fail("Not implemented");

    // a secret is **** there: a variable, a header
    [Test]
    [Arguments("a variable")]
    [Arguments("a header")]
    public async Task ASecret_IsHiddenOnTheDevelopersPage(string where) => Assert.Fail("Not implemented");

    // set user as developer holds for that one request: the next one sees the plain page
    [Test]
    public async Task OnlyThatRequest_IsADevelopers() => Assert.Fail("Not implemented");

    // a request for json or plang's format gets the error as it does today, no page, the developer's too
    [Test]
    [Arguments("application/json")]
    [Arguments("application/plang")]
    public async Task AProgram_GetsNoPage(string accept) => Assert.Fail("Not implemented");

    // after the first write out an error adds no page to the answer
    [Test]
    public async Task AfterSomethingWasSent_NoPageIsAdded() => Assert.Fail("Not implemented");
}
