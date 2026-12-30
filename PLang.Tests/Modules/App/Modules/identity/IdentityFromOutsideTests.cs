namespace PLang.Tests.App.Modules.identity;

/// <summary>An identity that arrives has no name: a program that asks for it reads an empty one, never a name nobody
/// gave.</summary>
public class IdentityFromOutsideTests : variable.NeverSetFixture
{
    private const string Key = "4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc";

    // sent and read back, as a file saved for a friend is
    [Test]
    public async Task OneSentAndReadBack_IsItsKey_WithAnEmptyName()
    {
        await (await Run("identity.create(Name=\"work\"); variable.set(Name=%made%, Value=%!data%)")).IsSuccess();
        var made = await Ctx.Variable.Get("made");
        using var bytes = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(bytes, made, Ctx, global::app.View.Out)).IsSuccess();

        var arrived = await App.type.list.Plang.Decode(bytes.ToArray(), Ctx, global::app.View.Out);

        await arrived.IsSuccess();
        var identity = (global::app.module.identity.Identity)(await arrived.Value())!;
        await Assert.That(identity.PublicKey).IsEqualTo(((global::app.module.identity.Identity)(await made.Value())!).PublicKey);
        await Assert.That(identity.Name).IsEmpty();
    }

    // bytes nobody signed, whoever sent them: they are refused, and stop nothing else
    [Test]
    [Arguments("null")]
    [Arguments("\"\"")]
    [Arguments("{}")]
    public async Task OneWithNoPublicKey_IsRefused(string key)
    {
        var arrived = await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(
            "{\"@schema\":\"data\",\"type\":{\"name\":\"identity\"},\"value\":{\"publicKey\":" + key + "}}"), Ctx, global::app.View.Out);

        await Assert.That(arrived.Error?.Key).IsEqualTo("CreateItemDeclined").Because(arrived.Error?.Message ?? "it was taken");
        await Assert.That(arrived.Error!.Message).Contains("publicKey");
    }

    // a key in a text
    [Test]
    public async Task OneReadFromAText_HasAnEmptyName()
    {
        var identity = global::app.module.identity.Identity.Create(Key, App.type.list[typeof(global::app.module.identity.Identity)]);

        await Assert.That(identity!.PublicKey).IsEqualTo(Key);
        await Assert.That(identity.Name).IsEmpty();
    }
}
