using System.Text;
using System.Text.Json.Nodes;
using Type = global::app.type.@this;
using FileSchema = global::app.type.schema.@this;
using Item = global::app.type.item.@this;
using Dict = global::app.type.item.dict.@this;
using Rows = global::app.type.item.list.@this;

namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 5 rows 45 to 47 (185): what the values of one file share is never written in by a check of one
/// of them, an <c>if</c> inside an <c>if</c> keeps what it turns on, and a tree too deep says so. A shape that overflows
/// the stack runs in a process of its own (<see cref="SchemaFixture.Alone{T}"/>): the outer test is the one run.</summary>
public class SchemaSharedTests : SchemaFixture
{
    // ── a file's type, a check, and what either says ──

    private async Task<Type> Loaded(string file) => await App.type.list.schema.Load(file, Ctx);

    private Item Sends(string json) => (Item)Ctx.Json.Parse(System.Text.Json.JsonDocument.Parse(json,
        new System.Text.Json.JsonDocumentOptions { MaxDepth = 512 }).RootElement.Clone())!;

    // a made value as json, its names in order: a number and a text read apart
    private JsonNode? Json(Item item) => item switch
    {
        Dict dict => new JsonObject(dict.Entries(Ctx).OrderBy(entry => entry.Name, System.StringComparer.Ordinal)
            .Select(entry => KeyValuePair.Create(entry.Name, Json(entry.Peek())))),
        Rows rows => new JsonArray([.. rows.Items(Ctx).Select(row => Json(row.Peek()))]),
        _ when item.IsNull => null,
        _ when item.Type.Name == "number" => JsonValue.Create(long.Parse(item.ToString()!)),
        _ => JsonValue.Create(item.ToString())
    };

    // what a check of `json` against `type` answers
    private async Task<string> Checked(Type type, string json)
    {
        var result = await type.Create(Sends(json), Ctx);
        return result.Success ? Json((Item)(await result.Value())!)!.ToJsonString() : $"{result.Error!.Key}: {result.Error.Message}";
    }

    // everything `type` says, all the way in: each field, each question a rule asks, each part. A schema already written
    // is named by its number, so one that reaches itself ends
    private static string Said(Type type)
    {
        var said = new StringBuilder();
        var seen = new Dictionary<FileSchema, int>(ReferenceEqualityComparer.Instance);
        Write(type);
        return said.ToString();

        void Write(Type one)
        {
            said.Append(one.Name);
            if (!one.kind.IsEmpty) said.Append('<').Append(one.kind.Name).Append('>');
            if (one.Element is { } element) { said.Append('['); Write(element); said.Append(']'); }
            if (one.Schema is not { } schema) return;
            if (schema.IsAddress) { said.Append('@').Append(schema.Place?.Pointer); return; }
            if (seen.TryGetValue(schema, out var at)) { said.Append('#').Append(at); return; }
            seen[schema] = seen.Count;
            said.Append('{');
            foreach (var field in schema.Property)
            {
                said.Append(field.Name).Append(field.Nullable ? "?" : "").Append(':');
                Write(field.Type);
                said.Append(',');
            }
            foreach (var rule in schema.Rule)
            {
                said.Append('!').Append(rule.Word);
                if (rule.Asks is { } asks) { said.Append('?'); Write(asks); }
                foreach (var part in rule.Parts) { said.Append('+'); Write(part); }
            }
            said.Append('}');
        }
    }

    // ── 45: an `if` inside an `if` ──

    private const string Inside = """
        {"type":"object","properties":{"n":{"type":"object","properties":{"k":{"type":"string"}}},"m":{}},
         "if":{"properties":{"n":{"type":"object","properties":{"y":{"type":"string"}},
             "if":{"properties":{"z":{"const":2}}},"then":{"properties":{"w":{"type":"string"}},"required":["w"]}}}},
         "then":{"properties":{"m":{"type":"integer"}}}}
        """;

    [Test] // `m` says which way the outer `if` answered: a number when it held, the text sent when not
    [Arguments("""{"n":{"k":"a","y":"b","z":2,"w":"c"},"m":"1"}""", """{"m":1,"n":{"k":"a","w":"c","y":"b","z":2}}""")]
    [Arguments("""{"n":{"z":2},"m":"1"}""", """{"m":"1","n":{"z":2}}""")]
    public async Task S545_AnIfInsideAnIf_KeepsWhatItTurnsOn(string sent, string made)
    {
        File("inside.schema.json", Inside);
        var type = await Loaded("inside.schema.json");

        var first = await Checked(type, sent);

        await Assert.That(first).IsEqualTo(made);
        await Assert.That(await Checked(type, first)).IsEqualTo(first).Because("made again of what was made");
    }

    // ── 46: a check writes nothing in what the file's values share ──

    private static readonly Dictionary<string, (string File, System.Func<int, string> Data)> Shapes = Shaped();

    private static Dictionary<string, (string, System.Func<int, string>)> Shaped()
    {
        const string node = """{"type":"object","properties":{"n":{"$ref":"#/$defs/a"}}}""";
        static string Of(string a) => "{\"$defs\":{\"a\":" + a + "},\"type\":\"object\",\"properties\":{\"f\":{\"$ref\":\"#/$defs/a\"}}}";
        static string A(string words) => "{\"type\":\"object\",\"properties\":{\"n\":{\"$ref\":\"#/$defs/a\"}}" + words + "}";
        static string Nested(int levels)
            => "{\"f\":" + string.Concat(Enumerable.Repeat("{\"n\":", levels)) + "{}" + new string('}', levels + 1);
        static string Grouped(int levels) => "{\"f\":" + string.Concat(Enumerable.Repeat("{\"kind\":\"group\",\"items\":[", levels))
            + "{\"kind\":\"leaf\"}" + string.Concat(Enumerable.Repeat("]}", levels)) + "}";
        return new()
        {
            ["no if"] = (Of(A("")), Nested),
            ["security's file"] = (Of(A(",\"if\":" + node + ",\"then\":{}")), Nested),
            ["if, then and else"] = (Of(A(",\"if\":" + node + ",\"then\":" + node + ",\"else\":" + node)), Nested),
            ["not"] = (Of(A(",\"not\":" + node)), Nested),
            ["security's list"] = (Of("""
                {"type":"object","properties":{"kind":{},"items":{"type":"array","items":{"$ref":"#/$defs/a"}}},
                 "if":{"properties":{"items":{"type":"array","items":{"properties":{"kind":{"const":"group"}}}}}},
                 "then":{"required":["kind"]}}
                """), Grouped),
            ["two files"] = ("""{"type":"object","properties":{"n":{"$ref":"other.schema.json"}},"if":{"type":"object","properties":{"n":{"$ref":"other.schema.json"}}},"then":{}}""",
                levels => Nested(levels)[5..^1]),
        };
    }

    private void Files(string shape)
    {
        File("shared.schema.json", Shapes[shape].File);
        File("other.schema.json", Shapes[shape].File.Replace("other.schema.json", "shared.schema.json"));
    }

    private async Task SameAfter(string shape)
    {
        Files(shape);
        var type = await Loaded("shared.schema.json");
        var before = Said(type);

        // looked at after each check: a deeper one may end the process, and what a shallow one wrote is seen first
        foreach (var levels in (int[])[1, 2, 5])
        {
            await Checked(type, Shapes[shape].Data(levels));
            await Assert.That(Said(type)).IsEqualTo(before).Because($"{shape}, after {levels} levels");
        }
    }

    // 50 checks of different values of one file at once, on a file just read; then each alone, by an app that has read none
    private async Task AtOnce(string shape)
    {
        Files(shape);
        var type = await Loaded("shared.schema.json");
        string[] sent = [.. Enumerable.Range(0, 50).Select(at => Shapes[shape].Data(1 + at % 9))];

        var together = await Task.WhenAll(sent.Select(json => Task.Run(() => Checked(type, json))));

        Another();
        var alone = await Loaded("shared.schema.json");
        for (var at = 0; at < sent.Length; at++)
        {
            await Assert.That(together[at]).IsEqualTo(await Checked(alone, sent[at])).Because($"{shape}, check {at}: {sent[at]}");
            await Assert.That(together[at]).DoesNotContain("Collection was modified").And.DoesNotContain("ServiceError");
        }
    }

    [Test, Explicit] public Task SameAfter_NoIf() => SameAfter("no if");
    [Test, Explicit] public Task SameAfter_SecuritysFile() => SameAfter("security's file");
    [Test, Explicit] public Task SameAfter_IfThenElse() => SameAfter("if, then and else");
    [Test, Explicit] public Task SameAfter_Not() => SameAfter("not");
    [Test, Explicit] public Task SameAfter_SecuritysList() => SameAfter("security's list");
    [Test, Explicit] public Task SameAfter_TwoFiles() => SameAfter("two files");

    [Test]
    [Arguments(nameof(SameAfter_NoIf))]
    [Arguments(nameof(SameAfter_SecuritysFile))]
    [Arguments(nameof(SameAfter_IfThenElse))]
    [Arguments(nameof(SameAfter_Not))]
    [Arguments(nameof(SameAfter_SecuritysList))]
    [Arguments(nameof(SameAfter_TwoFiles))]
    public Task S546_WhatAFileSays_IsTheSameAfterAValueWasChecked(string inside) => Alone<SchemaSharedTests>(inside, memory: 1L << 30);

    [Test, Explicit] public Task AtOnce_NoIf() => AtOnce("no if");
    [Test, Explicit] public Task AtOnce_SecuritysFile() => AtOnce("security's file");
    [Test, Explicit] public Task AtOnce_IfThenElse() => AtOnce("if, then and else");
    [Test, Explicit] public Task AtOnce_Not() => AtOnce("not");
    [Test, Explicit] public Task AtOnce_SecuritysList() => AtOnce("security's list");
    [Test, Explicit] public Task AtOnce_TwoFiles() => AtOnce("two files");

    [Test]
    [Arguments(nameof(AtOnce_NoIf))]
    [Arguments(nameof(AtOnce_SecuritysFile))]
    [Arguments(nameof(AtOnce_IfThenElse))]
    [Arguments(nameof(AtOnce_Not))]
    [Arguments(nameof(AtOnce_SecuritysList))]
    [Arguments(nameof(AtOnce_TwoFiles))]
    public Task S546_FiftyChecksAtOnce_EachAnswersAsItDoesAlone(string inside) => Alone<SchemaSharedTests>(inside, memory: 1L << 30);

    // ── 47: a tree too deep says so ──

    private async Task TooDeep(bool hasIf)
    {
        var group = """
            {"type":"object","properties":{"kind":{},"items":{"type":"array","items":{"$ref":"#/$defs/a"}}}
            """ + (hasIf ? """
            ,"if":{"properties":{"items":{"type":"array","items":{"properties":{"kind":{"const":"group"}}}}}},"then":{"required":["kind"]}
            """ : "") + "}";
        File("deep.schema.json", "{\"$defs\":{\"a\":" + group + "},\"type\":\"object\",\"properties\":{\"f\":{\"$ref\":\"#/$defs/a\"}}}");

        var result = await (await Loaded("deep.schema.json")).Create(Sends(Shapes["security's list"].Data(55)), Ctx);

        await Assert.That(result.Success).IsFalse().Because("55 groups is deeper than a value may be");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("deep").And.DoesNotContain("must be an object of fields");
    }

    [Test, Explicit] public Task TooDeep_WithoutAnIf() => TooDeep(false);
    [Test, Explicit] public Task TooDeep_WithAnIf() => TooDeep(true);

    [Test]
    [Arguments(nameof(TooDeep_WithoutAnIf))]
    [Arguments(nameof(TooDeep_WithAnIf))]
    public Task S547_ATreeTooDeep_IsRefusedAsTooDeep(string inside) => Alone<SchemaSharedTests>(inside, memory: 1L << 30);
}
