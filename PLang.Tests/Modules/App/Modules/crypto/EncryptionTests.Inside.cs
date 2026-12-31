namespace PLang.Tests.App.Modules.encrypting;

/// <summary><c>set %order.lines[0]!note%</c>: what is about something inside a value stays where it was put.</summary>
public partial class EncryptionTests
{
    private const string Lines = "variable.set(Name=%order%, Value={\"lines\": [{\"a\": 1}], \"d\": {\"e\": {\"f\": 1}}})";

    [Test]
    [Arguments(Lines, "order.lines[0]")]
    [Arguments(Lines, "order.d.e.f")]
    [Arguments("variable.set(Name=%order%, Value=[1, 2])", "order[0]")]
    public async Task ANoteSetOnSomethingInside_IsThere(string set, string at)
    {
        await Done(set);

        await Done($"variable.set(Name=%{at}!note%, Value=\"sold out\")");

        await Assert.That(await Read(at + "!note")).IsEqualTo("sold out");
    }

    // a note is no change to what was signed, however deep it is put
    [Test]
    public async Task ANoteSetInsideASignedValue_KeepsItsSignature()
    {
        var message = await BobsOrder();
        var bob = await PublicKey(Bob);
        await Arrives(message);

        await Done("variable.set(Name=%got.buyer!note%, Value=\"mine\")");

        await Assert.That(await Read("got.buyer!note")).IsEqualTo("mine");
        await SentOnToCarol(await Wire("got"), bob);
    }

    // a variable that shares the value doesn't get the note
    [Test]
    public async Task ANoteSetInside_IsNotTheOtherVariables()
    {
        await Done(Lines);
        await Done("variable.set(Name=%copy%, Value=%order%)");

        await Done("variable.set(Name=%order.lines[0]!note%, Value=\"sold out\")");

        await Assert.That(await Read("order.lines[0]!note")).IsEqualTo("sold out");
        await NotThere("copy.lines[0]!note");
    }
}
