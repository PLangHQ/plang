namespace PLang.Tests.App.Modules.webserver;

/// <summary>The layout around a page, and what counts as a browser asking for a whole page.</summary>
public class LayoutTests : ServerFixture
{
    // a browser takes text/html and doesn't ask for plang's format; json or plang's format get no page and no layout
    [Test]
    [Arguments("text/html", true)]
    [Arguments("text/html,application/xhtml+xml,*/*;q=0.8", true)]
    [Arguments("application/json", false)]
    [Arguments("application/plang", false)]
    [Arguments("text/html, application/plang", false)]
    [Arguments(null, false)]
    public async Task OnlyABrowser_GetsAWholePage(string? accept, bool page) => Assert.Fail("Not implemented");

    // what the goal wrote out stands where {{ main }} is, a second write out after the first
    [Test]
    public async Task WhatIsWritten_StandsWhereMainIs_InOrder() => Assert.Fail("Not implemented");

    // what is above main goes with the first write out, what is under it when the goal ends
    [Test]
    public async Task TheLayout_StreamsWithThePage() => Assert.Fail("Not implemented");

    // not there, a bad template, no {{ main }}, before anything is sent: the built-in 500 page, and the error channel
    [Test]
    [Arguments("not there")]
    [Arguments("a bad template")]
    [Arguments("no main")]
    public async Task ALayoutThatFails_BeforeAnythingIsSent_IsThe500Page(string broken) => Assert.Fail("Not implemented");

    // it fails under main: the answer ends where it is, and the error channel says why
    [Test]
    public async Task ALayoutThatFails_AfterTheTopWent_EndsTheAnswer() => Assert.Fail("Not implemented");

    // %title% is written as text, never markup; {{ main }} is not escaped
    [Test]
    public async Task WhatAVariableHolds_IsText_AndMainIsNot() => Assert.Fail("Not implemented");

    // a layout outside the app is refused: nothing of it is in the answer
    [Test]
    public async Task ALayoutOutsideTheApp_IsRefused() => Assert.Fail("Not implemented");

    // two servers, two layouts: each its own
    [Test]
    public async Task EachServer_HasItsOwnLayout() => Assert.Fail("Not implemented");

    // a status the goal set stays, with the layout around the page
    [Test]
    public async Task AStatusTheGoalSet_Stays() => Assert.Fail("Not implemented");

    // before page load runs after before request; not for a file, not for plang's format, not for json
    [Test]
    [Arguments("a page", true)]
    [Arguments("a file", false)]
    [Arguments("plang's format", false)]
    [Arguments("json", false)]
    public async Task BeforePageLoad_RunsForAWholePageOnly_AfterBeforeRequest(string asked, bool runs) => Assert.Fail("Not implemented");

    // what it answers ends the request as before request's does: a redirect, cancel it; the page's goal never starts
    [Test]
    [Arguments("redirect")]
    [Arguments("cancel it")]
    [Arguments("throw 403")]
    public async Task BeforePageLoad_CanEndTheRequest(string how) => Assert.Fail("Not implemented");
}
