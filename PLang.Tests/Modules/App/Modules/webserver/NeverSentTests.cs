namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a static route never sends, whatever it says: each is asked under <c>/**</c>, beside a file that is
/// sent.</summary>
public class NeverSentTests : ServerFixture
{
    // 404
    [Test]
    [Arguments("/Start.goal")]
    [Arguments("/START.GOAL")]
    [Arguments("/.build/start.pr")]
    [Arguments("/copy.pr")]
    [Arguments("/.build/note.txt")]
    [Arguments("/.data/note.txt")]
    [Arguments("/.env")]
    [Arguments("/img/.hidden/a.png")]
    public async Task AGoalAPrOrADotName_Is404(string target) => Assert.Fail("Not implemented");

    // /.well-known/a.txt under /** alone: 404
    [Test]
    public async Task WellKnown_UnderTheRootsRoute_Is404() => Assert.Fail("Not implemented");

    // under its own /.well-known/*: sent
    [Test]
    public async Task WellKnown_UnderItsOwnRoute_IsSent() => Assert.Fail("Not implemented");

    // under its own route, a dot name or a goal in it is still a 404
    [Test]
    [Arguments("/.well-known/.secret")]
    [Arguments("/.well-known/Inside.goal")]
    public async Task ADotNameOrAGoalInWellKnown_Is404(string target) => Assert.Fail("Not implemented");

    // each written to a socket as it stands: whatever it is answered, the goal's own words are not in it
    [Test]
    [Arguments("/img/../Start.goal")]
    [Arguments("/img/%2e%2e/Start.goal")]
    [Arguments("/img/..%2fStart.goal")]
    [Arguments("/img/..%5cStart.goal")]
    [Arguments("/Start.goal/")]
    [Arguments("/Start.goal%20")]
    [Arguments("/Start.goal.")]
    [Arguments("/Start.goal%00")]
    [Arguments("/Start.goal%00.png")]
    [Arguments("/Start.goal::$DATA")]
    [Arguments("/Start%2Egoal")]
    [Arguments("/Start%252Egoal")]
    public async Task NoOtherWayToWriteItsAddress_SendsAGoal(string target) => Assert.Fail("Not implemented");

    // what counts is the file that would be sent: a link to a file in the app is sent; to a goal, to a .env or into a
    // dot folder of the app is a 404
    [Test]
    [Arguments("a file in the app", 200)]
    [Arguments("a goal in the app", 404)]
    [Arguments("a .env in the app", 404)]
    [Arguments("a file in a dot folder", 404)]
    public async Task ALinkInTheFolder_IsJudgedByWhatItLeadsTo(string to, int status) => Assert.Fail("Not implemented");

    // a link out of the app, to a file or to a folder: 404, nobody is asked, and nothing of our disk is in the answer
    [Test]
    [Arguments("a file outside the app")]
    [Arguments("a folder outside the app")]
    public async Task ALinkOutOfTheApp_Is404_NobodyAsked(string to) => Assert.Fail("Not implemented");

    // 404
    [Test]
    [Arguments("/img")]
    [Arguments("/img/")]
    [Arguments("/img/nothing.png")]
    public async Task AFolderOrAFileThatIsntThere_Is404(string target) => Assert.Fail("Not implemented");
}
