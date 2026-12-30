using System.Text.Json.Nodes;
using Identity = global::app.module.identity.Identity;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// An encrypted value signed again, and one put in a dict or a list as it is written. A program that signs what it is
/// handed and keeps it says who handed it on, never that the app encrypted it: a layer that arrived is a value from then on.
/// </summary>
public partial class EncryptionTests
{
    private async Task<string> Me()
        => ((Identity)(await (await _app.actor.list.System.Identity(_app.actor.list.System.Context)).Value())!).PublicKey;

    [Test]
    [Arguments("signing.sign(Data=%got%)")]
    [Arguments("signing.sign(Data=%got%); signing.verify(Data=%signed%)")]
    public async Task AnArrivedValue_SignedByTheAppAndSaved_ReadsAndStaysClosed(string steps)
    {
        var sender = await Arrived();
        // its content read, so it holds the signature it came with
        await (await Ctx.Variable.Get("got")).Value();
        foreach (var step in steps.Split("; ")) await Into(step.StartsWith("signing.sign") ? "signed" : "verified", step);
        var me = await Me();

        await Save("signed", "again.plang");

        await GoesAsItCameOrAsAValue(System.IO.File.ReadAllText(File("again.plang")), sender);
        await NextRun();
        await Load("again.plang", "kept");
        await Closed("kept");
        // who it came from stays on it, and the app's own stands over that one
        await Assert.That(await Read("kept!signature.identity")).IsEqualTo(sender);
        await Assert.That(await Read("kept!signature.list.last.identity")).IsEqualTo(me);
        var read = await Ctx.Variable.Get("kept");
        await read.Value();
        await read.IsSuccess();
        await Decrypt("kept");
        await Holds("back");
    }

    [Test]
    public async Task WhatEncryptMade_SignedAndSaved_StillOpens()
    {
        await Secret();
        await Into("signed", "signing.sign(Data=%secret%)");
        await Save("signed", "again.plang");
        await NextRun();

        await Load("again.plang", "kept");

        await Holds("kept");
        await SaysItIsEncrypted("kept");
    }

    [Test]
    [Arguments("variable.set(Name=%a%, Value={\"form\": %back%})", "a.form")]
    [Arguments("variable.set(Name=%a%, Value=[%back%])", "a[0]")]
    [Arguments("variable.set(Name=%a%, Value={\"in\": [{\"form\": %back%}]})", "a.in[0].form")]
    public async Task AnOpenedValueWrittenIntoADictOrAList_StillSaysItWasEncrypted(string puts, string at)
    {
        await Opened();
        await Holds("back");

        await Done(puts);

        await Holds(at);
        await SaysItIsEncrypted(at);
        await Assert.That(await Written("a", global::app.View.Debug)).DoesNotContain(Content);
    }

    // the literal is where the file is first opened
    [Test]
    public async Task AFileFirstOpenedByALiteral_StillSaysItWasEncrypted()
    {
        await Opened();

        await Done("variable.set(Name=%a%, Value={\"form\": %back%})");

        await SaysItIsEncrypted("a.form");
        await Assert.That(await Written("a", global::app.View.Debug)).DoesNotContain(Content);
    }

    // a closed value that arrived is in the literal without the signature it came with, so it says nothing there, and taken
    // out and saved it is a value
    [Test]
    [Arguments("{\"form\": %got%}", "a.form")]
    [Arguments("[%got%]", "a[0]")]
    public async Task AnArrivedValueTakenOutOfALiteral_IsAValue(string literal, string at)
    {
        await Arrived();
        await (await Ctx.Variable.Get("got")).Value();
        await Done($"variable.set(Name=%a%, Value={literal})");
        await Done($"variable.set(Name=%out%, Value=%{at}%)");

        await Save("out", "out.plang");

        await Assert.That(JsonNode.Parse(System.IO.File.ReadAllText(File("out.plang")))!["value"]!["@schema"]!.GetValue<string>())
            .IsEqualTo("data");
        await NextRun();
        await Load("out.plang", "kept");
        await Closed("kept");
    }
}
