namespace PLang.Tests.App.Modules.schema;

/// <summary>schema test.md row 37 (221): a schema that names itself through a field, with many parts in each other at
/// each level, and a deep value: each is inside its limit, together they could end the process. It never does (223).</summary>
public class SchemaSelfTests : SchemaFixture
{
    private const string Set = "variable.set(Name=%form%, Value=%request%, Type=\"node.schema.json\")";

    private static string Wrapped(string part, string inner) => part switch
    {
        "not" => $$"""{"not":{{inner}}}""",
        "if" => $$"""{"if":{{inner}},"then":{} }""",
        "anyOf" => $$"""{"anyOf":[{{inner}}]}""",
        _ => $$"""{"allOf":[{{inner}}]}""",
    };

    // `node.schema.json`: an object whose `next` is the schema itself, in `times` parts one in another
    private void Node(string part, int times)
    {
        var next = """{"$ref":"node.schema.json"}""";
        for (var i = 0; i < times; i++) next = Wrapped(part, next);
        File("node.schema.json", "{\"type\":\"object\",\"properties\":{\"next\":" + next + "}}");
    }

    // `deep` of `next` in one another, the innermost `bottom`
    private static string Value(int deep, string bottom = "{}")
        => string.Concat(Enumerable.Repeat("{\"next\":", deep)) + bottom + new string('}', deep);

    // ── many at each level, a value 58 deep: the process never ends ──

    [Test, Explicit]
    public async Task S837_Deep_Inside()
    {
        var part = System.Environment.GetEnvironmentVariable(Case)!;
        // `anyOf` and `allOf` are two json levels each, and a file nested much over 60 isn't read at all
        Node(part, part is "anyOf" or "allOf" ? 30 : 55);
        await Ctx.Variable.Set("request", Value(58));

        var result = await Run(Set + "; on.error(Recovery=[variable.set(Name=%caught%, Value=%!error.message%)])");

        await Assert.That(result.Success).IsTrue().Because($"`on error` catches it: {Why(result)}");
        var refused = await IsSet("caught");
        // many `allOf` are one schema once read: the value is taken. For the others it is checked (and it fits), or
        // refused as nested too deep, by how much stack the machine has
        if (part == "allOf") await Assert.That(refused).IsFalse().Because($"caught: {await Held("caught")}");
        if (refused) await Assert.That(await Held("caught")).Contains("deep");
        else await Assert.That(await IsSet("form")).IsTrue();
    }

    [Test]
    [Arguments("not")]
    [Arguments("if")]
    [Arguments("anyOf")]
    [Arguments("allOf")]
    public Task S837_ASchemaAndAValueDeepTogether_NeverEndsTheProcess(string part)
        => Alone<SchemaSelfTests>(nameof(S837_Deep_Inside), memory: 1L << 31, which: part);

    // ── stage 8, row 39 (229): the refusal comes soon. The error passes thousands of methods, and takes a minute to
    // pass them unless its trace is started over on the way ──

    [Test, Explicit]
    public async Task S839_Soon_Inside()
    {
        Node("not", 45);
        await Ctx.Variable.Set("request", Value(58));

        var bytes = System.GC.GetTotalAllocatedBytes(true);
        var result = await Run(Set + "; on.error(Recovery=[variable.set(Name=%caught%, Value=%!error.message%)])");
        var allocated = System.GC.GetTotalAllocatedBytes(true) - bytes;

        await Assert.That(result.Success).IsTrue().Because($"`on error` catches it: {Why(result)}");
        await Assert.That(await IsSet("caught")).IsTrue().Because("out of stack, so it is refused");
        await Assert.That(await Held("caught")).Contains("deep");
        // the step allocates 25 MB when the trace starts over, 8,600 MB when it is copied at each method: bytes, which
        // don't move with the load as the time does (1 to 5 s against 25 to 45 s)
        await Assert.That(allocated).IsLessThan(500_000_000L);
    }

    [Test]
    public Task S839_TheRefusal_ComesSoon() => Alone<SchemaSelfTests>(nameof(S839_Soon_Inside), memory: 1L << 31);

    // ── beside it, 5 at each level and a value 20 deep: checked as any other ──

    [Test]
    [Arguments("not")]
    [Arguments("if")]
    [Arguments("anyOf")]
    [Arguments("allOf")]
    public async Task S837_ASmallOne_TakesWhatFits(string part)
    {
        Node(part, 5);
        await Ctx.Variable.Set("request", Value(20));

        await Succeeds(Set);
    }

    // what does not fit: 19 levels under an odd count of `not`; a number at the bottom under `anyOf` and `allOf`.
    // An `if` with an empty `then` takes everything, so it has nothing to refuse.
    [Test]
    [Arguments("not", 19, "{}")]
    [Arguments("anyOf", 20, "5")]
    [Arguments("allOf", 20, "5")]
    public async Task S837_ASmallOne_RefusesWhatDoesNot(string part, int deep, string bottom)
    {
        Node(part, 5);
        await Ctx.Variable.Set("request", Value(deep, bottom));

        var result = await Run(Set);

        await Assert.That(result.Success).IsFalse().Because("it doesn't fit");
        await Assert.That(result.Error!.Message).DoesNotContain("deep");
    }
}
