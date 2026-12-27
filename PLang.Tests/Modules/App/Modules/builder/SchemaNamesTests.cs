using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.builder;

/// <summary>schema test.md stage 8, row 22 (194): the writer's request has one line naming the app's schema files,
/// and none when the app has no such file.</summary>
public class SchemaNamesTests : RefusedAnswerBuildTests
{
    private const string Line = "This app's schemas:";

    private void File(string name)
    {
        var path = System.IO.Path.Combine(_root, name);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, """{ "type": "object", "properties": { "id": { "type": "integer" } } }""");
    }

    private void Files()
    {
        File("createUser.schema.json");
        File("shop/order.schema.json");
        File("shop/line.schema.json");
        File("stock/line.schema.json");
    }

    // what the writer was asked for one step: every text of the request's body, in order
    private async Task<string> Asked(string said)
    {
        _certain = ["s0_output.write"];
        _answer = [$"[0] output.write(Data=\"{said}\")"];
        var before = _requests.Count;
        await (await Build($"Start\n- write out \"{said}\"\n")).IsSuccess();
        await Assert.That(_requests.Count).IsGreaterThan(before);
        return string.Join("\n", Texts(JsonNode.Parse(_requests[^1])));
    }

    private static IEnumerable<string> Texts(JsonNode? node) => node switch
    {
        JsonObject o => o.SelectMany(one => Texts(one.Value)),
        JsonArray a => a.SelectMany(Texts),
        JsonValue v when v.TryGetValue<string>(out var text) => [text],
        _ => [],
    };

    private static string[] Lines(string request)
        => request.Split('\n').Where(line => line.Contains(Line)).Select(line => line.Trim()).ToArray();

    [Test]
    public async Task S822_TheWriterIsToldTheAppsSchemas_InOneLine_EachNameOnce()
    {
        Files();

        var lines = Lines(await Asked("a"));

        await Assert.That(string.Join("\n", lines)).IsEqualTo(Line + " createUser, line, order");
    }

    [Test] // without schema files the request is as before the line, letter for letter: the line is all that differs
    public async Task S822_WithNoSchemaFile_TheRequestHasNoLine_AndIsOtherwiseTheSame()
    {
        await using var with = new SchemaNamesTests();
        with.Files();

        var told = await with.Asked("a");
        var untold = await Asked("a");

        await Assert.That(untold).DoesNotContain(Line);
        await Assert.That(Lines(told).Length).IsEqualTo(1);
        var lines = told.Split('\n').ToList();
        lines.RemoveAll(line => line.Contains(Line));
        await Assert.That(string.Join("\n", lines)).IsEqualTo(untold);
    }

    // a hidden file, one in a hidden folder, and a name that is no word a step can write aren't told (222)
    [Test]
    [Arguments(".build/inbuild.schema.json")]
    [Arguments(".hidden/inhidden.schema.json")]
    [Arguments("shop/.build/deeper.schema.json")]
    [Arguments(".dotfile.schema.json")]
    [Arguments("two words.schema.json")]
    [Arguments("two\nlines.schema.json")]
    [Arguments("aaaaaaaaaabbbbbbbbbbccccccccccddddddddddeeeeeeeeeeffffffffffgggggggggghhhhhhhhhhiiiiiiiiiijjjjjjjjjj.schema.json")]
    // (226) a carriage return, an escape, a zero width space, a tag character
    [Arguments("two\rreturns.schema.json")]
    [Arguments("esc\u001bape.schema.json")]
    [Arguments("zero\u200bwidth.schema.json")]
    [Arguments("tag\U000E0041ged.schema.json")]
    public async Task S822_WhatAStepCantWriteAsAWord_IsNotTold(string name)
    {
        File("createUser.schema.json");
        var alone = await Asked("a");

        File(name);
        var beside = await Asked("b"); // another step, or the second build keeps the saved one and asks nothing

        await Assert.That(string.Join("\n", Lines(beside))).IsEqualTo(Line + " createUser");
        // and it adds no line of its own
        await Assert.That(beside.Split('\n').Length).IsEqualTo(alone.Split('\n').Length);
    }

    // letters of any language, a hyphen, an underscore and digits are a word (226)
    [Test]
    [Arguments("pöntun")]
    [Arguments("my-order_2")]
    public async Task S822_AWordAStepCanWrite_IsTold(string name)
    {
        File(name + ".schema.json");

        var lines = Lines(await Asked("a"));

        await Assert.That(string.Join("\n", lines)).IsEqualTo(Line + " " + name);
    }

    [Test]
    public async Task S822_AFileAddedBetweenTwoBuilds_IsNamedAtTheNext()
    {
        File("createUser.schema.json");
        var first = Lines(await Asked("a"));

        File("shop/order.schema.json");
        var second = Lines(await Asked("b"));

        await Assert.That(string.Join("\n", first)).IsEqualTo(Line + " createUser");
        await Assert.That(string.Join("\n", second)).IsEqualTo(Line + " createUser, order");
    }
}
