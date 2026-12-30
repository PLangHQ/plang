namespace PLang.Tests.App.Modules.webserver;

/// <summary>What goes out: what is written, the status, headers and cookies, and what is never sent.</summary>
public class AnswerTests
{
    // each says utf-8 where it is text; nothing written is a 200 with no body
    [Test]
    [Arguments("dict", "application/json")]
    [Arguments("list", "application/json")]
    [Arguments("text", "text/plain")]
    [Arguments("rendered page", "text/html")]
    [Arguments("number", "text/plain")]
    [Arguments("nothing", "")]
    public async Task WhatIsWritten_IsSentAsWhatItIs(string written, string mime) => Assert.Fail("Not implemented");

    [Test]
    [Arguments("set response status 201")]
    [Arguments("set response header \"X\" to \"y\"")]
    [Arguments("set cookie \"a\" to \"b\"")]
    [Arguments("redirect to \"/login\"")]
    public async Task AfterTheFirstWriteOut_TheHeadOfTheAnswerIsRefused(string step) => Assert.Fail("Not implemented");

    // a CR or LF in any of these is refused, and no such header leaves
    [Test]
    [Arguments("header name")]
    [Arguments("header value")]
    [Arguments("cookie name")]
    [Arguments("cookie value")]
    [Arguments("redirect address")]
    public async Task ALineBreak_IsRefused(string where) => Assert.Fail("Not implemented");

    // HttpOnly and SameSite=Lax; over https Secure as well (asked of the cookie itself, no certificate needed)
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ACookieIsSafeUnlessTheStepSaysOtherwise(bool https) => Assert.Fail("Not implemented");

    // a secret written out leaves as ****
    [Test]
    public async Task ASecretWrittenOut_IsMasked() => Assert.Fail("Not implemented");

    // nobody is asked; the visitor gets the 500 with its number
    [Test]
    [Arguments("a file outside the app")]
    [Arguments("a step that would ask a person")]
    public async Task WhatNeedsAPersonsYes_IsRefused_NobodyIsAsked(string step) => Assert.Fail("Not implemented");

    // `ask` in a page's goal: an error that says it isn't there yet, and the answer holds no snapshot
    [Test]
    public async Task AskInAPage_IsRefused_NoSnapshotLeaves() => Assert.Fail("Not implemented");
}
