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
                Make.Action(context, "permission", "give", ("Identity", "%identity%"), ("Path", "%path%"), ("Run", true))),
            Make.Step("return it", Make.Action(context, "goal", "return", ("Data", "%!data%")))));
    }

    // `request permission` asked in one execution
    private static async Task<global::app.data.@this> Requested(Path place, global::app.actor.context.@this context)
    {
        var request = new global::app.module.permission.request(context)
        {
            Path = context.Ok(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
        return await new global::app.goal.step.action.composed.@this(request, context).Start(context);
    }

    // `check permission` asked in one execution
    private static async Task<global::app.data.@this> Checked(Path place, global::app.actor.context.@this context)
    {
        var check = new global::app.module.permission.check(context)
        {
            Path = context.Ok(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        };
        return await new global::app.goal.step.action.composed.@this(check, context).Start(context);
    }

    // A sub app refused a place outside it asks the root, the app the place is in: the root's handler gives, signed by the
    // root, and what it gave counts in the sub app's execution, held there.
    [Test, Skip("waits on stage 10: the handler's answer comes back renamed; give and check flip to Out")]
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
        await Assert.That(await held.Signature!.Identity.Compare(await IdentityOf(root), root.actor.list.System.Context))
            .IsEqualTo(global::app.data.Comparison.Equal);
        await Assert.That(await held.Signature!.Identity.Compare(await IdentityOf(sub), root.actor.list.System.Context))
            .IsNotEqualTo(global::app.data.Comparison.Equal);
    }

    // A holder with no handler: the miss is the answer as it is, and nothing is kept.
    [Test]
    public async Task ARequest_WithNoHandler_IsTheMiss_AsItIs()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var place = Place(sub, System.IO.Path.Combine(_dir, "outside", "a.txt"));
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var requested = await Requested(place, run);

        await Assert.That(requested.Error?.Status).IsEqualTo(404).Because($"{requested.Error?.Key}: {requested.Error?.Message}");
        await Assert.That(run.Given.Items).IsEmpty();
    }
}
