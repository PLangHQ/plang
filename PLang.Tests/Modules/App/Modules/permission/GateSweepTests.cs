using Make = global::PLang.Tests.Shared.Make;
using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Overlay = global::app.type.item.path.file.filesystem.overlay.@this;
using FilePath = global::app.type.item.path.file.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 28 to 32: what an overwrite takes away is a delete and is asked as one, an
/// overwrite left out holds for a url and a link too, and a question that waits is no yes one step above the gate.</summary>
public class GateSweepTests : GateFixture
{
    // outside the root app, whose folder is app/
    private string Outside(string name) => At(name);

    private global::app.goal.step.action.@this Move(global::app.@this app, string source, string destination)
        => Make.Action(User(app), "file", "move", ("Source", Place(app, source)), ("Destination", Place(app, destination)),
            ("Overwrite", true));

    private static void Write(string file, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        System.IO.File.WriteAllText(file, content);
    }

    // ── 28: over a folder that holds a store ──

    // app/tmp/new.txt to move, and app/B with a file of its own and a sub app's store
    private void OverAStore()
    {
        Write(At("app", "tmp", "new.txt"), "new");
        Write(At("app", "B", "kept.txt"), "kept");
        Write(At("app", "B", ".data", "identity.key"), "the key");
    }

    private async Task StoreStands(global::app.data.@this result)
    {
        await Assert.That(System.IO.File.Exists(At("app", "B", ".data", "identity.key"))).IsTrue()
            .Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "B", "kept.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("app", "tmp", "new.txt"))).IsTrue();
        await Assert.That(result.Error is global::app.error.StoreDenied).IsTrue().Because(result.Error?.Message ?? "it went on");
    }

    [Test]
    public async Task AMoveOverAFolderHoldingAStore_IsRefused_AndTheStoreIsThere()
    {
        OverAStore();

        await StoreStands(await Does(_root, Move(_root, At("app", "tmp"), At("app", "B"))));
    }

    // ── 28b ──

    [Test]
    public async Task AMoveOverTheAppsOwnFolder_IsRefused_AndNothingIsGone()
    {
        Write(At("app", "tmp", "new.txt"), "new");
        Write(At("app", ".data", "kept.key"), "the key");

        var result = await Does(_root, Move(_root, At("app", "tmp"), At("app")));

        await Assert.That(System.IO.File.Exists(At("app", ".data", "kept.key"))).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "secret.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("app", "tmp", "new.txt"))).IsTrue();
        await Assert.That(result.Error is global::app.error.StoreDenied).IsTrue().Because(result.Error?.Message ?? "it went on");
    }

    // a build's filesystem deletes the same way, in memory
    [Test]
    public async Task InABuild_AMoveOverAFolderHoldingAStore_IsRefused()
    {
        OverAStore();
        var overlay = new Overlay(_root.filesystem);
        using var building = new global::app.actor.context.@this(_root, _root.actor.list.User, parent: User(_root), filesystem: overlay);
        var goal = await Load(_root, "Work", Make.Step("do it", Move(_root, At("app", "tmp"), At("app", "B"))));

        var result = await goal.Start(building);

        // a build never touches the disk
        await Assert.That(System.IO.File.Exists(At("app", "tmp", "new.txt"))).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "B", "kept.txt"))).IsTrue();
        await Assert.That(result.Error is global::app.error.StoreDenied).IsTrue()
            .Because($"{result.Error?.Key}: {result.Error?.Message ?? "it went on"}\n{result.Error?.Exception?.StackTrace}");
        var type = _root.type.list["path"].Kinded("file");
        await Assert.That(overlay.IsFile(new FilePath(At("app", "B", ".data", "identity.key"), type))).IsTrue();
    }

    // ── 29: what an overwrite takes away outside the app needs delete ──

    // the sub app's tmp/ over app/theirs/, which is its maker's and given to it for verbs
    private async Task<global::app.data.@this> OverTheMakers(params Verb[] verbs)
    {
        Write(At("app", "sub", "tmp", "new.txt"), "new");
        Write(At("app", "theirs", "kept.txt"), "kept");
        await Given(_root, _sub, At("app", "theirs"), verbs);
        await Given(_root, _sub, At("app", "theirs", "**"), verbs);
        return await Does(_sub, Move(_sub, At("app", "sub", "tmp"), At("app", "theirs")));
    }

    [Test]
    public async Task AMoveOverAFolderOutside_GivenWriteAndNotDelete_IsRefused_AndNothingIsTouched()
    {
        var result = await OverTheMakers(Verb.write);

        await Assert.That(System.IO.File.Exists(At("app", "theirs", "kept.txt"))).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "theirs", "new.txt"))).IsFalse();
        await Assert.That(System.IO.File.Exists(At("app", "sub", "tmp", "new.txt"))).IsTrue();
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
    }

    [Test]
    public async Task AMoveOverAFolderOutside_GivenDeleteToo_GoesThrough()
    {
        var result = await OverTheMakers(Verb.write, Verb.delete);

        await result.IsSuccess();
        await Assert.That(System.IO.File.Exists(At("app", "theirs", "new.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("app", "theirs", "kept.txt"))).IsFalse();
    }

    // ── 31: from a url, onto a file that's there ──

    [Test]
    [Arguments("copy", false)]
    [Arguments("move", false)]
    [Arguments("copy", true)]
    [Arguments("move", true)]
    public async Task FromAUrl_OntoAFileThatsThere_ReplacesItOnlyWithOverwrite(string verb, bool overwrite)
    {
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var url = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes("from the url"), "text/plain");
        await _root.Give(Path.Resolve(url, User(_root)));
        var file = At("app", "a.txt");
        Write(file, "mine");

        var result = await Does(_root, Make.Action(User(_root), "file", verb, ("Source", url),
            ("Destination", Place(_root, file)), ("Overwrite", overwrite)));

        await Assert.That(await System.IO.File.ReadAllTextAsync(file)).IsEqualTo(overwrite ? "from the url" : "mine")
            .Because(result.Error?.Message ?? "it went on");
        await Assert.That(server.Requests.Count(request => request.Method == "DELETE")).IsEqualTo(overwrite && verb == "move" ? 1 : 0);
        await Assert.That(result.Success).IsEqualTo(overwrite).Because(result.Error?.Message ?? "");
    }

    // ── 31b ──

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ACopyOfALink_OntoAFileThatsThere_WithoutOverwrite_IsRefused()
    {
        Write(At("app", "tree", "a.txt"), "a");
        System.IO.File.CreateSymbolicLink(At("app", "tree", "link"), "a.txt");
        Write(At("app", "copied", "link"), "mine");

        var result = await Does(_root, Make.Action(User(_root), "file", "copy",
            ("Source", Place(_root, At("app", "tree"))), ("Destination", Place(_root, At("app", "copied")))));

        await Assert.That(new System.IO.FileInfo(At("app", "copied", "link")).LinkTarget).IsNull()
            .Because(result.Error?.Message ?? "it went on");
        await Assert.That(await System.IO.File.ReadAllTextAsync(At("app", "copied", "link"))).IsEqualTo("mine");
        await result.IsFailure();
    }

    // ── 32: a question that waits, one step above the gate ──

    // action after the step that makes a refused check ask; the goal is to wait at it
    private async Task<(global::app.data.@this result, bool after)> Waiting(global::app.goal.step.action.@this action)
    {
        var waits = await AsksLater();
        var goal = await Load(_root, "Work", waits, Make.Step("do it", action),
            Make.Step("set %after% = true", Set(_root, "after", true)));
        var result = await goal.Start(User(_root));
        return (result, (await User(_root).Variable.Get("after")).IsInitialized);
    }

    private static async Task Waits((global::app.data.@this result, bool after) ran)
    {
        await Assert.That(ran.result.Exits).IsTrue().Because(ran.result.Error?.Message ?? "it went on");
        await Assert.That(ran.after).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ADownloadToAPlaceOutside_WritesNothing_AndWaits(bool hashed)
    {
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var body = System.Text.Encoding.UTF8.GetBytes("downloaded");
        var url = server.MapStoredBody(body, "text/plain");
        await _root.Give(Path.Resolve(url, User(_root)));
        (string, object?)[] hash = hashed
            ? [("Hash", "sha256:" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(body)))] : [];

        var ran = await Waiting(Make.Action(User(_root), "http", "download",
            [("Url", url), ("Path", Place(_root, Outside("landed.txt"))), .. hash]));

        await Assert.That(System.IO.Directory.GetFiles(_dir, "landed*")).IsEmpty();
        await Waits(ran);
    }

    [Test]
    public async Task ADllOutside_IsNotLoaded_AndTheGoalWaits()
    {
        var dll = Outside("TestProvider.dll");
        System.IO.File.Copy(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "Shared", "Fixtures", "dlls", "TestProvider.dll")), dll);

        await Waits(await Waiting(Make.Action(User(_root), "code", "load", ("Path", Place(_root, dll)))));
    }

    [Test]
    public async Task AnUploadOfAFileOutside_SendsNothing_AndWaits()
    {
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var url = server.NewResourceUrl();
        await _root.Give(Path.Resolve(url, User(_root)));
        Write(Outside("outside.txt"), Held);

        var ran = await Waiting(Make.Action(User(_root), "http", "upload",
            ("Url", url), ("Content", Place(_root, Outside("outside.txt")).Raw)));

        await Assert.That(server.Requests.Count).IsEqualTo(0);
        await Waits(ran);
    }

    [Test]
    public async Task AnImageOutside_InAnLlmMessage_IsNotSent_AndTheGoalWaits()
    {
        var sent = new List<string>();
        global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(_root).Handler = async request =>
        {
            sent.Add(await request.Content!.ReadAsStringAsync());
            return global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse(
                global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse("seen"));
        };
        Write(Outside("outside.png"), Held);
        var message = new global::app.module.llm.type.message.@this
        {
            Role = "user", Content = "what is this?", Images = [Place(_root, Outside("outside.png")).Raw],
        };
        var messages = new[] { message }.ToListData<global::app.module.llm.type.message.@this>(User(_root));
        messages.Name = "Message";

        var ran = await Waiting(Make.Action(User(_root), "llm", "query", ("Message", messages)));

        await Assert.That(sent).IsEmpty();
        await Waits(ran);
    }

    // ── 33: a listing's pattern that names a folder ──

    // app/ is the maker's: the fixture's two files and a folder; app/sub/ is the sub app's
    [Test]
    [Arguments(global::app.type.item.path.Entry.file)]
    [Arguments(global::app.type.item.path.Entry.folder)]
    public async Task APatternOutOfTheFolder_IsRefused_AndNamesNothingThere(global::app.type.item.path.Entry entry)
    {
        System.IO.Directory.CreateDirectory(At("app", "theirfolder"));
        var context = User(_sub);

        var result = await Path.Resolve("/", context).List("../*", false, context, entry);

        await Assert.That(result.Success).IsFalse()
            .Because(result.Success ? "listed " + string.Join(", ", await Names(result, context)) : "");
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied").Because(result.Error.Message);
    }

    [Test]
    public async Task APatternIntoAFolderUnderIt_ListsAsToday()
    {
        Write(At("app", "sub", "in", "a.txt"), "a");
        Write(At("app", "sub", "in", "b.md"), "b");
        var context = User(_sub);

        var result = await Path.Resolve("/", context).List("in/*.txt", false, context);

        await result.IsSuccess();
        await Assert.That(await Names(result, context)).IsEquivalentTo(["/in/a.txt"]);
    }

    [Test]
    public async Task APatternFromTheRoot_ListsUnderTheFolderItNames()
    {
        Write(At("app", "sub", "tmp", "a.txt"), "a");
        var context = User(_sub);

        var result = await Path.Resolve("/", context).List("/tmp/*", false, context);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(await Names(result, context)).IsEquivalentTo(["/tmp/a.txt"]);
    }

    private static async Task<List<string>> Names(global::app.data.@this result, global::app.actor.context.@this context)
    {
        var names = new List<string>();
        foreach (var entry in ((global::app.type.item.list.@this)(await result.Value())!).Items(context))
            names.Add((await entry.Value())!.ToString()!);
        return names;
    }
}
