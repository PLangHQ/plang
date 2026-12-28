namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 5 row 43 (180): a schema whose <c>if</c> asks about itself. A file and its data are made, or
/// refused by the depth of 64 or the limit on combinations as a problem; never the end of the process. A stack overflow
/// takes its whole process with it, so each shape runs in a process of its own (<see cref="SchemaFixture.Alone{T}"/>):
/// the tests run are the outer ones, each inner one Explicit.</summary>
public class SchemaSelfAskingTests : SchemaFixture
{
    private const string Node = """{"type":"object","properties":{"n":{"$ref":"#/$defs/a"}}}""";

    // a file whose `f` is the node `a`
    private static string Of(string a)
        => "{\"$defs\":{\"a\":" + a + "},\"type\":\"object\",\"properties\":{\"f\":{\"$ref\":\"#/$defs/a\"}}}";

    // a node of an object with `n` of its own kind, and the words that ask about it
    private static string A(string words)
        => "{\"type\":\"object\",\"properties\":{\"n\":{\"$ref\":\"#/$defs/a\"}}" + words + "}";

    // {"f": …} with `levels` of `n` in it
    private static string Nested(int levels)
        => "{\"f\":" + string.Concat(Enumerable.Repeat("{\"n\":", levels)) + "{}" + new string('}', levels + 1);

    private static readonly int[] Levels = [1, 2, 5, 60];

    // what the file makes of the data, as saved; null when the data is refused with a problem. A refused file is red:
    // no case here expects one
    private async Task<string?> Made(string file, string data)
    {
        await Ctx.Variable.Set("request", Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse(data,
            new System.Text.Json.JsonDocumentOptions { MaxDepth = 512 }).RootElement.Clone()));
        var result = await Run($"variable.set(Name=%form%, Value=%request%, Type=\"{file}\")");
        if (!result.Success)
        {
            await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
            return null;
        }
        await Succeeds("file.save(Path=\"/made.json\", Value=%form%)");
        return System.IO.File.ReadAllText(At("made.json"));
    }

    // the file says what the one without its `if` says: that `if` says nothing
    private async Task AsWithout(string file, string without, System.Func<int, string> data)
    {
        foreach (var levels in Levels)
        {
            File("asks.schema.json", file);
            File("plain.schema.json", without);
            var made = await Made("asks.schema.json", data(levels));
            if (made != null) await Assert.That(made).IsEqualTo(await Made("plain.schema.json", data(levels))).Because($"{levels} levels");
        }
    }

    [Test, Explicit]
    public Task S543_SecuritysFile_Inside()
        => AsWithout(Of(A(",\"if\":" + Node + ",\"then\":{}")), Of(A("")), Nested);

    // each inner one can take its process with it, and none of them leaves anything another meets
    private static readonly Together Inside = new(typeof(SchemaSelfAskingTests), 1L << 30, nameof(S543_SecuritysFile_Inside),
        nameof(S543_ListIfBesideItems_Inside), nameof(S543_ListIfInRows_Inside), nameof(S543_SecuritysList_Inside),
        nameof(S543_IfThenElse_Inside), nameof(S543_TwoFiles_Inside), nameof(S543_Not_Inside));

    [Test]
    public Task S543_AnIfThatAsksItsOwnNode() => Inside.Passed(nameof(S543_SecuritysFile_Inside));

    // a field that is a list of the same file; a type that is directly a list of itself is refused (81)
    private static string Listing(string l) => Of("{\"type\":\"object\",\"properties\":{\"l\":" + l + "}}");

    private const string Rows = """{"type":"array","items":{"$ref":"#/$defs/a"}}""";

    // {"f": {"l": [{"l": […]}]}} with `levels` of rows
    private static string Listed(int levels)
        => "{\"f\":" + string.Concat(Enumerable.Repeat("{\"l\":[", levels)) + "{}" + string.Concat(Enumerable.Repeat("]}", levels)) + "}";

    [Test, Explicit]
    public Task S543_ListIfBesideItems_Inside()
        => AsWithout(Listing("""{"type":"array","items":{"$ref":"#/$defs/a"},"if":{"type":"array","items":{"$ref":"#/$defs/a"}},"then":{}}"""),
            Listing(Rows), Listed);

    [Test]
    public Task S543_AListOfTheFile_WithTheIfBesideItsItems()
        => Inside.Passed(nameof(S543_ListIfBesideItems_Inside));

    [Test, Explicit]
    public Task S543_ListIfInRows_Inside()
        => AsWithout(Listing("""{"type":"array","items":{"$ref":"#/$defs/a","if":{"$ref":"#/$defs/a"},"then":{}}}"""),
            Listing(Rows), Listed);

    [Test]
    public Task S543_AListOfTheFile_WithTheIfInItsRows()
        => Inside.Passed(nameof(S543_ListIfInRows_Inside));

    // security's list, as it sent it: the `if` asks inside a field that is the file's own type, naming no type of the
    // file's. A node whose items are all groups needs a `kind`
    private const string Group = """
        {"$defs":{"a":{"type":"object",
          "properties":{"kind":{},"items":{"type":"array","items":{"$ref":"#/$defs/a"}}},
          "if":{"properties":{"items":{"type":"array","items":{"properties":{"kind":{"const":"group"}}}}}},
          "then":{"required":["kind"]}}},
         "type":"object","properties":{"f":{"$ref":"#/$defs/a"}}}
        """;

    private const string Groups = """{"items":[{"kind":"group"}]}""";
    private const string Leaves = """{"items":[{"kind":"leaf","name":"x"}]}""";

    // `node` three groups down, each of them with its own kind
    private static string Down(string node)
        => string.Concat(Enumerable.Repeat("{\"kind\":\"group\",\"items\":[", 3)) + node + string.Concat(Enumerable.Repeat("]}", 3));

    private async Task<global::app.data.@this> Grouped(string node)
    {
        File("group.schema.json", Group);
        await Ctx.Variable.Set("request", Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse("{\"f\":" + node + "}").RootElement.Clone()));
        return await Run("variable.set(Name=%form%, Value=%request%, Type=\"group.schema.json\")");
    }

    [Test, Explicit]
    public async Task S543_SecuritysList_Inside()
    {
        foreach (var fits in new[] { "{\"kind\":\"group\",\"items\":[{\"kind\":\"leaf\",\"name\":\"x\"}]}", Leaves, Down(Leaves) })
        {
            var result = await Grouped(fits);
            await Assert.That(result.Success).IsTrue().Because($"{fits} → {result.Error?.Key}: {result.Error?.Message}");
        }
        foreach (var refused in new[] { Groups, Down(Groups) })
        {
            var result = await Grouped(refused);
            await Assert.That(result.Success).IsFalse().Because($"{refused}: a group of groups needs a kind");
            await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because(result.Error.Message);
            await Assert.That(result.Error.Message).Contains("kind");
        }
    }

    [Test]
    public Task S543_SecuritysList() => Inside.Passed(nameof(S543_SecuritysList_Inside));

    [Test, Explicit]
    public Task S543_IfThenElse_Inside()
        => AsWithout(Of(A(",\"if\":" + Node + ",\"then\":" + Node + ",\"else\":" + Node)), Of(A("")), Nested);

    [Test]
    public Task S543_IfThenAndElse_AllNamingTheNode() => Inside.Passed(nameof(S543_IfThenElse_Inside));

    [Test, Explicit]
    public async Task S543_TwoFiles_Inside()
    {
        static string Naming(string other, bool asks) => "{\"type\":\"object\",\"properties\":{\"n\":{\"$ref\":\"" + other + "\"}}"
            + (asks ? ",\"if\":{\"type\":\"object\",\"properties\":{\"n\":{\"$ref\":\"" + other + "\"}}},\"then\":{}" : "") + "}";
        File("asks2.schema.json", Naming("asks.schema.json", true));
        File("plain2.schema.json", Naming("plain.schema.json", false));

        await AsWithout(Naming("asks2.schema.json", true), Naming("plain2.schema.json", false),
            levels => Nested(levels)[5..^1]);
    }

    [Test]
    public Task S543_TwoFilesThatNameEachOtherThroughAnIf() => Inside.Passed(nameof(S543_TwoFiles_Inside));

    [Test, Explicit] // `not` does say something, so there is no file it must agree with
    public async Task S543_Not_Inside()
    {
        File("not.schema.json", Of(A(",\"not\":" + Node)));
        foreach (var levels in Levels) await Made("not.schema.json", Nested(levels));
    }

    [Test]
    public Task S543_ANotThatAsksItsOwnNode() => Inside.Passed(nameof(S543_Not_Inside));
}
