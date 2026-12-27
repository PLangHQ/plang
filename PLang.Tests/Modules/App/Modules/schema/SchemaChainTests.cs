namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md row 34 (218): a schema file whose schemas stand in each other very deep is refused, never
/// the end of the process. Waiting for 218: each case runs in a process of its own, since today it ends one.</summary>
public class SchemaChainTests : SchemaFixture
{
    internal const string Set = "variable.set(Name=%form%, Value=%request%, Type=\"deep.schema.json\")";

    /// <summary>The ways one schema stands in the next.</summary>
    internal static readonly IReadOnlyDictionary<string, Func<string, string>> Ways = new Dictionary<string, Func<string, string>>
    {
        ["$ref"] = next => next,
        ["items"] = next => $$"""{"type":"array","items":{{next}}}""",
        ["additionalProperties"] = next => $$"""{"type":"object","additionalProperties":{{next}}}""",
        ["allOf"] = next => $$"""{"allOf":[{{next}}]}""",
        ["anyOf"] = next => $$"""{"anyOf":[{{next}}]}""",
        ["not"] = next => $$"""{"not":{{next}}}""",
        ["if"] = next => $$"""{"type":"object","if":{{next}},"then":{} }""",
        ["properties"] = next => "{\"type\":\"object\",\"properties\":{\"p\":" + next + "}}",
    };

    /// <summary>`deep.schema.json`, <paramref name="deep"/> schemas one in the next by <paramref name="way"/>: in one
    /// file through <c>$defs</c>, or <paramref name="across"/> as many files.</summary>
    internal static void Chain(Action<string, string> write, string way, int deep, bool across)
    {
        const string last = """{"type":"string"}""";
        if (across)
        {
            for (var at = 0; at < deep; at++)
                write(at == 0 ? "deep.schema.json" : $"c{at}.schema.json", Ways[way]($$"""{"$ref":"c{{at + 1}}.schema.json"}"""));
            write($"c{deep}.schema.json", last);
            return;
        }
        var defs = Enumerable.Range(0, deep).Select(at => $"\"a{at}\":" + Ways[way]($$"""{"$ref":"#/$defs/a{{at + 1}}"}"""))
            .Append($"\"a{deep}\":{last}");
        write("deep.schema.json", "{\"$defs\":{" + string.Join(",", defs) + "},\"$ref\":\"#/$defs/a0\"}");
    }

    public static IEnumerable<string> Refused()
        => Ways.Keys.Where(way => way != "properties").SelectMany(way => new[] { $"{way}|file", $"{way}|files" });

    private static (string way, bool across) Which()
    {
        var parts = System.Environment.GetEnvironmentVariable(Case)!.Split('|');
        return (parts[0], parts[1] == "files");
    }

    // ── past the limit: refused in a run, and `on error` catches it. Every way just past it, here; far past it, where
    // a walk that isn't stopped ends the process, a few ways in a process of their own (241) ──

    [Test]
    [MethodDataSource(nameof(Refused))]
    public async Task S834_AChainPastTheLimit_IsRefused_AndCaught(string which)
    {
        var parts = which.Split('|');
        await RefusedAndCaught(parts[0], parts[1] == "files", 100);
    }

    /// <summary>The ways asked 2,000 deep: a file's own, one through a row and one through a part, across files and in
    /// one.</summary>
    public static IEnumerable<string> FarPast() => ["$ref|files", "items|file", "anyOf|files"];

    [Test, Explicit]
    public async Task S834_Refused_Inside()
    {
        var (way, across) = Which();
        await RefusedAndCaught(way, across, 2000);
    }

    private async Task RefusedAndCaught(string way, bool across, int deep)
    {
        Chain(File, way, deep, across);
        await Ctx.Variable.Set("request", "{}");

        var result = await Run(Set + "; on.error(Recovery=[variable.set(Name=%caught%, Value=%!error.message%)])");

        await Assert.That(result.Success).IsTrue().Because($"`on error` catches it: {Why(result)}");
        // the file's name first, then what is said of it: the name is `deep.schema.json`
        var caught = await Held("caught");
        await Assert.That(caught).Contains(".schema.json");
        await Assert.That(caught!.Replace("deep.schema.json", "")).Contains("deep");
    }

    [Test]
    [MethodDataSource(nameof(FarPast))]
    public Task S834_AChain2000Deep_IsRefused_AndCaught(string which)
        => Alone<SchemaChainTests>(nameof(S834_Refused_Inside), memory: 1L << 31, which: which);

    // ── the same, written from the last to the first, so each is read before the one that names it ──

    [Test]
    [MethodDataSource(nameof(OneFile))]
    public async Task S834_AChainWrittenLastFirst_IsRefused(string way)
    {
        const int deep = 100;
        var defs = Enumerable.Range(0, deep).Select(at => $"\"a{at}\":" + Ways[way]($$"""{"$ref":"#/$defs/a{{at + 1}}"}"""))
            .Append($"\"a{deep}\":" + """{"type":"string"}""").Reverse();
        File("deep.schema.json", "{\"$defs\":{" + string.Join(",", defs) + "},\"type\":\"object\",\"properties\":{\"p\":{\"$ref\":\"#/$defs/a0\"}}}");
        await Ctx.Variable.Set("request", """{"p":"x"}""");

        var result = await Run(Set);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(Why(result)).Contains("deep.schema.json").And.Contains("nested deeper than");
    }

    public static IEnumerable<string> OneFile() => Ways.Keys.Where(way => way != "properties");

    // ── beside them: 20 deep reads ──

    [Test]
    [MethodDataSource(nameof(Refused))]
    public async Task S834_AChain20Deep_Reads(string which)
    {
        var parts = which.Split('|');
        Chain(File, parts[0], 20, parts[1] == "files");

        await App.type.list.schema.Load("deep.schema.json", Ctx);
    }

    // ── and 2,000 deep through `properties`, which is fields and not one schema in the next: it reads ──

    [Test, Explicit]
    public async Task S834_Fields_Inside()
    {
        var (_, across) = Which();
        Chain(File, "properties", 2000, across);
        await Ctx.Variable.Set("request", """{"p":{"p":{}}}""");
        Listen();

        await Succeeds(Set, "output.write(Data=%form%)");

        await Assert.That(Output).Contains("\"p\"");
    }

    [Test]
    [Arguments("properties|file")]
    [Arguments("properties|files")]
    public Task S834_Properties2000Deep_Read_AndAValueIsMadeAndWritten(string which)
        => Alone<SchemaChainTests>(nameof(S834_Fields_Inside), memory: 1L << 31, which: which);
}
