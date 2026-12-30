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

    // rule 17. It may arrive without the name or be refused; it never arrives with it
    [Test]
    public async Task AnIdentityThatArrivesWithAName_IsNeverReadWithIt()
    {
        await using var there = global::PLang.Tests.Root.App(Dir);
        var context = there.actor.list.User.Context;

        var arrived = await there.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(Named.Trim()), context,
            global::app.View.Out);

        if (!arrived.Success) return;
        var identity = await arrived.Value() as global::app.module.identity.Identity;
        await Assert.That(identity).IsNotNull();
        await Assert.That(identity!.PublicKey).IsEqualTo(Key);
        await Assert.That(identity.Name).IsNotEqualTo("Ingi");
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
