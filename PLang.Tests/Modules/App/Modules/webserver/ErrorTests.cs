namespace PLang.Tests.App.Modules.webserver;

/// <summary>What an error tells the visitor, and what it tells the app's error channel.</summary>
public class ErrorTests
{
    // throw with status 400 is its message. Any other is a number only: the answer holds no goal, file, step, setting or
    // message of ours, and the error channel has all of it under the same number
    [Test]
    [Arguments("throw with status 400")]
    [Arguments("any other error")]
    [Arguments("a missing goal")]
    [Arguments("a step that isn't allowed")]
    public async Task TheVisitorSeesTheThrown_ElseOnlyANumber(string error) => Assert.Fail("Not implemented");

    // an error after the first write out: the answer ends there, and the channel has the error
    [Test]
    public async Task AnErrorAfterAWrite_EndsTheAnswer_AndIsOnTheChannel() => Assert.Fail("Not implemented");

    // before request: the page's goal doesn't run. after request: the answer is as it was. Both are on the channel
    [Test]
    [Arguments("before")]
    [Arguments("after")]
    public async Task AnErrorInARequestEvent(string when) => Assert.Fail("Not implemented");

    // an error channel whose own goal fails: the next request is answered
    [Test]
    public async Task AFailingErrorChannel_DoesNotStopTheServer() => Assert.Fail("Not implemented");
}
