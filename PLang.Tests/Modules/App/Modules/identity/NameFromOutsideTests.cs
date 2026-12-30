namespace PLang.Tests.App.Modules.identity;

/// <summary>
/// No name is taken from outside: an identity that is sent has no name in it, and one that arrives is its public key and
/// nothing more, whatever the bytes say, also inside a permission.
/// </summary>
public class NameFromOutsideTests : variable.NeverSetFixture
{
    private const string Key = "4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc";

    // An identity named "Ingi", sent by an app that still wrote names, signed for real and good until 2126. Recorded from
    // that app (2026-12-30), so these are the bytes another could still send
    private const string Named = """
        {"@schema":"signature","type":"ed25519","nonce":"486f3b74-9c74-4c45-833a-e6441e7ee0d6","created":"2026-12-30T03:47:37.8744610\u002B00:00","expires":"2126-12-06T03:47:37.8744610\u002B00:00","identity":"4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc","hash":{"type":"keccak256","value":"etN20ibkKLkv0mnY/mGYxB4Cs3mwrVlu2lK2BG52TQk="},"signature":"a6mZTHnrNC3EFR86qPOWELFKtYg7One2YIR2zaj1zhp6TdW2xKm183W8oLLuu20zhr4RQf4RbkCW2ngLaUvKDA==","value":{"@schema":"data","type":{"name":"identity"},"value":{"name":"Ingi","publicKey":"4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc"}}}
        """;

    // rule 17. The name is dropped as the value is read, and the signature is checked over what was read, so bytes whose
    // signature holds a name are refused
    [Test]
    public async Task SignedBytesThatHoldAName_AreRefused()
    {
        await using var there = global::PLang.Tests.Root.App(Dir);
        var context = there.actor.list.User.Context;

        var arrived = await there.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(Named.Trim()), context,
            global::app.View.Out);

        await Assert.That(arrived.Success).IsFalse().Because("it arrived, its name with it");
        await Assert.That(arrived.Error!.Key).IsEqualTo("DataHashMismatch").Because(arrived.Error.Message);
    }

    private const string DeepKey = "eqwJonSw_n7EDvl9gTDBH02eLNsbfPAHoaQINW4T2cM";

    // {"a": {"b": [{"who": <an identity named "Ingi">}]}}, signed for real and good until 2126. Recorded from the app
    // that still wrote names (203de0045)
    private const string NamedDeep = """
        {"@schema":"signature","type":"ed25519","nonce":"9fc4627f-a0ba-4550-992b-a7a2c7562030","created":"2026-12-30T04:50:05.4277356\u002B00:00","expires":"2126-12-06T04:50:05.4277356\u002B00:00","identity":"eqwJonSw_n7EDvl9gTDBH02eLNsbfPAHoaQINW4T2cM","hash":{"type":"keccak256","value":"mTcaXY9X3MRHCYB2I4cQyP7cO644fNi9i4svQ6EOy6M="},"signature":"CxF31QHwI+zVoM64BSCeNCdlI0N62v0kUDLr81ts8R52i7OV3f13sZWiXO8wAk3iJqTd4B8pFVG4yxmT+qNFAQ==","value":{"@schema":"data","type":{"name":"dict"},"value":{"a":{"type":{"name":"dict"},"value":{"b":{"type":{"name":"list"},"value":[{"type":{"name":"dict"},"value":{"who":{"type":{"name":"identity"},"value":{"name":"Ingi","publicKey":"eqwJonSw_n7EDvl9gTDBH02eLNsbfPAHoaQINW4T2cM"}}}}]}}}}}}
        """;

    // rule 17, deep inside: the message isn't refused, and the name is nowhere once it is read
    [Test]
    public async Task ANamedIdentityDeepInsideADict_ArrivesAndItsNameIsNowhere()
    {
        await using var there = global::PLang.Tests.Root.App(Dir);
        var context = there.actor.list.User.Context;

        var arrived = await there.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(NamedDeep.Trim()), context,
            global::app.View.Out);

        await Assert.That(arrived.Success).IsTrue().Because(Why(arrived));
        await context.Variable.Set("got", arrived);
        async Task<string?> Read(string path)
        {
            var read = await (await context.Action($"variable.set(Name=%read%, Value=%{path}%)")).Start(context);
            await Assert.That(read.Success).IsTrue().Because(Why(read));
            return (await (await context.Variable.Get("read")).Value())?.ToString();
        }
        await Assert.That(await Read("got.a.b[0].who.publicKey")).IsEqualTo(DeepKey);
        await Assert.That(await Read("got.a.b[0].who.name") ?? "").IsNotEqualTo("Ingi");
        foreach (var view in new[] { global::app.View.Out, global::app.View.Store, global::app.View.Debug })
        {
            using var written = new System.IO.MemoryStream();
            await (await there.type.list.Plang.Encode(written, await context.Variable.Get("got"), context, view)).IsSuccess();
            await Assert.That(System.Text.Encoding.UTF8.GetString(written.ToArray())).DoesNotContain("Ingi").Because(view.ToString()!);
        }
    }

    private async Task<string> Sent(global::app.data.@this data)
    {
        using var bytes = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(bytes, data, Ctx, global::app.View.Out)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
    }

    // decision 11, inside something bigger
    [Test]
    [Arguments("variable.set(Name=%sent%, Value={\"who\": %made%})")]
    [Arguments("variable.set(Name=%sent%, Value=[%made%])")]
    [Arguments("variable.set(Name=%sent%, Value=\"x\"); variable.set(Name=%sent!who%, Value=%made%)")]
    public async Task AnIdentitySentInsideAnotherValue_HasNoNameInIt(string holds)
    {
        await (await Run("identity.create(Name=\"work\"); variable.set(Name=%made%, Value=%!data%)", holds)).IsSuccess();
        var made = (global::app.module.identity.Identity)(await (await Ctx.Variable.Get("made")).Value())!;

        var sent = await Sent(await Ctx.Variable.Get("sent"));

        await Assert.That(sent).Contains(made.PublicKey);
        await Assert.That(sent).DoesNotContain("\"work\"");
    }

    // the name stays the app's own to use
    [Test]
    public async Task TheAppsOwnIdentity_KeepsItsNameForItsSteps()
    {
        await (await Run("identity.create(Name=\"work\")", "identity.get(Name=\"work\"); variable.set(Name=%who%, Value=%!data%)",
            "variable.set(Name=%name%, Value=%who.name%)")).IsSuccess();

        await Assert.That(await Held("name")).IsEqualTo("work");
    }

    // rule 17, inside a permission: the permission is read, and its identity is the public key alone
    [Test]
    public async Task APermissionWhoseIdentityCarriesAName_IsReadWithoutIt()
    {
        var (permission, why) = await ReadAsPermission("{\"name\": \"Ingi\", \"publicKey\": \"" + Key + "\"}");

        await Assert.That(permission).IsNotNull().Because(why);
        await Assert.That(permission!.Identity.PublicKey).IsEqualTo(Key);
        await Assert.That(permission.Identity.Name).IsNotEqualTo("Ingi");
    }

    // a permission's written form, its identity as given, read as a permission is read off a path
    private async Task<(global::app.module.permission.type.permission.@this? permission, string why)> ReadAsPermission(string identity)
    {
        await (await Run("variable.set(Name=%p%, Value={\"identity\": " + identity + ", \"verbs\": [\"read\"]})")).IsSuccess();
        var data = await Ctx.Variable.Get("p");
        var permission = await data.Value<global::app.module.permission.type.permission.@this>();
        return (permission, Why(data));
    }

    // the control for the one above: the form a permission is written in reads today
    [Test]
    public async Task APermissionInItsWrittenForm_IsRead()
    {
        var (permission, why) = await ReadAsPermission("\"" + Key + "\"");

        await Assert.That(permission).IsNotNull().Because(why);
        await Assert.That(permission!.Identity.PublicKey).IsEqualTo(Key);
    }
}
