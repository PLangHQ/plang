namespace PLang.Tests.App.Modules.schema;

/// <summary>Closed (<c>"additionalProperties": false</c>) is about a type's own names: it has no other, and what the file asks
/// about inside its fields and rows is kept there as in an open one.</summary>
public class SchemaClosedTests : SchemaFixture
{
    private const string Rule = "rule.schema.json";

    private static string Object(string fields, string words = "")
        => "{ \"type\": \"object\", \"properties\": { " + fields + " }" + words + " }";

    private const string Closed = ", \"additionalProperties\": false";

    // `{path: {properties: …}}` down to `m`, asked of a value
    private static string Asks(string inside) => "{ \"properties\": { " + inside + " } }";

    private const string M = "\"m\": { \"const\": \"1\" }";

    [Test]
    [Arguments("not")]
    [Arguments("if")]
    public async Task WhatIsAskedInsideAFieldOfIt_IsKept(string word)
    {
        File(Rule, Object($"\"b\": {Object("\"x\": { \"type\": \"string\" }")}",
            $"{Closed}, \"{word}\": {Asks($"\"b\": {Asks(M)[..^2]}, \"required\": [\"m\"] }}")[..^2]}, \"required\": [\"b\"] }}"
            + (word == "if" ? ", \"then\": { \"properties\": { \"b\": { } } }" : "")));

        await Made("{b: {x: \"a\", m: \"2\"}}", Rule);

        await Assert.That(await Text("form.b.m")).IsEqualTo("2");
    }

    [Test] // the closed one is a field, or a row, of an open file, and of a closed one
    [Arguments("")]
    [Arguments(Closed)]
    public async Task TheClosedOneIsAField_OrARow(string top)
    {
        var closed = Object($"\"c\": {Object("\"x\": { \"type\": \"string\" }")}", Closed);
        var asks = Asks($"\"c\": {Asks(M)}");
        File(Rule, Object($"\"a\": {closed}, \"rows\": {{ \"type\": \"array\", \"items\": {closed} }}, \"k\": {{ \"type\": \"string\" }}",
            $"{top}, \"if\": {Asks($"\"a\": {asks}, \"rows\": {{ \"items\": {asks} }}")}, \"then\": {{ \"required\": [\"k\"] }}"));

        await Made("{a: {c: {x: \"1\", m: \"2\"}}, rows: [{c: {x: \"1\", m: \"2\"}}]}", Rule);

        await Assert.That(await Text("form.a.c.m")).IsEqualTo("2");
        await Assert.That(await Text("form.rows[0].c.m")).IsEqualTo("2");
    }

    [Test] // it gets no name added by what is asked, and refuses it as before
    public async Task ItsOwnNames_StayItsOwn()
    {
        File(Rule, Object($"\"b\": {Object("\"x\": { \"type\": \"string\" }", Closed)}",
            $"{Closed}, \"not\": {{ \"properties\": {{ \"b\": {{ \"properties\": {{ {M} }}, \"required\": [\"m\"] }} }}, \"required\": [\"b\"] }}"));

        await Made("{b: {x: \"a\"}}", Rule);
        await Stops(Make("{b: {x: \"a\", m: \"2\"}}", Rule), "b.m");
        await Stops(Make("{b: {x: \"a\"}, z: \"2\"}", Rule), "z");
    }

    [Test] // what an `if` asks about a field that is wrong has no answer: neither its `then` nor its `else` is told of
    [Arguments("then", "1")]
    [Arguments("else", "9")]
    public async Task AWrite_ThatIsWrongWhereTheIfAsks_IsToldOnce(string word, string n)
    {
        File(Rule, Object($"\"a\": {Object("\"n\": { \"type\": \"number\" }, \"q\": { \"type\": \"number\" }")}",
            ", \"if\": { \"properties\": { \"a\": { \"properties\": { \"n\": { \"const\": 9 } }, \"required\": [\"n\"] } }, \"required\": [\"a\"] }, \""
            + word + "\": { \"properties\": { \"a\": { \"properties\": { \"q\": { \"maximum\": 10 } } } } }"));
        await Made($"{{a: {{n: {n}, q: 1}}}}", Rule);

        var refused = await Run("variable.set(Name=%form.a%, Value={n: \"x\", q: 50})");

        await Assert.That(refused.Error!.Message).Contains("a.n");
        await Assert.That(refused.Error.Message).DoesNotContain("a.q");
        // where the `if` has an answer the part does apply: `then` where `n` is 9, `else` where it isn't
        await Stops(Make($"{{a: {{n: {(word == "then" ? "9" : "1")}, q: 50}}}}", Rule), "q");
    }

    [Test] // a part that doesn't apply closes the field: what no part names is left out, as `as` does; what one names is refused
    public async Task AWrite_IsJudgedByThePartsThatApply()
    {
        File(Rule, Object($"\"k\": {{ \"type\": \"string\" }}, \"a\": {Object("\"q\": { \"type\": \"string\" }")}",
            ", \"if\": { \"properties\": { \"k\": { \"const\": \"1\" } }, \"required\": [\"k\"] }, \"then\": { \"properties\": { \"a\": "
            + Object("\"q\": { \"type\": \"string\" }", Closed) + " } }"));
        await Made("{k: \"2\"}", Rule);

        await Succeeds("variable.set(Name=%form.a%, Value={q: \"1\", p: \"2\"})");

        await Assert.That(await Text("form.a.q")).IsEqualTo("1");
        await Stops(["output.write(Data=%form.a.p%)"], "p");
        await Succeeds("variable.set(Name=%form.k%, Value=\"1\")");
        await Stops(["variable.set(Name=%form.a%, Value={q: \"1\", p: \"2\"})"], "a.p");
    }
}
