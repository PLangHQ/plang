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
        public override IEnumerable<FilePath> List(FilePath folder, string pattern, bool recursive)
        {
            var at = folder.Absolute.TrimEnd('/');
            // as the OS refuses it: the folder itself, and a walk that would go into it
            if (at == _closed || recursive && _closed.StartsWith(at + "/", StringComparison.Ordinal))
                throw new UnauthorizedAccessException($"Access to the path '{_closed}' is denied.");
            return base.List(folder, pattern, recursive);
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

    // ── 14 ──

    // the listing went on past one folder it didn't go into, named in %files!skipped%: the link
    private static async Task SkippedOnly(string skipped, string link)
    {
        await Assert.That(skipped.Split(';').Length).IsEqualTo(1).Because(skipped);
        await Assert.That(skipped).EndsWith("/tree/" + link);
    }

    [Test]
    public async Task ARecursiveListing_NamesALinkToAFolderOutside_AndListsNothingUnderIt()
    {
        System.IO.Directory.CreateDirectory(At("outside"));
        await System.IO.File.WriteAllTextAsync(At("outside", "not-yours.txt"), "x");
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("outside"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).DoesNotContain("not-yours");
        await Assert.That(listed).EndsWith("/tree/a.txt");
        await SkippedOnly(skipped, "link");
    }

    // ── 14b ──

    [Test]
    public async Task ARecursiveListing_NamesALinkToAFolderInsideTheApp_AndListsNothingUnderIt()
    {
        System.IO.Directory.CreateDirectory(At("app", "elsewhere"));
        await System.IO.File.WriteAllTextAsync(At("app", "elsewhere", "there.txt"), "x");
        System.IO.Directory.CreateDirectory(At("app", "tree"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("app", "elsewhere"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true);

        await result.IsSuccess();
        await Assert.That(listed).DoesNotContain("there.txt");
        await Assert.That(listed).EndsWith("/tree/a.txt");
        await SkippedOnly(skipped, "link");
    }

    [Test]
    public async Task ARecursiveListing_WithALinkLeadingBackUp_Ends_AndListsEachFileOnce()
    {
        System.IO.Directory.CreateDirectory(At("app", "tree", "under"));
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "a.txt"), "a");
        await System.IO.File.WriteAllTextAsync(At("app", "tree", "under", "b.txt"), "b");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "under", "up"), At("app", "tree"));

        var (result, listed, skipped) = await Listed("/tree", User(_root), skipped: true).WaitAsync(TimeSpan.FromSeconds(60));

        await result.IsSuccess();
        await Assert.That(listed.Split(';').Length).IsEqualTo(2).Because(listed);
        await SkippedOnly(skipped, "under/up");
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

    // ── 36: folder.list asks no permission, so no step reaches it ──

    // a step that uses the name; root and os are the filesystem's plang names, the control that the node is reached
    private async Task<global::app.data.@this> Used(string name)
    {
        var goal = await Load(_root, "Reaching", Make.Step($"set %reached% = {name}", Set(_root, "reached", name)));
        return await goal.Start(User(_root));
    }

    [Test]
    [Arguments("%!app.filesystem.root%")]
    [Arguments("%!app.filesystem.os%")]
    public async Task AStep_ReachesTheFilesystemsOwnPlangNames(string name)
    {
        var result = await Used(name);

        await result.IsSuccess();
    }

    [Test]
    [Arguments("%!app.filesystem.folder%")]
    [Arguments("%!app.filesystem.Folder%")]
    [Arguments("%!app.filesystem.folder.list%")]
    [Arguments("%!app.filesystem.folder[\"/\"].list%")]
    public async Task AStep_CantReachTheFilesystemsFolders(string name)
    {
        var result = await Used(name);

        await Assert.That(result.Success).IsFalse().Because($"{name} was reached: {await Text(User(_root), "reached")}");
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotFound").Because(result.Error.Message);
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
}
