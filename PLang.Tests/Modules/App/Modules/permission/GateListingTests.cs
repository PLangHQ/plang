using Make = global::PLang.Tests.Shared.Make;
using Disk = global::app.type.item.path.file.filesystem.@this;
using FilePath = global::app.type.item.path.file.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 14, 15, 17, 18: a recursive listing goes on past a folder it can't read and says
/// which, never walks through a link to a folder, and a copy, a move and a delete still stop before anything is touched.
/// The tests run as root, which reads every folder, so the folder that can't be read is refused by a disk of their own.</summary>
public class GateListingTests : GateFixture
{
    private sealed class Refusing : Disk
    {
        private readonly string _closed;
        public Refusing(Disk disk, string closed) : base(disk) => _closed = closed;
        protected internal override IEnumerable<FilePath> List(global::app.type.item.path.file.place.@this folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            var at = folder.Absolute.TrimEnd('/');
            // as the OS refuses it: the folder itself, and a walk that would go into it
            if (at == _closed || recursive && _closed.StartsWith(at + "/", StringComparison.Ordinal))
                throw new UnauthorizedAccessException($"Access to the path '{_closed}' is denied.");
            return base.List(folder, pattern, recursive, entry);
        }
    }

    // a.txt, open/b.txt and locked/c.txt under the root app's tree/
    private void Tree()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree", "open"));
        System.IO.Directory.CreateDirectory(At("app", "tree", "locked"));
        System.IO.File.WriteAllText(At("app", "tree", "a.txt"), "a");
        System.IO.File.WriteAllText(At("app", "tree", "open", "b.txt"), "b");
        System.IO.File.WriteAllText(At("app", "tree", "locked", "c.txt"), "c");
    }

    private global::app.actor.context.@this WithALockedFolder()
        => new(_root, _root.actor.list.User, parent: User(_root), filesystem: new Refusing(_root.filesystem, At("app", "tree", "locked")));

    private global::app.goal.step.action.@this List(string folder)
        => Make.Action(User(_root), "file", "list", ("Path", folder), ("Recursive", true));

    // the listing of folder, and when asked for, what %files!skipped% says
    private async Task<(global::app.data.@this result, string listed, string skipped)> Listed(string folder,
        global::app.actor.context.@this context, bool skipped = false)
    {
        var steps = new List<Make.StepDef> { Make.Step("list files, write to %files%", List(folder), Set(_root, "files", "%!data%")) };
        if (skipped) steps.Add(Make.Step("set %skipped% = %files!skipped%", Set(_root, "skipped", "%files!skipped%")));
        var goal = await Load(_root, "Listing", [.. steps]);
        var result = await goal.Start(context);
        return (result, await Text(context, "files"), await Text(context, "skipped"));
    }

    private static async Task<string> Text(global::app.actor.context.@this context, string name)
    {
        var variable = await context.Variable.Get(name);
        if (!variable.IsInitialized || await variable.Value() is not global::app.type.item.list.@this list) return "";
        var entries = new List<string>();
        foreach (var entry in list.Items(context)) entries.Add((await entry.Value())?.ToString() ?? "");
        return string.Join(";", entries);
    }

    // ── 14: a link to a folder is gone into as any folder, and asks when it leads outside (35) ──

    // the listing went on past one folder it didn't go into, named in %files!skipped%: the link
    private static async Task SkippedOnly(string skipped, string link)
    {
        await Assert.That(skipped.Split(';').Length).IsEqualTo(1).Because(skipped);
        await Assert.That(skipped).EndsWith("/tree/" + link);
    }

    // app/tree holds a.txt and a link to outside/, which the app may not read unasked
    private void LinkOut()
    {
        System.IO.Directory.CreateDirectory(At("outside"));
        System.IO.File.WriteAllText(At("outside", "not-yours.txt"), "x");
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        System.IO.File.WriteAllText(At("app", "tree", "a.txt"), "a");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("outside"));
    }

    private int Questions => Shown.Split("Allow an app to").Length - 1;

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkLeadingOutside_AsksOnceAboutWhereItLeads_AndAYesListsUnderTheLinksName()
    {
        LinkOut();
        Typed("y", "y", "y");

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).Contains("/tree/link/not-yours.txt");
        await Assert.That(listed).Contains("/tree/a.txt");
        await Assert.That(skipped).IsEmpty();
        await Assert.That(Questions).IsEqualTo(1).Because(Shown);
        await Assert.That(Shown).Contains("Allow an app to read \"" + Place(_root, At("outside")).Raw + "\"").Because(Shown);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkLeadingOutside_AnsweredNo_IsLeftOutAndNamed_AndTheRestIsListed()
    {
        LinkOut();

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).DoesNotContain("not-yours");
        await Assert.That(listed).EndsWith("/tree/a.txt");
        await SkippedOnly(skipped, "link");
        await Assert.That(Questions).IsEqualTo(1).Because(Shown);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkLeadingOutside_ToAPlaceAlreadyGiven_AsksNobody()
    {
        LinkOut();
        await _root.Give(Place(_root, At("outside")), global::app.type.item.path.verb.read);

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).Contains("/tree/link/not-yours.txt");
        await Assert.That(skipped).IsEmpty();
        await Assert.That(Questions).IsEqualTo(0).Because(Shown);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkLeadingOutside_WhoseQuestionWaits_IsTheListingsAnswer()
    {
        LinkOut();

        var ran = await Waiting(List("/tree"));

        await Waits(ran);
    }

    // how many of the listed end in name
    private static int Times(string listed, string name) => listed.Split(';').Count(entry => entry.EndsWith("/" + name));

    // ── 64 and 65: a listing asks once about a place (46), and goes through a folder once (60) ──

    // data/ is outside the app and given for read, as that folder alone; data/link leads to data/other
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkToAnotherFolderUnderTheOneListed_AddsNothing_AndAsksNobody()
    {
        System.IO.Directory.CreateDirectory(At("data", "other"));
        await System.IO.File.WriteAllTextAsync(At("data", "other", "there.txt"), "x");
        System.IO.Directory.CreateSymbolicLink(At("data", "link"), At("data", "other"));
        await _root.Give(Place(_root, At("data")), global::app.type.item.path.verb.read);

        var (result, listed, skipped) = await Listed(Place(_root, At("data")).Raw, User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(Questions).IsEqualTo(0).Because(Shown);
        await Assert.That(listed).EndsWith("/data/other/there.txt");
        await Assert.That(Times(listed, "there.txt")).IsEqualTo(1).Because(listed);
        await Assert.That(skipped).IsEmpty();
    }

    // app/tree holds two links to the one outside/
    private void TwoLinksOut()
    {
        LinkOut();
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "again"), At("outside"));
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task TwoLinksToOnePlaceOutside_AnsweredNo_AsksOnce_AndSkipsBoth()
    {
        TwoLinksOut();
        Typed("n", "n", "n");

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(Questions).IsEqualTo(1).Because(Shown);
        await Assert.That(listed).DoesNotContain("not-yours");
        await Assert.That(listed).EndsWith("/tree/a.txt");
        await Assert.That(skipped.Split(';').Length).IsEqualTo(2).Because(skipped);
        await Assert.That(skipped).Contains("/tree/link");
        await Assert.That(skipped).Contains("/tree/again");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task TwoLinksToOnePlaceOutside_AnsweredYes_AsksOnce_AndListsItOnceUnderTheFirstName()
    {
        TwoLinksOut();
        Typed("y", "y", "y");

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(Questions).IsEqualTo(1).Because(Shown);
        await Assert.That(listed).Contains("/tree/again/not-yours.txt");
        await Assert.That(Times(listed, "not-yours.txt")).IsEqualTo(1).Because(listed);
        await Assert.That(skipped).IsEmpty();
    }

    // ── 77 to 79: a folder is gone through once, however many links lead to it (60) ──

    // a disk that stops a listing which keeps coming back: a count, so a slow machine can't miss it
    private sealed class Counting(Disk disk) : Disk(disk)
    {
        private int _read;
        protected internal override IEnumerable<FilePath> List(global::app.type.item.path.file.place.@this folder, string pattern, bool recursive, global::app.type.item.path.Entry? entry = null)
        {
            if (++_read > 200) throw new InvalidOperationException("the listing read a folder over 200 times: it goes through folders again and again");
            return base.List(folder, pattern, recursive, entry);
        }
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task FoldersThatLinkToEachOther_AreListedAtOnce_EachFileOnce()
    {
        for (var from = 0; from < 8; from++)
        {
            System.IO.Directory.CreateDirectory(At("app", "tree", "f" + from));
            await System.IO.File.WriteAllTextAsync(At("app", "tree", "f" + from, $"in{from}.txt"), "x");
        }
        for (var from = 0; from < 8; from++)
            for (var to = 0; to < 8; to++)
                if (from != to) System.IO.Directory.CreateSymbolicLink(At("app", "tree", "f" + from, "to" + to), "../f" + to);
        using var context = new global::app.actor.context.@this(_root, _root.actor.list.User, parent: User(_root), filesystem: new Counting(_root.filesystem));

        var (result, listed, skipped) = await Listed("/tree", context, skipped: true);

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(listed.Split(';').Length).IsEqualTo(8).Because(listed);
        for (var from = 0; from < 8; from++) await Assert.That(listed).Contains($"/tree/f{from}/in{from}.txt");
        await Assert.That(skipped).IsEmpty();
    }

    // one link to outside/, one to outside/sub/, their names in either order
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments("a_outer", "b_inner")]
    [Arguments("b_outer", "a_inner")]
    public async Task ALinkOutside_AndOneToAFolderUnderIt_ListEachFileOnce(string outer, string inner)
    {
        System.IO.Directory.CreateDirectory(At("outside", "sub"));
        await System.IO.File.WriteAllTextAsync(At("outside", "x.txt"), "x");
        await System.IO.File.WriteAllTextAsync(At("outside", "sub", "y.txt"), "y");
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", outer), At("outside"));
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", inner), At("outside", "sub"));
        Typed("y", "y", "y", "y");

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(Times(listed, "x.txt")).IsEqualTo(1).Because(listed);
        await Assert.That(Times(listed, "y.txt")).IsEqualTo(1).Because(listed);
        await Assert.That(skipped).IsEmpty();
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkToAFileListedAnyway_IsListedUnderItsOwnNameToo()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.File.CreateSymbolicLink(At("app", "tree", "link.txt"), "a.txt");

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(Times(listed, "a.txt")).IsEqualTo(1).Because(listed);
        await Assert.That(Times(listed, "link.txt")).IsEqualTo(1).Because(listed);
    }

    // ── 74 and 75: what a listing leaves out unnamed ──

    // the folders of /tree and under, as %folder.list% asks for them
    private async Task<string> Folders()
    {
        var tree = (global::app.type.item.path.file.@this)Place(_root, At("app", "tree"));
        var answer = await tree.List((global::app.type.item.text.@this)"*", (global::app.type.item.@bool.@this)true, User(_root), global::app.type.item.path.Entry.folder);
        await answer.IsSuccess();
        var names = new List<string>();
        foreach (var each in (await answer.Value())!.Items(User(_root))) names.Add((await each.Value())?.ToString() ?? "");
        return string.Join(";", names);
    }

    // app/tree holds a.txt and real/, a link to a file in the app's stores and one to a folder in them
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkIntoTheStores_IsNeitherListedNorNamed()
    {
        System.IO.Directory.CreateDirectory(At("app", ".data", "kept"));
        await System.IO.File.WriteAllTextAsync(At("app", ".data", "kept", "key.txt"), "x");
        System.IO.Directory.CreateDirectory(At("app", "tree", "real"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.File.CreateSymbolicLink(At("app", "tree", "tofile"), "../.data/kept/key.txt");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "tofolder"), "../.data/kept");

        var (result, files, skipped) = await Listed("/tree", User(_root), skipped: true);
        var folders = await Folders();

        await result.IsSuccess();
        await Assert.That(files).EndsWith("/tree/a.txt");
        await Assert.That(files.Split(';').Length).IsEqualTo(1).Because(files);
        await Assert.That(folders).EndsWith("/tree/real");
        await Assert.That(folders.Split(';').Length).IsEqualTo(1).Because(folders);
        await Assert.That(skipped).IsEmpty();
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkThatLeadsNowhere_IsNotListed()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.File.CreateSymbolicLink(At("app", "tree", "nowhere"), "not-there");

        var (result, files, skipped) = await Listed("/tree", User(_root), skipped: true);
        var folders = await Folders();

        await result.IsSuccess();
        await Assert.That(files).DoesNotContain("nowhere");
        await Assert.That(files).EndsWith("/tree/a.txt");
        await Assert.That(folders).DoesNotContain("nowhere");
    }

    // ── 14b ──

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkToAFolderInsideTheApp_HasItsFilesListedUnderItsName_AndAsksNobody()
    {
        System.IO.Directory.CreateDirectory(At("app", "elsewhere"));
        await System.IO.File.WriteAllTextAsync(At("app", "elsewhere", "there.txt"), "x");
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("app", "elsewhere"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).Contains("/tree/link/there.txt");
        await Assert.That(listed).Contains("/tree/a.txt");
        await Assert.That(skipped).IsEmpty();
        await Assert.That(Questions).IsEqualTo(0).Because(Shown);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ARecursiveListing_WithALinkLeadingBackUp_Ends_AndListsEachFileOnce()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree", "under"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "under", "b.txt"), "b");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "under", "up"), At("app", "tree"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true).WaitAsync(TimeSpan.FromSeconds(60));

        await result.IsSuccess();
        await Assert.That(listed.Split(';').Length).IsEqualTo(2).Because(listed);
        await Assert.That(skipped).IsEmpty();
    }

    // a/toB leads to b and b/toA back to a: both are there under their own names, so neither link adds anything (60)
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task TwoLinksLeadingToEachOther_AddNothing_AndAreNotNamed()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree", "a"));
        System.IO.Directory.CreateDirectory(At("app", "tree", "b"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a", "x.txt"), "x");
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "b", "y.txt"), "y");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "a", "toB"), At("app", "tree", "b"));
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "b", "toA"), At("app", "tree", "a"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true).WaitAsync(TimeSpan.FromSeconds(60));

        await result.IsSuccess();
        await Assert.That(listed).Contains("/tree/a/x.txt");
        await Assert.That(listed).Contains("/tree/b/y.txt");
        await Assert.That(listed.Split(';').Length).IsEqualTo(2).Because(listed);
        await Assert.That(skipped).IsEmpty();
    }

    // the link's name comes before the folder's, and the folder's own is still the one listed (60)
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkToAFolderUnderTheOneListed_AddsNothing()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree", "real"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "real", "there.txt"), "x");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("app", "tree", "real"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).Contains("/tree/real/there.txt");
        await Assert.That(Times(listed, "there.txt")).IsEqualTo(1).Because(listed);
        await Assert.That(skipped).IsEmpty();
        await Assert.That(Questions).IsEqualTo(0).Because(Shown);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkToAFolderAboveTheOneListed_IsNotGoneInto_AndIsNamed()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "above"), At("app"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true).WaitAsync(TimeSpan.FromSeconds(60));

        await result.IsSuccess();
        await Assert.That(listed.Split(';').Length).IsEqualTo(1).Because(listed);
        await SkippedOnly(skipped, "above");
    }

    // ── 15 ──

    [Test]
    public async Task AFolderThatCantBeRead_IsSkippedAndNamed_AndTheOtherFilesAreListed()
    {
        Tree();
        using var context = WithALockedFolder();

        var (result, listed, skipped) = await Listed("/tree", context, skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).Contains("a.txt");
        await Assert.That(listed).Contains("b.txt");
        await Assert.That(listed).DoesNotContain("c.txt");
        await Assert.That(skipped.Split(';').Length).IsEqualTo(1);
        await Assert.That(skipped).Contains("locked");
    }

    // ── 17 ──

    [Test]
    public async Task TheFolderTheStepNames_CantBeRead_IsAnError()
    {
        Tree();
        using var context = WithALockedFolder();

        var (result, listed, _) = await Listed("/tree/locked", context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError").Because(result.Error.Message);
        await Assert.That(listed).IsEmpty();
    }

    // ── 18 ──

    [Test]
    [Arguments("copy")]
    [Arguments("move")]
    [Arguments("delete")]
    public async Task ACopyAMoveAndADelete_StopAtAFolderTheyCantRead_AndNothingIsTouched(string verb)
    {
        Tree();
        using var context = WithALockedFolder();
        var action = verb == "delete"
            ? Make.Action(User(_root), "file", "delete", ("Path", "/tree"), ("Recursive", true))
            : Make.Action(User(_root), "file", verb, ("Source", "/tree"), ("Destination", "/copied"));
        var goal = await Load(_root, "Work", Make.Step("do it", action));

        var result = await goal.Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IOError").Because(result.Error.Message);
        await Assert.That(System.IO.File.Exists(At("app", "tree", "a.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("app", "tree", "open", "b.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("app", "tree", "locked", "c.txt"))).IsTrue();
        await Assert.That(System.IO.Directory.Exists(At("app", "copied"))).IsFalse();
    }

    // ── 34 ──

    // a goal of the app's own, one in a folder that can't be read, and one behind a link to a folder of goals
    private void Goals(string suffix)
    {
        void Goal(string name, params string[] folder)
            => System.IO.File.WriteAllText(At([.. folder, name + suffix]), name + "\n- write out 'hi'\n");
        System.IO.Directory.CreateDirectory(At("app", "lockedfolder"));
        System.IO.Directory.CreateDirectory(At("outside"));
        Goal("Mine", "app");
        Goal("Closed", "app", "lockedfolder");
        Goal("Behind", "outside");
        System.IO.Directory.CreateSymbolicLink(At("app", "linkedfolder"), At("outside"));
    }

    private global::app.actor.context.@this Closed()
        => new(_root, _root.actor.list.User, parent: User(_root), filesystem: new Refusing(_root.filesystem, At("app", "lockedfolder")));

    private System.IO.MemoryStream Channel(string name)
    {
        var written = new System.IO.MemoryStream();
        var channels = _root.actor.list.User.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, name, written,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        return written;
    }

    private static string Written(System.IO.MemoryStream written) => System.Text.Encoding.UTF8.GetString(written.ToArray());

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ABuild_GoesOnPastAFolderItDoesntGoInto_AndSaysWhich()
    {
        Goals(".goal");
        var warnings = Channel("builder");
        using var context = Closed();

        var result = await Make.Action(User(_root), "build", "goals", ("Path", "/")).Start(context);

        await result.IsSuccess();
        var built = ((global::app.type.item.list.@this)(await result.Value())!).Items(context).Count();
        await Assert.That(built).IsEqualTo(1);
        await Assert.That(Written(warnings)).Contains("lockedfolder");
        await Assert.That(Written(warnings)).Contains("linkedfolder");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ATestRun_GoesOnPastAFolderItDoesntGoInto_AndItsReportSaysWhich()
    {
        _root.Testing();
        Goals(".test.goal");
        var output = Channel(global::app.channel.list.@this.Output);
        using var context = Closed();

        var found = await Make.Action(User(_root), "test", "discover", ("Path", "/")).Start(context);
        await found.IsSuccess();
        var tests = (global::app.type.item.list.@this<global::app.test.@this>)(await found.Value())!;
        foreach (var test in tests.Items()) _root.test!.list.Add(test);
        await Make.Action(User(_root), "test", "report").Start(context);

        await Assert.That(tests.Items().Count()).IsEqualTo(1);
        await Assert.That(Written(output)).Contains("lockedfolder");
        await Assert.That(Written(output)).Contains("linkedfolder");
    }

    // app/from holds a link to app/elsewhere, which holds the one goal: only going through the link finds it under from/
    private void GoalBehindALinkInside(string suffix)
    {
        System.IO.Directory.CreateDirectory(At("app", "elsewhere"));
        System.IO.File.WriteAllText(At("app", "elsewhere", "Linked" + suffix), "Linked\n- write out 'hi'\n");
        System.IO.Directory.CreateDirectory(At("app", "from"));
        System.IO.Directory.CreateSymbolicLink(At("app", "from", "link"), At("app", "elsewhere"));
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ABuild_GoesThroughALinkToAFolderInsideTheApp()
    {
        GoalBehindALinkInside(".goal");
        var warnings = Channel("builder");

        var result = await Make.Action(User(_root), "build", "goals", ("Path", "/from")).Start(User(_root));

        await result.IsSuccess();
        var built = ((global::app.type.item.list.@this)(await result.Value())!).Items(User(_root)).Count();
        await Assert.That(built).IsEqualTo(1);
        await Assert.That(Written(warnings)).DoesNotContain("link");
        await Assert.That(Questions).IsEqualTo(0).Because(Shown);
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ATestRun_GoesThroughALinkToAFolderInsideTheApp()
    {
        _root.Testing();
        GoalBehindALinkInside(".test.goal");

        var found = await Make.Action(User(_root), "test", "discover", ("Path", "/from")).Start(User(_root));

        await found.IsSuccess();
        var tests = (global::app.type.item.list.@this<global::app.test.@this>)(await found.Value())!;
        await Assert.That(tests.Items().Count()).IsEqualTo(1);
        await Assert.That(Questions).IsEqualTo(0).Because(Shown);
    }
}
