namespace PLang.Tests.App.Modules.webserver;

/// <summary>A body still arriving may hold at most half of <c>request.concurrent</c>.</summary>
public class SlowUploadTests : ServerFixture
{
    // on a route with a larger max, more than half arriving: the next waits request.wait and gets a 503; a page is
    // answered meanwhile
    [Test]
    public async Task UploadsStillArriving_HoldHalfTheTurns_AndPagesKeepTheRest() => Assert.Fail("Not implemented");

    // such a body arrives whole, or its request ends: its place is free for the next
    [Test]
    [Arguments("it arrives whole")]
    [Arguments("the visitor leaves")]
    [Arguments("its time is up")]
    public async Task APlaceIsFreeAgain(string how) => Assert.Fail("Not implemented");

    // request.concurrent 1: one upload still runs
    [Test]
    public async Task WithOneAtATime_AnUploadStillRuns() => Assert.Fail("Not implemented");
}
