using Path = global::app.type.item.path.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// An option `give permission` is given and that doesn't read fails the give with its own error: an end that doesn't read
/// is never "for ever", a run that doesn't read never "stored for good", verbs that don't read never "read". Nothing is
/// signed or given.
/// </summary>
public class GiveOptionTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_give_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // a variable holding value as plang types it (7 a number, "maybe" a text)
    private static async Task Set(global::app.actor.context.@this context, string name, object value)
        => await context.Variable.Set(name, new global::app.data.@this(name, value, context: context));

    // `give %me% permission to %place%` with options, run by the app's System, the step's variables set first
    private async Task<global::app.data.@this> Given(global::app.@this app, params (string name, object? value)[] options)
    {
        var context = app.actor.list.System.Context;
        await context.Variable.Set("me", await app.actor.list.System.Identity(context));
        await context.Variable.Set("place", context.Ok<Path>(new global::app.type.item.path.file.@this(
            System.IO.Path.Combine(_dir, "outside", "a.txt"), app.type.list["path"].Kinded("file")).Relative(context)));
        return await Make.Action(context, "permission", "give", [("Identity", "%me%"), ("Path", "%place%"), .. options]).Start(context);
    }

    private static async Task Refused(global::app.data.@this given)
    {
        await Assert.That(given.Success).IsFalse().Because("an option that doesn't read must fail the give");
        await Assert.That(given.Error?.Key).IsNotNull();
        await Assert.That(given.Signature).IsNull();
    }

    // Expires=%days% where days holds a number (7, not 7d): refused, never signed for ever
    [Test]
    public async Task AnEndThatIsANumber_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Set(app.actor.list.System.Context, "days", 7);

        await Refused(await Given(app, ("Expires", "%days%")));
    }

    // Expires=%days% where days is not set: refused
    [Test]
    public async Task AnEndNotSet_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(await Given(app, ("Expires", "%days%")));
    }

    // Run=%once% where once holds no bool: refused, never given for good
    [Test]
    public async Task ARunThatIsNoBool_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Set(app.actor.list.System.Context, "once", "maybe");

        await Refused(await Given(app, ("Run", "%once%")));
    }

    // Run=%once% where once is not set: refused
    [Test]
    public async Task ARunNotSet_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(await Given(app, ("Run", "%once%")));
    }

    // Verbs=%verbs% where verbs is not set: refused, never read
    [Test]
    public async Task VerbsNotSet_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(await Given(app, ("Verbs", "%verbs%")));
    }
}
