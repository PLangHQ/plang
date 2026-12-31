using System.Text;
using binary = global::app.type.item.binary.@this;
using hash = global::app.module.crypto.type.hash.@this;
using Signature = global::app.type.item.signature.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>A signature covers the bytes as sent: the signed record is what is hashed and what goes on.</summary>
public partial class EncryptionTests
{
    private const string RecordStart = "{\"@schema\":\"data\"";

    // a message holding exactly record, under a signature who made for real over those bytes, whatever they say
    private async Task<byte[]> Signed(byte[] record, string who = Bob)
    {
        At(who);
        var signed = await (await _app.Identity()).Sign(new global::app.data.@this("x", "x", context: Ctx),
            null, null, null, Ctx);
        var layer = signed.Signature!.Top;
        var signer = _app.Code.Get<global::app.module.signing.code.ISigning>().Item1!;
        var binary = _app.type.list[typeof(binary)];
        var forged = new Signature(layer.Type, layer.Data, layer.Algorithm,
            Ctx.Text(System.Guid.NewGuid().ToString()), layer.Created, layer.Identity,
            hash.Of(record, layer.Hash.Algorithm!),
            unsigned => signer.Sign(new binary(unsigned.ToSigningBytes(), binary), Ctx.Text(layer.Identity.Secret!.Characters)),
            layer.Expires, layer.Contract);
        var written = Encoding.UTF8.GetString(await signed.Holding(forged).AsSigned());
        var head = written[..written.IndexOf("\"value\":" + RecordStart, System.StringComparison.Ordinal)];
        return [.. Encoding.UTF8.GetBytes(head + "\"value\":"), .. record, (byte)'}'];
    }

    private Task<byte[]> Signed(string record, string who = Bob) => Signed(Encoding.UTF8.GetBytes(record), who);

    // a record of a value of the type, as a writer writes it
    private static string Of(string type, string value) => $"{RecordStart},\"type\":{{\"name\":\"{type}\"}},\"value\":{value}}}";

    // the record in a message, as it stands there
    private static string Record(byte[] message)
    {
        var text = Encoding.UTF8.GetString(message);
        var start = text.IndexOf(RecordStart, System.StringComparison.Ordinal);
        var depth = 0;
        var quoted = false;
        for (var at = start; ; at++)
        {
            if (quoted)
            {
                if (text[at] == '\\') at++;
                else if (text[at] == '"') quoted = false;
                continue;
            }
            if (text[at] == '"') quoted = true;
            else if (text[at] == '{') depth++;
            else if (text[at] == '}' && --depth == 0) return text[start..(at + 1)];
        }
    }

    // Bob's order as a message
    private async Task<byte[]> BobsOrder()
    {
        At(Bob);
        await Done("variable.set(Name=%order%, Value={\"total\": 42, \"buyer\": \"Anna\"})");
        return await Wire("order");
    }

    // %name% goes on to Carol, who is answered what she got and checks that who first signed it is signer
    private async Task SentOnToCarol(byte[] message, string signer)
    {
        await Arrives(message, Carol);
        await Assert.That((await Ctx.Variable.Get("got")).Signature!.First.Identity.PublicKey).IsEqualTo(signer);
    }

    // ---- the byte rule ----

    // one space more, or two fields in another order, says the same and is not what was signed
    [Test]
    [Arguments("\"total\":", "\"total\": ")]
    [Arguments("{\"@schema\":\"data\",", "{\"@schema\":\"data\", ")]
    public async Task ASpaceInTheRecord_IsRefused(string from, string to)
    {
        var message = await BobsOrder();
        var changed = Encoding.UTF8.GetString(message).Replace(from, to);
        await Assert.That(changed).IsNotEqualTo(Encoding.UTF8.GetString(message));

        await ArrivesRefused(Encoding.UTF8.GetBytes(changed), "DataHashMismatch");
    }

    [Test]
    public async Task ARecordsFieldsInAnotherOrder_AreRefused()
    {
        var message = Encoding.UTF8.GetString(await BobsOrder());
        var changed = message.Replace("{\"type\":{\"name\":\"number\",\"kind\":\"long\"},\"value\":42}",
            "{\"value\":42,\"type\":{\"name\":\"number\",\"kind\":\"long\"}}");
        await Assert.That(changed).IsNotEqualTo(message);

        await ArrivesRefused(Encoding.UTF8.GetBytes(changed), "DataHashMismatch");
    }

    // json no plang writer would write: other spaces, another order (a type still before its value, which the reader
    // needs), a field plang doesn't know
    private const string OtherJson =
        """{"@schema":"data", "odd": [1,  2], "type" : { "name" : "dict" }, "value" : { "total" : {"type":{"kind":"long","name":"number"}, "value":42} } }""";

    [Test]
    public async Task ARecordWrittenAnotherWay_Holds()
    {
        var message = await Signed(OtherJson);
        var bob = await PublicKey(Bob);

        await Arrives(message);

        await Assert.That(await Read("got.total")).IsEqualTo("42");
        await Assert.That((await Ctx.Variable.Get("got")).Signature!.First.Identity.PublicKey).IsEqualTo(bob);
    }

    // ---- sent on ----

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WhatBobSigned_IsSentOnByteForByte(bool read)
    {
        var message = await Signed(OtherJson);
        var bob = await PublicKey(Bob);
        await Arrives(message);
        if (read) await Assert.That(await Read("got.total")).IsEqualTo("42");

        var sent = await Wire("got");

        await Assert.That(Encoding.UTF8.GetString(sent)).Contains(OtherJson);
        await SentOnToCarol(sent, bob);
    }

    // ---- unopened ----

    [Test]
    public async Task CheckingAMessage_OpensNoValue()
    {
        await Arrives(await BobsOrder());

        await Assert.That((await Ctx.Variable.Get("got")).Peek()).IsTypeOf<global::app.type.item.wire.@this>();
    }

    // ---- a program's own object ----

    // the variables change where they stand, under a signature: what is sent is what was signed
    [Test]
    public async Task TheVariablesSigned_ThenChanged_AreSentAsTheyWereSigned()
    {
        At(Bob);
        await Done("variable.set(Name=%s%, Value=\"before the signature\")");
        await Done("variable.set(Name=%held%, Value=%!app.variable.list%)");
        await Into("signed", "signing.sign(Data=%held%)");
        await Done("variable.set(Name=%s%, Value=\"after the signature\")");

        var message = await Wire("signed");

        await Assert.That(Record(message)).Contains("before the signature");
        await Assert.That(Record(message)).DoesNotContain("after the signature");
        await Arrives(message);
    }

    // ---- broken ----

    [Test]
    public async Task AMessageCutOffAnywhere_IsTheReadsAnswer()
    {
        var message = await BobsOrder();
        At(Anna);
        for (var length = 1; length < message.Length; length++)
        {
            var read = await _app.type.list.Plang.Decode(message[..length], Ctx, global::app.View.Out);
            await Assert.That(read.Success).IsFalse().Because($"cut at {length} of {message.Length}");
        }
    }

    // ---- a number with no kind (encryption 65) ----

    [Test]
    [Arguments("{\"name\":\"number\",\"kind\":\"long\"}")]
    [Arguments("{\"name\":\"number\"}")]
    public async Task ANumberSigned_SavedAndReadInTheNextRun_KeepsItsSigner(string type)
    {
        var message = await Signed($"{RecordStart},\"type\":{type},\"value\":5}}");
        var bob = await PublicKey(Bob);
        await Arrives(message);
        await Save("got", "kept.plang");
        await NextRun();

        await Load("kept.plang", "kept");

        var kept = await Ctx.Variable.Get("kept");
        await kept.Value();
        await Assert.That(await Read("kept")).IsEqualTo("5");
        await Assert.That(kept.Success).IsTrue().Because($"{kept.Error?.Key}: {kept.Error?.Message}");
        await Assert.That(kept.Signature?.First.Identity.PublicKey).IsEqualTo(bob);
    }
}
