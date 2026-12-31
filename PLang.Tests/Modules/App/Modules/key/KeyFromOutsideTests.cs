using Key = global::app.module.crypto.type.encryption.key.@this;

namespace PLang.Tests.App.Modules.encryption;

/// <summary>A key that isn't the app's own row: one another app sent, one a program wrote out, and a step that would write
/// the row itself. Only the public half is ever taken from it.</summary>
public class KeyFromOutsideTests : variable.NeverSetFixture
{
    private static readonly string Half = System.Buffers.Text.Base64Url.EncodeToString(
        new global::app.module.crypto.type.encryption.key.pair.@this().PublicKey);

    private static readonly string Record = "{\"name\": \"Ingi\", \"id\": \"theirs\", \"algorithm\": \"xwing-11\", \"publicKey\": \"" + Half
        + "\", \"lock\": \"none\", \"secret\": \"BBBB\", \"privateKey\": \"CCCC\"}";

    private static async Task IsThePublicHalfAlone(Key? key)
    {
        await Assert.That(key).IsNotNull();
        await Assert.That(key!.PublicKey).IsEqualTo(Half);
        await Assert.That(key.Algorithm).IsEqualTo("xwing-11");
        await Assert.That(key.Name).IsEmpty();
        await Assert.That(key.Id).IsEmpty();
        await Assert.That(key.Lock).IsEmpty();
        await Assert.That(key.Secret).IsNull();
        await Assert.That(key.PrivateKey).IsNull();
    }

    [Test]
    public async Task ARecordAProgramWrote_GivesThePublicHalfAlone()
    {
        await (await Run($"variable.set(Name=%k%, Value={Record})")).IsSuccess();

        await IsThePublicHalfAlone(await (await Ctx.Variable.Get("k")).Value<Key>());
    }

    // read as bytes that crossed are: in the view of what goes between apps
    [Test]
    public async Task ARecordThatArrived_GivesThePublicHalfAlone()
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes("{\"@schema\":\"data\",\"type\":{\"name\":\"encryption.key\"},\"value\":" + Record + "}");
        var arrived = new global::app.data.Wire(global::app.View.Out, context: Ctx).ReadBuffered(bytes)!;

        await IsThePublicHalfAlone(await arrived.Value() as Key);
    }

    // the row is the app's own: no step writes it, whole or an option of it
    [Test]
    [Arguments("variable.set(Name=%!key.setting.key%, Value=[])")]
    [Arguments("variable.set(Name=%!key.setting.archived%, Value=[])")]
    public async Task AStepThatWritesTheKeysRow_IsDenied(string step)
    {
        await (await Run("key.create(Name=\"home\")")).IsSuccess();

        var written = await Run(step);

        await Assert.That(written.Error?.Key).IsEqualTo("PermissionDenied").Because(written.Error?.Message ?? "it went on");
    }

    // X-Wing's sizes: a public half of 1,216 bytes, a secret of 32, and no two alike
    [Test]
    public async Task APair_IsXWings_AndNeverTheSameTwice()
    {
        var (one, two) = (new global::app.module.crypto.type.encryption.key.pair.@this(), new global::app.module.crypto.type.encryption.key.pair.@this());

        await Assert.That(one.PublicKey.Length).IsEqualTo(1216);
        await Assert.That(one.Secret.Length).IsEqualTo(32);
        await Assert.That(one.PublicKey.SequenceEqual(two.PublicKey)).IsFalse();
        await Assert.That(one.Secret.SequenceEqual(two.Secret)).IsFalse();
    }
}
