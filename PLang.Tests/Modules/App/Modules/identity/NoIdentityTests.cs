using IdData = global::app.data.@this<global::app.module.identity.Identity>;

namespace PLang.Tests.App.Modules.identity;

/// <summary>
/// An app whose identity code answers no identity signs nothing: the sign action, a give and the snapshot each ask the
/// System for its identity, open the answer, and answer <c>ValueRequired</c> — never a success with nothing signed.
/// </summary>
public class NoIdentityTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_noidentity_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // identity code whose default is no identity
    private sealed class None() : global::PLang.Tests.Shared.OneIdentity("none"), global::app.module.identity.code.IIdentity
    {
        public new Task<IdData> Default(global::app.actor.context.@this context)
            => Task.FromResult(new IdData(value: null, context: context));
    }

    private global::app.@this App()
    {
        var app = global::PLang.Tests.Parent.App(_dir).Testing();
        var registered = app.Code.Register<global::app.module.identity.code.IIdentity>(new None { IsBuiltIn = true });
        if (!registered.Success) throw new InvalidOperationException(registered.Error!.Message);
        var chosen = app.Code.SetDefault<global::app.module.identity.code.IIdentity>("none");
        if (!chosen.Success) throw new InvalidOperationException(chosen.Error!.Message);
        if (app.Code.Get<global::app.module.identity.code.IIdentity>().Provider?.Name != "none")
            throw new InvalidOperationException("the identity code is not 'none'");
        return app;
    }

    private static async Task IsValueRequired(global::app.data.@this answer)
    {
        await answer.IsFailure();
        await Assert.That(answer.Error!.Key).IsEqualTo("ValueRequired").Because(answer.Error!.Message);
        await Assert.That(answer.Signature).IsNull();
    }

    [Test]
    public async Task Sign_WithNoIdentity_IsValueRequired()
    {
        await using var app = App();
        var context = app.actor.list.System.Context;
        await context.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });

        await IsValueRequired(await global::PLang.Tests.Shared.Make.Action(context, "signing", "sign", ("Data", "%order%")).Start(context));
    }

    [Test]
    public async Task Give_WithNoIdentity_IsValueRequired()
    {
        await using var app = App();
        var context = app.actor.list.System.Context;
        var to = (await (await new global::PLang.Tests.Shared.OneIdentity("to").Default(context)).Value())!;
        var place = new global::app.type.item.path.file.@this(System.IO.Path.Combine(_dir, "..", "outside.txt"),
            app.type.list["path"].Kinded("file")).Relative(context);
        var give = new global::app.module.permission.give(context)
        {
            Identity = context.Ok(to),
            Path = context.Ok(place),
            Verbs = new global::app.data.@this<global::app.type.item.list.@this>("", global::PLang.Tests.Shared.Make.List(new List<string> { "read" }, context), context: context),
        };

        await IsValueRequired(await new global::app.goal.step.action.composed.@this(give, context).Start(context));
    }

    [Test]
    public async Task Snapshot_WithNoIdentity_IsValueRequired()
    {
        await using var app = App();

        await IsValueRequired(await app.Snapshot(app.actor.list.User.Context));
    }
}
