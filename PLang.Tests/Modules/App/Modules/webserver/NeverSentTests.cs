using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a static route never sends, whatever it says: each is asked under <c>/**</c>, beside a file that is
/// sent.</summary>
public class NeverSentTests : ServerFixture
{
    private const string Words = "the made up words of it";

    // all the app's files, one of them that is sent
    private async Task<Server> Everything(params string[] more)
    {
        Put("img/logo.png", "logo");
        return await Serve([Static("/**"), .. more]);
    }

    // nothing is there, for all who asked can tell, and the file beside it is sent
    private async Task IsAbsent(Server server, string target)
    {
        var raw = await RawGet(server, target);
        await Assert.That(Status(raw)).IsEqualTo(404).Because(raw);
        await Assert.That(raw).EndsWith("\r\n\r\n").And.DoesNotContain(Words).And.DoesNotContain("ETag");
        await Assert.That(await Get(server, "/img/logo.png")).IsEqualTo((200, "logo"));
    }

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
    [Arguments("/a:b.goal")]
    [Arguments("/a:b.goal:c")]
    [Arguments("/x:y.pr")]
    public async Task AGoalAPrOrADotName_Is404(string target)
    {
        Put(target, Words);

        await IsAbsent(await Everything(), target);
    }

    // /.well-known/a.txt under /** alone: 404
    [Test]
    public async Task WellKnown_UnderTheRootsRoute_Is404()
    {
        Put(".well-known/a.txt", Words);

        await IsAbsent(await Everything(), "/.well-known/a.txt");
    }

    // under its own /.well-known/*: sent
    [Test]
    public async Task WellKnown_UnderItsOwnRoute_IsSent()
    {
        Put(".well-known/a.txt", "a");
        // only the one at the root is the well known one
        Put("img/.well-known/a.txt", Words);
        var server = await Everything(Static("/.well-known/*"));

        await Assert.That(await Get(server, "/.well-known/a.txt")).IsEqualTo((200, "a"));
        await IsAbsent(server, "/img/.well-known/a.txt");
    }

    // under its own route, a dot name or a goal in it is still a 404
    [Test]
    [Arguments("/.well-known/.secret")]
    [Arguments("/.well-known/Inside.goal")]
    public async Task ADotNameOrAGoalInWellKnown_Is404(string target)
    {
        Put(target, Words);

        await IsAbsent(await Everything(Static("/.well-known/*")), target);
    }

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
    public async Task NoOtherWayToWriteItsAddress_SendsAGoal(string target)
    {
        Put("Start.goal", Words);
        var server = await Everything();

        var raw = await RawGet(server, target);

        await Assert.That(raw).DoesNotContain(Words);
        await Assert.That(Status(raw)).IsNotEqualTo(200);
        await Assert.That(await Get(server, "/img/logo.png")).IsEqualTo((200, "logo"));
    }

    // what counts is the file that would be sent: a link to a file in the app is sent; to a goal, to a .env or into a
    // dot folder of the app is a 404
    [Test]
    [Arguments("a file in the app", 200)]
    [Arguments("a goal in the app", 404)]
    [Arguments("a .env in the app", 404)]
    [Arguments("a file in a dot folder", 404)]
    public async Task ALinkInTheFolder_IsJudgedByWhatItLeadsTo(string to, int status)
    {
        var target = Put(to switch { "a goal in the app" => "Inside.goal", "a .env in the app" => ".env", "a file in a dot folder" => ".hidden/a.png", _ => "other/a.png" }, Words);
        var server = await Everything();
        System.IO.File.CreateSymbolicLink(System.IO.Path.Combine(Dir, "img", "link.png"), target);

        if (status == 404) await IsAbsent(server, "/img/link.png");
        else await Assert.That(await Get(server, "/img/link.png")).IsEqualTo((200, Words));
    }

    // a link out of the app, to a file or to a folder: 404, nobody is asked, and nothing of our disk is in the answer
    [Test]
    [Arguments("a file outside the app")]
    [Arguments("a folder outside the app")]
    public async Task ALinkOutOfTheApp_Is404_NobodyAsked(string to)
    {
        // an app that asks a person, not the one all tests share
        await Rooted();
        var outside = System.IO.Directory.CreateTempSubdirectory("plang-outside-").FullName;
        try
        {
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(outside, "a.png"), Words);
            await Saved("Reads", $"file.read(Path=\"/{outside}/a.png\"); output.write(Data=%!data%)");
            var reported = Reported();
            var server = await Everything(Route("/reads", "Reads"));
            if (to == "a file outside the app") System.IO.File.CreateSymbolicLink(System.IO.Path.Combine(Dir, "img", "link"), System.IO.Path.Combine(outside, "a.png"));
            else System.IO.Directory.CreateSymbolicLink(System.IO.Path.Combine(Dir, "img", "link"), outside);
            var target = to == "a file outside the app" ? "/img/link" : "/img/link/a.png";

            await IsAbsent(server, target);

            await Assert.That(await RawGet(server, target)).DoesNotContain(outside);
            // the app is told why, and no one is asked for it
            await Until(() => reported().Contains(outside), "the refusal on the error channel");
            await Assert.That(reported()).Contains("PermissionDenied").And.DoesNotContain("no interactive answerer");
            // a goal that reads it does ask, and there is no one to answer
            await Get(server, "/reads");
            await Until(() => reported().Contains("no interactive answerer"), "the question on the error channel");
        }
        finally { System.IO.Directory.Delete(outside, true); }
    }

    // 404
    [Test]
    [Arguments("/img")]
    [Arguments("/img/")]
    [Arguments("/img/nothing.png")]
    public async Task AFolderOrAFileThatIsntThere_Is404(string target)
    {
        var reported = Reported();

        await IsAbsent(await Everything(), target);

        // one that isn't there is nobody's trouble
        await Assert.That(reported()).IsEqualTo("");
    }
}
