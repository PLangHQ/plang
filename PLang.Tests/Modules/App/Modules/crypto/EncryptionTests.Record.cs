using System.Text;
using list = global::app.type.item.list.@this;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What a record from outside may say. Nothing is written a second time to check a signature, so what the writer
/// never writes is no longer refused by the hash: each record here is signed for real by a stranger over its own
/// bytes.</summary>
public partial class EncryptionTests
{
    private const string NamedRows = """[{"name":"password","type":{"name":"text"},"value":"x"}]""";

    [Test]
    public async Task ANameOnARowInside_IsNotTaken()
    {
        await Arrives(await Signed(Of("list", NamedRows)));

        var rows = (list)(await (await Ctx.Variable.Get("got")).Value())!;
        var row = rows.Items(Ctx).First();
        await Assert.That((await row.Value())!.ToString()).IsEqualTo("x");
        await Assert.That(row.Name).IsNotEqualTo("password");
    }

    private const string ValueTwice = """{"@schema":"data","type":{"name":"text"},"value":"a","value":"b"}""";
    private const string NameTwice = """{"@schema":"data","type":{"name":"text","name":"text"},"value":"a"}""";

    [Test]
    [Arguments(ValueTwice)]
    [Arguments(NameTwice)]
    public async Task AFieldSaidTwice_FromOutside_IsRefused(string record)
        => await ArrivesRefused(await Signed(record), "SignatureInvalid");

    // and where plang keeps a record, which nobody signed here
    [Test]
    [Arguments(ValueTwice)]
    [Arguments(NameTwice)]
    public async Task AFieldSaidTwice_InAKeptRecord_IsRefused(string record)
    {
        var read = await Bare(record);

        await Assert.That(read.Success).IsFalse().Because("it was read");
    }

    // {"@schema":"data","type":{"name":"text"},"value":"a?b"}, the ? a byte no utf-8 has
    private static byte[] NotUtf8()
    {
        var record = Encoding.UTF8.GetBytes(Of("text", "\"a?b\""));
        record[System.Array.IndexOf(record, (byte)'?')] = 0xFF;
        return record;
    }

    [Test]
    public async Task BytesThatAreNotUtf8_InAKeptRecord_AreRefused()
    {
        At(Anna);
        var read = await _app.type.list.Plang.Decode(NotUtf8(), Ctx, global::app.View.Store);

        await Assert.That(read.Success).IsFalse().Because("it was read, as " + read.Peek());
    }

    // signed for those very bytes, so it is the bytes that are refused and not the hash
    [Test]
    public async Task BytesThatAreNotUtf8_FromOutside_AreRefusedForWhatTheyAre()
    {
        var message = await Signed(NotUtf8());
        At(Anna);

        var read = await _app.type.list.Plang.Decode(message, Ctx, global::app.View.Out);

        await Assert.That(read.Success).IsFalse();
        await Assert.That(read.Error?.Key).IsNotEqualTo("DataHashMismatch").Because(read.Error?.Message ?? "");
    }

    // what a value nobody has opened holds arrives today, and goes on arriving
    [Test]
    [Arguments("""{"x":{"type":{"name":"path"},"value":"a/../../b"}}""")]
    [Arguments("""{"x":{"type":{"name":"number"},"value":1e999}}""")]
    [Arguments("""{"x":{"type":{"name":"text"},"odd":1,"value":"y"}}""")]
    [Arguments("""{"x":{"type":{"name":"text"},"value":"y"},"x":{"type":{"name":"text"},"value":"z"}}""")]
    public async Task WhatNoWriterWrites_InsideADict_StillArrives(string dict)
        => await Arrives(await Signed(Of("dict", dict)));

    [Test]
    [Arguments("""{"@schema":"data","type":{"name":"dict","schema":{"a":"text"}},"value":{}}""")]
    [Arguments("""{"@schema":"data","type":{"name":"order.json"},"value":"x"}""")]
    public async Task ATypeThatIsNoTypesName_IsRefused(string record)
    {
        var message = await Signed(record);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(message, Ctx, global::app.View.Out);

        await Assert.That(read.Success).IsFalse().Because("it was read");
    }

    // made in the dict's bytes, which no writer of a stranger's would do for them
    [Test]
    public async Task AVariableWrittenIntoADictsBytes_IsNeverOurs()
    {
        var message = await Signed(Of("dict", "{\"token\":" + AVariable + "}"), Eve);
        await AnnaHasAPassword();

        await Arrives(message);

        await NeverOurs("got.token");
    }
}
