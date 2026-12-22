namespace PLang.Tests.App.Modules.identity;

/// <summary>
/// An option an identity action is given and that doesn't read fails it with its own error: a name never answers the
/// default in its place, a default or a provider never makes an identity as if left out, a force never archives as if
/// false. Nothing is made or changed.
/// </summary>
[NotInParallel]
public class IdentityOptionTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_identity_option_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    private static Task<global::app.data.@this> Run(global::app.@this app, string action, params (string name, object? value)[] options)
        => Make.Action(app.actor.list.System.Context, "identity", action, options).Start(app.actor.list.System.Context);

    private static async Task<global::app.module.identity.setting.@this> Identities(global::app.@this app)
        => await app.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();

    private static async Task Refused(global::app.data.@this answer)
    {
        await Assert.That(answer.Success).IsFalse().Because("an option that doesn't read must fail the action");
        await Assert.That(answer.Error?.Key).IsNotNull();
    }

    // get Name=%who% where who is not set: refused, never the default identity in its place
    [Test]
    public async Task AGetsNameNotSet_FailsTheGet()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).TestSigning();

        await Refused(await Run(app, "get", ("Name", "%who%")));
    }

    // create Default=%first% where first is not set: refused, nothing made
    [Test]
    public async Task ACreatesDefaultNotSet_FailsTheCreate()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).TestSigning();

        await Refused(await Run(app, "create", ("Name", "second"), ("Default", "%first%")));
        await Assert.That((await Identities(app)).Get("second")).IsNull();
    }

    // create Provider=%maker% where maker is not set: refused, nothing made
    [Test]
    public async Task ACreatesProviderNotSet_FailsTheCreate()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).TestSigning();

        await Refused(await Run(app, "create", ("Name", "second"), ("Provider", "%maker%")));
        await Assert.That((await Identities(app)).Get("second")).IsNull();
    }

    // archive Force=%force% where force is not set: refused, the identity (not the default) stays in use
    [Test]
    public async Task AnArchivesForceNotSet_FailsTheArchive()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).TestSigning();
        await (await Run(app, "create", ("Name", "first"))).IsSuccess();
        await (await Run(app, "create", ("Name", "second"))).IsSuccess();

        await Refused(await Run(app, "archive", ("Name", "second"), ("Force", "%force%")));
        var identities = await Identities(app);
        await Assert.That(identities.IsArchived(identities.Get("second")!)).IsFalse();
    }
}
