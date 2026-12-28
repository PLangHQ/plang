namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45p (decision 40): a type is compared all the way in. A value made with one schema two
/// levels down is made anew when set with another, though both are "a list of a list".</summary>
public class SchemaDepthTests : SchemaFixture
{
    public SchemaDepthTests()
    {
        // order's id is a number; invoice's is a text, with a currency filled in, so a value made anew shows it
        File("invoice.schema.json", """
            { "type": "object", "properties": { "id": { "type": "string" }, "currency": { "type": "string", "default": "ISK" } },
              "required": ["id"] }
            """);
        File("paid.schema.json", """
            { "type": "object", "properties": { "id": { "type": "integer" }, "total": { "type": "integer" } },
              "required": ["total"] }
            """);
    }

    private static string Two(string outer, string inner, string file)
        => $"{{name: \"{outer}\", kind: {{name: \"{inner}\", kind: \"{file}\"}}}}";

    private async Task MadeOfOrders(string value, string outer, string inner)
        => await Succeeds($"variable.set(Name=%x%, Value={value}, Type={Two(outer, inner, "order.schema.json")})");

    [Test]
    [Arguments("list", "list", "[[{id: 1}]]", "y[0][0]")]
    [Arguments("dict", "list", "{a: [{id: 1}]}", "y.a[0]")]
    [Arguments("list", "dict", "[{a: {id: 1}}]", "y[0].a")]
    public async Task S45p_SetAsAnotherSchemaTwoLevelsIn_IsMadeAnew(string outer, string inner, string value, string at)
    {
        await MadeOfOrders(value, outer, inner);

        await Succeeds($"variable.set(Name=%y%, Value=%x%, Type={Two(outer, inner, "invoice.schema.json")})");

        await Assert.That(await Type(at)).IsEqualTo("invoice");
        await Assert.That(await Type(at + ".id")).IsEqualTo("text");
        await Assert.That(await Text(at + ".currency")).IsEqualTo("ISK");
        // the one it came from is untouched
        await Assert.That(await Type("x" + at[1..])).IsEqualTo("order");
    }

    [Test]
    [Arguments("list", "list", "[[{id: 1}]]", "[0][0].total")]
    [Arguments("dict", "list", "{a: [{id: 1}]}", "a[0].total")]
    [Arguments("list", "dict", "[{a: {id: 1}}]", "[0].a.total")]
    public async Task S45p_WhatDoesntFitTwoLevelsIn_IsTold(string outer, string inner, string value, string problem)
    {
        await MadeOfOrders(value, outer, inner);

        await Refused("%x%", Two(outer, inner, "paid.schema.json"));

        await HasProblem(problem, "required");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    [Test]
    [Arguments("list", "list", "[[{id: 1}]]", "y[0][0]")]
    [Arguments("dict", "list", "{a: [{id: 1}]}", "y.a[0]")]
    [Arguments("list", "dict", "[{a: {id: 1}}]", "y[0].a")]
    public async Task S45p_SetAgainAsWhatItIs_HasTheSameFieldsAndType(string outer, string inner, string value, string at)
    {
        await MadeOfOrders(value, outer, inner);

        await Succeeds($"variable.set(Name=%y%, Value=%x%, Type={Two(outer, inner, "order.schema.json")})");

        await Assert.That(await Type(at)).IsEqualTo(await Type("x" + at[1..]));
        await Assert.That(await Type(at + ".id")).StartsWith("number");
        await Assert.That(await Text(at + ".id")).IsEqualTo("1");
    }

    // ── 12ad (125): what a few files put together doubles with each file; there is a limit ──

    // `s` has itself in `a` and `b`, and its `then` says `a` is also q1; each q's `then` says `a` and `b` are the next
    private void Doubling(int files)
    {
        static string Part(string then) => "\"if\": { \"required\": [\"k\"] }, \"then\": { \"properties\": { " + then + " } }";
        File("s.schema.json", "{ \"type\": \"object\", \"properties\": { \"k\": { \"type\": \"string\" }, "
            + "\"a\": { \"$ref\": \"s.schema.json\" }, \"b\": { \"$ref\": \"s.schema.json\" } }, "
            + Part("\"a\": { \"$ref\": \"q1.schema.json\" }") + " }");
        for (var i = 1; i < files - 1; i++)
            File($"q{i}.schema.json", "{ \"type\": \"object\", \"properties\": { \"k\": { \"type\": \"string\" } }, "
                + Part($"\"a\": {{ \"$ref\": \"q{i + 1}.schema.json\" }}, \"b\": {{ \"$ref\": \"q{i + 1}.schema.json\" }}") + " }");
        File($"q{files - 1}.schema.json", "{ \"type\": \"object\", \"properties\": { \"k\": { \"type\": \"string\" } } }");
    }

    // these run apart from the other tests, in little memory: fifteen files ended a process
    private static readonly Together Doublings = new(typeof(SchemaDepthTests), 0x20000000,
        nameof(Alone_TwelveDouble), nameof(Alone_FifteenDouble));

    [Test]
    public async Task S212ad_TwelveFilesThatDouble_AreNoSchema() => await Doublings.Passed(nameof(Alone_TwelveDouble));

    [Test]
    public async Task S212ad_FifteenFilesThatDouble_AreNoSchema() => await Doublings.Passed(nameof(Alone_FifteenDouble));

    [Test, Explicit]
    public async Task Alone_TwelveDouble() => await Refuses(12);

    [Test, Explicit]
    public async Task Alone_FifteenDouble() => await Refuses(15);

    private async Task Refuses(int files)
    {
        Doubling(files);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var bytes = System.GC.GetTotalAllocatedBytes();

        var result = await Run(Make("{k: \"1\"}", "s.schema.json"));

        var allocated = System.GC.GetTotalAllocatedBytes() - bytes;
        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("SchemaInvalid").Because(result.Error.Message);
        // the place: the file it is at
        await Assert.That(result.Error.Message).Contains(".schema.json");
        // with the limit about 12 MB, whatever the files; without it eleven files took 17 and thirteen 64
        await Assert.That(allocated).IsLessThan(20_000_000);
        await Assert.That(clock.Elapsed.TotalSeconds).IsLessThan(10);
    }

    [Test]
    public async Task S212ad_TenIfsOverOneField_Load()
    {
        var ifs = string.Join(", ", Enumerable.Range(0, 10).Select(i =>
            $"{{ \"if\": {{ \"properties\": {{ \"n\": {{ \"minimum\": {i} }} }} }}, \"then\": {{ \"properties\": {{ \"s\": {{ \"minLength\": {i} }} }} }} }}"));
        File("ten.schema.json", "{ \"type\": \"object\", \"properties\": { \"n\": { \"type\": \"integer\" }, \"s\": { \"type\": \"string\" } }, "
            + $"\"allOf\": [ {ifs} ] }}");

        await Made("{n: 9, s: \"123456789\"}", "ten.schema.json");

        // the last `then` applies: nine letters at least
        await Stops(Make("{n: 9, s: \"12345678\"}", "ten.schema.json"), "s");
    }
}
