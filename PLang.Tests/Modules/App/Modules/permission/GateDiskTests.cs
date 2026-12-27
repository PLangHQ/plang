using System.Reflection;
using Make = global::PLang.Tests.Shared.Make;
using Verb = global::app.type.item.path.verb;
using Disk = global::app.type.item.path.file.filesystem.@this;
using Overlay = global::app.type.item.path.file.filesystem.overlay.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>permission-gate test.md rows 35 and 40 to 46: only the path reaches the disk. A step reaches the folders
/// through the app's tree, as paths, and each checks itself.</summary>
public class GateDiskTests : GateFixture
{
    private static void Write(string file, string content)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        System.IO.File.WriteAllText(file, content);
    }

    private static async Task<string> Text(global::app.actor.context.@this context, string name)
    {
        var variable = await context.Variable.Get(name);
        if (!variable.IsInitialized) return "";
        var value = await variable.Value();
        if (value is not global::app.type.item.list.@this list) return value?.ToString() ?? "";
        var entries = new List<string>();
        foreach (var entry in list.Items(context)) entries.Add((await entry.Value())?.ToString() ?? "");
        return string.Join(";", entries);
    }

    // a build's own context: its filesystem is an overlay, so the disk is never touched
    private global::app.actor.context.@this Building()
        => new(_root, _root.actor.list.User, parent: User(_root), filesystem: new Overlay(_root.filesystem));

    // ── 35 ──

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ARecursiveListing_AnswersItsFilesystemsOwnFolders(bool build)
    {
        Write(At("app", "tree", "stays", "kept.txt"), "kept");
        Write(At("app", "tree", "gone", "deleted.txt"), "deleted");
        // a link to a folder is gone into as any folder (35)
        Write(At("app", "elsewhere", "there.txt"), "there");
        System.IO.Directory.CreateSymbolicLink(At("app", "tree", "link"), At("app", "elsewhere"));
        using var building = Building();
        var context = build ? building : User(_root);
        var goal = await Load(_root, "Work",
            Make.Step("save 'new' to '/tree/made/new.txt'", Make.Action(User(_root), "file", "save", ("Path", "/tree/made/new.txt"), ("Value", "new"))),
            Make.Step("delete '/tree/gone', recursive", Make.Action(User(_root), "file", "delete", ("Path", "/tree/gone"), ("Recursive", true))),
            Make.Step("list files, write to %files%", Make.Action(User(_root), "file", "list", ("Path", "/tree"), ("Recursive", true)),
                Set(_root, "files", "%!data%")),
            Make.Step("set %skipped% = %files!skipped%", Set(_root, "skipped", "%files!skipped%")));

        var result = await goal.Start(context);

        await result.IsSuccess();
        var files = await Text(context, "files");
        await Assert.That(files).Contains("/tree/made/new.txt");
        await Assert.That(files).Contains("/tree/stays/kept.txt");
        await Assert.That(files).DoesNotContain("deleted.txt");
        await Assert.That(files).Contains("/tree/link/there.txt");
        await Assert.That(await Text(context, "skipped")).IsEmpty();
        await Assert.That(System.IO.Directory.Exists(At("app", "tree", "made"))).IsEqualTo(!build);
    }

    // ── 41 ──

    // outside the root app: elsewhere/ holds one folder, whose name nothing may answer before the app may read
    private const string Unseen = "unseen-folder";

    private string Elsewhere()
    {
        System.IO.Directory.CreateDirectory(At("elsewhere", Unseen));
        return Place(_root, At("elsewhere")).Raw;
    }

    private global::app.goal.step.action.@this Folders(string place)
        => Set(_root, "folders", $"%!app.filesystem.folder[\"{place}\"].list%");

    [Test]
    public async Task TheFoldersOfAFolderOutside_AreRefused_AndNoNameIsAnswered()
    {
        var place = Elsewhere();
        var goal = await Load(_root, "Work", Make.Step("set %folders% = the folders there", Folders(place)));

        var result = await goal.Start(User(_root));

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Error!.Message).DoesNotContain(Unseen);
        await Assert.That(await Text(User(_root), "folders")).DoesNotContain(Unseen);
    }

    [Test]
    public async Task TheFoldersOfAFolderOutside_WithPermission_AreAnswered()
    {
        var place = Elsewhere();
        await _root.Give(Place(_root, At("elsewhere")), Verb.read);
        var goal = await Load(_root, "Work", Make.Step("set %folders% = the folders there", Folders(place)));

        var result = await goal.Start(User(_root));

        await result.IsSuccess();
        await Assert.That(await Text(User(_root), "folders")).EndsWith("/elsewhere/" + Unseen);
    }

    [Test]
    public async Task TheFoldersOfAFolderOutside_WhereTheQuestionWaits_AnswerTheQuestion()
    {
        var place = Elsewhere();

        var ran = await Waiting(Folders(place));

        await Waits(ran);
        await Assert.That(await Text(User(_root), "folders")).DoesNotContain(Unseen);
    }

    // ── 42 ──

    [Test]
    public async Task AFolder_IsAPathToAStep()
    {
        // root is a file path a step already reaches: a folder says of itself what that one does
        var goal = await Load(_root, "Work",
            Make.Step("set %root% = %!app.filesystem.root!type%", Set(_root, "root", "%!app.filesystem.root!type%")),
            Make.Step("set %type% = %!app.filesystem.folder!type%", Set(_root, "type", "%!app.filesystem.folder!type%")));

        var result = await goal.Start(User(_root));

        await result.IsSuccess();
        var path = await Text(User(_root), "root");
        await Assert.That(path).StartsWith("path");
        await Assert.That(await Text(User(_root), "type")).IsEqualTo(path);
        await Assert.That(_root.type.list.Contains("folder")).IsFalse();
    }

    // ── 43 ──

    [Test]
    public async Task ARecursiveListingOutside_AllowedOnTheFolderAlone_FindsWhatIsUnderIt_AndAsksOnce()
    {
        Write(At("data", "a", "b", "deep.txt"), "deep");
        Typed("y", "n", "n");

        var goal = await Load(_root, "Work",
            Make.Step("list files, write to %files%", Make.Action(User(_root), "file", "list", ("Path", Place(_root, At("data"))), ("Recursive", true)),
                Set(_root, "files", "%!data%")));

        var result = await goal.Start(User(_root));

        await Assert.That(result.Success).IsTrue().Because($"{result.Error?.Message}\nshown: {Shown}");
        await Assert.That(await Text(User(_root), "files")).EndsWith("/data/a/b/deep.txt");
        await Assert.That(Shown.Split("Allow an app to").Length - 1).IsEqualTo(1).Because(Shown);
    }

    // the permission already held: nobody is asked
    [Test]
    public async Task ARecursiveListingOutside_HeldForTheFolderAlone_FindsWhatIsUnderIt()
    {
        Write(At("data", "a", "b", "deep.txt"), "deep");
        await _root.Give(Place(_root, At("data")), Verb.read);
        var goal = await Load(_root, "Work",
            Make.Step("list files, write to %files%", Make.Action(User(_root), "file", "list", ("Path", Place(_root, At("data"))), ("Recursive", true)),
                Set(_root, "files", "%!data%")));

        var result = await goal.Start(User(_root));

        await result.IsSuccess();
        await Assert.That(await Text(User(_root), "files")).EndsWith("/data/a/b/deep.txt");
        await Assert.That(Shown).DoesNotContain("Allow an app to");
    }

    // ── 44 ──

    [Test]
    [Arguments("disk")]
    [Arguments("build")]
    public async Task NoMethodOfAFilesystem_IsPublic(string which)
    {
        // named by a word: TUnit's generated source drops the @ of a type called this
        var filesystem = which == "disk" ? typeof(Disk) : typeof(Overlay);
        var open = filesystem.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName).Select(method => method.Name).Distinct();

        await Assert.That(string.Join(", ", open)).IsEqualTo("");
    }

    [Test]
    [Arguments("root")]
    [Arguments("os")]
    [Arguments("folder")]
    public async Task TheFilesystemsFolders_ArePublic(string name)
    {
        await Assert.That(typeof(Disk).GetProperties().Select(property => property.Name)).Contains(name);
    }

    // ── 45 ──

    [Test]
    public async Task APackOfSomethingOutside_AnswersTheSame_WhetherItIsThereOrNot()
    {
        System.IO.Directory.CreateDirectory(At("there"));
        Typed("n", "n");

        async Task<global::app.data.@this> Pack(string name)
            => await Does(_root, Make.Action(User(_root), "archive", "pack", ("Value", Place(_root, At(name))), ("Format", "tar")));

        var there = await Pack("there");
        var nothing = await Pack("nothing");

        await Assert.That(there.Error?.Key).IsEqualTo("PermissionDenied").Because(there.Error?.Message ?? "it went on");
        await Assert.That(nothing.Error?.Key).IsEqualTo("PermissionDenied").Because(nothing.Error?.Message ?? "it went on");
    }

    // ── 46 ──

    // the target holds the source: moving over it would take the source away first
    [Test]
    [Arguments("tmp", "/", false)]
    [Arguments("tmp", "/", true)]
    [Arguments("a/tmp", "a", false)]
    [Arguments("a/tmp", "a", true)]
    public async Task AMoveOverWhatHoldsTheSource_IsRefused_AndNothingIsTouched(string source, string target, bool build)
    {
        Write(At("app", source, "new.txt"), "new");
        Write(At("app", "a", "kept.txt"), "kept");
        using var building = Building();
        var context = build ? building : User(_root);
        var goal = await Load(_root, "Work", Make.Step("do it", Make.Action(User(_root), "file", "move",
            ("Source", source), ("Destination", target), ("Overwrite", true))));

        var result = await goal.Start(context);

        await Assert.That(System.IO.File.Exists(At("app", source, "new.txt"))).IsTrue().Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.Exists(At("app", "a", "kept.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("app", "secret.txt"))).IsTrue();
        await result.IsFailure();
        // a build's deletes are its own: what it says is gone is gone for it
        await Assert.That(context.Filesystem.IsFile(new global::app.type.item.path.file.@this(At("app", "a", "kept.txt"),
            _root.type.list["path"].Kinded("file")))).IsTrue();
    }
}
