using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Default = global::app.module.permission.code.Default;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// A step's <c>check permission</c> answers as the gate does: ok in the app's own folder, and in the os folder to read and
/// run, with nobody asked. A link there is asked about where the gate finds it. A place the gate hands the check itself is
/// asked about as it is, never followed.
/// </summary>
public class CheckOwnFolderTests
{
    private string _dir = null!;
    private global::app.@this _app = null!;

    [Before(Test)]
    public async Task Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_checkown_" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app"));
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "outside"));
        await System.IO.File.WriteAllTextAsync(Out("secret.txt"), "outside");
        _app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;
    private string In(string name) => System.IO.Path.Combine(_dir, "app", name);
    private string Out(string name) => System.IO.Path.Combine(_dir, "outside", name);

    // `check permission to <verb> <path>`, a step of the app's own, with the event the os ships bound
    private async Task<global::app.data.@this> Checked(string path, Verb verb)
    {
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, "Check", "/Check.goal",
            Make.Step("check permission", Make.Action(Ctx, "permission", "check", ("Path", path), ("Verb", verb.ToString())))));
        _app.goal.list.Add(goal);
        return await goal.Start(Ctx);
    }

    // the app's handler gives whatever it is asked for; %asked% counts each request for a permission
    private async Task Giving()
    {
        await Ctx.Variable.Set("asked", new List<object?>());
        _app.goal.list.Add(Make.Goal(Ctx, "CountAsked", Make.Step("add 1 to %asked%",
            Make.Action(Ctx, "list", "add", Make.Param(Ctx, "ListName", "asked", "variable"), ("Value", 1)))));
        await (await Make.Action(Ctx, "on", "event", ("Event", "%!app.module.permission.request.on.start%"), ("When", "before"),
            ("Action", Make.Call(Ctx, "CountAsked"))).Start(Ctx)).IsSuccess();
        var system = _app.actor.list.System.Context;
        _app.goal.list.Add(Make.Goal(system, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to %path% for good",
                Make.Action(system, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"), .. system.ForGood()])),
            Make.Step("return it", Make.Action(system, "goal", "return", ("Data", "%!data%")))));
    }

    private async Task<int?> Asked()
        => ((await (await Ctx.Variable.Get("asked")).Value()) as global::app.type.item.list.@this)?.CountRaw;

    private async Task<int> Kept()
        => (await (await _app.store.GetAll<Path>(Default.Exact)).Value())!.Items(Ctx).Count();

    // the refusal names where verb was refused
    private static async Task Refused(global::app.data.@this answer, Verb verb, string place)
    {
        var denied = answer.Error as global::app.error.PermissionDenied;
        await Assert.That(denied).IsNotNull().Because($"{answer.Error?.Key}: {answer.Error?.Message}");
        await Assert.That(denied!.Verb).IsEqualTo(verb);
        await Assert.That(denied.Path!.Absolute).IsEqualTo(place);
    }

    [Test]
    [Arguments(Verb.read)]
    [Arguments(Verb.write)]
    [Arguments(Verb.delete)]
    [Arguments(Verb.execute)]
    public async Task AFileInTheAppsOwnFolder_IsOk_NobodyAsked_NothingKept(Verb verb)
    {
        await Giving();

        await (await Checked("/data/report.csv", verb)).IsSuccess();

        await Assert.That(await Asked()).IsEqualTo(0);
        await Assert.That(await Kept()).IsEqualTo(0);
    }

    // the handler is reached by a check the gate would refuse: the count above can be other than 0
    [Test]
    public async Task AFileOutsideTheApp_AsksTheHandler()
    {
        await Giving();

        await (await Checked("/" + Out("secret.txt"), Verb.read)).IsSuccess();

        await Assert.That(await Asked()).IsEqualTo(1);
        await Assert.That(await Kept()).IsEqualTo(1);
    }

    [Test]
    public async Task TheOsFolder_IsReadAndRun_NeverWritten()
    {
        var file = System.IO.Path.Combine(_app.filesystem.os.Absolute, "system", "Start.goal");

        await (await Checked("/" + file, Verb.read)).IsSuccess();
        await (await Checked("/" + file, Verb.execute)).IsSuccess();
        var written = await Checked("/" + file, Verb.write);
        await Refused(written, Verb.write, file);
        await Assert.That(written.Error!.Message).IsEqualTo($"Permission denied: write {file}");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkInTheAppLeadingOut_IsReadWhereItLeads_AndDeletedWhereItIs()
    {
        System.IO.File.CreateSymbolicLink(In("lnk"), Out("secret.txt"));

        await Refused(await Checked("/lnk", Verb.read), Verb.read, Out("secret.txt"));
        await (await Checked("/lnk", Verb.delete)).IsSuccess();
    }

    // a permission on where the link leads is what a check through the link counts
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkInTheAppLeadingOut_IsOk_WithAPermissionWhereItLeads()
    {
        System.IO.File.CreateSymbolicLink(In("lnk"), Out("secret.txt"));
        await _app.Give(Ctx.File(Out("secret.txt")), Verb.read);

        await (await Checked("/lnk", Verb.read)).IsSuccess();
    }

    [Test]
    public async Task TheStores_AreDenied()
    {
        var error = (await Checked("/.data/data.sqlite", Verb.read)).Error;

        await Assert.That(error).IsTypeOf<global::app.error.StoreDenied>();
        await Assert.That(error!.Message).IsEqualTo($"Permission denied: read {System.IO.Path.Combine(In(".data"), "data.sqlite")}: it is in an app's stores, which no permission gives");
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkToTheStores_IsDenied()
    {
        System.IO.Directory.CreateDirectory(In(".data"));
        System.IO.Directory.CreateSymbolicLink(In("into"), In(".data"));

        await Assert.That((await Checked("/into/data.sqlite", Verb.read)).Error).IsTypeOf<global::app.error.StoreDenied>();
    }

    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ALinkLoop_IsRefusedAsOne()
    {
        System.IO.File.CreateSymbolicLink(In("a"), In("b"));
        System.IO.File.CreateSymbolicLink(In("b"), In("a"));

        await Assert.That((await Checked("/a", Verb.read)).Error?.Key).IsEqualTo("LinkLoop");
    }

    // a move onto /outside/lnk -> <app>/in.txt replaces an entry outside the app: refused there, though the link leads in
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AMoveOntoALinkOutsideLeadingIn_IsRefused()
    {
        await System.IO.File.WriteAllTextAsync(In("in.txt"), "in");
        await System.IO.File.WriteAllTextAsync(In("x.txt"), "x");
        System.IO.File.CreateSymbolicLink(Out("lnk"), In("in.txt"));

        var moved = await Ctx.File(In("x.txt")).MoveTo(Ctx.File(Out("lnk")), overwrite: true, Ctx);

        await Refused(moved, Verb.write, Out("lnk"));
        await Assert.That(new System.IO.FileInfo(Out("lnk")).LinkTarget).IsNotNull();
        await Assert.That(System.IO.File.Exists(In("x.txt"))).IsTrue();
    }

    // a move from it takes the entry away: refused there
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AMoveFromALinkOutsideLeadingIn_IsRefused()
    {
        await System.IO.File.WriteAllTextAsync(In("in.txt"), "in");
        System.IO.File.CreateSymbolicLink(Out("lnk"), In("in.txt"));

        var moved = await Ctx.File(Out("lnk")).MoveTo(Ctx.File(In("moved")), overwrite: true, Ctx);

        await Refused(moved, Verb.read, Out("lnk"));
        await Assert.That(new System.IO.FileInfo(Out("lnk")).LinkTarget).IsNotNull();
        await Assert.That(System.IO.Path.Exists(In("moved"))).IsFalse();
    }
}
