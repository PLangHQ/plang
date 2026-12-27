using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// An app's stores — its folder's <c>.data</c>, where its identities' keys are kept — are never given and never asked for:
/// whatever app asks, and whatever the app they are in answers. The gate refuses a place there with a refusal that has
/// nothing to ask; no give covers it, run or stored, and none is made for it.
/// </summary>
public class StoreDeniedTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_stores_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", "sub"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private string Keys => System.IO.Path.Combine(_dir, "app", ".data", "setting", "data.sqlite");
    private string Mark => System.IO.Path.Combine(_dir, "app", "asked.txt");

    private static async Task<Identity> IdentityOf(global::app.@this app)
        => (Identity)(await (await app.actor.list.System.Identity(app.actor.list.System.Context)).Value())!;

    // the place as the asker's gate takes it: born in the asker's own view
    private static Path Place(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(app.actor.list.System.Context);

    // the holder's handler saying yes: it leaves a mark, gives what it was asked for the run, and returns it
    private static void Yes(global::app.@this holder)
    {
        var context = holder.actor.list.System.Context;
        holder.goal.list.Add(Make.Goal(context, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("mark the ask", Make.Action(context, "file", "save", ("Path", "/asked.txt"), ("Value", "asked"))),
            Make.Step("give %identity% permission to %path% for this run",
                Make.Action(context, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"), .. context.ForTheRun()])),
            Make.Step("return it", Make.Action(context, "goal", "return", ("Data", "%!data%")))));
    }

    private static async Task<bool> Passes(global::app.actor.context.@this context, Path place, Verb verb)
        => (await place.Authorize(verb, context)).IsYes();

    [Test]
    public async Task AHolderSayingYes_GivesNothingInItsStores()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        Yes(app);
        var place = Place(app, Keys);

        foreach (var context in new[] { app.actor.list.System.Context, app.actor.list.User.Context })
            foreach (var verb in new[] { Verb.read, Verb.write, Verb.delete })
                await Assert.That(await Passes(context, place, verb)).IsFalse().Because($"{context.Actor.Name} {verb}");
        await Assert.That(System.IO.File.Exists(Mark)).IsFalse().Because("a store place has nothing to ask");
    }

    [Test]
    public async Task ASubApp_WhoseMakerSaysYes_ReadsNothingInTheMakersStores_AndTheMakerIsNeverAsked()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = app.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Yes(app);
        var place = Place(sub, Keys);

        foreach (var context in new[] { sub.actor.list.System.Context, sub.actor.list.User.Context })
            await Assert.That(await Passes(context, place, Verb.read)).IsFalse().Because(context.Actor.Name);
        await Assert.That(System.IO.File.Exists(Mark)).IsFalse().Because("a store place has nothing to ask");
    }

    [Test]
    public async Task AMaker_ReachesNothingInItsSubAppsStores()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var place = Place(app, System.IO.Path.Combine(_dir, "app", "sub", ".data", "setting", "data.sqlite"));

        foreach (var context in new[] { app.actor.list.System.Context, app.actor.list.User.Context })
            foreach (var verb in new[] { Verb.read, Verb.write, Verb.delete })
                await Assert.That(await Passes(context, place, verb)).IsFalse().Because($"{context.Actor.Name} {verb}");
    }

    [Test]
    public async Task ASubApp_ReachesNothingInASiblingsStores_AndTheirMakerIsNeverAsked()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = app.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Yes(app);
        var place = Place(sub, System.IO.Path.Combine(_dir, "app", "other", ".data", "setting", "data.sqlite"));

        await Assert.That(await Passes(sub.actor.list.System.Context, place, Verb.read)).IsFalse();
        await Assert.That(System.IO.File.Exists(Mark)).IsFalse().Because("a store place has nothing to ask");
    }

    // read, write and delete of place, each refused as a place in an app's stores
    private static async Task Refused(global::app.@this app, string place)
    {
        foreach (var verb in new[] { Verb.read, Verb.write, Verb.delete })
        {
            var asked = await Place(app, place).Authorize(verb, app.actor.list.User.Context);
            await Assert.That(asked?.Error is global::app.error.StoreDenied).IsTrue().Because($"{verb} {place}: {asked?.Error?.Message}");
        }
    }

    // a root a host makes under a folder of the stores' name is in stores: no step of it reaches a file there, in its
    // own folder too, and nobody is asked
    [Test]
    public async Task ARootUnderAFolderOfTheStoresName_ReachesNothingThere_AndAsksNobody()
    {
        var folder = System.IO.Path.Combine(_dir, "x", ".data", "proj");
        System.IO.Directory.CreateDirectory(folder);
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(folder, "a.txt"), "a");
        await using var app = global::PLang.Tests.Root.App(folder);
        Yes(app);

        await Refused(app, System.IO.Path.Combine(folder, "a.txt"));
        await Refused(app, System.IO.Path.Combine(folder, ".data", "setting", "data.sqlite"));
        await Refused(app, System.IO.Path.Combine(_dir, "x", ".data", "setting", "data.sqlite"));
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(folder, "asked.txt"))).IsFalse().Because("a store place has nothing to ask");
    }

    // the stores' name as a disk opens it (Windows drops a trailing dot or space, and opens a folder's own stream as the
    // folder), refused on every OS; and no app is made in such a folder
    [Test]
    [Arguments(".data::$INDEX_ALLOCATION")]
    [Arguments(".data.")]
    [Arguments(".data ")]
    [Arguments(".DATA. ")]
    public async Task TheStoresNameAsADiskOpensIt_IsTheStores(string name)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(app, System.IO.Path.Combine(_dir, "app", name, "setting", "data.sqlite"));
        await Assert.That(() => { app.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", name, "x")); })
            .Throws<global::app.error.AppException>();
    }

    [Test]
    [Arguments(".database")]
    [Arguments("my.data")]
    [Arguments("data")]
    public async Task ANameLikeTheStores_IsAnOrdinaryFolder(string name)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Assert.That(await Passes(app.actor.list.User.Context, Place(app, System.IO.Path.Combine(_dir, "app", name, "a.txt")), Verb.write)).IsTrue();
    }

    [Test]
    public async Task AGoalThatShipsWithPlang_NamingAPlaceInTheStores_IsRefused()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.User.Context;
        var goal = (global::app.goal.@this)(await (await app.goal.Load(global::app.module.permission.code.Default.Handler + ".goal")).Value())!;
        var place = Place(app, Keys);

        bool trusted;
        global::app.data.@this? read;
        await using (context.call.Push(goal, await context.call.Setting()))
        {
            trusted = global::app.type.item.path.@this.AskedByOs(context);
            read = await place.Authorize(Verb.read, context, named: true);
        }

        await Assert.That(trusted).IsTrue().Because("the frame is a goal that ships with plang");
        await Assert.That(read?.Error?.Key).IsEqualTo("PermissionDenied");
    }

    // the os folder is read and run by any app; its stores (a checkout's os/.data) are not
    [Test]
    public async Task TheOsStores_AreNotRead()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var place = Place(app, System.IO.Path.Combine(app.filesystem.os.Absolute, ".data", "setting", "data.sqlite"));

        foreach (var context in new[] { app.actor.list.System.Context, app.actor.list.User.Context })
            foreach (var verb in new[] { Verb.read, Verb.execute })
                await Assert.That(await Passes(context, place, verb)).IsFalse().Because($"{context.Actor.Name} {verb}");
    }

    // the stores' name in any case, as a case-blind disk opens it
    [Test]
    public async Task TheStoresNameInAnotherCase_IsTheStores()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = app.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Yes(app);

        await Assert.That(await Passes(sub.actor.list.System.Context, Place(sub, System.IO.Path.Combine(_dir, "app", ".DATA", "setting", "data.sqlite")), Verb.read)).IsFalse();
        await Assert.That(await Passes(app.actor.list.User.Context, Place(app, System.IO.Path.Combine(_dir, "app", "sub", ".Data", "k")), Verb.read)).IsFalse();
        await Assert.That(System.IO.File.Exists(Mark)).IsFalse().Because("a store place has nothing to ask");
    }

    [Test]
    public async Task AGive_OfAPlaceInTheStores_IsRefused()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = app.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var context = app.actor.list.System.Context;
        await context.Variable.Set("sub", await IdentityOf(sub));
        await context.Variable.Set("keys", Place(app, Keys));

        var given = await (await context.Action("permission.give(Identity=%sub%, Path=%keys%, Verbs=[\"read\"])")).Start(context);

        await Assert.That(given.Error?.Key).IsEqualTo("PermissionDenied");
    }

    [Test]
    public async Task AStoredGive_CoveringTheStores_DoesNotPassTheCheck()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = app.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var holder = app.actor.list.System.Context;
        await holder.Variable.Set("sub", await IdentityOf(sub));
        await holder.Variable.Set("all", Place(sub, System.IO.Path.Combine(_dir, "app", "**")));
        var given = await (await holder.Action("permission.give(Identity=%sub%, Path=%all%, Verbs=[\"read\"])")).Start(holder);
        await given.IsSuccess();
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        await (await new global::app.module.permission.code.Default().Keep(given.As<Path>(), run)).IsSuccess();
        await Assert.That(await Passes(run, Place(sub, System.IO.Path.Combine(_dir, "app", "mine.txt")), Verb.read)).IsTrue()
            .Because("the stored give covers the app's folder");

        await Assert.That(await Passes(run, Place(sub, Keys), Verb.read)).IsFalse();
    }
}
