namespace PLang.Tests;

/// <summary>
/// A test's app, composed only from production doors — nothing a program's app can't do, and no state of its
/// own. <see cref="Testing"/> writes the app's testing on (<c>--test</c>: test mode, the store in memory, scoped by
/// the app's id), opens its session on the user actor (test's setting's default) and swaps in the no-crypto signing
/// mock through the code door; a test that exercises real crypto leaves it out.
/// </summary>
public static class AppTesting
{
    /// <summary>This app as a test runs it: testing on (as <c>%!app.test.enabled%</c> = true writes it), its session
    /// open, signing through the no-crypto mock.</summary>
    public static global::app.@this Testing(this global::app.@this app)
    {
        app.Test().list.Open(app.actor.list.User);
        return app.TestSigning();
    }

    /// <summary>This app as one test's own app, as the run makes it (<c>test.list.Run</c>): its testing made, its session
    /// opened holding that test — so the apps made inside it on one folder share its stores in memory, as on disk.</summary>
    public static async System.Threading.Tasks.Task<global::app.@this> OneTest(this global::app.@this app)
    {
        var testing = app.Test();
        var test = new global::app.test.@this(app.type.list) { Goal = Make.Goal(app.actor.list.User.Context, "Start") };
        await testing.list.Open(test);
        return app.TestSigning();
    }

    /// <summary>This app's testing, made on when it has none — what a write on <c>%!app.test%</c> makes.</summary>
    public static global::app.test.node.@this Test(this global::app.@this app)
        => app.test ??= (global::app.test.node.@this)app.type.list[typeof(global::app.test.node.@this)].Empty(app.actor.list.System.Context);

    /// <summary>This app building, as <c>plang build</c> starts it: its build on, and the goals' steps are checked over
    /// its files (<c>app.build.Files(context)</c>), where a test adds a mock.</summary>
    public static global::app.@this Building(this global::app.@this app)
    {
        app.build = new global::app.module.build.@this(app.type.list[typeof(global::app.module.build.@this)]);
        return app;
    }

    /// <summary>
    /// Signing through the no-crypto <see cref="global::PLang.Tests.Shared.TestSigning"/> mock, through the code
    /// door — for an app kept on disk (its own store) that doesn't test crypto. Real ed25519 keygen + keccak256 +
    /// signing per Data dominates wall-clock and, run massively in parallel, makes suites look hung. The mock
    /// replaces both ISigning and IKey (keygen); IsBuiltIn keeps it out of the Code snapshot.
    /// </summary>
    public static global::app.@this TestSigning(this global::app.@this app)
    {
        var provider = new global::PLang.Tests.Shared.TestSigning { IsBuiltIn = true };
        app.Uses<global::app.module.signing.code.ISigning>(provider);
        app.Uses<global::app.module.signing.code.IKey>(provider);
        return app;
    }

    // The app's T is the provider: registered and made the default only where its registry doesn't already find it so
    // (a sub app's layer finds what its maker holds), so nothing is refused and nothing is written that's there.
    private static void Uses<T>(this global::app.@this app, T provider) where T : class, global::app.module.code.ICode
    {
        if (!app.Code.List<T>().Any(registered => registered.Name == provider.Name))
            Must(app.Code.Register<T>(provider));
        if (app.Code.Get<T>().Provider?.Name != provider.Name)
            Must(app.Code.SetDefault<T>(provider.Name));
    }

    // A registration the harness makes can't fail quietly: a refusal is the test's setup broken.
    private static void Must(global::app.data.@this done)
    {
        if (!done.Success) throw new global::app.error.AppException(done.Error!);
    }

    /// <summary>The action <paramref name="formal"/> reads as (<c>file.read(Path="a.txt")</c>) — built as the
    /// builder builds one: the step notation's reader, over this app's modules, for a step of its own. Its
    /// <c>Start(context)</c> runs it as plang does. A line the reader refuses is the test's own mistake: thrown.</summary>
    public static async System.Threading.Tasks.Task<global::app.goal.step.action.@this> Action(this global::app.actor.context.@this context, string formal)
    {
        var step = new global::app.goal.step.@this(context.App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, context.App.module).Read(formal, context);
        if (!read.Success) throw new System.InvalidOperationException($"'{formal}' does not read: {read.Error!.Message}");
        var actions = (global::app.goal.step.action.list.@this)read.Peek();
        // one action, never the first of several: a clause left behind (`; on.cache(…)`) would test nothing
        return actions.Count == 1 ? actions[0]
            : throw new System.InvalidOperationException($"'{formal}' reads as {actions.Count} actions: this answers one, so the rest would be dropped");
    }

    /// <summary>The in-memory <see cref="global::PLang.Tests.Shared.TestIdentity"/>, through the code door — for
    /// real-signing fixtures that need an identity to sign with but don't test the identity provider.</summary>
    public static global::app.@this TestIdentity(this global::app.@this app)
    {
        app.Uses<global::app.module.identity.code.IIdentity>(new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        return app;
    }
}
