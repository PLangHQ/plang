namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// Contracts `sign` or `verify` is given and that don't read fail the action with their own error: a sign is never
/// signed without them, a verify never passes as if none were asked for.
/// </summary>
public class ContractsOptionTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_contracts_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_dir);
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // Contracts=%contracts% where contracts is not set: refused, nothing signed
    [Test]
    public async Task ASignsContractsNotSet_FailTheSign()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.System.Context;

        var signed = await Make.Action(context, "signing", "sign", ("Data", "hello"), ("Contracts", "%contracts%")).Start(context);

        await Assert.That(signed.Success).IsFalse().Because("contracts that don't read must fail the sign");
        await Assert.That(signed.Error?.Key).IsEqualTo("VariableNotFound").Because(signed.Error?.Message ?? "");
        await Assert.That(signed.Signature).IsNull();
    }

    // a signature with no contracts, verified against Contracts=%contracts% where contracts is not set: refused, never
    // passed as if none were asked for
    [Test]
    public async Task AVerifysContractsNotSet_FailTheVerify()
    {
        await using var app = global::PLang.Tests.Root.App(_dir);
        var context = app.actor.list.System.Context;
        var signed = await Make.Action(context, "signing", "sign", ("Data", "hello")).Start(context);
        await signed.IsSuccess();
        await context.Variable.Set("signed", signed);

        var verified = await Make.Action(context, "signing", "verify", ("Data", "%signed%"), ("Contracts", "%contracts%")).Start(context);

        await Assert.That(verified.Success).IsFalse().Because("contracts that don't read must fail the verify");
        await Assert.That(verified.Error?.Key).IsEqualTo("VariableNotFound").Because(verified.Error?.Message ?? "");
    }
}
