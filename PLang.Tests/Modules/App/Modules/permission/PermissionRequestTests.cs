using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// `request permission`: the app the refused place is in answers, as its System, through its
/// /system/permission/HandlePermissionDenied, and what it gives is kept in the asker's execution (60, 61, 124, 129).
/// </summary>
public class PermissionRequestTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_request_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", "sub"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private static async Task<Identity> IdentityOf(global::app.@this app)
        => (Identity)(await (await app.actor.list.System.Identity(app.actor.list.System.Context)).Value())!;

    // the place as the asker's gate refuses it: born in the asker's own view
    private static Path Place(global::app.@this app, string absolute)
        => new global::app.type.item.path.file.@this(absolute, app.type.list["path"].Kinded("file")).Relative(app.actor.list.System.Context);

    // the holder's handler, as an app writes its own: it gives what it was asked, for the run, and returns it
    private static void Handler(global::app.@this holder)
    {
        var context = holder.actor.list.System.Context;
        holder.goal.list.Add(Make.Goal(context, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to %path% for this run",
                Make.Action(context, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"), .. context.ForTheRun()])),
            Make.Step("return it", Make.Action(context, "goal", "return", ("Data", "%!data%")))));
    }

    // `request permission for %!error%` asked in one execution, the refusal handed whole as a recovery hands it: a Data
    // holding the error as its value (context.Ok of an error would be a failure)
    private static async Task<global::app.data.@this> Requested(global::app.error.@this refused, global::app.actor.context.@this context)
    {
        var request = new global::app.module.permission.request(context)
        {
            Error = new global::app.data.@this<global::app.error.@this>("error", refused, context: context),
        };
        return await new global::app.goal.step.action.composed.@this(request, context).Start(context);
    }

    // `request permission` for the gate's refusal of place, for read
    private static Task<global::app.data.@this> Requested(Path place, global::app.actor.context.@this context)
        => Requested(new global::app.error.PermissionDenied(place, Verb.read), context);

    // what the default provider answers a read of place in one execution: its answer alone, with no action around it, so no
    // event bound on a refusal (the os's PermissionDenied) requests on it
    private static async Task<global::app.data.@this> Checked(Path place, global::app.actor.context.@this context)
        => await new global::app.module.permission.code.Default().Check(new global::app.module.permission.check(context)
        {
            Path = context.Ok(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        });

    // A sub app refused a place outside it asks the root, the app the place is in: the root's handler gives, signed by the
    // root, and what it gave counts in the sub app's execution, held there.
    [Test]
    public async Task ARequest_IsAnsweredByThePlacesApp_SignedByIt_KeptInTheAskersExecution()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Handler(root);
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        await Assert.That((await Checked(place, run)).Error?.Key).IsEqualTo("PermissionDenied");

        var requested = await Requested(place, run);

        await requested.IsSuccess();
        await (await Checked(place, run)).IsSuccess();
        var held = run.Given.Items.Single();
        await Assert.That(await held.Signature!.First.Identity.Compare(await IdentityOf(root), root.actor.list.System.Context))
            .IsEqualTo(global::app.data.Comparison.Equal);
        await Assert.That(await held.Signature!.First.Identity.Compare(await IdentityOf(sub), root.actor.list.System.Context))
            .IsNotEqualTo(global::app.data.Comparison.Equal);
    }

    // The holder's handler is handed the asker's public key alone: no private key it could keep, nor the name the asker
    // chose. What it gives is still for that key.
    [Test]
    public async Task ARequest_HandsTheHolderTheAskersPublicKeyAlone()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        // a handler that answers with the identity it was handed beside what it gives
        var context = root.actor.list.System.Context;
        root.goal.list.Add(Make.Goal(context, "HandlePermissionDenied", "/system/permission/HandlePermissionDenied.goal",
            Make.Step("give %identity% permission to %path% for this run, write to %given%",
                Make.Action(context, "permission", "give", [("Identity", "%identity%"), ("Path", "%path%"), .. context.ForTheRun()]),
                Make.Action(context, "variable", "set", Make.Param(context, "Name", "%given%", "variable"), ("Value", "%!data%"))),
            Make.Step("set %given!handed% = %identity%",
                Make.Action(context, "variable", "set", Make.Param(context, "Name", "%given!handed%", "variable"), ("Value", "%identity%"))),
            Make.Step("sign %given%, return it", Make.Action(context, "signing", "sign", ("Data", "%given%")),
                Make.Action(context, "goal", "return", ("Data", "%!data%")))));
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        await sub.Identity();
        await (await Make.Action(run, "identity", "rename", ("Name", "default"), ("NewName", "chosen")).Start(run)).IsSuccess();
        var asker = await IdentityOf(sub);
        await Assert.That(asker.Secret).IsNotNull();

        await (await Requested(place, run)).IsSuccess();

        var held = run.Given.Items.Single();
        var permission = await new global::app.data.@this("permission", held.Properties["permission"], parent: held)
            .Value<global::app.module.permission.type.permission.@this>();
        await Assert.That(permission!.Identity.PublicKey).IsEqualTo(asker.PublicKey);
        var handed = (await new global::app.data.@this("handed", held.Properties["handed"], parent: held).Value<Identity>())!;
        await Assert.That(handed.PublicKey).IsEqualTo(asker.PublicKey);
        // kept in the holder's store, whose view writes a private key, its row holds none
        await (await root.store.Set("kept", "asker", new Data("asker", handed, context: context))).IsSuccess();
        await Assert.That((await (await root.store.Get<Identity>("kept", "asker")).Value())!.Secret).IsNull();
        await Assert.That(handed.Secret).IsNull();
        await Assert.That(handed.Name).IsNotEqualTo("chosen");
    }

    // A consent said no to names no place: it asks for nothing, so no holder's handler is asked, and the refusal answers
    // itself.
    [Test]
    public async Task ARequest_ForAConsentSaidNoTo_AnswersTheRefusal_AsksNobody()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Handler(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        var consent = new global::app.error.PermissionDenied(new global::app.type.item.text.@this("create an app?", sub.type.list["text"]));

        var requested = await Requested(consent, run);

        await Assert.That(requested.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(requested.Error?.Message).Contains("create an app?");
        await Assert.That(run.Given.Items).IsEmpty();
    }

    // An error of another class that carries the key asks for nothing: no holder's handler is asked, and it stands.
    [Test]
    public async Task ARequest_ForAnotherErrorWithTheKey_AnswersIt_AsksNobody()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Handler(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(new global::app.error.ServiceError("disk said no", "PermissionDenied", 403), run);

        await Assert.That(requested.Error).IsTypeOf<global::app.error.ServiceError>();
        await Assert.That(requested.Error?.Message).Contains("disk said no");
        await Assert.That(run.Given.Items).IsEmpty();
    }
}
