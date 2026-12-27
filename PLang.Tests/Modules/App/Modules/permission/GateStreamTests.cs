using System.Net;
using Make = global::PLang.Tests.Shared.Make;
using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 53 to 57: what is written as a stream is there whole or what was there stays,
/// judged as a write of the place the step names and no other; a template's file that waits is no missing file; and the
/// goal list lists the disk once.</summary>
public class GateStreamTests : GateFixture
{
    private static void Write(string file, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        System.IO.File.WriteAllText(file, content);
    }

    // the names of what is in folder
    private static string In(string folder)
        => string.Join(", ", System.IO.Directory.GetFileSystemEntries(folder).Select(System.IO.Path.GetFileName).Order());

    private int Asked(string verb) => Shown.Split("Allow an app to " + verb + " ").Length - 1;

    // ── 53 ──

    // there/out.<format> is outside the app, given write; so is outside/, the folder packed, given nothing
    private async Task<string> OldArchive(string format)
    {
        var archive = At("there", "out." + format);
        Write(archive, "the old archive");
        Write(At("outside", "a.txt"), Held);
        Write(At("outside", "b.txt"), Held);
        await _root.Give(Place(_root, archive), Verb.write);
        return archive;
    }

    // a disk that opens one file and refuses the next, as the OS refuses one that can't be read
    private sealed class OpensOne(global::app.type.item.path.file.filesystem.@this disk) : global::app.type.item.path.file.filesystem.@this(disk)
    {
        private int _opened;
        protected internal override Task<Stream> Open(global::app.type.item.path.file.place.@this p)
            => ++_opened == 1 ? base.Open(p) : throw new UnauthorizedAccessException($"Access to the path '{p.Absolute}' is denied.");
    }

    private global::app.goal.step.action.@this Pack(string archive, string format)
        => Make.Action(User(_root), "archive", "pack",
            ("Value", Place(_root, At("outside"))), ("Format", format), ("To", Place(_root, archive)));

    private async Task OldStands(string archive, string format, global::app.data.@this result)
    {
        await Assert.That(System.IO.File.Exists(archive)).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(await System.IO.File.ReadAllTextAsync(archive)).IsEqualTo("the old archive");
        await Assert.That(In(At("there"))).IsEqualTo("out." + format);
    }

    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackStoppedHalfWay_LeavesTheOldArchive_AndAsksNobodyToDelete(string format)
        => await StoppedHalfWay(format);

    // the folder's own question, answered no: nothing was written yet, and nothing is
    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackRefusedItsFolder_LeavesTheOldArchive_AndAsksNobodyToDelete(string format)
    {
        var archive = await OldArchive(format);
        Typed("n", "n", "n", "n");

        var result = await Does(_root, Pack(archive, format));

        await OldStands(archive, format, result);
        await Assert.That(Asked("delete")).IsEqualTo(0).Because(Shown);
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
    }

    private async Task StoppedHalfWay(string format)
    {
        var archive = await OldArchive(format);
        await _root.Give(Place(_root, At("outside")), Verb.read);
        Typed("n", "n", "n", "n");
        var context = new global::app.actor.context.@this(_root, _root.actor.list.User, parent: User(_root), filesystem: new OpensOne(_root.filesystem));
        var goal = await Load(_root, "Work", Make.Step("pack it", Pack(archive, format)));

        var result = await goal.Start(context);

        await OldStands(archive, format, result);
        await Assert.That(Asked("delete")).IsEqualTo(0).Because(Shown);
        await Assert.That(result.Error?.Key).IsEqualTo("IOError").Because(result.Error?.Message ?? "it went on");
    }

    [Test]
    [Arguments("tar")]
    [Arguments("zip")]
    public async Task APackWhoseQuestionWaits_LeavesTheOldArchive(string format)
    {
        var archive = await OldArchive(format);

        var ran = await Waiting(Pack(archive, format));

        await OldStands(archive, format, ran.result);
        await Waits(ran);
    }

    // ── 59 ──

    // both ends outside the app, nothing given: outside/ to pack, there/out.tar to write
    private async Task<(global::app.data.@this result, string archive)> PackOutside(params string[] answers)
    {
        Write(At("outside", "a.txt"), Held);
        System.IO.Directory.CreateDirectory(At("there"));
        var archive = At("there", "out.tar");
        Typed(answers);
        return (await Does(_root, Pack(archive, "tar")), archive);
    }

    // the questions the person was shown, in order, each its verb and its place under the test's folder
    private List<string> Questions()
        => System.Text.RegularExpressions.Regex.Matches(Shown, "Allow an app to (\\w+) \"([^\"]*)\"")
            .Select(asked => asked.Groups[1].Value + " " + asked.Groups[2].Value[Place(_root, _dir).Raw.Length..].TrimStart('/'))
            .ToList();

    [Test]
    public async Task APackToAFileOutside_AnsweredNoToTheFile_AsksNothingAboutTheFolder()
    {
        var (result, _) = await PackOutside("n", "n", "n", "n");

        await Assert.That(string.Join(", ", Questions())).IsEqualTo("write there/out.tar");
        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(In(At("there"))).IsEmpty();
    }

    [Test]
    public async Task APackToAFileOutside_AsksAboutTheFileItWrites_Before_TheFolder()
    {
        var (result, archive) = await PackOutside("y", "y", "y", "y", "y", "y");

        await Assert.That(string.Join(", ", Questions().Take(2))).IsEqualTo("write there/out.tar, read outside")
            .Because(string.Join(", ", Questions()));
        await result.IsSuccess();
        await Assert.That(System.IO.File.Exists(archive)).IsTrue();
    }

    // ── 54 ──

    private static readonly byte[] Body = System.Text.Encoding.UTF8.GetBytes("downloaded");

    private static string Sha(byte[] of) => "sha256:" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(of));

    private global::app.goal.step.action.@this Download(string url, string file, string? hash = null)
        => Make.Action(User(_root), "http", "download",
            [("Url", url), ("Path", Place(_root, file)), .. hash == null ? Array.Empty<(string, object?)>() : [("Hash", hash)]]);

    // a url the app may ask, and a file outside it to download to
    private async Task<(global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer server, string url, string file)> ToOutside()
    {
        var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var url = server.MapStoredBody(Body, "text/plain");
        await _root.Give(Path.Resolve(url, User(_root)));
        System.IO.Directory.CreateDirectory(At("there"));
        return (server, url, At("there", "a.zip"));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ADownloadOutside_GivenWriteOnThatFileAlone_GoesThrough_AndAsksNobody(bool hashed)
    {
        var (server, url, file) = await ToOutside();
        using var _ = server;
        await _root.Give(Place(_root, file), Verb.write);
        // every question is answered yes, so the failure names each one that was asked
        Typed("y", "y", "y", "y", "y", "y");

        var result = await Does(_root, Download(url, file, hashed ? Sha(Body) : null));

        await Assert.That(Shown).DoesNotContain("Allow an app to").Because(Shown);
        await result.IsSuccess();
        await Assert.That(await System.IO.File.ReadAllTextAsync(file)).IsEqualTo("downloaded");
        await Assert.That(In(At("there"))).IsEqualTo("a.zip");
    }

    [Test]
    public async Task ADownloadOutside_WithNothingGiven_AsksOneQuestion_AboutThatFile()
    {
        var (server, url, file) = await ToOutside();
        using var _ = server;
        Typed("y", "y", "y", "y", "y", "y");

        var result = await Does(_root, Download(url, file));

        await Assert.That(Shown.Split("Allow an app to").Length - 1).IsEqualTo(1).Because(Shown);
        await Assert.That(Shown).Contains("Allow an app to write \"" + Place(_root, file).Raw + "\"").Because(Shown);
        await result.IsSuccess();
    }

    // refused over a hash the body doesn't have: the refusal, not the mismatch, shows the question came before the body
    [Test]
    public async Task ADownloadOutside_IsAskedAbout_BeforeItsBodyIsRead()
    {
        var (server, url, file) = await ToOutside();
        using var _ = server;
        Typed("n", "n", "n");

        var result = await Does(_root, Download(url, file, Sha([1, 2, 3])));

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(In(At("there"))).IsEmpty();
    }

    // ── 55 ──

    // app/down/a.zip is there before the download
    private string Old()
    {
        var file = At("app", "down", "a.zip");
        Write(file, "mine");
        return file;
    }

    private async Task Untouched(string file, global::app.data.@this result)
    {
        await result.IsFailure();
        await Assert.That(System.IO.File.Exists(file)).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(await System.IO.File.ReadAllTextAsync(file)).IsEqualTo("mine");
        await Assert.That(In(At("app", "down"))).IsEqualTo("a.zip");
    }

    [Test]
    public async Task ADownloadWhoseHashDoesntMatch_LeavesTheOldFile()
    {
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var url = server.MapStoredBody(Body, "text/plain");
        await _root.Give(Path.Resolve(url, User(_root)));
        var file = Old();

        var result = await Does(_root, Download(url, file, Sha([1, 2, 3])));

        await Untouched(file, result);
    }

    // some of the body, then the connection is gone
    private sealed class Cut : System.IO.MemoryStream
    {
        private bool _sent;
        public Cut() : base(new byte[4096]) { }
        public override bool CanSeek => false;
        public override int Read(byte[] buffer, int offset, int count) => Next(buffer.AsSpan(offset, count));
        public override int Read(Span<byte> buffer) => Next(buffer);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => new(Next(buffer.Span));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
            => Task.FromResult(Next(buffer.AsSpan(offset, count)));
        public override Task CopyToAsync(System.IO.Stream into, int size, CancellationToken ct)
        {
            into.Write(new byte[16]);
            throw new System.IO.IOException("the connection was cut");
        }
        private int Next(Span<byte> into)
        {
            if (_sent) throw new System.IO.IOException("the connection was cut");
            _sent = true;
            var some = Math.Min(16, into.Length);
            into[..some].Clear();
            return some;
        }
    }

    private sealed class Cutting : HttpMessageHandler
    {
        public int Asked;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Asked++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new Cut()) });
        }
    }

    [Test]
    public async Task ADownloadThatIsCutShort_LeavesTheOldFile()
    {
        var cutting = global::PLang.Tests.App.Modules.llm.LlmTestHelper.Mock(_root, new Cutting());
        const string url = "http://cut.invalid/a.zip";
        await _root.Give(Path.Resolve(url, User(_root)));
        var file = Old();

        var result = await Does(_root, Download(url, file));

        await Assert.That(cutting.Asked).IsEqualTo(1).Because(result.Error?.Message ?? "");
        await Untouched(file, result);
    }

    [Test]
    public async Task ADownloadThatGoesWell_LeavesTheUsersOwnPartFile()
    {
        using var server = new global::PLang.Tests.App.Types.PathTests.Http.HttpTestServer();
        var url = server.MapStoredBody(Body, "text/plain");
        await _root.Give(Path.Resolve(url, User(_root)));
        var file = Old();
        Write(file + ".part", "the user's own");

        var result = await Does(_root, Download(url, file));

        await result.IsSuccess();
        await Assert.That(await System.IO.File.ReadAllTextAsync(file)).IsEqualTo("downloaded");
        await Assert.That(System.IO.File.Exists(file + ".part")).IsTrue();
        await Assert.That(await System.IO.File.ReadAllTextAsync(file + ".part")).IsEqualTo("the user's own");
    }

    // ── 56 ──

    private global::app.goal.step.action.@this Render(bool said)
    {
        var template = At("outside", "page.liquid");
        Write(template, Held);
        return Make.Action(User(_root), "ui", "render",
            [("Template", Place(_root, template).Raw), .. said ? [("IsFile", true)] : Array.Empty<(string, object?)>()]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ATemplatesFileOutside_WhoseQuestionWaits_AnswersTheQuestion(bool saidToBeAFile)
    {
        var ran = await Waiting(Render(saidToBeAFile));

        await Waits(ran);
    }

    // the control: given, the same file renders
    [Test]
    public async Task ATemplatesFileOutside_ThatWasGiven_Renders()
    {
        var render = Render(true);
        await _root.Give(Place(_root, At("outside", "page.liquid")), Verb.read);
        var goal = await Load(_root, "Work", Make.Step("render, write to %page%", render, Set(_root, "page", "%!data%")));

        var result = await goal.Start(User(_root));

        await result.IsSuccess();
        await Assert.That((await (await User(_root).Variable.Get("page")).Value())?.ToString()).IsEqualTo(Held);
    }

    // ── 57 ──

    private async Task<List<string>> Walked()
    {
        var mine = new global::app.type.item.dict.@this(_root.type.list[typeof(global::app.type.item.dict.@this)]).Set("os", false);
        var names = new List<string>();
        await foreach (var goal in _root.goal.list.Walk(mine, User(_root))) names.Add(goal.Name.ToString()!);
        return names;
    }

    [Test]
    public async Task AGoalAddedWhileTheAppRuns_IsFoundByTheNextWalk()
    {
        await Walked();

        await Load(_root, "Added", Make.Step("set %x% = 1", Set(_root, "x", 1)));

        await Assert.That(await Walked()).Contains("Added");
    }

    // a goal file written after the first walk is found only by a second listing of the disk
    [Test]
    public async Task AGoalAdded_DoesntMakeTheDiskBeListedAgain()
    {
        await OnDisk(_root, At("app"), "/First.goal", Make.Step("set %x% = 1", Set(_root, "x", 1)));
        await Assert.That(await Walked()).Contains("First");
        await OnDisk(_root, At("app"), "/Later.goal", Make.Step("set %x% = 1", Set(_root, "x", 1)));

        await Load(_root, "Added", Make.Step("set %x% = 1", Set(_root, "x", 1)));

        await Assert.That(await Walked()).DoesNotContain("Later");
    }
}
