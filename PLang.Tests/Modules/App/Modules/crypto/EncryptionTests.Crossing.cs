using System.Text;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What the signed bytes may carry with them: no secret where one is shown, nothing of ours into a stranger's
/// text, and nothing a stranger put beside a value into the value who receives it reads.</summary>
public partial class EncryptionTests
{
    // the bytes Bob signed hold the secret's characters: a signature that is written as a value shows it as stars
    [Test]
    [Arguments("%got!signature%")]
    [Arguments("{\"held\": %got!signature%}")]
    [Arguments("%got!signature.list%")]
    public async Task ASignatureOverASecret_WrittenAsAValue_ShowsNothingOfIt(string value)
    {
        const string pin = "4711-only-in-the-pin";
        await Friend(Anna, Bob);
        await Done($"variable.set(Name=%pw%, Value=\"{pin}\", Type={{name:\"sensitive\"}})");
        await Into("secret", "crypto.encrypt(Value={\"password\": %pw%}, Encryption={key: %key%})");
        await Arrives(await Wire("secret"));
        await Assert.That(await Read("got.password!type.name")).IsEqualTo("sensitive");
        var written = Sink();

        await Run($"output.write(Data={value}, Channel=\"sink\")");

        var shown = Encoding.UTF8.GetString(written.ToArray());
        await Assert.That(shown).DoesNotContain(pin);
        await Assert.That(shown).Contains("****");
    }

    // a stranger's text that says it is a template: signed for real, with the variables it names beside it or not
    [Test]
    [Arguments("got", """{"@schema":"data","type":{"name":"text","template":"plang"},"value":"hi %password%"}""")]
    [Arguments("got", """{"@schema":"data","type":{"name":"text","template":"plang"},"value":"hi %password%","variable":[{"text":"%password%","code":[{"variable":"password"}]}]}""")]
    [Arguments("got.x", """{"@schema":"data","type":{"name":"dict"},"value":{"x":{"type":{"name":"text","template":"plang"},"value":"hi %password%"}}}""")]
    public async Task ATemplateFromOutside_ReadsNothingOfOurs(string path, string record)
    {
        var message = await Signed(record, Eve);
        await AnnaHasAPassword();
        await Arrives(message);

        var (held, _) = await Used(path);

        await Assert.That(held).IsEqualTo("hi %password%");
    }

    // Eve's message holding, in a slot of a dict, what Bob signed with another value put in it
    private async Task ArrivesWithBobsForgedIn(string before = "", string after = "")
    {
        var bobs = Encoding.UTF8.GetString(await Signed(Of("text", "\"paid\"")));
        var forged = bobs.Replace("\"paid\"", "\"free\"");
        await Assert.That(forged).IsNotEqualTo(bobs);
        await Arrives(await Signed(Of("dict", $"{{\"x\":{before}{forged}{after}}}"), Eve));
    }

    // a signature signs nothing in a slot: a layer lies only at the top of a message
    [Test]
    public async Task ASignaturesLayer_InADictsSlot_IsRefused()
    {
        await ArrivesWithBobsForgedIn();

        var read = await Run("variable.set(Name=%x%, Value=%got.x%)");

        await Assert.That(read.Error?.Key).IsEqualTo("ReservedKey").Because(read.Error?.Message ?? "it was read");
        await Assert.That((await Ctx.Variable.Get("x")).IsInitialized).IsFalse();
    }

    // one that says it is a signature is a value: what holds it is signed by nobody, and it is refused when it is asked
    [Test]
    public async Task ASignatureThatIsAValue_InADictsSlot_IsCheckedWhenItIsAsked()
    {
        await ArrivesWithBobsForgedIn("{\"type\":{\"name\":\"signature\"},\"value\":", "}");
        await Done("variable.set(Name=%x%, Value=%got.x%)");

        var asked = await Run("signing.verify(Data=%x%)");

        await Assert.That(asked.Error?.Key).IsEqualTo("DataHashMismatch").Because(asked.Error?.Message ?? "it held");
        await Assert.That((await Ctx.Variable.Get("x")).Signature).IsNull();
    }

    // what lies beside a row is nobody's word where it arrives, and goes on in the bytes of who signed it
    [Test]
    public async Task ARowWithANameAndNotes_ForwardedUnread_GoesOnAsSigned_AndTheReceiverHasNeither()
    {
        var record = Of("dict", """{"x":{"name":"planted","type":{"name":"text"},"value":"y","properties":{"note":"eve-says"}}}""");
        await Arrives(await Signed(record, Eve));

        var sent = await Wire("got");

        await Assert.That(Encoding.UTF8.GetString(sent)).Contains(record);
        await Arrives(sent, Carol);
        await Done("variable.set(Name=%row%, Value=%got.x%)");
        var row = await Ctx.Variable.Get("row");
        await Assert.That(await Read("got.x")).IsEqualTo("y");
        await Assert.That(row.Name).IsEqualTo("row");
        await Assert.That(row.Properties.ContainsKey("note")).IsFalse();
        await NotThere("got.x!note");
    }

    // the store keeps the bytes that were signed, however they are written: it is read back
    [Test]
    public async Task AMessageInOtherJson_KeptInTheStore_IsReadBack()
    {
        var bob = await PublicKey(Bob);
        await Arrives(await Signed(OtherJson));
        var row = await Written("got", global::app.View.Store);

        var read = await Bare(row, "kept");

        await Assert.That(read.Success).IsTrue().Because($"{read.Error?.Key}: {read.Error?.Message}");
        await Ctx.Variable.Set("kept", read);
        await Assert.That(await Read("kept.total")).IsEqualTo("42");
        await Assert.That(await Read("kept!signature.identity")).IsEqualTo(bob);
    }
}
