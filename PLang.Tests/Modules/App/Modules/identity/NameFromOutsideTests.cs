namespace PLang.Tests.App.Modules.identity;

/// <summary>
/// No name is taken from outside: an identity that is sent has no name in it, and one that arrives is its public key and
/// nothing more, whatever the bytes say, also inside a permission.
/// </summary>
public class NameFromOutsideTests : variable.NeverSetFixture
{
    private const string Key = "4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc";

    // An identity named "Ingi", as an app that writes names sends one, signed for real and good until 2126. The value is
    // what such an app wrote, signed again in today's form: the bytes another could still send
    private const string Named = """
        {"@schema":"signature","type":"ed25519","nonce":"486f3b74-9c74-4c45-833a-e6441e7ee0d6","created":"2026-12-30T03:47:37.8744610\u002B00:00","expires":"2126-12-06T03:47:37.8744610\u002B00:00","identity":"5vJNiZbYfZKfTjY3GiaDcdaLNAMR00BvvGdog1jRjj0","hash":{"type":"keccak256","value":"etN20ibkKLkv0mnY/mGYxB4Cs3mwrVlu2lK2BG52TQk="},"signature":"zaiXuP8ohL7MktFRrkiqB38S5qJLWjS5qnRbgtHPikdlTbX6VM4PHzMVV+oeRmVUdmg+5cySSDs8gxIrWmuPAw==","value":{"@schema":"data","type":{"name":"identity"},"value":{"name":"Ingi","publicKey":"4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc"}}}
        """;

    // rule 17. The signature covers the bytes as they came, the name among them, so it holds; the name is dropped as the
    // value is read, and nothing that is read has it
    [Test]
    public async Task SignedBytesThatHoldAName_Arrive_AndTheNameIsNowhere()
    {
        await using var there = global::PLang.Tests.Root.App(Dir);
        var context = there.actor.list.User.Context;

        var arrived = await there.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(Named.Trim()), context,
            global::app.View.Out);

        await Assert.That(arrived.Success).IsTrue().Because(Why(arrived));
        await context.Variable.Set("got", arrived);
        await Assert.That(await Read(context, "got.publicKey")).IsEqualTo("4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc");
        await Assert.That(await Read(context, "got.name") ?? "").IsNotEqualTo("Ingi");
    }

    private async Task<string?> Read(global::app.actor.context.@this context, string path)
    {
        var read = await (await context.Action($"variable.set(Name=%read%, Value=%{path}%)")).Start(context);
        await Assert.That(read.Success).IsTrue().Because(Why(read));
        return (await (await context.Variable.Get("read")).Value())?.ToString();
    }

    private const string DeepKey = "eqwJonSw_n7EDvl9gTDBH02eLNsbfPAHoaQINW4T2cM";

    // {"a": {"b": [{"who": <an identity named "Ingi">}]}}, signed for real and good until 2126, made as the
    // one above
    private const string NamedDeep = """
        {"@schema":"signature","type":"ed25519","nonce":"9fc4627f-a0ba-4550-992b-a7a2c7562030","created":"2026-12-30T04:50:05.4277356\u002B00:00","expires":"2126-12-06T04:50:05.4277356\u002B00:00","identity":"5vJNiZbYfZKfTjY3GiaDcdaLNAMR00BvvGdog1jRjj0","hash":{"type":"keccak256","value":"mTcaXY9X3MRHCYB2I4cQyP7cO644fNi9i4svQ6EOy6M="},"signature":"vite5ubxr4420nQKYPFtIcR4ErNs9MUe470zAb4OvIHaG3Dm/ll+9E1t50ndORSmSYEfq694B0OOoZkV7/cOBQ==","value":{"@schema":"data","type":{"name":"dict"},"value":{"a":{"type":{"name":"dict"},"value":{"b":{"type":{"name":"list"},"value":[{"type":{"name":"dict"},"value":{"who":{"type":{"name":"identity"},"value":{"name":"Ingi","publicKey":"eqwJonSw_n7EDvl9gTDBH02eLNsbfPAHoaQINW4T2cM"}}}}]}}}}}}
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
        await Assert.That(await Read(context, "got.a.b[0].who.publicKey")).IsEqualTo(DeepKey);
        await Assert.That(await Read(context, "got.a.b[0].who.name") ?? "").IsNotEqualTo("Ingi");
        async Task<string> Written(global::app.View view)
        {
            using var written = new System.IO.MemoryStream();
            await (await there.type.list.Plang.Encode(written, await context.Variable.Get("got"), context, view)).IsSuccess();
            return System.Text.Encoding.UTF8.GetString(written.ToArray());
        }
        // what goes on, and what plang keeps, is what was signed, name and all (10)
        await Assert.That(await Written(global::app.View.Out)).Contains("\"name\":\"Ingi\"");
        var kept = await Written(global::app.View.Store);
        await Assert.That(kept).Contains("\"name\":\"Ingi\"");
        await Assert.That(await Written(global::app.View.Debug)).DoesNotContain("Ingi");

        // and no read of what was kept gives it
        var back = await there.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(kept), context, global::app.View.Store);
        await Assert.That(back.Success).IsTrue().Because(Why(back));
        await context.Variable.Set("back", back);
        await Assert.That(await Read(context, "back.a.b[0].who.publicKey")).IsEqualTo(DeepKey);
        await Assert.That(await Read(context, "back.a.b[0].who.name") ?? "").IsNotEqualTo("Ingi");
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
