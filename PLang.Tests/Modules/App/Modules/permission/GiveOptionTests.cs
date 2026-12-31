using Path = global::app.type.item.path.@this;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// An option `give permission` is given and that doesn't read fails the give with its own error: an end that doesn't read
/// is never "for ever", an always that doesn't read never "stored for good", verbs that don't read never "read". Nothing is
/// signed or given. An option the row writes as null is left out, as if the step hadn't said it.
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

    // refused with the option's own error, nothing signed
    private static async Task Refused(global::app.data.@this given, string key)
    {
        await Assert.That(given.Success).IsFalse().Because("an option that doesn't read must fail the give");
        await Assert.That(given.Error?.Key).IsEqualTo(key).Because(given.Error?.Message ?? "");
        await Assert.That(given.Signature).IsNull();
    }

    // Expires=%days% where days holds a number (7, not 7d): refused, never signed for ever
    [Test]
    public async Task AnEndThatIsANumber_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Set(app.actor.list.System.Context, "days", 7);

        await Refused(await Given(app, ("Expires", "%days%")), "DurationConversionFailed");
    }

    // Expires=%days% where days is not set: refused
    [Test]
    public async Task AnEndNotSet_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(await Given(app, ("Expires", "%days%")), "VariableNotFound");
    }

    // Expires=null, as a row writes "none": given with no end, as if the step hadn't said it
    [Test]
    public async Task AnEndWrittenNull_GivesWithNoEnd()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        var given = await Given(app, ("Expires", null));

        await given.IsSuccess();
        await Assert.That(given.Signature!.First.Expires).IsNull();
    }

// Expires=%n% where n holds nothing is the setting's, as one left out: it has that end, and isn't for the run alone
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnEmptyEnd_IsTheSetting(bool written)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Setting(app);

        var given = await Given(app, written ? [("Expires", "%n%")] : []);

        await given.IsSuccess();
        await Assert.That(given.Signature!.First.Expires).IsNotNull();
        await Assert.That(ForTheRun(given)).IsFalse();
    }

    // and for good beside it contradicts the setting's end
    [Test]
    public async Task AnEmptyEnd_WithASetting_AndForGood_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Setting(app);

        await Refused(await Given(app, ("Expires", "%n%"), ("Always", true)), "AlwaysAndExpires");
    }

    // with no setting it is as left out: for the run alone, with no end
    [Test]
    public async Task AnEmptyEnd_WithNoSetting_IsForTheRunAlone()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await app.actor.list.System.Context.Variable.Set("n", null);

        var given = await Given(app, ("Expires", "%n%"));

        await given.IsSuccess();
        await Assert.That(given.Signature!.First.Expires).IsNull();
        await Assert.That(ForTheRun(given)).IsTrue();
    }

    // %n% holding nothing, and a setting for how long a permission is good
    private static async Task Setting(global::app.@this app)
    {
        var context = app.actor.list.System.Context;
        await context.Variable.Set("n", null);
        context.Setting.Set($"{app.Module("permission")!["give"]!.Address}.expires", "1h");
    }

    private static bool ForTheRun(global::app.data.@this given)
        => ((global::app.module.permission.type.permission.@this)given.Properties["permission"]!).Run;

    // Always=%keep% where keep holds no bool: refused, never given for good
    [Test]
    public async Task AnAlwaysThatIsNoBool_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Set(app.actor.list.System.Context, "keep", "maybe");

        await Refused(await Given(app, ("Always", "%keep%")), "BoolParseFailed");
    }

    // Always=%keep% where keep is not set: refused
    [Test]
    public async Task AnAlwaysNotSet_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(await Given(app, ("Always", "%keep%")), "VariableNotFound");
    }

    // for good and a length of time, where only the run can tell it is for good: refused, naming the two, nothing given
    [Test]
    public async Task ForGoodFromAVariable_WithALength_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Set(app.actor.list.System.Context, "keep", true);

        var given = await Given(app, ("Always", "%keep%"), ("Expires", TimeSpan.FromDays(1)));

        await Assert.That(given.Success).IsFalse().Because("for good and for a day can't both hold");
        await Assert.That(given.Error!.Key).IsNotEqualTo("UnknownProperty").Because(given.Error.Message);
        await Assert.That(given.Error.Message).Contains("Always");
        await Assert.That(given.Error.Message).Contains("Expires");
        await Assert.That(given.Signature).IsNull();
    }

    // a verb that is none, two verbs written as one text: refused, never another verb (the numbers of write and delete
    // add up to execute's) — written in the step, or held by a variable
    [Test]
    [Arguments("write, delete")]
    [Arguments("read, delete")]
    [Arguments("run")]
    [Arguments("7")]
    public async Task AVerbThatIsNone_FailsTheGive(string verb)
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await Set(app.actor.list.System.Context, "verb", verb);

        await Refused(await Given(app, ("Verbs", new List<object?> { verb })), "ChoiceInvalid");
        await Refused(await Given(app, ("Verbs", new List<object?> { "read", "%verb%" })), "ChoiceInvalid");
    }

    // Verbs=%verbs% where verbs is not set: refused, never read
    [Test]
    public async Task VerbsNotSet_FailsTheGive()
    {
        await using var app = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));

        await Refused(await Given(app, ("Verbs", "%verbs%")), "VariableNotFound");
    }
}
