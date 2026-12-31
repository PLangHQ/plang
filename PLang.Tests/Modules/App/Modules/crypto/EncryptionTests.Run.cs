namespace PLang.Tests.App.Modules.encrypting;

/// <summary>A run is signed over a form that holds what is about its values, however deep they lie: a note on one is a
/// change of the run, and of what holds it.</summary>
public partial class EncryptionTests
{
    private const string Saved = "app.actor.list.user.context.variable.row.said";

    [Test]
    public async Task ANoteSetInsideARun_DropsItsSignatures()
    {
        At(Anna);
        await Done("variable.set(Name=%said%, Value=\"hello\")");
        await SavedRun();
        await Assert.That((await Ctx.Variable.Get("run")).Signature).IsNotNull();

        await Done($"variable.set(Name=%run.{Saved}!note%, Value=\"mine\")");

        await Assert.That(await Read($"run.{Saved}!note")).IsEqualTo("mine");
        await NobodySigned("run");
    }

    [Test]
    public async Task ANoteSetInsideARunInASignedList_DropsTheListsSignature()
    {
        At(Anna);
        await Done("variable.set(Name=%said%, Value=\"hello\")");
        await SavedRun();
        await Done("variable.set(Name=%box%, Value=[])");
        await Done("list.add(ListName=%box%, Value=%run%)");
        await Into("box", "signing.sign(Data=%box%)");
        await Assert.That((await Ctx.Variable.Get("box")).Signature).IsNotNull();

        await Done($"variable.set(Name=%box[0].{Saved}!note%, Value=\"mine\")");

        await NobodySigned("box");
    }
}
