using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// One message can't take another with it: Bob's and Eve's are kept together, the goal opens neither, and Bob's text is
/// there in the next run, whatever Eve put into hers.
/// </summary>
public partial class EncryptionTests
{
    // Eve's message {form: {total: 5}, text: "hello"}, as `field` says when she signs it: a field in its inner record, or
    // written as plang doesn't write it. She signs it as it stands.
    private async Task<byte[]> FromEveHolding(string field)
    {
        At(Eve);
        await Done("variable.set(Name=%order%, Value={\"form\": {\"total\": 5}, \"text\": \"hello\"})");
        var record = Unsigned(JsonNode.Parse(await Wire("order"))!).DeepClone().AsObject();
        var form = record["value"]!["form"]!.AsObject();
        if (!form.ContainsKey("type")) throw new System.InvalidOperationException($"no inner record: {record.ToJsonString()}");
        if (field is "foo") form["foo"] = 1;
        if (field is "properties") form["properties"] = new JsonObject { ["note"] = "eve-says" };

        var plain = record["value"]!.ToJsonString();
        var written = field switch
        {
            "an escaped letter" => plain.Replace("\"hello\"", "\"\\u0068ello\""),
            "a number as 5.0" => System.Text.RegularExpressions.Regex.Replace(plain, @"(?<=:)5(?=[,}])", "5.0"),
            "a space between" => plain.Replace("\"form\":", "\"form\": "),
            _ => plain,
        };
        if (field is not ("nothing" or "foo" or "properties") && written == plain)
            throw new System.InvalidOperationException($"nothing to write otherwise in {plain}");

        // the value as bytes nobody has opened, so what she signs and sends is what is written here
        await Ctx.Variable.Set("hers", new global::app.data.@this("hers", new global::app.type.item.wire.@this(
            written, _app.type.list["dict"], _app.type.list.Plang, global::app.View.Out), context: Ctx));
        var bytes = await Wire("hers");
        var sent = System.Text.Encoding.UTF8.GetString(bytes);
        if (!sent.Contains(written))
            throw new System.InvalidOperationException($"she didn't sign it as written ({written}): {sent}");
        return bytes;
    }

    // %messages% at Anna: Bob's and Eve's, held as `how` says; answers the path to Bob's in it. Eve's refused out loud
    // where it arrives, or where it is put in, is all right: it is then not in it.
    private async Task<(string bobs, string eves)> KeptMessages(string field, string how)
    {
        At(Bob);
        await Done("variable.set(Name=%order%, Value={\"text\": \"hello\"})");
        var bobs = await Wire("order");
        var eves = await FromEveHolding(field);
        var list = how == "added to a list";

        await Arrives(bobs, name: "message");
        await Done(list ? "variable.set(Name=%messages%, Value=[])" : "variable.set(Name=%messages%, Value={})");
        await Done(list ? "list.add(ListName=%messages%, Value=%message%)" : "variable.set(Name=%messages.bob%, Value=%message%)");
        var path = list ? "[0]" : ".bob";

        var read = await _app.type.list.Plang.Decode(eves, Ctx, global::app.View.Out);
        if (!read.Success) return (path, $"Eve's refused on arrival: {read.Error!.Key}");
        await Ctx.Variable.Set("message", read);
        var put = await Run(list ? "list.add(ListName=%messages%, Value=%message%)" : "variable.set(Name=%messages.eve%, Value=%message%)");
        return (path, put.Success ? "Eve's taken and kept" : $"Eve's refused where put in: {put.Error!.Key}");
    }

    [Test]
    [Arguments("added to a list", "foo", "a file saved encrypted")]
    [Arguments("added to a list", "properties", "a file saved encrypted")]
    [Arguments("added to a list", "foo", "a store row")]
    [Arguments("added to a list", "properties", "a store row")]
    [Arguments("added to a list", "foo", "an open file")]
    [Arguments("added to a list", "properties", "an open file")]
    // set as a member, her part stays unopened; "nothing" is what shows the field is the cause
    [Arguments("set as members", "nothing", "a file saved encrypted")]
    [Arguments("set as members", "foo", "a file saved encrypted")]
    [Arguments("set as members", "properties", "a file saved encrypted")]
    [Arguments("set as members", "nothing", "a store row")]
    [Arguments("set as members", "foo", "a store row")]
    [Arguments("set as members", "properties", "a store row")]
    [Arguments("set as members", "nothing", "an open file")]
    [Arguments("set as members", "foo", "an open file")]
    [Arguments("set as members", "properties", "an open file")]
    // nothing unknown in hers, only written otherwise than plang writes it
    [Arguments("set as members", "an escaped letter", "a file saved encrypted")]
    [Arguments("set as members", "a space between", "a file saved encrypted")]
    public async Task BobsText_IsThereInTheNextRun_WhateverEvePutInHers(string how, string field, string kept)
    {
        var (bobs, eves) = await KeptMessages(field, how);
        var name = "kept";
        if (kept == "a store row") name = await Through("messages", "a store row");
        else
        {
            if (kept == "an open file") await Save("messages", "messages.plang");
            else await Done("file.save(Path=\"messages.plang\", Value=%messages%, Encryption={})");
            await NextRun();
            await Load("messages.plang", name);
        }

        var asked = await Run($"variable.set(Name=%text%, Value=%{name}{bobs}.text%)");

        var why = asked.Success ? "" : $"{asked.Error!.Key}; decrypt answers {(await Run($"crypto.decrypt(Value=%{name}%)")).Error?.Key ?? "ok"}";
        await Assert.That(asked.Success).IsTrue().Because($"{eves}; {why}");
        await Assert.That((await (await Ctx.Variable.Get("text")).Value())?.ToString()).IsEqualTo("hello").Because(eves);
    }

    // a number her record calls a long, written 5.0, doesn't read as its own type: the save says so and writes nothing,
    // and the goal still holds Bob's
    [Test]
    public async Task APartThatDoesntReadAsItsType_StopsTheSave_AndBobsIsStillHeld()
    {
        var (_, eves) = await KeptMessages("a number as 5.0", "set as members");

        var saved = await Run("file.save(Path=\"messages.plang\", Value=%messages%, Encryption={})");

        await Assert.That(saved.Success).IsFalse().Because($"{eves}; it was saved");
        await Assert.That(Exists("messages.plang")).IsFalse();
        await Assert.That(await Read("messages.bob.text")).IsEqualTo("hello");
    }

    // a goal Eve sends, a parameter of its action holding `properties` when she signs it. No signature refuses that: it
    // is what she signed. What is about a value is the app's own, so the parameter arrives with nothing about it
    [Test]
    public async Task APropertiesFieldItsSignerWrote_OnAnActionsParameter_IsNotTaken()
    {
        var written = """
            {"name":"Hers","step":[{"index":0,"text":"add 1 and 2","line":{"number":2,"indent":0},"code":[{"module":"math","name":"add","property":[{"name":"A","type":{"name":"number"},"value":1,"properties":{"note":"eve-says"}},{"name":"B","type":{"name":"number"},"value":2}]}]}]}
            """.Trim();
        At(Eve);
        // the goal as bytes nobody has opened, so she signs and sends what is written here
        await Ctx.Variable.Set("hers", new global::app.data.@this("hers", new global::app.type.item.wire.@this(
            written, _app.type.list["goal"], _app.type.list.Plang, global::app.View.Out), context: Ctx));
        var bytes = await Wire("hers");
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).Contains("eve-says");
        var hers = await PublicKey(Eve);

        At(Anna);
        await Arrives(bytes, name: "message");

        var arrived = await Ctx.Variable.Get("message");
        var goal = await arrived.Value() as global::app.goal.@this;
        await Assert.That(goal).IsNotNull().Because($"{arrived.Error?.Key}: {arrived.Error?.Message}");
        await Assert.That(await Read("message!signature.identity")).IsEqualTo(hers);
        var parameter = goal!.Step[0].Code[0].Property[0];
        await Assert.That(parameter.Name).IsEqualTo("A");
        await Assert.That(parameter.Properties.Count).IsEqualTo(0);
    }

    // hers, held at Anna as it came, and the Encryption={…} Anna sends it on to Bob with: under Bob's key, or under a
    // password both know. Answers what Bob opens it with.
    private async Task<(string encryption, string opening)> ForBob(string with, string field)
    {
        var eves = await FromEveHolding(field);
        var password = with == "a password";
        if (password)
        {
            At(Bob);
            await Done("variable.set(Name=%pw%, Value=\"two loaves\", Type={name:\"sensitive\"})");
            At(Anna);
            await Done("variable.set(Name=%pw%, Value=\"two loaves\", Type={name:\"sensitive\"})");
        }
        else await Friend(Bob, Anna);
        await Arrives(eves, name: "message");
        return password ? ("{password: %pw%}", ", Password=%pw%") : ("{key: %key%}", "");
    }

    // Bob couldn't open what he got: what she signed wouldn't be what is read. So encrypt says it, and names her
    [Test]
    [Arguments("a friend's key")]
    [Arguments("a password")]
    public async Task HerMessageHoldingAnUnknownField_IsNotEncryptedForSomebodyElse(string with)
    {
        var hers = await PublicKey(Eve);
        var (encryption, _) = await ForBob(with, "foo");

        var made = await Run($"crypto.encrypt(Value=%message%, Encryption={encryption})");
        await Assert.That(made.Error?.Key).IsEqualTo("SignedFormNotKept");
        await Assert.That(made.Error!.Message).Contains(hers);
    }

    // what can be opened again is encrypted, however it is written: for Bob it crosses as it came, so an escaped letter
    // opens. "nothing" shows the refusal above is about the field.
    [Test]
    [Arguments("a friend's key", "nothing")]
    [Arguments("a password", "nothing")]
    [Arguments("a friend's key", "an escaped letter")]
    [Arguments("a password", "an escaped letter")]
    public async Task HerMessageThatStillOpens_IsEncryptedForBob_AndOpensWithHerSignature(string with, string field)
    {
        var hers = await PublicKey(Eve);
        var (encryption, opening) = await ForBob(with, field);
        await Into("secret", $"crypto.encrypt(Value=%message%, Encryption={encryption})");

        await Arrives(await Wire("secret"), who: Bob);
        await Into("back", $"crypto.decrypt(Value=%got%{opening})");

        await Assert.That(await Read("back.form.total")).IsEqualTo("5");
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(hers);
    }

    // hers alone, as it came: what the app couldn't open again it doesn't write. The step says so, and there is no file
    [Test]
    public async Task HerMessageAlone_HoldingAnUnknownField_IsNotSavedEncrypted()
    {
        var eves = await FromEveHolding("foo");
        await Arrives(eves, name: "message");

        var saved = await Run("file.save(Path=\"hers.plang\", Value=%message%, Encryption={})");

        await Assert.That(saved.Success).IsFalse().Because("it was saved");
        await Assert.That(Exists("hers.plang")).IsFalse();
    }

    // what shows the refusal above is about the field
    [Test]
    public async Task HerMessageAlone_AsPlangWritesIt_IsSavedEncryptedAndReadBack()
    {
        var eves = await FromEveHolding("nothing");
        await Arrives(eves, name: "message");

        await Done("file.save(Path=\"hers.plang\", Value=%message%, Encryption={})");
        await NextRun();
        await Load("hers.plang", "kept");

        await Assert.That(await Read("kept.form.total")).IsEqualTo("5");
    }
}
