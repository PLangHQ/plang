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

    // ── what is written is the value a file opens to, with its own type ──

    // the type written for what `stands` in the plang bytes, as the type's name and kind
    private static string Written(byte[] bytes, string stands)
    {
        using var document = System.Text.Json.JsonDocument.Parse(bytes);
        var record = document.RootElement;
        while (record.GetProperty("@schema").GetString() != "data") record = record.GetProperty("value");
        if (stands == AField) record = record.GetProperty("value").GetProperty("f");
        if (stands == ARow) record = record.GetProperty("value")[0];
        var type = record.GetProperty("type");
        if (type.ValueKind == System.Text.Json.JsonValueKind.String) return type.GetString()!;
        return type.GetProperty("name").GetString() + (type.TryGetProperty("kind", out var kind) ? $"<{kind}>" : "");
    }

    public static IEnumerable<(string file, string stands, string type)> Contents() =>
        from content in new[] { ("order.json", "dict"), ("lines.json", "list"), ("dot.png", "image<png>"), ("note.txt", "text") }
        from stands in Stands select (content.Item1, stands, content.Item2);

    [Test]
    [MethodDataSource(nameof(Contents))]
    public async Task AFileNeverOpened_IsWrittenWithTheTypeOfItsValue(string file, string stands, string type)
    {
        File("order.json", "{\"id\": 7}");
        File("lines.json", "[1, 2]");
        File("note.txt", "hello");
        System.IO.File.WriteAllBytes(At("dot.png"), Png);
        await Holds(file, stands);

        await Succeeds("file.save(Path=\"kept.plang\", Value=%form%)");

        await Assert.That(Written(System.IO.File.ReadAllBytes(At("kept.plang")), stands)).IsEqualTo(type);
    }

    // in the format it already has it isn't opened: its bytes are copied
    [Test]
    public async Task AJsonFile_SavedAsJson_IsItsBytes()
    {
        const string json = "{ \"id\":7,\n   \"total\" : 5120.00 }\n";
        File("order.json", json);

        await Succeeds("file.read(Path=\"order.json\"); variable.set(Name=%order%, Value=%!data%)",
            "file.save(Path=\"orders2.json\", Value=%order%)");

        await Assert.That(System.IO.File.ReadAllText(At("orders2.json"))).IsEqualTo(json);
    }

    [Test]
    [MethodDataSource(nameof(Others))]
    public async Task ACsvFile_KeptOrSent_IsItsRows(string way, string stands)
    {
        await AsOneTest();
        File("people.csv", "name,age\nAda,36\nBob,41\n");
        await Holds("people.csv", stands);

        await Back(way);

        var back = At("back", stands);
        await Assert.That(await Text(back + "[0].name")).IsEqualTo("Ada");
        await Assert.That(await Text(back + "[1].age")).IsEqualTo("41");
        await Assert.That(await Text(back + "!column.list[1].name")).IsEqualTo("age");
        await Assert.That(await Type(back)).IsEqualTo("table");

        // and kept again, it is the same table (one that arrived signed itself keeps its signature, which is taken once)
        if (stands == Alone) return;
        await Succeeds($"file.save(Path=\"again.plang\", Value=%{back}%)", "file.read(Path=\"again.plang\"); variable.set(Name=%again%, Value=%!data%)");
        await Assert.That(await Text("again[1].name")).IsEqualTo("Bob");
        Listen();
        await Succeeds("output.write(Data=%again%)");
        await Assert.That(Output).Contains("Ada").And.Contains("41").And.DoesNotContain("headers");
    }

    // a cell nobody filled is null, a quoted one keeps its characters, and a table with no rows still has its headers
    [Test]
    [Arguments("name,note,age\n\"Ada, \"\"A\"\"\",\"two\nlines\"\n", "1")]
    [Arguments("name,note,age\n", "0")]
    public async Task ACsvFile_Kept_HasTheSameHeadersAndCells(string csv, string count)
    {
        File("people.csv", csv);

        await Succeeds("file.read(Path=\"people.csv\"); variable.set(Name=%people%, Value=%!data%)",
            "file.save(Path=\"kept.plang\", Value=%people%)", "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)");

        var table = (global::app.type.table.@this)(await (await Ctx.Variable.Get("back")).Value())!;
        // the name of a .plang file doesn't say what is in it, so a fact of it is there once it is opened
        await Assert.That(await Text("back!count")).IsEqualTo(count);
        await Assert.That(string.Join("|", table.Column.Select(column => column.Name))).IsEqualTo("name|note|age");
        await Assert.That(Written(System.IO.File.ReadAllBytes(At("kept.plang")), Alone)).IsEqualTo("table");
        if (count == "0") return;
        await Assert.That(await Text("back[0].name")).IsEqualTo("Ada, \"A\"");
        await Assert.That(await Text("back[0].note")).IsEqualTo("two\nlines");
        await Assert.That((await Read("back[0].age")).Peek().IsNull).IsTrue();
    }

    // a table's own fact opens the file, so a file that can't be read is that read's error, never a count
    [Test]
    public async Task TheCountOfACsvFileThatIsGone_IsTheReadsError()
    {
        File("people.csv", "name,age\nAda,36\n");
        await Succeeds("file.read(Path=\"people.csv\"); variable.set(Name=%people%, Value=%!data%)");
        System.IO.File.Delete(At("people.csv"));

        var count = await Read("people!count");

        await Assert.That(count.Success).IsFalse();
        await Assert.That(count.Error!.Key).IsEqualTo("NotFound");
        await Assert.That(count.Error!.Message).Contains("people.csv");
    }

    // csv says how to read what nobody has opened; opened it is a table, with no kind
    [Test]
    public async Task ACsvFile_Opened_IsATableOfNoKind_AndStillFromACsv()
    {
        File("people.csv", "name,age\nAda,36\n");

        await Succeeds("file.read(Path=\"people.csv\"); variable.set(Name=%people%, Value=%!data%)");
        await Assert.That((await Ctx.Variable.Get("people")).Type.kind.Name).IsEqualTo("csv");
        await Succeeds("variable.set(Name=%count%, Value=%people!count%)",
            "condition.if(Left=%people%, Operator=\"is\", Right=\"csv\") { variable.set(Name=%yes%, Value=\"yes\") }");

        await Assert.That(await Type("people")).IsEqualTo("table");
        await Assert.That(await Text("yes")).IsEqualTo("yes");
    }

    // ── a signature ──

    [Test]
    public async Task ASignature_KeptAndReadBack_IsComparedAsWhatItIs()
    {
        await Succeeds("signing.sign(Data=\"made-up words\"); variable.set(Name=%signed%, Value=%!data%)",
            "variable.set(Name=%value%, Value=%signed!signature%)", "file.save(Path=\"signature.plang\", Value=%value%)",
            "file.read(Path=\"signature.plang\"); variable.set(Name=%back%, Value=%!data%)",
            "condition.if(Left=%back%, Operator=\"==\", Right=%value%) { variable.set(Name=%same%, Value=\"yes\") }",
            "assert.compare(Left=%back%, Operator=\"==\", Right=%value%)");

        await Assert.That(await Text("same")).IsEqualTo("yes");
        await Assert.That((await Ctx.Variable.Get("back")).Peek()).IsTypeOf<global::app.type.item.signature.@this>();
    }

    // a signature read as a value was checked by nobody, so what it is over is not signed by it: never proof
    [Test]
    public async Task ASignature_ReadAsAValue_IsNoProofOfWhatItIsOver()
    {
        await Succeeds("signing.sign(Data=\"made-up words\"); variable.set(Name=%signed%, Value=%!data%)",
            "variable.set(Name=%value%, Value=%signed!signature%)");
        await Ctx.Variable.Set("forged", await Over("value", new global::app.type.item.text.@this("other words", App.type.list["text"])));

        await Succeeds("file.save(Path=\"forged.plang\", Value=%forged%)",
            "file.read(Path=\"forged.plang\"); variable.set(Name=%back%, Value=%!data%)");
        var back = (global::app.type.item.signature.@this)(await (await Ctx.Variable.Get("back")).Value())!;
        await Ctx.Variable.Set("words", back.Data);
        await Assert.That(await Text("words")).IsEqualTo("other words");

        var verified = await Run("signing.verify(Data=%words%)");
        await Assert.That(verified.Error?.Key).IsEqualTo("NoSignature");
        await Ctx.Variable.Set("kept", new global::app.data.@this("kept", back, context: Ctx));
        await Assert.That((await Run("signing.verify(Data=%kept%)")).Error?.Key).IsEqualTo("DataHashMismatch");
    }

    // The signature the variable holds, claims and bytes as they are, over another value
    private async Task<global::app.data.@this> Over(string variable, global::app.type.item.@this value)
    {
        var signed = (global::app.type.item.signature.@this)(await (await Ctx.Variable.Get(variable)).Value())!;
        return new global::app.data.@this("", new global::app.type.item.signature.@this(signed.Type,
            new global::app.data.@this("", value, context: Ctx), signed.Algorithm, signed.Nonce, signed.Created, signed.Identity,
            signed.Hash, signed.Signature), context: Ctx);
    }

    private const string Same = "condition.if(Left=%back%, Operator=\"==\", Right=%value%) { variable.set(Name=%same%, Value=\"yes\") }";

    // what a signature is over is a part of it: a real one over another value is not the same signing
    [Test]
    public async Task ASignatureOverAnotherValue_IsNotEqualToTheOriginal()
    {
        await Succeeds("signing.sign(Data=\"made-up words\"); variable.set(Name=%signed%, Value=%!data%)",
            "variable.set(Name=%value%, Value=%signed!signature%)");
        await Ctx.Variable.Set("forged", await Over("value", new global::app.type.item.text.@this("other words", App.type.list["text"])));

        await Succeeds("file.save(Path=\"forged.plang\", Value=%forged%)",
            "file.read(Path=\"forged.plang\"); variable.set(Name=%back%, Value=%!data%)", "variable.set(Name=%same%, Value=\"no\")", Same);

        await Assert.That(await Text("same")).IsEqualTo("no");
    }

    // two alike paths or images aren't equal themselves; what they are written as is what was signed
    [Test]
    [Arguments("variable.set(Name=%over%, Value=\"made-up/notes.txt\", Type=\"path\")")]
    [Arguments("file.read(Path=\"dot.png\"); variable.set(Name=%over%, Value=%!data%)")]
    [Arguments("variable.set(Name=%over%, Value=\"is-IS\", Type=\"culture\")")]
    public async Task ASignatureOverAPathOrAnImage_KeptAndReadBack_EqualsTheOriginal(string over)
    {
        System.IO.File.WriteAllBytes(At("dot.png"), Png);

        await Succeeds(over, "signing.sign(Data=%over%); variable.set(Name=%signed%, Value=%!data%)",
            "variable.set(Name=%value%, Value=%signed!signature%)", "file.save(Path=\"signature.plang\", Value=%value%)",
            "file.read(Path=\"signature.plang\"); variable.set(Name=%back%, Value=%!data%)", "variable.set(Name=%same%, Value=\"no\")", Same);

        await Assert.That(await Text("same")).IsEqualTo("yes");
    }

    // a secret is never compared as the **** it is shown as
    [Test]
    public async Task TwoSignaturesOverDifferentSecrets_AreNeverEqual()
    {
        await Succeeds("signing.sign(Data=\"made-up words\"); variable.set(Name=%signed%, Value=%!data%)",
            "variable.set(Name=%claims%, Value=%signed!signature%)", "variable.set(Name=%same%, Value=\"no\")");
        foreach (var (name, secret) in new[] { ("value", "made-up-one"), ("back", "made-up-two") })
            await Ctx.Variable.Set(name, await Over("claims", new global::app.type.item.dict.@this(App.type.list["dict"])
                .Set("v", new global::app.type.item.sensitive.@this(secret, App.type.list["sensitive"]))));

        var compared = await Run(Same);

        await Assert.That(await Text("same")).IsEqualTo("no");
        await Assert.That(compared.Success ? "" : Why(compared)).DoesNotContain("made-up-");
    }

    // what a kept signature is made of arrives from outside: one that can't be read says so in plang's own error
    [Test]
    [Arguments("nosuchhash", 1, "SignatureInvalid")]
    [Arguments("keccak256", 100, "PlangDeserializeError")]
    public async Task AKeptSignatureThatCantBeRead_AnswersAnError(string hash, int deep, string key)
    {
        var over = new string('[', deep) + new string(']', deep);
        var json = "{\"@schema\":\"data\",\"type\":{\"name\":\"signature\"},\"value\":{\"@schema\":\"signature\",\"type\":\"ed25519\","
            + "\"nonce\":\"n\",\"created\":\"2026-12-28T00:00:00+00:00\",\"identity\":\"AAAA\",\"hash\":{\"type\":\"" + hash
            + "\",\"value\":\"AAAA\"},\"signature\":\"AAAA\",\"value\":{\"@schema\":\"data\",\"type\":{\"name\":\"list\"},\"value\":" + over + "}}}";

        var data = await Plang.Decode(System.Text.Encoding.UTF8.GetBytes(json), Ctx, global::app.View.Store, "back");
        if (data.Success) await data.Value();

        await Assert.That(data.Error?.Key).IsEqualTo(key).Because(Why(data));
    }

    // ── a text file and an image ──

    private static readonly byte[] Png = System.Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    // read back, it is what was kept once it is opened
    [Test]
    [Arguments("dot.png", "image", "condition.if(Left=%back%, Operator=\"==\", Right=%kept%) { variable.set(Name=%seen%, Value=\"yes\") }")]
    [Arguments("dot.png", "image", "condition.if(Left=%back%) { variable.set(Name=%seen%, Value=\"yes\") }")]
    [Arguments("dot.png", "image", "variable.set(Name=%seen%, Value=%back.mime%)")]
    [Arguments("order.json", "dict", "condition.if(Left=%back%) { variable.set(Name=%seen%, Value=\"yes\") }")]
    [Arguments("order.json", "dict", "variable.set(Name=%seen%, Value=%back.id%)")]
    public async Task AFile_ReadBack_HasItsTypeOnceItIsOpened(string file, string type, string use)
    {
        System.IO.File.WriteAllBytes(At("dot.png"), Png);
        File("order.json", "{\"id\": 7}");

        await Succeeds($"file.read(Path=\"{file}\"); variable.set(Name=%kept%, Value=%!data%)",
            "file.save(Path=\"kept.plang\", Value=%kept%)",
            "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)", use,
            "variable.set(Name=%name%, Value=%back!type.name%)");

        await Assert.That(await Text("name")).IsEqualTo(type);
    }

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
    [Arguments("note.txt", "Hi %name%", TheStore, "back", "Hi Ada")]
    [Arguments("note.json", "{\"to\": \"%name%\"}", TheStore, "back.to", "Ada")]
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
        // the store's form holds the characters; signed over those bytes, it is a file somebody could make
        System.IO.File.WriteAllBytes(At("secret.plang"),
            await Ctx.Signing(PLang.Tests.Shared.SignatureExtensions.Record(bytes.ToArray())));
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
