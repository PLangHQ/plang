using System.Buffers.Text;
using Key = global::app.module.crypto.type.encryption.key.@this;
using Pair = global::app.module.crypto.type.encryption.key.pair.@this;

namespace PLang.Tests.App.Modules.encryption;

/// <summary>A record is a key only when it holds a public half: of a kind plang knows, base64url, as long as that kind's.
/// Anything else is refused, and says what is wrong, whoever wrote it. A text names a key only where the app itself wrote
/// it.</summary>
public class KeyRecordTests : variable.NeverSetFixture
{
    // its base64 holds both characters the two alphabets write differently
    private static readonly byte[] Half = Enumerable.Range(0, 1216).Select(at => (byte)(at * 73)).ToArray();
    private static readonly string Url = Base64Url.EncodeToString(Half);

    // the last character's unused bits set: it reads as the same bytes, and isn't how they are written
    private static string Crooked => Url[..^1] + (char)(Url[^1] + 1);

    private static string Record(string half, string kind = "xwing-11")
        => $"{{\"algorithm\": \"{kind}\", \"publicKey\": \"{half}\"}}";

    public static IEnumerable<(string record, string why)> Wrong()
    {
        yield return ("{}", "no publicKey");
        yield return ("{\"public\": \"AAAA\"}", "no publicKey");
        yield return ("{\"name\": \"work\"}", "no publicKey");
        yield return (Record(""), "no publicKey");
        yield return ($"{{\"publicKey\": \"{Url}\"}}", "xwing-11");
        yield return (Record(Url, "xwing-12"), "xwing-11");
        yield return (Record("AAAA"), "3 bytes");
        yield return (Record(Url + "AAAA"), "1219 bytes");
        yield return (Record("not base64!"), "base64url");
        yield return (Record(Crooked), "base64url");
        yield return (Record(Url[..8] + " " + Url[8..]), "base64url");
    }

    [Test]
    [MethodDataSource(nameof(Wrong))]
    public async Task ARecordWithNoGoodPublicHalf_AProgramWrote_IsRefused(string record, string why)
    {
        await (await Run($"variable.set(Name=%k%, Value={record})")).IsSuccess();
        var data = await Ctx.Variable.Get("k");

        var key = await data.Value<Key>();

        await Assert.That(key).IsNull();
        await Assert.That(data.Error?.Message ?? "it was taken").Contains(why);
    }

    private global::app.data.@this Read(string value, global::app.View view)
        => new global::app.data.Wire(view, context: Ctx).ReadBuffered(System.Text.Encoding.UTF8.GetBytes(
            "{\"@schema\":\"data\",\"type\":{\"name\":\"encryption.key\"},\"value\":" + value + "}"))!;

    [Test]
    [MethodDataSource(nameof(Wrong))]
    public async Task ARecordWithNoGoodPublicHalf_ThatArrived_IsRefused(string record, string why)
    {
        var refused = Assert.Throws<global::app.error.AppException>(() => { Read(record, global::app.View.Out); });

        await Assert.That(refused.Error.Message).Contains(why);
    }

    [Test]
    public async Task AHalfInTheStandardAlphabet_IsTheSameKey()
    {
        var standard = System.Convert.ToBase64String(Half);
        await Assert.That(standard).Contains("+").And.Contains("/").And.EndsWith("=");

        var one = (Key)(await Read(Record(standard), global::app.View.Out).Value())!;
        var other = (Key)(await Read(Record(Url), global::app.View.Out).Value())!;

        await Assert.That(one.PublicKey).IsEqualTo(Url);
        await Assert.That(one.Equals(other)).IsTrue();
    }

    // a name from outside picks none of the app's keys
    [Test]
    public async Task ATextThatArrived_IsNoKey()
    {
        await (await Run("key.create(Name=\"work\")")).IsSuccess();
        var arrived = Read("\"work\"", global::app.View.Out);

        await Assert.That(await arrived.Value() as Key).IsNull();
        await arrived.IsFailure();
        await Assert.That(arrived.Error!.Message).Contains("arrived");
    }

    // as a step's option stands in a .pr, and as a program writes it
    [Test]
    public async Task ATextTheAppWrote_IsTheNameOfAKey()
    {
        var kept = (Key)(await Read("\"work\"", global::app.View.Store).Value())!;
        await Assert.That(kept.Name).IsEqualTo("work");

        await (await Run("variable.set(Name=%k%, Value=\"work\")")).IsSuccess();
        var written = await (await Ctx.Variable.Get("k")).Value<Key>();
        await Assert.That(written!.Name).IsEqualTo("work");
    }

    // the size the check asks for is the library's
    [Test]
    public async Task APairsPublicHalf_IsAsLongAsItsKindSays()
        => await Assert.That(new Pair().PublicKey.Length).IsEqualTo(1216);
}
