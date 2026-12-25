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
}
