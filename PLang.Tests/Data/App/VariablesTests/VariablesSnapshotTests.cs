namespace PLang.Tests.App.VariablesTests;

public class VariablesSnapshotTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    [Test]
    public async Task Variables_RoundTrip_PreservesValuesAndProperties_ForUserVars()
    {
        // Set %x%=1 and %obj%={a:1}; Capture; Restore into fresh Variables; deep-equal.
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        await src.actor.list.User.Context.Variable.Set("x", 1);
        await src.actor.list.User.Context.Variable.Set("obj", new Dictionary<string, object?> { ["a"] = 1 });

        var snap = (await src.Snapshot(src.actor.list.User.Context).Saved());
        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        await dst.Restore(snap, dst.actor.list.User.Context);

        var x = await dst.actor.list.User.Context.Variable.Get("x");
        await Assert.That(x).IsNotNull();
        await Assert.That((await x!.Value())?.ToString()).IsEqualTo("1");

        // The dict round-trips as a native dict value — read its key the plang way,
        // not by casting to a raw CLR IDictionary.
        var obj = await dst.actor.list.User.Context.Variable.Get("obj");
        await Assert.That(obj).IsNotNull();
        var dict = (await obj!.Value()) as global::app.type.item.dict.@this;
        await Assert.That(dict).IsNotNull();
        await Assert.That((await dict!.Get("a", app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("1");
    }

    // A restored value's type is the one the app it is restored into holds, never a copy: the same object a value set there
    // has.
    [Test]
    [Arguments("hello")]
    [Arguments(1)]
    public async Task ARestoredVariable_HasTheAppsOwnType(object value)
    {
        await using var src = global::PLang.Tests.Parent.App("/src").Testing();
        await src.actor.list.User.Context.Variable.Set("x", value);
        var snap = await src.Snapshot(src.actor.list.User.Context).Saved();
        await using var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var memory = dst.actor.list.User.Context.Variable;

        await dst.Restore(snap, dst.actor.list.User.Context);

        await memory.Set("set", value);
        var restored = await (await memory.Get("x")).Value();
        await Assert.That(restored!.ToString()).IsEqualTo(value.ToString());
        await Assert.That(ReferenceEquals(restored.Type, (await (await memory.Get("set")).Value())!.Type)).IsTrue();
    }

    // One actor restores the whole app, and each actor's variables answer as that actor: a number of a kind its token
    // can't say is written with its type, so it is read back as a Data of the actor restoring.
    [Test]
    public async Task ARestoredVariable_AnswersAsItsOwnActor_WhoeverRestores()
    {
        await using var src = global::PLang.Tests.Parent.App("/src").Testing();
        await src.actor.list.System.Context.Variable.Set("n", 5L);
        var snap = await src.Snapshot(src.actor.list.User.Context).Saved();
        await using var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var system = dst.actor.list.System.Context;

        await dst.Restore(snap, dst.actor.list.User.Context);

        var restored = await system.Variable.Get("n");
        await Assert.That((await restored.Value())!.ToString()).IsEqualTo("5");
        await Assert.That(ReferenceEquals(restored.Context, system)).IsTrue();
    }

    [Test]
    public async Task Variables_Snapshot_ExcludesBangPrefixedAndDynamicData()
    {
        // Existing partition: skip !-prefix, DynamicData (Now/GUID/!app/MyIdentity).
        // Settings is now a navigable resolver (not in _variables) so it's absent
        // by construction — no special-case needed.
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        var vars = src.actor.list.User.Context.Variable;
        await vars.Set("user", "alice");        // user var — survives
        await vars.Set("!myInfra", "infra");    // !-prefixed — skipped

        var snap = (await src.Snapshot(src.actor.list.User.Context).Saved());
        var captured = (await snap.Node(SnapshotPathExtensions.UserVariable)).Rows(snap.Context).ToList();   // each captured variable is its own entry

        var names = captured.Select(d => d.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        await Assert.That(names.Contains("user")).IsTrue();
        await Assert.That(names.Any(n => n.StartsWith("!"))).IsFalse();
        await Assert.That(names.Contains("Now")).IsFalse();
        await Assert.That(names.Contains("NowUtc")).IsFalse();
        await Assert.That(names.Contains("GUID")).IsFalse();
        await Assert.That(names.Contains("Settings")).IsFalse();
    }
}
