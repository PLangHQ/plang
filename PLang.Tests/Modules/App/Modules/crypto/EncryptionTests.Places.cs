using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// Where a Data is handed on, or loses its signature (rules 29 and 33, and 56). A value that arrived closed keeps the
/// signature it came with over it, under the app's new one; else it is a value inside a data. Either way it is never the
/// app's own layer, which would open by itself. Every other value keeps saying it is encrypted wherever it goes,
/// signature or none.
/// </summary>
public partial class EncryptionTests
{
    // what was written: the layer under the sender's signature, or a value inside a data under another's
    private static async Task GoesAsItCameOrAsAValue(string written, string sender)
    {
        var signature = JsonNode.Parse(written)!;
        while (signature["value"] is JsonObject under && under["@schema"]?.GetValue<string>() == "signature") signature = under;
        var whole = signature["value"]!["@schema"]!.GetValue<string>();
        await Assert.That(whole).IsEqualTo(signature["identity"]!.GetValue<string>() == sender ? "encryption" : "data").Because(written);
    }

    // a stranger's file, read, opened as a file is, and what it holds still closed
    private async Task<string> Arrived()
    {
        var sender = await SignedByAnother();
        await Load("order.plang", "got");
        // asking who signed it opens the file
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(sender);
        await Closed("got");
        return sender;
    }

    // one nobody opened is written under the app's signature, and never as the app's own layer
    [Test]
    public async Task AnArrivedValueNobodyOpened_IsSavedAsAValue_AndStaysClosed()
    {
        var sender = await SignedByAnother();
        await Load("order.plang", "got");

        await Save("got", "passed.plang");

        var written = System.IO.File.ReadAllText(File("passed.plang"));
        await Assert.That(JsonNode.Parse(written)!["identity"]!.GetValue<string>()).IsNotEqualTo(sender);
        await GoesAsItCameOrAsAValue(written, sender);
        await NextRun();
        await Load("passed.plang", "read");
        await Closed("read");
    }

    [Test]
    public async Task AnArrivedValue_SavedAsItCame_CarriesTheSignatureItCameWith()
    {
        var sender = await Arrived();

        await Save("got", "passed.plang");

        var root = JsonNode.Parse(System.IO.File.ReadAllText(File("passed.plang")))!;
        await Assert.That(root["identity"]!.GetValue<string>()).IsEqualTo(await Me());
        await Assert.That(root["value"]!["identity"]!.GetValue<string>()).IsEqualTo(sender);
        await Assert.That(root["value"]!["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
    }

    [Test]
    [Arguments("variable.set(Name=%kept%, Value=%got%)", "read")]
    [Arguments("variable.set(Name=%kept%, Value=%got%); variable.set(Name=%kept!note%, Value=\"seen\")", "read")]
    [Arguments("variable.set(Name=%kept%, Value=[]); list.add(ListName=%kept%, Value=%got%)", "read[0]")]
    [Arguments("variable.set(Name=%kept%, Value={\"form\": %got%})", "read.form")]
    public async Task AnArrivedValue_HandedOnAndSaved_IsNeverTheAppsOwnLayer(string keeps, string at)
    {
        var sender = await Arrived();
        foreach (var step in keeps.Split("; ")) await Done(step);

        await Save("kept", "kept.plang");

        await GoesAsItCameOrAsAValue(System.IO.File.ReadAllText(File("kept.plang")), sender);
        await NextRun();
        await Load("kept.plang", "read");
        await Closed(at);
    }

    // set on it, it is a change: the sender's signature goes, and the app signs it as a value
    [Test]
    public async Task APropertySetOnAnArrivedValue_MakesItAValue()
    {
        await Arrived();
        await Done("variable.set(Name=%got.note%, Value=\"seen\")");

        await Save("got", "noted.plang");

        var root = JsonNode.Parse(System.IO.File.ReadAllText(File("noted.plang")))!;
        await Assert.That(root["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("data");
    }

    // what is set about it is under the sender's signature of nothing: the file holds it beside the sender's layer, which
    // is there as it came
    [Test]
    public async Task APropertySetAboutAnArrivedValue_LeavesItAsItCame()
    {
        await Arrived();
        var came = System.IO.File.ReadAllText(File("order.plang"));
        await Done("variable.set(Name=%got!note%, Value=\"seen\")");

        await Save("got", "noted.plang");

        var written = System.IO.File.ReadAllText(File("noted.plang"));
        await Assert.That(written).Contains(came);
        var record = JsonNode.Parse(written)!["value"]!;
        await Assert.That(record["properties"]).IsNotNull().Because($"the file holds no note: {written}");
        await Assert.That(record["properties"]!["note"]!.GetValue<string>()).IsEqualTo("seen");
        await Assert.That(record["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("signature");
        await Assert.That(Unsigned(record["value"]!)["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
    }

    [Test]
    public async Task EveryCopyOfAnArrivedValue_HasTheSignatureAndTheMark_OrNeither()
    {
        var sender = await Arrived();
        var got = await Ctx.Variable.Get("got");

        foreach (var made in new[]
                 {
                     got.Copy(), got.Copy("other"), got.Copy(Ctx), got.Clone(),
                     global::app.data.@this<global::app.type.item.@this>.From(got),
                 })
            await GoesAsItCameOrAsAValue(await Written(made, global::app.View.Out), sender);
    }

    private async Task<string> Streamed(string name)
    {
        using var stream = new System.IO.MemoryStream();
        Ctx.Actor!.Channel.Register(new global::app.channel.type.stream.@this(Ctx.Actor.Channel, "wire", stream)
            { Mime = "application/plang" });
        await Done($"output.write(Data=%{name}%, channel=\"wire\")");
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    // a stream is a send: the app's goes on top
    [Test]
    public async Task AnArrivedValue_WrittenToAStream_GoesAsAValue()
    {
        var sender = await Arrived();

        var written = await Streamed("got");

        await GoesAsItCameOrAsAValue(written, sender);
        await Assert.That(JsonNode.Parse(written)!["identity"]!.GetValue<string>()).IsNotEqualTo(sender);
    }

    // what encrypt made never arrived, so it keeps its mark with no signature
    [Test]
    public async Task WhatEncryptMade_WrittenToAStream_IsTheLayer()
    {
        await Secret();

        var written = await Streamed("secret");

        await Assert.That(JsonNode.Parse(written)!["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
    }

    // a refusal carries what arrived as its evidence, with no signature on it: so no bare layer either
    [Test]
    public async Task TheEvidenceOfARefusedSignature_HoldsNoBareLayer()
    {
        await SignedByAnother();
        var root = JsonNode.Parse(System.IO.File.ReadAllText(File("order.plang")))!.AsObject();
        var salt = root["value"]!["salt"]!.GetValue<string>();
        root["value"]!["salt"] = Flipped(salt);

        var read = await _app.type.list.Plang.Decode(
            System.Text.Encoding.UTF8.GetBytes(root.ToJsonString()), Ctx, global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("DataHashMismatch").Because(read.Error?.Message ?? "it was read");
        var refused = (global::app.error.@this)read.Error!;
        var list = (global::app.type.item.list.@this)(await refused.Data!.Value())!;
        var written = await Written(list.Items(Ctx).First(), global::app.View.Out);
        await Assert.That(JsonNode.Parse(written)!["value"]!["@schema"]!.GetValue<string>()).IsEqualTo("data").Because(written);
    }

    // ---- every other value: the mark goes wherever the Data goes, signature or none ----

    private async Task Opened()
    {
        await Secret();
        await Save("secret", "order.plang");
        await NextRun();
        await Load("order.plang", "back");
    }

    private async Task SaysItIsEncrypted(string name)
        => await Assert.That(await Read(name + "!encryption")).IsNotNull().Because($"%{name}% lost its encryption");

    [Test]
    public async Task AFileFirstOpenedByALaterStep_SaysItWasEncrypted()
    {
        await Opened();

        await Holds("back");

        await SaysItIsEncrypted("back");
    }

    [Test]
    [Arguments("variable.set(Name=%y%, Value=%back%)", "y")]
    [Arguments("variable.set(Name=%y%, Value=%back%); variable.set(Name=%y!note%, Value=\"seen\")", "y")]
    [Arguments("variable.set(Name=%all%, Value=[]); list.add(ListName=%all%, Value=%back%)", "all[0]")]
    public async Task AnOpenedValueHandedOn_StillSaysItWasEncrypted(string hands, string at)
    {
        await Opened();
        await Holds("back");

        foreach (var step in hands.Split("; ")) await Done(step);

        await SaysItIsEncrypted(at);
    }

    [Test]
    public async Task EveryCopyOfAnOpenedValue_StillSaysItWasEncrypted()
    {
        await Opened();
        await Holds("back");
        var back = await Ctx.Variable.Get("back");

        var made = new[]
        {
            back.Copy(), back.Copy("other"), back.Copy(Ctx), back.Clone(),
            global::app.data.@this<global::app.type.item.@this>.From(back),
        };

        for (var i = 0; i < made.Length; i++)
        {
            await Ctx.Variable.Set($"made{i}", made[i]);
            await SaysItIsEncrypted($"made{i}");
        }
    }
}
