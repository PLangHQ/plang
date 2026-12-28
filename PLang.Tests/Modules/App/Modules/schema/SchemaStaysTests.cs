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

    /// <summary>The bytes <paramref name="work"/> allocates per row. The count is one thread's, so a run that ended on
    /// another thread than it began on is measured again.</summary>
    private static async Task<long> Bytes(Func<Task> work)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var thread = System.Environment.CurrentManagedThreadId;
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            await work();
            var after = System.GC.GetAllocatedBytesForCurrentThread();
            if (thread == System.Environment.CurrentManagedThreadId) return (after - before) / Rows;
        }
        throw new System.InvalidOperationException("never ended on the thread it began on: the bytes can't be counted");
    }

    [Test] // 59
    public async Task S59_ReadingAndWritingAField_CostsNoExtraObjectPerField()
    {
        await Succeeds("variable.set(Name=%d%, Value={\"name\": \"a\", \"age\": 1})");
        var read = Variable("%d.name%");
        var one = Ctx.Ok("b");
        for (var i = 0; i < 200; i++) { await read.Start(Ctx); await read.Set(one, Ctx); }

        var reading = await Bytes(async () => { for (var i = 0; i < Rows; i++) await read.Start(Ctx); });
        var writing = await Bytes(async () => { for (var i = 0; i < Rows; i++) await read.Set(one, Ctx); });

        await Assert.That(reading).IsLessThan(ReadBytes);
        await Assert.That(writing).IsLessThan(WriteBytes);
    }

    [Test]
    public async Task AskingAValuesType_DoesntMakeItsType()
    {
        await Succeeds("variable.set(Name=%d%, Value={\"name\": \"a\", \"age\": 1})");
        var type = Variable("%d!type%");
        for (var i = 0; i < 200; i++) await type.Start(Ctx);

        var bytes = await Bytes(async () => { for (var i = 0; i < Rows; i++) await type.Start(Ctx); });

        await Assert.That(bytes).IsLessThan(TypeBytes);
    }

    [Test] // 59
    public async Task S59_MakingRows_CostsNoExtraObjectPerField()
    {
        var json = "[" + string.Join(",", Enumerable.Repeat("{\"name\":\"a\",\"age\":1}", Rows)) + "]";
        async Task Made()
        {
            await Ctx.Variable.Set("rows", json);
            await Succeeds("variable.set(Name=%list%, Value=%rows%, Type={name: \"item\", kind: \"json\"})",
                "list.query(List=%list%, Query={where: {field: \"age\", op: \">\", value: 0}}); variable.set(Name=%kept%, Value=%!data%)");
        }
        await Made();
        var bytes = await Bytes(Made);

        await Assert.That(bytes).IsLessThan(RowBytes);
    }

    // The limits an op must stay under. Each stands between the two states it tells apart, measured in Debug, where the
    // sweep runs: as it is, and with one object (24 bytes) made for each field (242). Today: a read 760, a write 4032, a
    // row of two fields 3483; with the objects 784, 4056 and 3531
    private const long ReadBytes = 772, WriteBytes = 4044, RowBytes = 3507;

    // Between a `!type` read as it is, 1072 in Debug, and one that makes the type's own type to answer, 2080
    private const long TypeBytes = 1576;

    [Test] // 60
    public async Task S60_SettingFromAFileNotRead_DoesntReadIt()
    {
        File("big.json", "{\"a\": 1}");
        await Succeeds("file.read(Path=\"/big.json\")", "variable.set(Name=%y%, Value=%!data%)");
        System.IO.File.Delete(At("big.json"));

        await Succeeds("variable.set(Name=%x%, Value=%y%)");
    }
}
