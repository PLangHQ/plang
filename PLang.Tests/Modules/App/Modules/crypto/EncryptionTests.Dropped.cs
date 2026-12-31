using System.Text;
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using text = global::app.type.item.text.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>Whoever puts another value in a Data drops its signature. With the bytes kept, a signature that stayed would
/// send the old content under Bob's name.</summary>
public partial class EncryptionTests
{
    private const string Dict = "{\"total\": 42, \"lines\": [1, 2], \"order\": {\"total\": 1}}";
    private const string Rows = "[1, 2]";
    private const string Word = "\"hello\"";

    // Bob signs value and sends it, Anna's step changes it, and what she sends on, and keeps, is the new value and not
    // Bob's
    [Test]
    [Arguments(Dict, "variable.set(Name=%got.total%, Value=9)", "got.total", "9")]
    [Arguments(Dict, "variable.set(Name=%got.lines[0]%, Value=9)", "got.lines[0]", "9")]
    [Arguments(Dict, "variable.set(Name=%got.order.total%, Value=9)", "got.order.total", "9")]
    [Arguments(Dict, "list.add(ListName=%got.lines%, Value=9)", "got.lines[2]", "9")]
    [Arguments(Rows, "list.add(ListName=%got%, Value=9)", "got[2]", "9")]
    [Arguments(Rows, "list.remove(ListName=%got%, Value=1)", "got[0]", "2")]
    [Arguments(Word, "variable.set(Name=%got.mark%, Value=9)", "got.mark", "9")]
    public async Task AChangedValue_IsSentAndKept_WithoutItsSignature(string value, string step, string at, string now)
    {
        At(Bob);
        await Done($"variable.set(Name=%order%, Value={value})");
        var message = await Wire("order");
        var bob = await PublicKey(Bob);
        await Arrives(message);

        await Done(step);

        var sent = await Wire("got");
        await Assert.That(Encoding.UTF8.GetString(sent)).DoesNotContain(bob);
        await Assert.That(await Written("got", global::app.View.Store)).DoesNotContain(bob);
        await Arrives(sent, Carol);
        await Assert.That(await Read(at)).IsEqualTo(now);
    }

    // what is about the value is no other value
    [Test]
    public async Task ANoteOnAValue_KeepsItsSignature()
    {
        var message = await BobsOrder();
        var bob = await PublicKey(Bob);
        await Arrives(message);

        await Done("variable.set(Name=%got!note%, Value=\"call them back\")");

        await SentOnToCarol(await Wire("got"), bob);
    }

    // a signed number settled into a slot that takes a text is a text nobody signed
    [Test]
    public async Task ASignedValueMadeIntoTheSlotsType_HoldsNoSignature()
    {
        At(Bob);
        await Done("variable.set(Name=%n%, Value=42)");
        await Into("x", "signing.sign(Data=%n%)");

        var settled = await PLang.Tests.Shared.Make.Built(Ctx, "v", "%x%").As<text>().Settle();

        await Assert.That(settled.Success).IsTrue();
        await Assert.That(settled.Peek()).IsTypeOf<text>();
        await Assert.That(settled.Signature).IsNull();
        await Assert.That((await Ctx.Variable.Get("x")).Signature).IsNotNull();
    }

    [Test]
    public async Task AFileWrittenOver_BetweenItsSignatureAndItsValue_NeverPutsTheNewContentUnderTheOldSignature()
    {
        var message = Encoding.UTF8.GetString(await BobsOrder());
        var bob = await PublicKey(Bob);
        At(Anna);
        System.IO.File.WriteAllText(File("kept.plang"), message);
        await Load("kept.plang", "kept");
        await Assert.That(await Read("kept!signature.identity")).IsEqualTo(bob);
        await Assert.That(message).Contains("\"value\":42}");
        System.IO.File.WriteAllText(File("kept.plang"), message.Replace("\"value\":42}", "\"value\":43}"));

        var look = await Run("variable.set(Name=%look%, Value=%kept.total%)");

        if (look.Success) await Assert.That(await Read("look")).IsNotEqualTo("43");
    }

    // a value that answers another when it is read holds the same content: signed, read, sent, and what was read is what
    // the bytes say
    [Test]
    [Arguments("file")]
    [Arguments("url")]
    [Arguments("arrived")]
    public async Task ASignedValue_ReadAndThenSent_IsWhatWasRead(string how)
    {
        using var server = new HttpTestServer();
        const string json = "{\"total\": 42}";
        At(Anna);
        if (how == "arrived")
        {
            var message = await BobsOrder();
            await Arrives(message, name: "signed");
        }
        else
        {
            if (how == "file")
            {
                System.IO.File.WriteAllText(File("order.json"), json);
                await Load("order.json", "order");
            }
            else
            {
                var url = server.MapStoredBody(Encoding.UTF8.GetBytes(json), "application/json");
                await _app.Give(Ctx.Url(url));
                await Into("order", $"file.read(Path=\"{url}\")");
            }
            await Into("signed", "signing.sign(Data=%order%)");
        }
        var signer = (await Ctx.Variable.Get("signed")).Signature!.First.Identity.PublicKey;
        await Assert.That(await Read("signed.total")).IsEqualTo("42");

        var sent = await Wire("signed");

        await Arrives(sent, Carol);
        await Assert.That(await Read("got.total")).IsEqualTo("42");
        await Assert.That((await Ctx.Variable.Get("got")).Signature!.First.Identity.PublicKey).IsEqualTo(signer);
    }
}
