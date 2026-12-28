using PLang.Tests.App.Modules.llm;
using PLang.Tests.App.Types.PathTests.Http;

namespace PLang.Tests.App.Modules.file;

/// <summary>
/// A file or a url that was read is kept and sent as its content, of the content's own type: what refers to it (a name on
/// this disk) says nothing to who reads it back. Every value here comes back as what was in the file.
/// </summary>
public class KeptFileTests : schema.SchemaFixture
{
    private const string Ours = "private-7731";
    private const string PlangFile = "a .plang file", Sent = "sent as plang", TheStore = "the store", ASnapshot = "a snapshot";
    private const string Alone = "alone", AField = "a field", ARow = "a row";

    private static readonly string[] Ways = [PlangFile, Sent, TheStore];
    private static readonly string[] Stands = [Alone, AField, ARow];

    private static string At(string name, string stands) => stands switch { Alone => name, AField => name + ".f", _ => name + "[0]" };

    // %form% is what is read at `location`, unread: by itself, in a dict's field, or as a list's row
    private async Task Holds(string location, string stands)
    {
        await Succeeds($"file.read(Path=\"{location}\"); variable.set(Name=%content%, Value=%!data%)");
        // put in by a write: a dict or list written out in a step with %content% in it reads the file
        await Succeeds(stands switch
        {
            Alone => ["variable.set(Name=%form%, Value=%content%)"],
            AField => ["variable.set(Name=%form%, Value={})", "variable.set(Name=%form.f%, Value=%content%)"],
            _ => new[] { "variable.set(Name=%form%, Value=[0])", "variable.set(Name=%form[0]%, Value=%content%)" },
        });
        Ctx.Variable.Remove("content");
    }

    private global::app.type.item.wire.kind.plang.@this Plang => App.type.list.Plang;

    private async Task<byte[]> Bytes(string name)
    {
        using var bytes = new System.IO.MemoryStream();
        var written = await Plang.Encode(bytes, await Ctx.Variable.Get(name), Ctx, global::app.View.Out);
        await Assert.That(written.Success).IsTrue().Because(Why(written));
        return bytes.ToArray();
    }

    // %back% is %form% kept the given way and read back, its content unread
    private async Task Back(string way)
    {
        switch (way)
        {
            case PlangFile:
                await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)", "variable.set(Name=%form%, Value=0)",
                    "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");
                break;
            case Sent:
                var back = await Plang.Decode(await Bytes("form"), Ctx, global::app.View.Out, "back");
                await Assert.That(back.Success).IsTrue().Because(Why(back));
                await Ctx.Variable.Set(back);
                break;
            default:
                await Kept(way == TheStore ? Store : Snapshot, isUnread: true);
                break;
        }
    }

    // ── the four steps of the plan ──

    [Test]
    public async Task AJsonFile_SavedToAPlangFile_AndReadAgain_WritesOutItsField()
    {
        File("order.json", "{\"id\": 7, \"total\": 5120}");
        Listen();

        await Succeeds("file.read(Path=\"order.json\"); variable.set(Name=%order%, Value=%!data%)",
            "file.save(Path=\"kept.plang\", Value=%order%)",
            "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)",
            "output.write(Data=%back.total%)");

        await Assert.That(Output.Trim()).IsEqualTo("5120");
    }

    // ── a json file, never opened, or after one field was read ──

    public static IEnumerable<(string way, string stands, bool read)> Json() =>
        from way in Ways from stands in Stands from read in new[] { false, true } select (way, stands, read);

    [Test]
    [MethodDataSource(nameof(Json))]
    public async Task AJsonFile_KeptOrSent_IsTheValueThatWasInIt(string way, string stands, bool read)
    {
        await AsOneTest();
        File("order.json", "{\"id\": 7, \"lines\": [{\"count\": 3}]}\n");
        await Holds("order.json", stands);
        if (read) await Succeeds($"variable.set(Name=%one%, Value=%{At("form", stands)}.id%)");

        await Back(way);

        var at = At("back", stands);
        await Assert.That(await Text(at + ".lines[0].count")).IsEqualTo("3");
        await Assert.That(await Text(at + ".id")).IsEqualTo("7");
        await Assert.That(await Type(at)).IsEqualTo("dict");
    }

    // kept, it is read again from what was kept, never from the file it came from
    [Test]
    [MethodDataSource(nameof(KeptWays))]
    public async Task AJsonFile_Kept_StandsWhenItsFileIsGone(string way, string stands)
    {
        await AsOneTest();
        File("order.json", "{\"id\": 7}");
        await Holds("order.json", stands);
        await Bytes("form");
        if (way == PlangFile) await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)");
        else await Assert.That((await App.store.Set("kept", "value", await Ctx.Variable.Get("form"))).Success).IsTrue();
        System.IO.File.Delete(At("order.json"));

        if (way == PlangFile) await Succeeds("file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");
        else await Ctx.Variable.Set("back", await App.store.Get<global::app.type.item.@this>("kept", "value"));

        await Assert.That(await Text(At("back", stands) + ".id")).IsEqualTo("7");
    }

    public static IEnumerable<(string way, string stands)> KeptWays() =>
        from way in new[] { PlangFile, TheStore } from stands in Stands select (way, stands);

    // a file that can't be read isn't kept as its name
    [Test]
    [MethodDataSource(nameof(KeptWays))]
    public async Task AFileThatIsGone_StopsTheWrite(string way, string stands)
    {
        File("order.json", "{\"id\": 7}");
        await Holds("order.json", stands);
        System.IO.File.Delete(At("order.json"));

        var kept = way == PlangFile ? await Run("file.save(Path=\"kept.plang\", Value=%form%)")
            : await App.store.Set("kept", "value", await Ctx.Variable.Get("form"));

        await Assert.That(kept.Success).IsFalse();
        await Assert.That(kept.Error!.Key).IsEqualTo("NotFound").Because(kept.Error.Message);
        await Assert.That(System.IO.File.Exists(At("kept.plang"))).IsFalse();
    }

    // a dump shows what is held and reads nothing: a file nobody opened is its name, there or gone
    [Test]
    [MethodDataSource(nameof(Dumped))]
    public async Task AFileNeverOpened_InADump_IsItsPath_AndIsNotRead(string stands, bool gone)
    {
        File("order.json", $"{{\"id\": \"{Ours}\"}}");
        await Holds("order.json", stands);
        if (gone) System.IO.File.Delete(At("order.json"));

        using var bytes = new System.IO.MemoryStream();
        var dumped = await Plang.Encode(bytes, await Ctx.Variable.Get("form"), Ctx, global::app.View.Debug);

        await Assert.That(dumped.Success).IsTrue().Because(Why(dumped));
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes.ToArray())).Contains("order.json").And.DoesNotContain(Ours);
    }

    public static IEnumerable<(string stands, bool gone)> Dumped() =>
        from stands in Stands from gone in new[] { false, true } select (stands, gone);

    // ── a text file and an image ──

    public static IEnumerable<(string way, string stands)> Others() => from way in Ways from stands in Stands select (way, stands);

    [Test]
    [MethodDataSource(nameof(Others))]
    public async Task ATextFile_KeptOrSent_IsItsText(string way, string stands)
    {
        await AsOneTest();
        File("note.txt", "hello \"you\"\n");
        await Holds("note.txt", stands);

        await Back(way);

        await Succeeds($"variable.set(Name=%shown%, Value=\"<%{At("back", stands)}%>\")");
        await Assert.That(await Text("shown")).IsEqualTo("<hello \"you\"\n>");
        Listen();
        await Succeeds($"output.write(Data=%{At("back", stands)}%)");
        await Assert.That(Output.Trim()).IsEqualTo("hello \"you\"");
        if (way != PlangFile || stands != Alone) await Assert.That(await Type(At("back", stands))).IsEqualTo("text");
    }

    [Test]
    [MethodDataSource(nameof(Others))]
    public async Task AnImage_KeptOrSent_IsTheImage(string way, string stands)
    {
        await AsOneTest();
        byte[] png = System.Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
        System.IO.File.WriteAllBytes(At("dot.png"), png);
        await Holds("dot.png", stands);

        await Back(way);

        var image = await (await Read(At("back", stands))).Value();
        await Assert.That(image).IsTypeOf<global::app.type.item.image.@this>();
        await Assert.That(image!.Type.ToString()).IsEqualTo("image<png>");
        await Succeeds($"file.save(Path=\"again.png\", Value=%{At("back", stands)}%)");
        await Assert.That(System.IO.File.ReadAllBytes(At("again.png"))).IsEquivalentTo(png);
    }

    // a .plang file is what it holds too, never the signed document around it
    [Test]
    [MethodDataSource(nameof(Others))]
    public async Task APlangFile_NeverOpened_KeptOrSentAgain_IsWhatItHolds(string way, string stands)
    {
        await AsOneTest();
        await Succeeds("file.save(Path=\"first.plang\", Value={id: 7})");
        await Holds("first.plang", stands);

        await Back(way);

        await Assert.That(await Text(At("back", stands) + ".id")).IsEqualTo("7");
        await Assert.That(await Type(At("back", stands))).IsEqualTo("dict");
    }

    // a file read with its variables filled in is what they filled in when it was kept
    [Test]
    [Arguments("note.txt", "Hi %name%", PlangFile, "back", "Hi Ada")]
    [Arguments("note.txt", "Hi %name%", Sent, "back", "Hi Ada")]
    [Arguments("note.json", "{\"to\": \"%name%\"}", PlangFile, "back.to", "Ada")]
    [Arguments("note.json", "{\"to\": \"%name%\"}", Sent, "back.to", "Ada")]
    public async Task ATemplateFile_KeptOrSent_IsItsTextFilledIn(string name, string content, string way, string at, string expected)
    {
        await AsOneTest();
        File(name, content);
        await Succeeds("variable.set(Name=%name%, Value=\"Ada\")",
            $"file.read(Path=\"{name}\", Template=\"plang\"); variable.set(Name=%form%, Value=%!data%)");

        await Back(way);

        await Succeeds("variable.set(Name=%name%, Value=\"Bob\")", $"variable.set(Name=%shown%, Value=\"<%{at}%>\")");
        await Assert.That(await Text("shown")).IsEqualTo($"<{expected}>");
    }

    // a secret in the content of a file the step names stops the step, named by where the step finds it
    [Test]
    [Arguments(Alone, "form.v")]
    [Arguments(AField, "form.f.v")]
    public async Task ASecretInAPlangFile_StopsTheSave_NamingWhereItIs(string stands, string named)
    {
        const string password = "Made-up-77123";
        await Succeeds($"variable.set(Name=%password%, Value=\"{password}\", Type=\"sensitive\")", "variable.set(Name=%held%, Value={\"v\": %password%})");
        using var bytes = new System.IO.MemoryStream();
        await Assert.That((await Plang.Encode(bytes, await Ctx.Variable.Get("held"), Ctx, global::app.View.Store)).Success).IsTrue();
        System.IO.File.WriteAllBytes(At("secret.plang"), bytes.ToArray());
        await Holds("secret.plang", stands);

        var saved = await Run("file.save(Path=\"kept.plang\", Value=%form%)");

        await Assert.That(saved.Error?.Key).IsEqualTo("SecretInside");
        await Assert.That(saved.Error!.Message).Contains(named).And.DoesNotContain(password);
        await Assert.That(System.IO.File.Exists(At("kept.plang"))).IsFalse();
    }

    // ── what somebody else put in the json names no file of ours ──

    public static IEnumerable<(string source, string way, string stands)> Paths() =>
        from source in new[] { "a file", "an address" }
        from way in new[] { PlangFile, Sent, TheStore, ASnapshot }
        from stands in Stands
        select (source, way, stands);

    [Test]
    [MethodDataSource(nameof(Paths))]
    public async Task JsonWithAPath_KeptOrSent_IsTheDict_AndOpensNothing(string source, string way, string stands)
    {
        await AsOneTest();
        using var server = new HttpTestServer();
        var location = await APath(source, server);
        await Holds(location, stands);

        await Back(way);

        await IsTheDict(At("back", stands));
    }

    // sent to a second app, which has a file of that name too
    [Test]
    [MethodDataSource(nameof(PathsSent))]
    public async Task JsonWithAPath_ReadByASecondApp_IsTheDict_AndOpensNothing(string source, string stands)
    {
        using var server = new HttpTestServer();
        await Holds(await APath(source, server), stands);
        var bytes = await Bytes("form");
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).DoesNotContain(Ours);

        var folder = System.IO.Path.Combine(Dir, "there");
        System.IO.Directory.CreateDirectory(folder);
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "private-notes.txt"), Ours);
        await using var there = global::PLang.Tests.Root.App(folder).Testing();
        var context = there.actor.list.User.Context;
        var back = await there.type.list.Plang.Decode(bytes, context, global::app.View.Out, "back");
        await Assert.That(back.Success).IsTrue().Because(Why(back));
        await context.Variable.Set(back);

        var read = await new global::app.type.item.variable.parser.@this("%" + At("back", stands) + ".path%", there.type.list).Whole!.Start(context);
        await Assert.That(read.Success).IsTrue().Because(Why(read));
        await Assert.That(await (await read.Value())!.Letters(context)).IsEqualTo("private-notes.txt");
        using var on = new System.IO.MemoryStream();
        await there.type.list.Plang.Encode(on, await context.Variable.Get("back"), context, global::app.View.Out);
        await Assert.That(System.Text.Encoding.UTF8.GetString(on.ToArray())).DoesNotContain(Ours);
    }

    public static IEnumerable<(string source, string stands)> PathsSent() =>
        from source in new[] { "a file", "an address" } from stands in Stands select (source, stands);

    private async Task<string> APath(string source, HttpTestServer server)
    {
        const string body = "{\"path\": \"private-notes.txt\"}";
        File("private-notes.txt", Ours);
        if (source == "a file")
        {
            File("sent.json", body);
            return "sent.json";
        }
        var url = server.NewResourceUrl() + ".json";
        using var client = new System.Net.Http.HttpClient();
        (await client.PutAsync(url, new System.Net.Http.StringContent(body))).EnsureSuccessStatusCode();
        await App.Give(Ctx.Url(url));
        return url;
    }

    private async Task IsTheDict(string at)
    {
        await Assert.That(await Text(at + ".path")).IsEqualTo("private-notes.txt");
        await Assert.That(await Type(at)).IsEqualTo("dict");
        Listen();
        await Succeeds($"output.write(Data=%{at}%)");
        await Assert.That(Output).Contains("private-notes.txt").And.DoesNotContain(Ours);
    }
}
