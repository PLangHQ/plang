namespace PLang.Tests.App.Modules.webserver;

/// <summary>Events on a file, the pattern they are written with, and a file a goal writes out.</summary>
public class FileEventTests : ServerFixture
{
    // 100 files with no event on their address, under a `before request` with no address and an event on another one: no
    // app is made, and LoadUser doesn't run
    [Test]
    public async Task AFileWithNoEventOnItsAddress_MakesNoApp() => Assert.Fail("Not implemented");

    // the guard does nothing: sent; redirects: 302; throws with 403: 403; cancels as its last step: not sent
    [Test]
    [Arguments("does nothing", 200)]
    [Arguments("redirects", 302)]
    [Arguments("throws 403", 403)]
    [Arguments("cancels", null)]
    public async Task TheGuardOnAFile_DecidesWhatIsSent(string guard, int? status) => Assert.Fail("Not implemented");

    // the guard runs for each, every time
    [Test]
    [Arguments("a 304")]
    [Arguments("a part")]
    [Arguments("a HEAD")]
    [Arguments("//video//film.mp4")]
    [Arguments("/VIDEO/film.mp4")]
    [Arguments("/video%2Ffilm.mp4")]
    [Arguments("/x/../video/film.mp4")]
    [Arguments("/video/film.mp4/")]
    public async Task TheGuard_RunsHoweverTheFileIsAskedFor(string asked) => Assert.Fail("Not implemented");

    // `before request to /product/%id%` and `/product/%id%(number)` run for /product/5, and for /product/abc too
    [Test]
    [Arguments("/product/%id%", "/product/5")]
    [Arguments("/product/%id%", "/product/abc")]
    [Arguments("/product/%id%(number)", "/product/5")]
    [Arguments("/product/%id%(number)", "/product/abc")]
    public async Task APatternWithAValue_CoversWhatItsRouteWould(string pattern, string asked) => Assert.Fail("Not implemented");

    // {id}, a % alone, a ?: refused, the error naming what is wrong
    [Test]
    [Arguments("/product/{id}", "{")]
    [Arguments("/product/%", "%")]
    [Arguments("/product/?", "?")]
    public async Task APatternThatCouldCoverNothing_IsRefused_NamingIt(string pattern, string named) => Assert.Fail("Not implemented");

    // `set response header` in the guard is on the file's answer
    [Test]
    public async Task AHeaderTheGuardSets_IsOnTheFilesAnswer() => Assert.Fail("Not implemented");

    // `after request to /video/**` runs when the file has been sent, with its status and duration
    [Test]
    public async Task AfterRequest_RunsWhenTheFileIsSent_WithStatusAndDuration() => Assert.Fail("Not implemented");

    // a goal writes out a big file: not held in memory
    [Test]
    public async Task ABigFileAGoalWritesOut_IsNotHeld() => Assert.Fail("Not implemented");

    // asked for a part: the part; after something else has been written: the whole file; with status 201 set before
    // it: the whole file with 201
    [Test]
    [Arguments("a part asked for", 206)]
    [Arguments("after another write", 200)]
    [Arguments("status 201 before it", 201)]
    public async Task AFileAGoalWritesOut_AnswersAsAsked(string how, int status) => Assert.Fail("Not implemented");

    // a goal or a .env the goal chose itself is sent
    [Test]
    [Arguments("Start.goal")]
    [Arguments(".env")]
    public async Task AGoalMayWriteOutAGoalOrADotFile(string name) => Assert.Fail("Not implemented");

    // a file outside the app is refused: nothing of it is in the answer
    [Test]
    public async Task AFileOutsideTheApp_AGoalWritesOut_IsRefused() => Assert.Fail("Not implemented");
}
