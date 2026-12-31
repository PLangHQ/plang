using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Permission = global::app.module.permission.type.permission.@this;
using Default = global::app.module.permission.code.Default;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// An app's permissions answer whether it may act on a path its kind's own rules don't allow: a path's Data carrying a
/// permission (<c>%x!permission%</c>) for it (its identity) and the verb, signed by the app the path is in with its own
/// signature, and not past its expiry. The app the path is in is the nearest app holding it, up to the root (126, 129).
/// </summary>
public class PermissionCheckTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_permission_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private static async Task<Identity> IdentityOf(global::app.@this app)
        => (Identity)(await (await app.actor.list.System.Identity(app.actor.list.System.Context)).Value())!;

    // a place as the app's gate refuses it: born in the app's own view (//x outside it, /x inside)
    private static Path Place(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(app.actor.list.System.Context);

    // a path as a step's Path is: typed, resolved in the app
    private static Path Resolved(global::app.@this app, string typed)
        => Path.Resolve(typed, app.actor.list.System.Context);

    // `give permission` run by the giver's System: the path's Data carrying the permission, signed with the giver's key
    private static async Task<global::app.data.@this> Given(global::app.@this giver, Identity to, Path path, params string[] verbs)
    {
        var context = giver.actor.list.System.Context;
        (string name, object? value)[] named = verbs.Length == 0 ? []
            : [("Verbs", new global::app.data.@this<global::app.type.item.list.@this>("Verbs", global::PLang.Tests.Shared.Make.List(verbs.ToList(), context), context: context))];
        return await Make.Action(context, "permission", "give",
            [Whom(context, to), On(context, path), .. named, .. context.ForGood()]).Start(context);
    }

    // the permissions kept by the app, each its own row, through its permission provider
    private static async Task Hold(global::app.@this app, params global::app.data.@this[] given)
    {
        foreach (var data in given) await app.Keep(data);
    }

    // the key a row is kept under, as the app's provider names it
    private static string Key(global::app.@this app, Path path, Verb verb)
        => ((Default)app.Code.Get<global::app.module.permission.code.IPermission>().Item1!).Key(path, verb, app.actor.list.System.Context);

    // the row kept for verb on path, read from the app's store as a check reads it
    private static async Task<global::app.data.@this> Row(global::app.@this app, Path path, Verb verb)
        => await app.store.Get<Path>(path.Glob != null ? Default.Glob : Default.Exact, Key(app, path, verb));

    // `check permission` run by the app's System, as the gate runs it
    private static Task<global::app.data.@this> Checked(global::app.@this app, Path path, Verb verb)
        => Checked(app, path, verb, app.actor.list.System.Context);

    // `check permission` asked in one execution, context
    private static async Task<global::app.data.@this> Checked(global::app.@this app, Path path, Verb verb, global::app.actor.context.@this context)
    {
        var check = new global::app.module.permission.check(context)
        {
            Path = context.Ok(path),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(verb, app.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
        return await new global::app.goal.step.action.composed.@this(check, context).Start(context);
    }

    // The given permission is the path's Data: its value the path as handed, its permission a property beside it, both
    // under the giver's signature.
    [Test]
    public async Task AGivenPermission_IsThePathsData_CarryingItsPermission()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var given = await Given(app, await IdentityOf(app), Place(app, outside), "read", "write");
        await given.IsSuccess();
        await Assert.That(given.Signature).IsNotNull();
        await Assert.That(((Path)(await given.Value())!).Equals(Place(app, outside))).IsTrue();
        var permission = (Permission)(await given.Opened("permission"))!;
        await Assert.That(permission.Verbs.SetEquals([Verb.read, Verb.write])).IsTrue();
        await Assert.That(await permission.Identity.Compare(await IdentityOf(app), context)).IsEqualTo(global::app.data.Comparison.Equal);
    }

    // A row signed by the right app whose permission is no permission — none, a text, a number — counts for nothing:
    // keeping it is refused, and one in the store anyway (kept by another provider, a copied store) is denied.
    [Test]
    [Arguments("absent")]
    [Arguments("text")]
    [Arguments("number")]
    public async Task ASignedRow_WhosePermissionIsMalformed_IsRefusedAndDenied(string form)
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var place = Place(app, outside);
        var holder = app.App(place).actor.list.System.Context;
        var row = holder.Ok<Path>(place);
        if (form == "text") row.Properties["permission"] = "read";
        if (form == "number") row.Properties["permission"] = 7;
        // signed as give signs: by the app the place is in, in plang's store's view
        var asked = await holder.App.actor.list.System.Identity(holder);
        var signed = await ((global::app.module.identity.Identity)(await asked.Value())!).Sign(row, global::app.View.Store, null, null, holder);
        await signed.IsSuccess();

        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();
        var kept = await provider!.Keep(signed.As<Path>(), app.actor.list.System.Context);
        // none is no permission: the keeper says so; one of another type is the permission type's own refusal, answered whole
        await Assert.That(kept.Error?.Key).IsEqualTo(form == "absent" ? "PermissionInvalid" : "CreateItemDeclined");

        await (await app.store.Set(Default.Exact, Key(app, place, Verb.read), signed)).IsSuccess();
        await Assert.That((await Checked(app, place, Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A permission given for the run alone never outlives its run: one in the store anyway (a copied store, another
    // provider) counts for nothing there, where the same permission given for good counts.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ARunPermission_InTheStore_CountsForNothing(bool run)
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var place = Place(app, outside);
        var signed = await Make.Action(context, "permission", "give",
            [Whom(context, await IdentityOf(app)), On(context, place), .. run ? context.ForTheRun() : context.ForGood()]).Start(context);
        await signed.IsSuccess();
        await Assert.That(((Permission)(await signed.Opened("permission"))!).Run).IsEqualTo(run);

        await (await app.store.Set(Default.Exact, Key(app, place, Verb.read), signed)).IsSuccess();
        var answer = await Checked(app, place, Verb.read);
        await Assert.That(answer.Error?.Key).IsEqualTo(run ? "PermissionDenied" : null);
    }

    // `give permission … for this run only`, signed by the giver's System
    private static async Task<global::app.data.@this> GivenForTheRun(global::app.@this giver, Identity to, Path path)
    {
        var context = giver.actor.list.System.Context;
        return await Make.Action(context, "permission", "give",
            [Whom(context, to), On(context, path), .. context.ForTheRun()]).Start(context);
    }

    // a ready Data keeps its own name, so each option's is born with it
    private static (string, object?) Whom(global::app.actor.context.@this context, Identity to)
        => ("Identity", new global::app.data.@this<Identity>("Identity", to, context: context));

    private static (string, object?) On(global::app.actor.context.@this context, Path path)
        => ("Path", new global::app.data.@this<Path>("Path", path, context: context));

    // A permission for the run, kept in one execution, counts for the rest of it and in the executions it starts (a
    // task's child), never in its parent, never in another execution of the same app, and is never stored.
    [Test]
    public async Task ARunPermission_CountsInItsExecution_AndItsChildren_Only()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var system = app.actor.list.System;
        var place = Place(app, outside);
        using var run = new global::app.actor.context.@this(app, system);
        using var task = run.Child(system, run.CancellationToken);
        using var parent = new global::app.actor.context.@this(app, system);
        using var kept = parent.Child(system, parent.CancellationToken);

        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();
        await (await provider!.Keep((await GivenForTheRun(app, await IdentityOf(app), place)).As<Path>(), run)).IsSuccess();
        await (await provider.Keep((await GivenForTheRun(app, await IdentityOf(app), place)).As<Path>(), kept)).IsSuccess();

        await (await Checked(app, place, Verb.read, run)).IsSuccess();
        await (await Checked(app, place, Verb.read, task)).IsSuccess();
        await (await Checked(app, place, Verb.read, kept)).IsSuccess();
        await Assert.That((await Checked(app, place, Verb.read, parent)).Error?.Key).IsEqualTo("PermissionDenied");
        using var next = new global::app.actor.context.@this(app, system);
        await Assert.That((await Checked(app, place, Verb.read, next)).Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That((await Row(app, place, Verb.read)).Peek() is { IsNull: false }).IsFalse();
    }

    // A held permission counts by its own signature, as a stored one does: one a program changes after it was kept holds
    // no signature, and one signed by an app the place isn't in counts for nothing.
    [Test]
    [Arguments("tampered")]
    [Arguments("another signer")]
    public async Task AHeldPermission_CountsOnlyAsItsGiverSigned(string how)
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var other = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "other"));
        var system = app.actor.list.System;
        var place = Place(app, outside);
        using var run = new global::app.actor.context.@this(app, system);
        var given = await GivenForTheRun(how == "tampered" ? app : other, await IdentityOf(app), place);
        await given.IsSuccess();

        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();
        await (await provider!.Keep(given.As<Path>(), run)).IsSuccess();
        if (how == "tampered")
        {
            await (await Checked(app, place, Verb.read, run)).IsSuccess();
            // changed as a program changes it: through the variable that holds it
            await run.Variable.Set("given", given);
            var widened = new Permission(await IdentityOf(app), new HashSet<Verb> { Verb.read, Verb.write }, true, app.type.list[typeof(Permission)]);
            await (await global::PLang.Tests.Shared.Make.Action(run, "variable", "set",
                global::PLang.Tests.Shared.Make.Param(run, "Name", "%given!permission%", "variable"), ("Value", widened)).Start(run)).IsSuccess();
            // the variable holds the kept Data itself, so the write lands on the held permission: it is unsigned
            await Assert.That(given.Signature).IsNull();
        }
        await Assert.That((await Checked(app, place, Verb.read, run)).Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That((await Checked(app, place, Verb.write, run)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // where a permission is kept: held for the run, or stored in its own row, a glob's or an exact place's
    public enum Kept { Held, Glob, Exact }

    // the permission to read, given to `to` by the app the place is in: for a file, or for its folder's every file (a glob),
    // and kept where the asking app's check finds it
    private async Task<global::app.data.@this> Give(global::app.@this app, Identity to, Kept kept, global::app.actor.context.@this run)
    {
        var place = Place(app, System.IO.Path.Combine(_dir, "outside", kept == Kept.Glob ? "*" : "a.txt"));
        var given = kept == Kept.Held ? await GivenForTheRun(app, to, place) : await Given(app, to, place, "read");
        await given.IsSuccess();
        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();
        await (await provider!.Keep(given.As<Path>(), run)).IsSuccess();
        return given;
    }

    // An exact row's key is the store's name for it, not signed: a row that reached another verb's or place's key (a
    // copied store, another provider) is found there, and what it says still decides.
    private static async Task Misplaced(global::app.@this app, global::app.data.@this given, Path place, Verb verb)
        => await (await app.store.Set(Default.Exact, Key(app, place, verb), given)).IsSuccess();

    // A permission to read is none to write or delete.
    [Test]
    [Arguments(Kept.Held)]
    [Arguments(Kept.Glob)]
    [Arguments(Kept.Exact)]
    public async Task APermission_LetsOnlyItsVerbs(Kept kept)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        using var run = new global::app.actor.context.@this(app, app.actor.list.System);
        var place = Place(app, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        var given = await Give(app, await IdentityOf(app), kept, run);
        if (kept == Kept.Exact)
            foreach (var verb in new[] { Verb.write, Verb.delete }) await Misplaced(app, given, place, verb);

        await (await Checked(app, place, Verb.read, run)).IsSuccess();
        await Assert.That((await Checked(app, place, Verb.write, run)).Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That((await Checked(app, place, Verb.delete, run)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A permission for one place (or one folder's files) is none for another.
    [Test]
    [Arguments(Kept.Held)]
    [Arguments(Kept.Glob)]
    [Arguments(Kept.Exact)]
    public async Task APermission_CoversOnlyItsPath(Kept kept)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        using var run = new global::app.actor.context.@this(app, app.actor.list.System);
        var another = Place(app, System.IO.Path.Combine(_dir, kept == Kept.Glob ? "elsewhere" : "outside", "b.txt"));
        var given = await Give(app, await IdentityOf(app), kept, run);
        if (kept == Kept.Exact) await Misplaced(app, given, another, Verb.read);

        await (await Checked(app, Place(app, System.IO.Path.Combine(_dir, "outside", "a.txt")), Verb.read, run)).IsSuccess();
        await Assert.That((await Checked(app, another, Verb.read, run)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A permission on URLs: a * before the query is any run within a part, the query it reaches included; from the ? on,
    // every character is as written.
    [Test]
    [Arguments("https://a.com/*", "https://a.com/x", true)]
    [Arguments("https://a.com/*", "https://a.com/x?id=1", true)]
    [Arguments("https://a.com/*", "https://a.com/x?next=/y", false)]
    [Arguments("https://a.com/*", "https://a.com/x/y", false)]
    [Arguments("https://a.com/*?id=1", "https://a.com/x?id=1", true)]
    [Arguments("https://a.com/*?id=1", "https://a.com/xZid=1", false)]
    [Arguments("https://a.com/*?id=1", "https://a.com/fooid=1", false)]
    [Arguments("https://a.com/*?user=me", "https://a.com/x?admin=1?user=me", false)]
    [Arguments("https://a.com/*?id=*", "https://a.com/x?id=1", false)]
    [Arguments("https://a.com/%2A", "https://a.com/x", false)]
    [Arguments("https://a.com/x%3F", "https://a.com/xy", false)]
    [Arguments("https://a.com/%2A", "https://a.com/%2A", true)]
    public async Task AUrlsWildcard_IsAStarBeforeItsQuery(string given, string asked, bool allowed)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Hold(app, await Given(app, await IdentityOf(app), Resolved(app, given)));

        await Assert.That((await Checked(app, Resolved(app, asked), Verb.read)).Error?.Key)
            .IsEqualTo(allowed ? null : "PermissionDenied");
    }

    // A permission that names no verb is to read, and to nothing else.
    [Test]
    public async Task APermissionNamingNoVerb_IsToRead()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var place = Place(app, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        await Hold(app, await Given(app, await IdentityOf(app), place));

        await (await Checked(app, place, Verb.read)).IsSuccess();
        foreach (var verb in new[] { Verb.write, Verb.delete, Verb.execute })
            await Assert.That((await Checked(app, place, verb)).Error?.Key).IsEqualTo("PermissionDenied").Because(verb.ToString());
    }

    // A permission on a folder's files (*) is none for what is in its folders; one on everything under it (**) is.
    [Test]
    [Arguments("*", false)]
    [Arguments("**", true)]
    public async Task AGlobPermission_ReachesIntoFolders_OnlyWithTwoStars(string glob, bool reaches)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Hold(app, await Given(app, await IdentityOf(app), Place(app, System.IO.Path.Combine(_dir, "outside", glob)), "read"));

        await (await Checked(app, Place(app, System.IO.Path.Combine(_dir, "outside", "a.txt")), Verb.read)).IsSuccess();
        var inside = await Checked(app, Place(app, System.IO.Path.Combine(_dir, "outside", "folder", "a.txt")), Verb.read);
        await Assert.That(inside.Error?.Key).IsEqualTo(reaches ? null : "PermissionDenied");
    }

    // A permission the right app gave another app counts for nothing where this one holds it; the same one given to this
    // app counts.
    [Test]
    [Arguments(Kept.Held)]
    [Arguments(Kept.Glob)]
    [Arguments(Kept.Exact)]
    public async Task APermission_IsOnlyForItsApp(Kept kept)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var other = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "other"));
        using var run = new global::app.actor.context.@this(app, app.actor.list.System);
        var place = Place(app, System.IO.Path.Combine(_dir, "outside", "a.txt"));

        await Give(app, await IdentityOf(other), kept, run);
        await Assert.That((await Checked(app, place, Verb.read, run)).Error?.Key).IsEqualTo("PermissionDenied");

        await Give(app, await IdentityOf(app), kept, run);
        await (await Checked(app, place, Verb.read, run)).IsSuccess();
    }

    // A permission for good, kept through one app, shows to the next check of every app over the same store: the stored
    // rows are read through the store at each ask, never copied.
    [Test]
    public async Task APermissionKeptThroughTheParent_ShowsToTheSubAppsNextCheck()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = new global::app.@this(app.filesystem.root, app.actor.list.User);
        var place = Place(app, outside);
        await Assert.That((await Checked(sub, place, Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
        await Hold(app, await Given(app, await IdentityOf(sub), place, "read"));
        await (await Checked(sub, place, Verb.read)).IsSuccess();
    }

    // A kept permission read back from the store opens to a permission through %x!permission%: the bag holds its item,
    // read unopened, and the asker opens it in the row's context.
    [Test]
    public async Task AKeptPermission_ReadBack_OpensThroughItsBang()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        await Hold(app, await Given(app, await IdentityOf(app), Place(app, outside), "read", "write"));
        var row = await Row(app, Place(app, outside), Verb.read);
        await row.IsSuccess();
        await context.Variable.Set("x", row);
        var opened = await new global::app.type.item.variable.parser.@this("%x!permission%", app.type.list).Whole!.Start(context);
        await opened.IsSuccess();
        var permission = await opened.Value();
        await Assert.That(permission).IsTypeOf<Permission>();
        await Assert.That(((Permission)permission!).Verbs.SetEquals([Verb.read, Verb.write])).IsTrue();
    }

    // A path no app under the root holds is the root's: a permission the root gave itself opens it, and it is still there
    // when the root's permissions are read again from its store.
    [Test]
    public async Task APermissionTheRootGave_IsKeptAndChecked()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
        {
            await Hold(app, await Given(app, await IdentityOf(app), Place(app, outside), "read"));
            await (await Checked(app, Place(app, outside), Verb.read)).IsSuccess();
        }

        await using var again = global::PLang.Tests.Root.App(folder);
        await (await Checked(again, Place(again, outside), Verb.read)).IsSuccess();
        var write = await Checked(again, Place(again, outside), Verb.write);
        await Assert.That(write.Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A permission whose path was changed after it was signed doesn't count, and doesn't fail the check: a glob beside it
    // still opens the path — in the run, and read back from the store.
    [Test]
    public async Task APermissionWithAChangedPath_IsSkipped_TheRestStillCount()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var signed = System.IO.Path.Combine(_dir, "outside", "a.txt");
        var other = System.IO.Path.Combine(_dir, "outside", "b.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
        {
            var me = await IdentityOf(app);
            var given = await Given(app, me, Place(app, signed), "read");
            var context = app.actor.list.System.Context;
            var changed = context.Ok(Place(app, other));
            changed.Properties["permission"] = await given.Opened("permission");
            await Hold(app, global::PLang.Tests.Shared.SignatureExtensions.Holding(changed, given.Signature!.First));
            await Assert.That((await Checked(app, Place(app, other), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");

            await Hold(app, await Given(app, me, Place(app, System.IO.Path.Combine(_dir, "outside", "*")), "read"));
            await (await Checked(app, Place(app, other), Verb.read)).IsSuccess();
        }

        await using var again = global::PLang.Tests.Root.App(folder);
        await Assert.That((await Row(again, Place(again, other), Verb.read)).Peek()).IsNotNull();
        await (await Checked(again, Place(again, other), Verb.read)).IsSuccess();
    }

    // A permission given by an app the path isn't in doesn't count — signed honestly by it, or with its signer changed to
    // the app the path is in.
    [Test]
    public async Task APermissionNotSignedByTheAppThePathIsIn_DoesntCount()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var stranger = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "stranger"));
        var me = await IdentityOf(app);
        var honest = await Given(stranger, me, Place(stranger, outside), "read");
        await honest.IsSuccess();
        var by = honest.Signature!.First;
        var claimed = new global::app.type.item.signature.@this(by.Type, by.Data, by.Algorithm, by.Nonce, by.Created, me,
            by.Hash, by.Signature, by.Expires, by.Contract, arrival: null,
            record: global::PLang.Tests.Shared.SignatureExtensions.Recorded(honest));
        var forged = global::PLang.Tests.Shared.SignatureExtensions.Holding(honest, claimed);

        await Hold(app, honest);
        await Assert.That((await Checked(app, Place(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
        await Hold(app, forged);
        await Assert.That((await Checked(app, Place(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A permission another app sends is about its own places, signed honestly by it: kept as data, it never counts on
    // ours, where that place is held by the app ours runs under (126).
    [Test]
    public async Task APermissionFromAnotherApp_ForItsOwnPlace_IsKeptAndNeverCountsOnOurs()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var theirs = System.IO.Path.Combine(_dir, "stranger");
        await using var stranger = global::PLang.Tests.Root.App(theirs);
        var given = await Given(stranger, await IdentityOf(app), Resolved(stranger, "/data/x.txt"), "read");
        await given.IsSuccess();
        var place = Place(app, System.IO.Path.Combine(theirs, "data", "x.txt"));
        await Hold(app, given);

        await Assert.That((await Row(app, place, Verb.read)).Peek()).IsNotNull();
        await Assert.That((await Checked(app, place, Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A step's permission for a place outside its app (//etc) is signed by the wrong app: the place is the root's, which
    // sits at the OS root, so it counts for nothing (129).
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task AStepsPermissionForEtc_CountsForNothing()
    {
        var folder = System.IO.Path.Combine(_dir, "sub");
        System.IO.Directory.CreateDirectory(folder);
        await using var app = global::PLang.Tests.Parent.App(folder).Testing();
        var place = Resolved(app, "//etc/hostname");
        await Assert.That(ReferenceEquals(app.App(place), app)).IsFalse();

        await Hold(app, await Given(app, await IdentityOf(app), place, "read"));
        await Assert.That((await Row(app, place, Verb.read)).Peek()).IsNotNull();
        await Assert.That((await Checked(app, place, Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A permission held inside a value the right app signed (a snapshot's list) has no signature of its own: the
    // enclosing signature isn't its, so it is never kept (the keeper doesn't sign it), and it counts for nothing.
    [Test]
    public async Task APermissionSignedOnlyByAnEnclosingSignature_CountsForNothing()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var given = await Given(app, await IdentityOf(app), Place(app, outside), "read");
        var inner = context.Ok(Place(app, outside));
        inner.Properties["permission"] = await given.Opened("permission");
        var snapshot = context.Ok(new global::app.type.item.list.@this([inner], app.type.list["list"]));
        var signed = await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.sign(context) { Data = snapshot }, context).Start(context);
        await signed.IsSuccess();
        await Assert.That(signed.Signature).IsNotNull();

        var held = ((global::app.type.item.list.@this)(await signed.Value())!).Items(context).Single();
        await Assert.That(held.Signature).IsNull();
        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();
        var kept = await provider!.Keep(held.As<Path>(), context);
        await Assert.That(kept.Error?.Key).IsEqualTo("PermissionUnsigned");
        await Assert.That((await Row(app, Place(app, outside), Verb.read)).Peek()).IsTypeOf<global::app.type.item.@null.@this>();
        await Assert.That((await Checked(app, Place(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A contract says what a signature is for, so one the right app made with any gives no permission: it isn't kept, and
    // one in the store anyway counts for nothing.
    [Test]
    public async Task APermissionSignedWithAContract_IsNotKept_AndCountsForNothing()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var place = Place(app, outside);
        var given = await Given(app, await IdentityOf(app), place, "read");
        var contracts = new global::app.data.@this<global::app.type.item.list.@this>("",
            global::PLang.Tests.Shared.Make.List(new List<string> { "approved" }, context), context: context);
        var signed = await (await IdentityOf(app)).Sign(given.Copy(), null, null, contracts, context);
        await signed.IsSuccess();
        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();

        await Assert.That((await provider!.Keep(signed.As<Path>(), context)).Error?.Key).IsEqualTo("ContractMismatch");

        await (await app.store.Set(Default.Exact, Key(app, place, Verb.read), signed)).IsSuccess();
        await Assert.That((await Checked(app, place, Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
        // the same one as it was given does
        await Hold(app, given);
        await (await Checked(app, place, Verb.read)).IsSuccess();
    }

    // Keeping a row again keeps its giver's signature: read back from the store it is the giver's, held as stored (no
    // window to run past), and it still opens its path.
    [Test]
    public async Task AResavedPermission_KeepsItsGiversSignature()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Place(app, outside), "read"));

        await using (var again = global::PLang.Tests.Root.App(folder))
            await Hold(again, await Row(again, Place(again, outside), Verb.read));

        await using var third = global::PLang.Tests.Root.App(folder);
        var context = third.actor.list.System.Context;
        var row = await Row(third, Place(third, outside), Verb.read);
        await Assert.That(row.Signature!.First.Expires).IsNull();
        await Assert.That(await (await IdentityOf(third)).Compare(row.Signature.First.Identity, context)).IsEqualTo(global::app.data.Comparison.Equal);
        // %x!permission% read back is the permission itself, not a dict of its fields
        var permission = await row.Opened("permission");
        await Assert.That(permission).IsTypeOf<Permission>();
        await Assert.That(((Permission)permission!).Verbs.SetEquals([Verb.read])).IsTrue();
        await (await Checked(third, Place(third, outside), Verb.read)).IsSuccess();
    }

    // A glob permission read back from the store is the row as its giver signed it: it verifies, and it covers a path
    // under it in the next run.
    [Test]
    public async Task AReloadedGlobPermission_VerifiesAndCounts()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var glob = System.IO.Path.Combine(_dir, "outside", "*");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Place(app, glob), "read"));

        await using var again = global::PLang.Tests.Root.App(folder);
        var context = again.actor.list.System.Context;
        var row = (await (await again.store.GetAll<Path>(Default.Glob)).Value())!.Items(context).Single();
        var verified = await new global::app.goal.step.action.composed.@this(new global::app.module.signing.verify(context) { Data = row }, context).Start(context);
        await verified.IsSuccess();
        await (await Checked(again, Place(again, System.IO.Path.Combine(_dir, "outside", "b.txt")), Verb.read)).IsSuccess();
    }

    // A permission's path is written as the path writes itself in the app that keeps it, and read back as a path: given,
    // kept and reloaded, it is the same place, written the same way — on the disk (//), in the app (/), a glob of each.
    [Test]
    [Arguments("//etc/hostname", "//etc/hostname")]
    [Arguments("//usr/bin/*", "//usr/bin/dash")]
    [Arguments("/own/data.txt", "/own/data.txt")]
    [Arguments("/own/*", "/own/x.txt")]
    public async Task APermissionGivenKeptAndReloaded_IsTheSamePlace(string given, string covered)
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app.App(Resolved(app, given)), await IdentityOf(app), Resolved(app, given), "read"));

        await using var again = global::PLang.Tests.Root.App(folder);
        var place = Resolved(again, given);
        var path = (Path)(await (await Row(again, place, Verb.read)).Value())!;
        await Assert.That(path.ToString()).IsEqualTo(given);
        await Assert.That(path.Equals(place)).IsTrue();
        // asked of the path too: a check in the app's own folder is ok with no permission
        await Assert.That(path.Covers(Resolved(again, covered))).IsTrue();
        await (await Checked(again, Resolved(again, covered), Verb.read)).IsSuccess();
    }

    // An app moved to another folder keeps its permission on a place in its folder: the permission's path names /own,
    // never the folder the app was in. Asked of the row, since a check there is ok with no permission.
    [Test]
    public async Task AMovedApp_KeepsItsPermissionOnAPlaceInItsFolder()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Resolved(app, "/own/data.txt"), "read"));

        var moved = System.IO.Path.Combine(_dir, "moved");
        System.IO.Directory.Move(folder, moved);
        await using var again = global::PLang.Tests.Root.App(moved);
        var path = (Path)(await (await Row(again, Resolved(again, "/own/data.txt"), Verb.read)).Value())!;
        await Assert.That(path.Absolute).IsEqualTo(System.IO.Path.Combine(moved, "own", "data.txt"));
        await Assert.That(path.Covers(Resolved(again, "/own/data.txt"))).IsTrue();
        await Assert.That(path.Covers(Resolved(again, "/own/other.txt"))).IsFalse();
    }

    // The tests' root app sits at "/", so /usr/bin is under its root; its sub app reads /usr/bin as its own folder. The
    // path the sub app's gate refused (born in its view: //usr/bin/*) is handed whole to the root, which signs it
    // unchanged (124): the sub app's permission covers what it ran.
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task ARootAtTheFilesystemsRoot_GivesASubAppItsOsPrograms()
    {
        var folder = System.IO.Path.Combine(_dir, "sub");
        System.IO.Directory.CreateDirectory(folder);
        await using var app = global::PLang.Tests.Parent.App(folder).Testing();
        var context = app.actor.list.System.Context;
        var refused = Resolved(app, "//usr/bin/*");
        await Assert.That(app.App(refused).filesystem.root.Absolute).IsEqualTo("/");

        var given = await Given(app.App(refused), await IdentityOf(app), refused, "execute");
        await Assert.That(((Path)(await given.Value())!).ToString()).IsEqualTo("//usr/bin/*");
        await Hold(app, given);
        await (await Checked(app, context.File("//usr/bin/env"), Verb.execute)).IsSuccess();
    }

    // A permission for read, then one for write, on the same path: each is kept under its own verb, and both count.
    [Test]
    public async Task ReadThenWrite_ForTheSamePath_BothCount()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var me = await IdentityOf(app);
        await Hold(app, await Given(app, me, Place(app, outside), "read"));
        await Hold(app, await Given(app, me, Place(app, outside), "write"));
        await (await Checked(app, Place(app, outside), Verb.read)).IsSuccess();
        await (await Checked(app, Place(app, outside), Verb.write)).IsSuccess();
        await Assert.That((await Checked(app, Place(app, outside), Verb.delete)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // how long a permission lasts in the tests that let one end mid-run: long enough to be used first on a loaded machine
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(15);

    // A permission given for a while counts until it expires, and then counts for nothing.
    [Test]
    public async Task AnExpiredPermission_DoesntCount()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var give = new global::app.module.permission.give(context)
        {
            Identity = context.Ok(await IdentityOf(app)),
            Path = context.Ok(Place(app, outside)),
            Expires = context.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)Window),
        };
        var given = await new global::app.goal.step.action.composed.@this(give, context).Start(context);
        await given.IsSuccess();
        await Assert.That(given.Signature!.First.Expires).IsNotNull();
        await Hold(app, given);
        await (await Checked(app, Place(app, outside), Verb.read)).IsSuccess();

        // past the window, whatever the load the give, keep and first check ran under
        while (DateTimeOffset.UtcNow <= given.Signature.First.Expires!.Value) await Task.Delay(200);
        // the one answer is verify's: the row as given, never through the store, is refused as expired
        var verified = await new global::app.goal.step.action.composed.@this(
            new global::app.module.signing.verify(context) { Data = given }, context).Start(context);
        await Assert.That(verified.Error?.Key).IsEqualTo("Expired");
        await Assert.That((await Checked(app, Place(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // given's signature waited out, and then `set %NowUtc%` to long before its end, in the asker's own memory and in System's
    private static async Task PastTheEnd_NowUtcSetBack(global::app.data.@this given, global::app.actor.context.@this asker)
    {
        while (DateTimeOffset.UtcNow <= given.Signature!.First.Expires!.Value) await Task.Delay(100);
        var before = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await asker.SetNowUtc(before);
        await asker.App.actor.list.System.Context.SetNowUtc(before);
    }

    // A permission held for the run sits in the run's memory past its read: its window is asked at each use, so one whose
    // signature ends mid-run stops counting at the next check, by the machine's clock: %NowUtc% set back brings nothing back.
    [Test]
    public async Task AHeldPermission_WhoseSignatureEndsMidRun_StopsCounting_WhateverNowUtcIsSetTo()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var place = Place(app, outside);
        using var run = new global::app.actor.context.@this(app, app.actor.list.User);
        // signed directly: no step gives for the run and for a length of time at once
        var context = app.actor.list.System.Context;
        var unsigned = context.Ok<Path>(place);
        unsigned.Properties["permission"] = new Permission(await IdentityOf(app), new HashSet<Verb> { Verb.read }, true,
            app.type.list[typeof(Permission)]);
        var me = (Identity)(await (await app.actor.list.System.Identity(context)).Value())!;
        var given = await me.Sign(unsigned, global::app.View.Store,
            context.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)Window), null, context);
        await given.IsSuccess();
        var (provider, _) = app.Code.Get<global::app.module.permission.code.IPermission>();
        await (await provider!.Keep(given.As<Path>(), run)).IsSuccess();
        await (await Checked(app, place, Verb.read, run)).IsSuccess();

        await PastTheEnd_NowUtcSetBack(given, run);

        await Assert.That((await Checked(app, place, Verb.read, run)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A stored permission past its end is refused, whoever asks: its window is asked at each check, whatever the store
    // holds and whatever %NowUtc% is set to.
    [Test]
    public async Task AStoredPermission_PastItsEnd_IsRefused_WhateverNowUtcIsSetTo()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var give = new global::app.module.permission.give(context)
        {
            Identity = context.Ok(await IdentityOf(app)),
            Path = context.Ok(Place(app, outside)),
            Expires = context.Ok<global::app.type.item.duration.@this>((global::app.type.item.duration.@this)Window),
        };
        var given = await new global::app.goal.step.action.composed.@this(give, context).Start(context);
        await given.IsSuccess();
        await Hold(app, given);
        using var run = new global::app.actor.context.@this(app, app.actor.list.User);
        await (await Checked(app, Place(app, outside), Verb.read, run)).IsSuccess();

        await PastTheEnd_NowUtcSetBack(given, run);

        await Assert.That((await Checked(app, Place(app, outside), Verb.read, run)).Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That((await Checked(app, Place(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // A stored permission has no window: past the signing setting's window it still verifies and still opens its path.
    [Test]
    public async Task AStoredPermission_PastTheSettingsWindow_StillCounts()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Place(app, outside), "read"));

        await using var again = global::PLang.Tests.Root.App(folder);
        (await again.actor.list.System.Context.Setting.Get<global::app.module.signing.setting.@this>()).Expiry = TimeSpan.FromMilliseconds(1);
        await Task.Delay(20);
        await (await Checked(again, Place(again, outside), Verb.read)).IsSuccess();
    }
}
