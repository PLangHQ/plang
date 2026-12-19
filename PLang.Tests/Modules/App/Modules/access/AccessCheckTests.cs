using Verb = global::app.type.item.path.verb;
using Access = global::app.module.access.type.access.@this;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.access;

/// <summary>
/// An app's accesses answer whether it may act on a path outside its own folder: one given to it (its identity), for that
/// path and verb, signed by the app the path is in and not past its expiry. The app the path is in is the nearest app
/// holding it, up to the root.
/// </summary>
public class AccessCheckTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_access_" + Guid.NewGuid().ToString("N")[..8]);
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
    private static global::app.type.item.path.@this Path(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(app.actor.list.System.Context);

    // `give access` run by the giver's System: the access, signed with the giver's key
    private static async Task<global::app.data.@this> Given(global::app.@this giver, Identity to, global::app.type.item.path.@this path,
        params string[] verbs)
    {
        var context = giver.actor.list.System.Context;
        var given = new global::app.module.access.give(context)
        {
            Identity = context.Ok(to),
            Path = context.Ok(path),
            Verbs = verbs.Length == 0 ? null
                : new global::app.data.@this<global::app.type.item.list.@this>("", global::PLang.Tests.Shared.Make.List(verbs.ToList(), context), context: context),
        };
        return await new global::app.goal.step.action.composed.@this(given, context).Start(context);
    }

    // the accesses kept by the app, each its own row, through its access provider
    private static async Task Hold(global::app.@this app, params global::app.data.@this[] accesses)
    {
        foreach (var access in accesses) await app.Keep(access);
    }

    // the row kept for verb on path, read from the app's store as a check reads it
    private static async Task<global::app.data.@this> Row(global::app.@this app, global::app.type.item.path.@this path, Verb verb)
        => await app.store.Get<Access>(global::app.module.access.type.access.exact.Rows, Access.Key(path, verb, app.actor.list.System.Context));

    // `check access` run by the app's System, as the gate runs it
    private static async Task<global::app.data.@this> Checked(global::app.@this app, global::app.type.item.path.@this path, Verb verb)
    {
        var context = app.actor.list.System.Context;
        var check = new global::app.module.access.check(context)
        {
            Path = context.Ok(path),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(verb, app.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
        return await new global::app.goal.step.action.composed.@this(check, context).Start(context);
    }

    // A path no app under the root holds is the root's: an access the root gave itself opens it, and it is still there
    // when the root's accesses are read again from its store.
    [Test]
    public async Task AnAccessTheRootGave_IsKeptAndChecked()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
        {
            var given = await Given(app, await IdentityOf(app), Path(app, outside), "read");
            await given.IsSuccess();
            await Assert.That(given.Signature).IsNotNull();
            await Hold(app, given);
            await (await Checked(app, Path(app, outside), Verb.read)).IsSuccess();
        }

        await using var again = global::PLang.Tests.Root.App(folder);
        await (await Checked(again, Path(again, outside), Verb.read)).IsSuccess();
        var write = await Checked(again, Path(again, outside), Verb.write);
        await Assert.That(write.Error?.Key).IsEqualTo("PermissionDenied");
    }

    // An access whose path was changed after it was signed doesn't count, and doesn't fail the check: a glob beside it
    // still opens the path — in the run, and read back from the store.
    [Test]
    public async Task AnAccessWithAChangedPath_IsSkipped_TheRestStillCount()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var signed = System.IO.Path.Combine(_dir, "outside", "a.txt");
        var other = System.IO.Path.Combine(_dir, "outside", "b.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
        {
            var me = await IdentityOf(app);
            var given = await Given(app, me, Path(app, signed), "read");
            var context = app.actor.list.System.Context;
            var changed = context.Ok(Access.Of(me, Path(app, other), new HashSet<Verb> { Verb.read }, false, context))
                .Copy(given.Signature!);
            await Hold(app, changed);
            await Assert.That((await Checked(app, Path(app, other), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");

            await Hold(app, await Given(app, me, Path(app, System.IO.Path.Combine(_dir, "outside", "*")), "read"));
            await (await Checked(app, Path(app, other), Verb.read)).IsSuccess();
        }

        await using var again = global::PLang.Tests.Root.App(folder);
        await Assert.That((await Row(again, Path(again, other), Verb.read)).Peek()).IsNotNull();
        await (await Checked(again, Path(again, other), Verb.read)).IsSuccess();
    }

    // An access given by an app the path isn't in doesn't count — signed honestly by it, or with its signer changed to
    // the app the path is in.
    [Test]
    public async Task AnAccessNotSignedByTheAppThePathIsIn_DoesntCount()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var stranger = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "stranger"));
        var me = await IdentityOf(app);
        var honest = await Given(stranger, me, Path(stranger, outside), "read");
        await honest.IsSuccess();
        var by = honest.Signature!;
        var claimed = new global::app.type.item.signature.@this(by.Type, by.Value, by.Algorithm, by.Nonce, by.Created, me,
            by.Hash, by.Signature, contracts: by.Contracts);
        var forged = honest.Copy(claimed);

        await Hold(app, honest);
        await Assert.That((await Checked(app, Path(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
        await Hold(app, forged);
        await Assert.That((await Checked(app, Path(app, outside), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // Keeping a row again keeps its giver's signature: read back from the store it is the giver's, held as stored (no
    // window to run past), and it still opens its path.
    [Test]
    public async Task AResavedAccess_KeepsItsGiversSignature()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Path(app, outside), "read"));

        await using (var again = global::PLang.Tests.Root.App(folder))
            await Hold(again, await Row(again, Path(again, outside), Verb.read));

        await using var third = global::PLang.Tests.Root.App(folder);
        var context = third.actor.list.System.Context;
        var row = await Row(third, Path(third, outside), Verb.read);
        await Assert.That(row.Signature!.Origin.Value).IsEqualTo(global::app.type.item.signature.Origin.Stored);
        await Assert.That(row.Signature.Expires).IsNull();
        await Assert.That(await (await IdentityOf(third)).Compare(row.Signature.Identity, context)).IsEqualTo(global::app.data.Comparison.Equal);
        await (await Checked(third, Path(third, outside), Verb.read)).IsSuccess();
    }

    // A glob access read back from the store is the row as its giver signed it: it verifies, and it covers a path under
    // it in the next run.
    [Test]
    public async Task AReloadedGlobAccess_VerifiesAndCounts()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var glob = System.IO.Path.Combine(_dir, "outside", "*");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Path(app, glob), "read"));

        await using var again = global::PLang.Tests.Root.App(folder);
        var context = again.actor.list.System.Context;
        var row = (await (await again.store.GetAll<Access>(global::app.module.access.type.access.glob.Rows)).Value())!.Items(context).Single();
        var verified = await new global::app.goal.step.action.composed.@this(new global::app.module.signing.verify(context) { Data = row }, context).Start(context);
        await verified.IsSuccess();
        await (await Checked(again, Path(again, System.IO.Path.Combine(_dir, "outside", "b.txt")), Verb.read)).IsSuccess();
    }

    // An access's path is written as the path writes itself in the app that keeps it, and read back as a path: given,
    // kept and reloaded, it is the same place, written the same way — on the disk (//), in the app (/), a glob of each.
    [Test]
    [Arguments("//etc/hostname", "//etc/hostname")]
    [Arguments("//usr/bin/*", "//usr/bin/dash")]
    [Arguments("/.data/data.sqlite", "/.data/data.sqlite")]
    [Arguments("/own/*", "/own/x.txt")]
    public async Task AnAccessGivenKeptAndReloaded_IsTheSamePlace(string given, string covered)
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app.App(Resolved(app, given)), await IdentityOf(app), Resolved(app, given), "read"));

        await using var again = global::PLang.Tests.Root.App(folder);
        var context = again.actor.list.System.Context;
        var place = Resolved(again, given);
        var table = place.Glob != null ? global::app.module.access.type.access.glob.Rows : global::app.module.access.type.access.exact.Rows;
        var row = await again.store.Get<Access>(table, Access.Key(place, Verb.read, context));
        var access = (Access)(await row.Value())!;
        await Assert.That(access.Path.ToString()).IsEqualTo(given);
        await Assert.That(access.Path.Equals(place)).IsTrue();
        await (await Checked(again, Resolved(again, covered), Verb.read)).IsSuccess();
    }

    // An app moved to another folder keeps its access to its own stores' folder: the access names /.data, never the
    // folder the app was in.
    [Test]
    public async Task AMovedApp_KeepsItsAccessToItsOwnData()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Resolved(app, "/.data/data.sqlite"), "read"));

        var moved = System.IO.Path.Combine(_dir, "moved");
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        System.IO.Directory.Move(folder, moved);
        await using var again = global::PLang.Tests.Root.App(moved);
        await (await Checked(again, Resolved(again, "/.data/data.sqlite"), Verb.read)).IsSuccess();
        await Assert.That((await Checked(again, Resolved(again, "/.data/other.sqlite"), Verb.read)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // The tests' root app sits at "/", so /usr/bin is under its root; its sub app reads /usr/bin as its own folder. The
    // path the sub app's gate refused (born in its view: //usr/bin/*) is handed whole to the root, which signs it
    // unchanged (decision 124): the sub app's access covers what it ran.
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
        await Assert.That(((Access)(await given.Value())!).Path.ToString()).IsEqualTo("//usr/bin/*");
        await Hold(app, given);
        await (await Checked(app, context.File("//usr/bin/env"), Verb.execute)).IsSuccess();
    }

    // a path as a step's Path is: typed, resolved in the app
    private static global::app.type.item.path.@this Resolved(global::app.@this app, string typed)
        => global::app.type.item.path.@this.Resolve(typed, app.actor.list.System.Context);

    // An access for read, then one for write, to the same path: each is kept under its own verb, and both count.
    [Test]
    public async Task ReadThenWrite_ForTheSamePath_BothCount()
    {
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var me = await IdentityOf(app);
        await Hold(app, await Given(app, me, Path(app, outside), "read"));
        await Hold(app, await Given(app, me, Path(app, outside), "write"));
        await (await Checked(app, Path(app, outside), Verb.read)).IsSuccess();
        await (await Checked(app, Path(app, outside), Verb.write)).IsSuccess();
        await Assert.That((await Checked(app, Path(app, outside), Verb.delete)).Error?.Key).IsEqualTo("PermissionDenied");
    }

    // An access for this run only is never saved.
    [Test]
    public async Task ASessionAccess_IsNotSaved()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = app.actor.list.System.Context;
        var session = context.Ok(Access.Of(await IdentityOf(app), Path(app, System.IO.Path.Combine(_dir, "outside", "a.txt")),
            new HashSet<Verb> { Verb.read }, true, context));
        var (provider, _) = app.Code.Get<global::app.module.access.code.IAccess>();
        await Assert.That((await provider!.Keep(session, context)).Error?.Key).IsEqualTo("SessionAccessNotSaved");
    }

    // A stored access has no window: past the signing setting's window it still verifies and still opens its path.
    [Test]
    public async Task AStoredAccess_PastTheSettingsWindow_StillCounts()
    {
        var folder = System.IO.Path.Combine(_dir, "app");
        var outside = System.IO.Path.Combine(_dir, "outside", "a.txt");
        await using (var app = global::PLang.Tests.Root.App(folder))
            await Hold(app, await Given(app, await IdentityOf(app), Path(app, outside), "read"));

        await using var again = global::PLang.Tests.Root.App(folder);
        (await again.actor.list.System.Context.Setting.Get<global::app.module.signing.setting.@this>()).Expiry = TimeSpan.FromMilliseconds(1);
        await Task.Delay(20);
        await (await Checked(again, Path(again, outside), Verb.read)).IsSuccess();
    }
}
