namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 2, rows 16a-16d (decision 46): a schema that builds on another is also that one.</summary>
public class SchemaBuildsOnTests : SchemaRuleFixture
{
    private const string Person = "person.schema.json";
    private const string Employee = "employee.schema.json";
    private const string Anna = "{name: \"Anna\", salary: \"100\"}";

    public SchemaBuildsOnTests()
    {
        File(Person, """
            { "type": "object", "required": ["name"],
              "properties": { "name": { "type": "string", "minLength": 2 }, "country": { "type": "string", "default": "IS" } } }
            """);
        File(Employee, """
            { "type": "object", "allOf": [ { "$ref": "person.schema.json" } ], "required": ["salary"],
              "properties": { "salary": { "type": "integer" }, "country": { "type": "string", "default": "DK" } } }
            """);
        File("manager.schema.json", """
            { "type": "object", "allOf": [ { "$ref": "employee.schema.json" } ], "properties": { "team": { "type": "string" } } }
            """);
    }

    // ── 16a ──

    [Test]
    public async Task S216a_HasBothSchemasFields_AndTheNearestDefault()
    {
        await Made(Anna, Employee);

        await Assert.That(await Text("form.name")).IsEqualTo("Anna");
        await Assert.That(await Type("form.salary")).StartsWith("number");
        await Assert.That(await Text("form.country")).IsEqualTo("DK");
    }

    [Test]
    [Arguments("{name: \"A\", salary: 1}", "name", "minLength")]
    [Arguments("{salary: 1}", "name", "required")]
    [Arguments("{name: \"Anna\"}", "salary", "required")]
    public async Task S216a_KeepsBothSchemasRules(string value, string field, string rule)
    {
        await Refused(value, Employee);

        await HasProblem(field, rule);
    }

    [Test]
    public async Task S216a_IsBoth_AndItsTypeIsItsOwn()
    {
        await Made(Anna, Employee);

        await Is("form", "employee", true);
        await Is("form", "person", true);
        await Assert.That(await Type("form")).IsEqualTo("employee");
    }

    [Test] // all the way up
    public async Task S216a_AThirdThatBuildsOnIt_IsThemAll()
    {
        await Made(Anna, "manager.schema.json");

        await Is("form", "manager", true);
        await Is("form", "employee", true);
        await Is("form", "person", true);
    }

    [Test] // mine: a named $defs is one too
    public async Task S216a_ADefsItBuildsOn_IsOne()
    {
        File(Rule, """
            { "type": "object", "allOf": [ { "$ref": "#/$defs/badge" } ],
              "$defs": { "badge": { "type": "object", "properties": { "no": { "type": "integer" } } } } }
            """);

        await Made("{no: 1}", Rule);

        await Is("form", "badge", true);
    }

    // ── 16b ──

    [Test]
    public async Task S216b_APerson_IsNoEmployee()
    {
        await Made("{name: \"Anna\"}", Person);

        await Is("form", "person", true);
        await Is("form", "employee", false);
    }

    [Test]
    public async Task S216b_TheSameFields_WithoutBuildingOnIt_IsNotOne()
    {
        File("twin.schema.json", """
            { "type": "object", "required": ["name"],
              "properties": { "name": { "type": "string", "minLength": 2 }, "country": { "type": "string", "default": "IS" } } }
            """);

        await Made("{name: \"Anna\"}", "twin.schema.json");

        await Is("form", "twin", true);
        await Is("form", "person", false);
    }

    [Test] // a `then` is only what more is asked of the value, not what it is (46)
    [Arguments("\"if\": { \"required\": [\"name\"] }, \"then\": { \"$ref\": \"person.schema.json\" }", false)]
    // a choice the value fits is one of what it is (9, 97)
    [Arguments("\"anyOf\": [ { \"$ref\": \"person.schema.json\" } ]", true)]
    [Arguments("\"oneOf\": [ { \"$ref\": \"person.schema.json\" } ]", true)]
    public async Task S216b_APartThatOnlyApplied_IsNotBuiltOn(string part, bool isPerson)
    {
        File(Rule, "{ \"type\": \"object\", \"properties\": { \"name\": { \"type\": \"string\" } }, " + part + " }");

        await Made("{name: \"Anna\"}", Rule);

        await Is("form", "rule", true);
        await Is("form", "person", isPerson);
        // the `then` applies: only it refuses a short name
        if (part.StartsWith("\"if\"")) await Stops(Make("{name: \"A\"}", Rule), "name");
    }

    // ── 16c ──

    private void TwoParents()
    {
        File("short.schema.json", """{ "type": "object", "properties": { "code": { "type": "string", "maxLength": 5 } } }""");
        File("long.schema.json", """{ "type": "object", "properties": { "code": { "type": "string", "minLength": 3 } } }""");
        File("both.schema.json", """{ "type": "object", "allOf": [ { "$ref": "short.schema.json" }, { "$ref": "long.schema.json" } ] }""");
    }

    [Test]
    public async Task S216c_WithTwoParents_IsEach()
    {
        TwoParents();

        await Made("{code: \"abcd\"}", "both.schema.json");

        await Is("form", "both", true);
        await Is("form", "short", true);
        await Is("form", "long", true);
    }

    [Test]
    [Arguments("abcdefg", "maxLength")]
    [Arguments("ab", "minLength")]
    public async Task S216c_AFieldInBoth_KeepsBothRules(string code, string rule)
    {
        TwoParents();

        await Refused($"{{code: \"{code}\"}}", "both.schema.json");

        await HasProblem("code", rule);
    }

    // The file is refused, the type itself being known: the step stops, naming each word
    private async Task RefusedOverTheFile(string file, params string[] words)
    {
        var result = await Run(Make("{serial: 1}", file));

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsNotEqualTo("UnknownType").Because(result.Error.Message);
        foreach (var word in words)
            await Assert.That(result.Error.Message).Contains(word);
    }

    [Test]
    public async Task S216c_TypesThatCantBothHold_AreAnErrorInTheFile()
    {
        File("texted.schema.json", """{ "type": "object", "properties": { "serial": { "type": "string" } } }""");
        File("numbered.schema.json", """{ "type": "object", "properties": { "serial": { "type": "integer" } } }""");
        File(Rule, """{ "type": "object", "allOf": [ { "$ref": "texted.schema.json" }, { "$ref": "numbered.schema.json" } ] }""");

        await RefusedOverTheFile(Rule, "serial");
    }

    [Test]
    public async Task S216c_TwoFilesThatBuildOnEachOther_AreAnErrorInTheFile()
    {
        File("first.schema.json", """{ "type": "object", "allOf": [ { "$ref": "second.schema.json" } ] }""");
        File("second.schema.json", """{ "type": "object", "allOf": [ { "$ref": "first.schema.json" } ] }""");

        await Within(10, () => RefusedOverTheFile("first.schema.json", "second.schema.json"));
    }

    // ── 16d ──

    [Test]
    public async Task S216d_AsTheParent_MakesOneWithoutTheRest_AndTheFirstIsAsItWas()
    {
        await Made(Anna, Employee);

        await Succeeds($"variable.set(Name=%p%, Value=%form%, Type=\"{Person}\")");

        await Assert.That(await Type("p")).IsEqualTo("person");
        await Assert.That(await Text("p.name")).IsEqualTo("Anna");
        await Assert.That(await Text("p.country")).IsEqualTo("DK");
        await Assert.That(await Text("p.count")).IsEqualTo("2");
        await Assert.That(await Type("form")).IsEqualTo("employee");
        await Assert.That(await Text("form.salary")).IsEqualTo("100");
    }

    [Test] // asking changes nothing
    public async Task S216d_Is_LeavesItAsItWas()
    {
        await Made(Anna, Employee);

        await Is("form", "person", true);

        await Assert.That(await Type("form")).IsEqualTo("employee");
        await Assert.That(await Text("form.salary")).IsEqualTo("100");
    }
}
