namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, what works now and must stay (rows 58-60): green before the branch.</summary>
public class SchemaStaysTests : SchemaFixture
{
    [Test] // 58
    [Arguments("[\"a.txt\"]", "{name: \"list\", kind: \"path\"}", "list<path>")]
    [Arguments("\"{\\\"a\\\": 1}\"", "{name: \"item\", kind: \"json\"}", null)]
    [Arguments("\"# title\"", "{name: \"text\", kind: \"md\"}", "text<md>")]
    [Arguments("\"cat.gif\"", "{name: \"image\", kind: \"gif\"}", "image<gif>")]
    [Arguments("5", "{name: \"number\", kind: \"long\"}", "number<long>")]
    public async Task S58_ATypeThatWorksNow_StillDoes(string value, string type, string? name)
    {
        await Succeeds($"variable.set(Name=%x%, Value={value}, Type={type})");

        var read = await Read("x");
        await Assert.That(read.Success).IsTrue();
        if (name != null) await Assert.That(await Type("x")).IsEqualTo(name);
    }

    // ── 59: bytes, with no schema ──

    private const int Rows = 10_000;

    private global::app.type.item.variable.@this Variable(string path)
        => new global::app.type.item.variable.parser.@this(path, App.type.list).Whole!;

    private static long Allocated() => System.GC.GetAllocatedBytesForCurrentThread();

    [Test] // 59: today's bytes, with room for less than one object (24 bytes) per field
    public async Task S59_ReadingAndWritingAField_CostsNoExtraObjectPerField()
    {
        await Succeeds("variable.set(Name=%d%, Value={\"name\": \"a\", \"age\": 1})");
        var read = Variable("%d.name%");
        var one = Ctx.Ok("b");
        for (var i = 0; i < 200; i++) { await read.Start(Ctx); await read.Set(one, Ctx); }

        var before = Allocated();
        for (var i = 0; i < Rows; i++) await read.Start(Ctx);
        var reading = (Allocated() - before) / Rows;
        before = Allocated();
        for (var i = 0; i < Rows; i++) await read.Set(one, Ctx);
        var writing = (Allocated() - before) / Rows;

        System.IO.File.AppendAllText("/tmp/claude-0/s/310505779356/scratchpad/schema-bytes.txt", $"read {reading} write {writing}\n");
        await Assert.That(reading).IsLessThan(ReadBytes + 24);
        await Assert.That(writing).IsLessThan(WriteBytes + 24);
    }

    [Test] // 59
    public async Task S59_MakingRows_CostsNoExtraObjectPerField()
    {
        var json = "[" + string.Join(",", Enumerable.Repeat("{\"name\":\"a\",\"age\":1}", Rows)) + "]";
        async Task<long> Make()
        {
            await Ctx.Variable.Set("rows", json);
            var before = Allocated();
            await Succeeds("variable.set(Name=%list%, Value=%rows%, Type={name: \"item\", kind: \"json\"})",
                "list.query(List=%list%, Query={where: {field: \"age\", op: \">\", value: 0}}); variable.set(Name=%kept%, Value=%!data%)");
            return (Allocated() - before) / Rows;
        }
        await Make();
        var bytes = await Make();

        System.IO.File.AppendAllText("/tmp/claude-0/s/310505779356/scratchpad/schema-bytes.txt", $"rows {bytes}\n");
        await Assert.That(bytes).IsLessThan(RowBytes + 24);
    }

    // measured on runtime2 d200c5ae4, per op
    private const long ReadBytes = 872, WriteBytes = 3896, RowBytes = 3887;

    [Test] // 60
    public async Task S60_SettingFromAFileNotRead_DoesntReadIt()
    {
        File("big.json", "{\"a\": 1}");
        await Succeeds("file.read(Path=\"/big.json\")", "variable.set(Name=%y%, Value=%!data%)");
        System.IO.File.Delete(At("big.json"));

        await Succeeds("variable.set(Name=%x%, Value=%y%)");
    }
}
