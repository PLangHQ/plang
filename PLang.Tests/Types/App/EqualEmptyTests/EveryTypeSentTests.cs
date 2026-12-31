using System.Text.Json.Nodes;
using PLang.Tests.Shared;

namespace PLang.Tests.App.EqualEmptyTests;

/// <summary>
/// Every type's value, sent by Bob as the whole message: Anna saves it, and her next run reads the same value with
/// Bob's signature on it. Whether a step has read it before the save makes no difference.
/// </summary>
public class EveryTypeSentTests : System.IAsyncDisposable
{
    private const string AnOpenFile = "an open file";
    private const string Encrypted = "encrypted with the app's own key";

    // a number's kinds, beside the types' own values: set by a step, as a sender's goal writes them
    private static readonly string[] Numbers = ["5", "1.5", "12.34", "9223372036854775808"];

    private readonly EveryTypeTests _bob = new() { Signs = true };
    private readonly string _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-sent-" + System.Guid.NewGuid().ToString("N")[..8]);
    private global::app.@this? _anna;

    // as a run, not as a test: real signatures, and what one run keeps the next one reads
    private global::app.@this Anna => _anna ??= global::PLang.Tests.Root.App(_root);
    private global::app.actor.context.@this Ctx => Anna.actor.list.User.Context;

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        if (_anna != null) await _anna.DisposeAsync();
        await _bob.DisposeAsync();
        if (System.IO.Directory.Exists(_root)) System.IO.Directory.Delete(_root, true);
    }

    private async Task NextRun()
    {
        await _anna!.DisposeAsync();
        _anna = null;
    }

    public static System.Collections.Generic.IEnumerable<(string, string, bool)> Cases()
        => from what in EveryTypeTests.Values.Concat(Numbers)
           // left out: a secret. What crosses shows it as ****, so the real one is never in Bob's message to read back
           // (a step that sends one names it; the sensitive tests hold that)
           where what != "sensitive"
           // left out: prose and app.parent. No program makes one to send
           where what is not ("app.type.item.prose" or "app.parent")
           from how in new[] { AnOpenFile, Encrypted }
           // left out: binary to an open file. A file takes plain bytes as they are, whatever its name, so no signature
           // is in it to read back
           where !(what == "binary" && how == AnOpenFile)
           from read in new[] { false, true }
           select (what, how, read);

    private async Task<Data> Value(string what)
    {
        // an image and a table are what reading their file makes
        if (what is "image" or "table") return await ReadByBob(what == "image" ? "dot.png" : "people.csv");
        if (!Numbers.Contains(what)) return await _bob.Value(what, filled: true);
        var set = await (await _bob.Ctx.Action($"variable.set(Name=%x%, Value={what})")).Start(_bob.Ctx);
        await Assert.That(set.Success).IsTrue().Because($"Bob sets {what}: {set.Error?.Message}");
        return await _bob.Ctx.Variable.Get("x");
    }

    // a real png of one dot, and a csv of one row
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    private async Task<Data> ReadByBob(string file)
    {
        var ctx = _bob.Ctx;
        System.IO.Directory.CreateDirectory(_bob.RootPath);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(_bob.RootPath, file), file.EndsWith(".png")
            ? System.Convert.FromBase64String(Png)
            : System.Text.Encoding.UTF8.GetBytes("name\nAda\n"));
        var read = await (await ctx.Action($"file.read(Path=\"{file}\")")).Start(ctx);
        await Assert.That(read.Success).IsTrue().Because($"Bob reads {file}: {read.Error?.Message}");
        await ctx.Variable.Set("x", read);
        return await ctx.Variable.Get("x");
    }

    // what the bytes hold under their signature
    private static (string value, string? signer) Held(string json)
    {
        var node = JsonNode.Parse(json)!;
        var signer = node["@schema"]?.GetValue<string>() == "signature" ? node["identity"]?.GetValue<string>() : null;
        while (node["@schema"]?.GetValue<string>() == "signature") node = node["value"]!;
        return (node["value"]?.ToJsonString() ?? "null", signer);
    }

    private async Task<Data> Step(string formal) => await (await Ctx.Action(formal)).Start(Ctx);

    private async Task Done(string formal)
    {
        var done = await Step(formal);
        await Assert.That(done.Success).IsTrue().Because($"{formal} → {done.Error?.Key}: {done.Error?.Message}");
    }

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task BobSendsIt_AnnaSavesIt_AndTheNextRunReadsTheSame(string what, string how, bool readFirst)
    {
        using var bytes = new System.IO.MemoryStream();
        var sent = await _bob.App.type.list.Plang.Encode(bytes, await Value(what), _bob.Ctx, global::app.View.Out);
        await Assert.That(sent.Success).IsTrue().Because($"Bob sends: {sent.Error?.Key}: {sent.Error?.Message}");
        var (value, bob) = Held(System.Text.Encoding.UTF8.GetString(bytes.ToArray()));
        await Assert.That(bob).IsNotNull();

        var arrived = await Anna.type.list.Plang.Decode(bytes.ToArray(), Ctx, global::app.View.Out);
        await Assert.That(arrived.Success).IsTrue().Because($"arrives: {arrived.Error?.Key}: {arrived.Error?.Message}");
        await Ctx.Variable.Set("message", arrived);
        if (readFirst)
        {
            var message = await Ctx.Variable.Get("message");
            await message.Value();
            await Assert.That(message.Success).IsTrue().Because($"read: {message.Error?.Key}: {message.Error?.Message}");
        }

        await Done(how == Encrypted
            ? "file.save(Path=\"kept.plang\", Value=%message%, Encryption={})"
            : "file.save(Path=\"kept.plang\", Value=%message%)");
        await NextRun();
        await Ctx.Variable.Set("kept", await Step("file.read(Path=\"kept.plang\")"));

        // nothing is no value `decrypt` takes: the app's own key opens it where it is used
        if (what == "null" && how == Encrypted)
        {
            var nothing = await Ctx.Variable.Get("kept");
            await Assert.That(await nothing.Value()).IsTypeOf<global::app.type.item.@null.@this>();
            await Assert.That(nothing.Signature?.First.Identity.PublicKey).IsEqualTo(bob);
            return;
        }
        if (how == Encrypted) await Ctx.Variable.Set("kept", await Step("crypto.decrypt(Value=%kept%)"));
        var kept = await Ctx.Variable.Get("kept");
        await kept.Value();
        await Assert.That(kept.Success).IsTrue().Because($"next run: {kept.Error?.Key}: {kept.Error?.Message}");
        using var again = new System.IO.MemoryStream();
        var written = await Anna.type.list.Plang.Encode(again, kept, Ctx, global::app.View.Out);
        await Assert.That(written.Success).IsTrue().Because($"written again: {written.Error?.Key}: {written.Error?.Message}");
        await Assert.That(Held(System.Text.Encoding.UTF8.GetString(again.ToArray())).value).IsEqualTo(value);
        // the first signature from the data outwards is the sender's, whatever Anna put around it
        await Assert.That(kept.Signature?.First.Identity.PublicKey).IsEqualTo(bob);
    }
}
