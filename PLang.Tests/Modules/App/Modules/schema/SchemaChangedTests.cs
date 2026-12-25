namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, rows 45t and 45u (decision 43): `as` a schema always checks, also a value made of it and
/// then changed; and a null in what is named by its values' type.</summary>
public class SchemaChangedTests : SchemaFixture
{
    private const string Kept = "kept.schema.json";

    public SchemaChangedTests()
    {
        File(Kept, """
            { "type": "object", "additionalProperties": false, "required": ["name"],
              "properties": {
                "name": { "type": "string" },
                "age":  { "type": "integer" },
                "tags": { "type": "array", "items": { "type": "integer" } },
                "at":   { "type": "object", "additionalProperties": false, "required": ["city"],
                          "properties": { "city": { "type": "string" }, "no": { "type": "integer" } } } } }
            """);
    }

    private const string Whole = "{name: \"a\", age: 1, tags: [1], at: {city: \"c\", no: 2}}";

    private const string Caught = "; on.error(Recovery=[variable.set(Name=%key%, Value=%!error.Key%), "
        + "variable.set(Name=%problems%, Value=%!error.validation.list%)])";

    private static string As(string name, string from, string type) =>
        $"variable.set(Name=%{name}%, Value=%{from}%, Type={(type.StartsWith('{') ? type : $"\"{type}\"")})";

    // the change, the problem it is, and what the variable must still hold after the refused `as`
    public static IEnumerable<(string Change, string Field, string Rule, string Path, string? Held)> Changes() =>
    [
        ("variable.set(Name=%form.age%, Value=\"abc\")", "age", "type", "form.age", "abc"),
        ("variable.set(Name=%form.nickname%, Value=\"n\")", "nickname", "additionalProperties", "form.nickname", "n"),
        ("variable.set(Name=%form.name%, Value=null)", "name", "required", "form.name", null),
        ("list.add(ListName=%form.tags%, Value=\"x\")", "tags[1]", "type", "form.tags[1]", "x"),
        ("variable.set(Name=%form.at.no%, Value=\"abc\")", "at.no", "type", "form.at.no", "abc"),
        ("variable.set(Name=%form.at.zip%, Value=\"z\")", "at.zip", "additionalProperties", "form.at.zip", "z"),
        ("variable.set(Name=%form.at.city%, Value=null)", "at.city", "required", "form.at.city", null),
    ];

    public static IEnumerable<(string Change, string Field, string Rule, string Path, string? Held, string Target)> Cases()
        => from change in Changes()
           from target in new[] { "form", "other" }
           select (change.Change, change.Field, change.Rule, change.Path, change.Held, target);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task S45t_ChangedThenSetAsTheSchemaAgain_IsChecked(string change, string field, string rule,
        string path, string? held, string target)
    {
        await Made(Whole, Kept);
        await Succeeds(change);

        await Succeeds(As(target, "form", Kept) + Caught);

        await Assert.That(await Text("key")).IsEqualTo("ValidationError");
        await HasProblem(field, rule);
        await Assert.That(await Text(path)).IsEqualTo(held);
        if (target == "other")await Assert.That(await IsSet("other")).IsFalse();
    }

    [Test]
    public async Task S45t_SeveralChanges_AreAllTold()
    {
        await Made(Whole, Kept);
        await Succeeds(Changes().Select(change => change.Change).ToArray());

        await Succeeds(As("form", "form", Kept) + Caught);

        await Assert.That(await Text("key")).IsEqualTo("ValidationError");
        foreach (var change in Changes())
            await HasProblem(change.Field, change.Rule);
    }

    [Test]
    [Arguments("form")]
    [Arguments("other")]
    public async Task S45t_AWrongRowAddedToATypedList_IsChecked(string into)
    {
        await Made("[{id: 1}]", Orders);
        await Succeeds("list.add(ListName=%form%, Value={id: \"abc\"})");

        await Succeeds(As(into, "form", Orders) + Caught);

        await Assert.That(await Text("key")).IsEqualTo("ValidationError");
        await HasProblem("[1].id", "type");
        await Assert.That(await Text("form[1].id")).IsEqualTo("abc");
        if (into == "other") await Assert.That(await IsSet("other")).IsFalse();
    }

    // ── 45u ──

    [Test] // as in any field: the dict doesn't hold it
    public async Task S45u_ANullInADictOfNumber_IsAsNotSent()
    {
        await Made("{a: 1, b: null}", Numbers);

        await Assert.That(await Text("form.a")).IsEqualTo("1");
        await Assert.That(await Text("form.b")).IsNull();
        await Assert.That(await Text("form.count")).IsEqualTo("1");
    }

    [Test] // leaving it out would move the rows after it
    public async Task S45u_ANullRowInAFieldThatIsAListOfNumber_IsAProblem()
    {
        await Refused("{v: [1, null]}", "{name: \"dict\", schema: {v: {name: \"list\", kind: \"number\"}}}");

        await HasProblem("v[1]", "type");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    // a list that isn't a schema's isn't walked when it is set (45)

    [Test]
    public async Task S45u_APlainListOfNumber_WithANullRow_IsSet()
    {
        await Made("[1, null]", "{name: \"list\", kind: \"number\"}");

        await Assert.That(await Text("form.count")).IsEqualTo("2");
        await Assert.That(await Text("form[0]")).IsEqualTo("1");
    }

    [Test]
    public async Task S45u_APlainListOfNumber_SaysAWrongRowWhenItIsRead()
    {
        await Made("[1, \"abc\"]", "{name: \"list\", kind: \"number\"}");

        await Stops(["variable.set(Name=%n%, Value=%form[1]%); output.write(Data=%n%)"], "number");
    }
}
