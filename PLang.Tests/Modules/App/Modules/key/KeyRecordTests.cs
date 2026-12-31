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
        yield return ("{\"algorithm\": \"xwing-11\", \"publicKey\": null}", "no publicKey");
        yield return ("{\"algorithm\": \"xwing-11\", \"publicKey\": {}}", "publicKey");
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

    // a name is in none of these, so a text in one was written by somebody who isn't the app
    public static IEnumerable<global::app.View> Nameless()
    {
        yield return global::app.View.Out;
        yield return global::app.View.Use;
        yield return global::app.View.Send;
    }

    // what the app keeps, its names with it
    public static IEnumerable<global::app.View> Kept()
    {
        yield return global::app.View.Store;
        yield return global::app.View.Snapshot;
    }

    [Test]
    [MethodDataSource(nameof(Nameless))]
    public async Task ATextThatArrived_IsNoKey(global::app.View view)
    {
        await (await Run("key.create(Name=\"work\")")).IsSuccess();
        var text = Read("\"work\"", view);

        await Assert.That(await text.Value() as Key).IsNull();
        await Assert.That(text.Error?.Key).IsEqualTo("CreateItemDeclined").Because(text.Error?.Message ?? "it was taken");
    }

    // a program holds a key by its name alone: it is saved, and is that key when it is read back
    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task AKeyHeldByItsName_IsWrittenAsItsName_AndReadsBack(global::app.View view)
    {
        var written = await Written("variable.set(Name=%k%, Value=\"work\", Type=\"encryption.key\")", view);

        await Assert.That(written).IsEqualTo("\"work\"");
        var back = (Key)(await Read(written, view).Value())!;
        await Assert.That(back.Name).IsEqualTo("work");
        await Assert.That(back.PublicKey).IsEmpty();
    }

    // its name never goes out, and it holds no public half to give
    [Test]
    [MethodDataSource(nameof(Nameless))]
    public async Task AKeyHeldByItsName_IsNeverSent(global::app.View view)
    {
        var stopped = await Assert.ThrowsAsync<global::app.error.AppException>(
            () => Written("variable.set(Name=%k%, Value=\"work\", Type=\"encryption.key\")", view));

        await Assert.That(stopped!.Error.Message).Contains("get the key first");
    }

    // a key the program got is the same key where the program goes on later, its name and its pair's kind with it
    [Test]
    [MethodDataSource(nameof(Kept))]
    public async Task AKey_IsWrittenWhole_AndIsTheSameKeyWhenItIsReadBack(global::app.View view)
    {
        var written = await Written("key.create(Name=\"work\"); variable.set(Name=%k%, Value=%!data%)", view);

        var back = (Key)(await Read(written, view).Value())!;

        var key = (await (await Ctx.Variable.Get("k")).Value<Key>())!;
        await Assert.That(back.Equals(key)).IsTrue().Because(written);
        await Assert.That(back.Name).IsEqualTo("work");
        await Assert.That(back.Algorithm).IsEqualTo(key.Algorithm);
        await Assert.That(back.Id).IsEqualTo(key.Id);
    }

    // what %k% writes in the view, after the step
    private async Task<string> Written(string step, global::app.View view)
    {
        await (await Run(step)).IsSuccess();
        var key = (await (await Ctx.Variable.Get("k")).Value<Key>())!;
        return (string)(await global::app.type.item.wire.@this.Of(key, view, Ctx)).Raw;
    }

    // a record whose half a variable holds
    [Test]
    public async Task ARecordWithItsHalfInAVariable_IsAKey()
    {
        await (await Run($"variable.set(Name=%half%, Value=\"{Url}\")",
            "variable.set(Name=%k%, Value={\"algorithm\": \"xwing-11\", \"publicKey\": %half%})")).IsSuccess();

        var data = await Ctx.Variable.Get("k");
        var key = await data.Value<Key>();

        await Assert.That(key?.PublicKey).IsEqualTo(Url).Because(data.Error?.Message ?? "");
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
