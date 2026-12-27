namespace PLang.Tests.App.Modules.schema;

/// <summary>Edges of <c>$ref</c>, <c>$defs</c> and <c>allOf</c> that no row of test.md has.</summary>
public class SchemaPartEdgeTests : SchemaRuleFixture
{
    // The file is refused, naming each word
    private async Task FileRefusedAs(string file, params string[] words)
    {
        var result = await Run(Make("{a: 1}", file));

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsEqualTo("SchemaInvalid").Because(result.Error.Message);
        foreach (var word in words) await Assert.That(result.Error.Message).Contains(word);
    }

    // ── made of itself ──

    [Test]
    [Arguments("""{ "type": "array", "items": { "$ref": "self.schema.json" } }""")]
    [Arguments("""{ "type": "object", "additionalProperties": { "$ref": "self.schema.json" } }""")]
    [Arguments("""{ "$ref": "self.schema.json" }""")]
    [Arguments("""{ "$ref": "#/$defs/x", "$defs": { "x": { "$ref": "#/$defs/x" } } }""")]
    public async Task ATypeMadeOfItself_IsRefused(string file)
    {
        File("self.schema.json", file);

        await Within(60, () => FileRefusedAs("self.schema.json", "self.schema.json", "$ref"));
    }

    [Test]
    public async Task FieldsThatLeadBack_ThroughTwoThatAreBoth_End()
    {
        File("u.schema.json", """{ "type": "object", "properties": { "next": { "$ref": "v.schema.json" }, "n": { "type": "integer" } } }""");
        File("v.schema.json", """{ "type": "object", "properties": { "next": { "$ref": "w.schema.json" }, "n": { "type": "number" } } }""");
        File("w.schema.json", """
            { "type": "object", "allOf": [ { "$ref": "u.schema.json" }, { "$ref": "v.schema.json" } ],
              "properties": { "next": { "allOf": [ { "$ref": "v.schema.json" }, { "$ref": "u.schema.json" } ] }, "n": { "minimum": 1 } } }
            """);

        await Within(60, () => Made("{n: 1, next: {n: 2, next: {n: 3}}}", "w.schema.json"));

        await Assert.That(await Type("form.next.next.n")).StartsWith("number");
        await Is("form.next", "u", true);
        await Refused("{n: 0}", "w.schema.json");
        await HasProblem("n", "minimum");
    }

    // ── a field in both ──

    private void Homes(string mine, string its)
    {
        File("its.schema.json", "{ \"type\": \"object\", \"properties\": { \"f\": " + its + " } }");
        File("mine.schema.json", "{ \"type\": \"object\", \"allOf\": [ { \"$ref\": \"its.schema.json\" } ], \"properties\": { \"f\": " + mine + " } }");
    }

    [Test]
    public async Task AnObjectInBoth_HasTheFieldsOfBoth()
    {
        Homes("""{ "type": "object", "properties": { "zip": { "type": "integer" } }, "required": ["zip"] }""",
            """{ "type": "object", "properties": { "street": { "type": "string", "minLength": 2 } } }""");

        await Made("{f: {zip: \"101\", street: \"Main\", other: 1}}", "mine.schema.json");
        await Assert.That(await Text("form.f.count")).IsEqualTo("2");

        await Refused("{f: {street: \"M\"}}", "mine.schema.json");
        await HasProblem("f.zip", "required");
        await HasProblem("f.street", "minLength");
    }

    [Test]
    [Arguments("""{ "type": "number", "maximum": 5 }""", """{ "type": "integer" }""", "1.5", "type")]
    [Arguments("""{ "type": "string", "format": "date" }""", """{ "type": "string", "maxLength": 12 }""", "\"no\"", "format")]
    [Arguments("""{ "type": "string", "maxLength": 12 }""", """{ "type": "string", "format": "date" }""", "\"no\"", "format")]
    [Arguments("""{ "description": "x" }""", """{ "type": "integer" }""", "\"no\"", "type")]
    [Arguments("""{ "enum": [1, 2] }""", """{ "type": "integer" }""", "3", "enum")]
    [Arguments("""{ "type": "array", "items": { "type": "number" } }""", """{ "type": "array", "items": { "type": "integer" } }""", "[1.5]", "type", "f[0]")]
    public async Task TheNarrowerTypeHolds(string mine, string its, string value, string rule, string field = "f")
    {
        Homes(mine, its);

        await Refused($"{{f: {value}}}", "mine.schema.json");
        await HasProblem(field, rule);
    }

    [Test]
    [Arguments("""{ "type": "string", "format": "date" }""", """{ "type": "string", "format": "uuid" }""")]
    [Arguments("""{ "type": "array", "items": { "type": "string" } }""", """{ "type": "array", "items": { "type": "integer" } }""")]
    public async Task TypesThatCantBothHold_NameTheField(string mine, string its)
    {
        Homes(mine, its);

        await FileRefusedAs("mine.schema.json", "`f");
    }

    [Test]
    public async Task ANull_IsTakenOnlyWhereBothTakeOne()
    {
        const string either = """{ "type": ["string", "null"] }""", never = """{ "type": "string" }""";
        Homes(either, either);
        await Made("{f: null}", "mine.schema.json");
        await Assert.That(await Text("form.count")).IsEqualTo("1");

        Homes("{ \"type\": \"array\", \"items\": " + either + " }", "{ \"type\": \"array\", \"items\": " + never + " }");
        await Refused("{f: [null]}", "mine.schema.json");
        await HasProblem("f[0]", "type");
    }

    // ── fields nobody names ──

    private void Closed(string mine, string its)
    {
        File("its.schema.json", "{ \"type\": \"object\", \"additionalProperties\": " + its + ", \"properties\": { \"name\": { \"type\": \"string\" } } }");
        File("mine.schema.json", "{ \"type\": \"object\", \"allOf\": [ { \"$ref\": \"its.schema.json\" } ], \"additionalProperties\": " + mine
            + ", \"properties\": { \"salary\": { \"type\": \"integer\" } } }");
    }

    [Test]
    public async Task WhereBothSayNoOthers_AFieldOfEitherIsNone_AndOneOfNeitherIsToldOnce()
    {
        Closed("false", "false");

        await Made("{name: \"Anna\", salary: 1}", "mine.schema.json");
        await Refused("{name: \"Anna\", salary: 1, other: 1}", "mine.schema.json");

        await HasProblem("other", "additionalProperties");
        await Assert.That((await Problems()).Count).IsEqualTo(1);
    }

    [Test]
    [Arguments("true", "text")]
    [Arguments("{\"type\": \"number\"}", "number")]
    public async Task WhatOneSaysOfTheOthers_HoldsWhereAnotherSaysNone(string its, string type)
    {
        Closed("false", its);

        await Made("{name: \"Anna\", salary: \"1\", other: \"7\"}", "mine.schema.json");

        await Assert.That(await Type("form.other")).StartsWith(type);
        await Assert.That(await Type("form.salary")).StartsWith("number");
        await Assert.That(await Type("form.name")).IsEqualTo("text");
    }

    [Test]
    public async Task TwoThatSayDifferentTypesOfTheOthers_AreAnErrorInTheFile()
    {
        Closed("{\"type\": \"boolean\"}", "{\"type\": \"number\"}");

        await FileRefusedAs("mine.schema.json", "bool", "number");
    }

    // ── defaults ──

    [Test]
    public async Task ADefaultOfAField_IsFilledFromTheDefaultsInIt_InWhicheverFile()
    {
        File("order.schema.json", """{ "type": "object", "properties": { "to": { "$ref": "home.schema.json", "default": {} } } }""");
        File("home.schema.json", """{ "type": "object", "properties": { "country": { "type": "string", "default": "IS" } } }""");

        await Made("{}", "order.schema.json");

        await Assert.That(await Text("form.to.country")).IsEqualTo("IS");
    }

    [Test]
    public async Task ADefaultTheOthersRuleRefuses_IsAnErrorInTheFile()
    {
        Homes("""{ "type": "string", "default": "x" }""", """{ "type": "string", "minLength": 2 }""");

        await FileRefusedAs("mine.schema.json", "default", "at least 2");
    }

    // ── required ──

    [Test]
    public async Task APartsRequired_MayNameAFieldOfTheWhole()
    {
        File(Rule, """{ "type": "object", "allOf": [ { "required": ["salary"] } ], "properties": { "salary": { "type": "integer" } } }""");

        await Refused("{}", Rule);
        await HasProblem("salary", "required");
    }

    [Test]
    public async Task ARequiredNobodyHas_IsAnErrorInTheFile()
    {
        File(Rule, """{ "type": "object", "allOf": [ { "required": ["salry"] } ], "properties": { "salary": { "type": "integer" } } }""");

        await FileRefusedAs(Rule, "salry");
    }

    [Test] // person is built on twice, itself and through employee
    public async Task ARuleReachedTwoWays_IsToldOnce()
    {
        File("person.schema.json", """{ "type": "object", "properties": { "name": { "type": "string", "minLength": 2 } }, "minProperties": 2 }""");
        File("employee.schema.json", """{ "allOf": [ { "$ref": "person.schema.json" } ] }""");
        File(Rule, """{ "allOf": [ { "$ref": "person.schema.json" }, { "$ref": "employee.schema.json" } ] }""");

        await Refused("{name: \"A\"}", Rule);

        await Assert.That((await Problems()).Count).IsEqualTo(2);
    }

    // ── names and files ──

    [Test]
    public async Task ADefsNamedAsAPlangType_IsOnlyADict()
    {
        File(Rule, """
            { "type": "object", "properties": { "v": { "$ref": "#/$defs/event" } },
              "$defs": { "event": { "type": "object", "properties": { "n": { "type": "integer" } } } } }
            """);

        await Made("{v: {n: 1}}", Rule);

        await Assert.That(await Type("form.v")).IsEqualTo("dict");
        await Is("form.v", "event", false);
    }

    [Test] // known once its file is read
    public async Task ADefsName_IsKnown_ToAValueThatIsNone()
    {
        File(Rule, """{ "type": "object", "$defs": { "line": { "type": "object", "properties": { "n": { "type": "integer" } } } } }""");
        await Made("{}", Rule);

        await Is("form", "line", false);
    }

    [Test]
    [Arguments("""{ "type": "object", "$defs": { "x": { "minLenth": 1 } } }""", "minLenth")]
    [Arguments("""{ "type": "object", "$defs": [] }""", "$defs")]
    [Arguments("""{ "type": "object", "properties": { "v": { "$defs": {} } } }""", "$defs")]
    [Arguments("""{ "type": "object", "properties": { "v": { "$ref": "#/$defs/gone" } } }""", "gone")]
    [Arguments("""{ "type": "object", "allOf": [] }""", "allOf")]
    [Arguments("""{ "type": "object", "properties": { "v": { "$ref": "HTTPS://api.test/x.schema.json" } } }""", "$ref")]
    [Arguments("""{ "type": "object", "properties": { "v": { "$ref": "*.schema.json" } } }""", "$ref")]
    [Arguments("""{ "type": "object", "properties": { "v": { "$ref": 1 } } }""", "$ref")]
    public async Task WhatNoSchemaSays_IsAnErrorInTheFile(string file, string word)
    {
        File(Rule, file);

        await FileRefusedAs(Rule, word);
    }

    [Test]
    public async Task ARefUpAFolder_AndOneFromTheRoot_AreTheOneFile()
    {
        File("line.schema.json", """{ "type": "object", "properties": { "n": { "type": "integer" } } }""");
        File("types/order.schema.json", """
            { "type": "object", "properties": { "a": { "$ref": "../line.schema.json" }, "b": { "$ref": "/line.schema.json" } } }
            """);

        await Made("{a: {n: 1}, b: {n: 2}}", "types/order.schema.json");

        await Is("form.a", "line.schema.json", true);
        await Is("form.b", "line.schema.json", true);
    }

    [Test]
    public async Task AChangeInAFileItNames_IsReadAgain()
    {
        File("line.schema.json", """{ "type": "object", "properties": { "n": { "type": "integer" } } }""");
        File("order.schema.json", """{ "type": "object", "properties": { "line": { "$ref": "line.schema.json" } } }""");
        await Made("{line: {n: 1}}", "order.schema.json");

        File("line.schema.json", """{ "type": "object", "properties": { "n": { "type": "integer", "minimum": 1000 } } }""");

        await Refused("{line: {n: 1}}", "order.schema.json");
        await HasProblem("line.n", "minimum");
    }

    [Test] // one file is one type, whoever asked for it first
    public async Task AFileReadBefore_IsTheTypeAnotherNames()
    {
        File("line.schema.json", """{ "type": "object", "properties": { "n": { "type": "integer" } } }""");
        File("order.schema.json", """{ "type": "object", "properties": { "line": { "$ref": "line.schema.json" } } }""");
        await Made("{n: 1}", "line.schema.json");
        await Succeeds("variable.set(Name=%line%, Value=%form%)");
        await Made("{line: {n: 1}}", "order.schema.json");

        var line = (await Read("line")).Peek().Type;
        var its = (await Read("form.line")).Peek().Type;

        await Assert.That(line.Schema).IsNotNull();
        await Assert.That(its.Schema).IsNotNull();
        await Assert.That(ReferenceEquals(line.Schema, its.Schema)).IsTrue();
    }

    [Test] // the type asked of a type, and the word asked of a value, answer the same
    public async Task TheTypeItBuildsOn_IsAskedAsTheWordIs()
    {
        File("person.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" } } }""");
        File("employee.schema.json", """{ "type": "object", "allOf": [ { "$ref": "person.schema.json" } ] }""");
        await Made("{name: \"Anna\"}", "person.schema.json");
        var person = (await Ctx.Variable.Get("form"))!.Type!;
        await Made("{name: \"Anna\"}", "employee.schema.json");
        var employee = (await Ctx.Variable.Get("form"))!.Type!;

        await Assert.That(employee.Is(person)).IsTrue();
        await Assert.That(person.Is(employee)).IsFalse();
        await Assert.That(employee.Equals(person)).IsFalse();
    }

    // ── what a field several schemas have says of null, and its default ──

    [Test]
    [Arguments("{ \"description\": \"her name\" }", true)]
    [Arguments("{ \"minLength\": 2 }", true)]
    [Arguments("{ \"type\": [\"string\", \"null\"] }", true)]
    [Arguments("{ \"type\": \"string\" }", false)]
    public async Task ANull_IsTaken_WhenOneSaysSo_AndNoneSaysNot(string mine, bool isTaken)
    {
        Homes(mine, "{ \"type\": [\"string\", \"null\"] }");
        // read by an earlier step, and it says the same
        await Made("{f: null}", "its.schema.json");

        await Made("{f: null}", "mine.schema.json");

        await Assert.That(await Text("form.count")).IsEqualTo(isTaken ? "1" : "0");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ADefault_IsAskedTheRulesOfTheFieldItEndsOn(bool isReadBefore)
    {
        Homes("{ \"minLength\": 5 }", "{ \"type\": \"string\", \"default\": \"x\" }");
        if (isReadBefore) await Made("{}", "its.schema.json");

        await FileRefusedAs("mine.schema.json", "mine.schema.json", "`f`", "default");
    }

    // ── a list of lists of a plain type ──

    [Test] // its rows are made their type when they are read, however deep; the set looks at none
    [Arguments("{name: \"list\", kind: {name: \"list\", kind: \"number\"}}", "[[\"a\"]]", "%x[0][0]%")]
    [Arguments("{name: \"list\", kind: {name: \"list\", kind: {name: \"list\", kind: \"number\"}}}", "[[[\"a\"]]]", "%x[0][0][0]%")]
    public async Task ARowInAListOfLists_IsToldWhenItIsRead(string type, string value, string row)
    {
        await Succeeds($"variable.set(Name=%x%, Value={value}, Type={type})");
        await Stops([$"output.write(Data={row})"], "number");

        await Succeeds($"variable.set(Name=%x%, Value={value.Replace("a", "7")}, Type={type})");
        await Succeeds($"variable.set(Name=%row%, Value={row})");
        await Assert.That(await Type("row")).StartsWith("number");
    }

    [Test]
    public async Task TwoListsOfLists_AreTheSame_OnlyAllTheWayIn()
    {
        async Task<global::app.type.@this> Of(string kind)
        {
            await Succeeds($"variable.set(Name=%x%, Value=[], Type={{name: \"list\", kind: {{name: \"list\", kind: \"{kind}\"}}}})");
            return (await Ctx.Variable.Get("x"))!.Type!;
        }
        var number = await Of("number");
        var text = await Of("text");

        await Assert.That(number.Equals(await Of("number"))).IsTrue();
        await Assert.That(number.Equals(text)).IsFalse();
        await Assert.That(number.Is(text)).IsFalse();
        await Assert.That(number.Is(await Of("number"))).IsTrue();
    }

    // ── schemas that combine each other ──

    // `count` schemas, each with a field that is itself and the next at once, the last with the first
    private void Ring(int count)
        => File("ring.schema.json", "{ \"$ref\": \"#/$defs/s0\", \"$defs\": { " + string.Join(", ", Enumerable.Range(0, count).Select(at =>
            $$"""
            "s{{at}}": { "type": "object", "properties": { "n{{at}}": { "type": "integer" },
                "f": { "allOf": [ { "$ref": "#/$defs/s{{at}}" }, { "$ref": "#/$defs/s{{(at + 1) % count}}" } ] } } }
            """)) + " } }");

    [Test]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(10)]
    public async Task SchemasThatCombineEachOther_AreRead(int count)
    {
        Ring(count);

        await Within(60, () => Made("{f: {n0: 1, n1: 2}}", "ring.schema.json"));

        await Is("form.f", "s0", true);
        await Is("form.f", "s1", true);
        await Is("form", "s1", false);
        await Refused("{f: {n1: \"x\"}}", "ring.schema.json");
        await HasProblem("f.n1", "type");
    }

    [Test]
    public async Task ASchemaTwiceInAnother_ThirtyDeep_IsAsked()
    {
        var defs = Enumerable.Range(0, 30).Select(at => $$"""
            "d{{at}}": { "allOf": [ { "$ref": "#/$defs/d{{at + 1}}" }, { "$ref": "#/$defs/d{{at + 1}}" } ] }
            """).Append("\"d30\": { \"type\": \"object\", \"properties\": { \"n\": { \"type\": \"integer\" } } }");
        File("deep.schema.json", "{ \"$ref\": \"#/$defs/d0\", \"$defs\": { " + string.Join(", ", defs) + " } }");

        await Within(60, () => Made("{n: 1}", "deep.schema.json"));

        await Within(60, async () =>
        {
            await Is("form", "d30", true);
            await Is("form", "text", false);
        });
    }

    [Test]
    public async Task SchemasThatCombineInAMillionWays_AreRefused()
    {
        var defs = Enumerable.Range(1, 19).Select(at => $$"""
            "q{{at}}": { "type": "object", "properties": { "a": { "$ref": "#/$defs/q{{at + 1}}" }, "b": { "$ref": "#/$defs/q{{at + 1}}" } } }
            """).Prepend("""
            "q0": { "type": "object", "properties": { "a": { "allOf": [ { "$ref": "#/$defs/q0" }, { "$ref": "#/$defs/q1" } ] }, "b": { "$ref": "#/$defs/q0" } } }
            """).Append("\"q20\": { \"type\": \"object\" }");
        File("many.schema.json", "{ \"$ref\": \"#/$defs/q0\", \"$defs\": { " + string.Join(", ", defs) + " } }");

        await Within(60, () => FileRefusedAs("many.schema.json", "many.schema.json", "too many ways"));
    }

    [Test]
    public async Task FiftySchemas_EachBuiltOnTheOneBefore_AreRead()
    {
        var defs = Enumerable.Range(1, 49).Select(at => $$"""
            "b{{at}}": { "allOf": [ { "$ref": "#/$defs/b{{at - 1}}" } ], "properties": { "n{{at}}": { "type": "integer" }, "same": { "minimum": {{at}} } } }
            """).Prepend("\"b0\": { \"type\": \"object\", \"properties\": { \"n0\": { \"type\": \"integer\" }, \"same\": { \"type\": \"integer\" } } }");
        File("tall.schema.json", "{ \"$ref\": \"#/$defs/b49\", \"$defs\": { " + string.Join(", ", defs) + " } }");

        await Within(60, () => Made("{n0: 1, n49: 2, same: 49}", "tall.schema.json"));

        await Is("form", "b0", true);
        await Refused("{same: 48}", "tall.schema.json");
        await HasProblem("same", "minimum");
    }

    [Test] // a list whose rows may be null is no list of rows that never are
    public async Task ARowThatMayBeNull_IsAsked()
    {
        File("line.schema.json", """{ "type": "object", "properties": { "n": { "type": "integer" } } }""");
        File("some.schema.json", """{ "type": "array", "items": { "type": ["integer", "null"] } }""");
        File("each.schema.json", """{ "type": "array", "items": { "type": "integer" } }""");

        await Made("[1, null, 2]", "some.schema.json");
        await Assert.That(await Text("form.count")).IsEqualTo("3");
        await Refused("[1, null, 2]", "each.schema.json");
        await HasProblem("[1]", "type");
    }
}
