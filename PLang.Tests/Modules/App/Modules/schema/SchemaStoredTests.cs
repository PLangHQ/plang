namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 5: a value kept and read back is what it was. Each row is asked of the two places a program's
/// value is written in the store's view and made again: the store (a sqlite row) and a snapshot. The llm's kept answer
/// is stage 6's row 12; a setting, a setup record and a permission hold no value of a program's schema.</summary>
public class SchemaStoredTests : SchemaRuleFixture
{
    private const string Store = "store", Snapshot = "snapshot";

    public static IEnumerable<string> Places() => [Store, Snapshot];

    /// <summary><c>%back%</c> is <c>%form%</c> kept in <paramref name="place"/> and read back, by an app that has read
    /// and held nothing. <paramref name="between"/> happens while it is kept.</summary>
    private async Task Kept(string place, Action? between = null)
    {
        if (place == Store)
        {
            var saved = await App.store.Set("kept", "value", await Ctx.Variable.Get("form"));
            await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");
            between?.Invoke();
            Another();
            var back = await App.store.Get<global::app.type.item.@this>("kept", "value");
            await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
            await Ctx.Variable.Set("back", await back.Value());
            return;
        }

        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
        between?.Invoke();
        Another();
        await App.Restore(await Ctx.Snapshot(text), Ctx);
        await Ctx.Variable.Set("back", await (await Ctx.Variable.Get("form")).Value());
    }

    [Before(Test)]
    public Task OneTestsApp() => AsOneTest();

    private void Delete(string name) => System.IO.File.Delete(At(name));

    // ── 1 ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S501_IsWhatItWas(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place);

        await Is("back", "createUser", true);
        await Is("back", "dict", true);
        await Assert.That(await Type("back")).IsEqualTo("createUser");
        await Assert.That(await Type("back.age")).StartsWith("number");
    }

    // ── 2 ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S502_AFieldNotSent_IsEmpty_AndAMisspeltOneStops(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place);

        await ReadsEmpty("back.phone");
        await Stops(["output.write(Data=%back.phnoe%)"], "phnoe");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S502_AWrongWrite_IsTheError_AsBeforeItWasKept(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place);

        await Stops(["variable.set(Name=%back.age%, Value=12)"], "age");
        await Assert.That(await Text("back.age")).IsNotEqualTo("12");
    }

    // ── 3 ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S503_AListOfOrders_ComesBackAsOne(string place)
    {
        await Made("[{id: 1}]", Orders);

        await Kept(place);

        await Assert.That(await Type("back")).IsEqualTo("list<order>");
        await Assert.That(await Type("back[0]")).IsEqualTo("order");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S503_ADictOfNumber_ComesBackAsOne(string place)
    {
        await Made("{a: \"1\"}", Numbers);

        await Kept(place);

        await Assert.That(await Type("back")).IsEqualTo("dict<number>");
        await Assert.That(await Type("back.a")).StartsWith("number");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S503_TheShortForm_AndATypeInsideIt_ComeBack(string place)
    {
        await Made("{n: \"1\", o: {street: \"x\"}}", "{name: \"dict\", schema: {n: \"number\", o: {name: \"dict\", schema: {street: \"text\"}}}}");

        await Kept(place);

        await Assert.That(await Type("back.n")).StartsWith("number");
        await Assert.That(await Text("back.o.street")).IsEqualTo("x");
        await Stops(["output.write(Data=%back.o.stret%)"], "stret");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S503_ASchemaInsideASchema_ComesBackAllTheWayIn(string place)
    {
        File("home.schema.json", """{ "type": "object", "properties": { "street": { "type": "string" }, "no": { "type": "integer" } } }""");
        File("person.schema.json", """{ "type": "object", "properties": { "home": { "$ref": "home.schema.json" } } }""");
        await Made("{home: {street: \"x\"}}", "person.schema.json");

        await Kept(place);

        await Is("back.home", "home", true);
        await ReadsEmpty("back.home.no");
    }

    // ── 4 ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S504_ReadingItBack_AndIs_DoNotOpenTheFile(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place, between: () => Delete("createUser.schema.json"));

        await Is("back", "createUser", true);
        await Assert.That(await Type("back")).IsEqualTo("createUser");
    }

    // ── 5 ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S505_TheFileGone_AFieldThatIsThere_IsRead_AndOneThatIsnt_NamesTheFile(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place, between: () => Delete("createUser.schema.json"));

        await Assert.That(await Text("back.name")).IsNotNull();
        await Stops(["output.write(Data=%back.phone%)"], "createUser.schema.json");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S505_TheFileGone_AWrite_NamesTheFile(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place, between: () => Delete("createUser.schema.json"));

        await Stops(["variable.set(Name=%back.age%, Value=42)"], "createUser.schema.json");
    }

    // ── 6 ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S506_TheFileChanged_TheValueIsAsItWas_AndValidatingItStops(string place)
    {
        File("age.schema.json", """{ "type": "object", "properties": { "age": { "type": "integer" } } }""");
        await Made("{age: 12}", "age.schema.json");

        await Kept(place, between: () => File("age.schema.json",
            """{ "type": "object", "properties": { "age": { "type": "integer", "minimum": 18 } } }"""));

        await Assert.That(await Text("back.age")).IsEqualTo("12");
        await Stops(["variable.set(Name=%x%, Value=%back%, Type=\"age.schema.json\")"], "age");
    }

    // ── 13 (92): the fields of the parts that applied ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S513_AFieldOfThePartThatApplied_ReadsEmpty_AndOneOfTheOtherStops(string place)
    {
        File("address.schema.json", """
            { "type": "object", "properties": { "country": { "type": "string" } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string" } } },
              "else": { "properties": { "region": { "type": "string" } } } }
            """);
        await Made("{country: \"US\"}", "address.schema.json");

        await Kept(place);

        await ReadsEmpty("back.state");
        await Stops(["output.write(Data=%back.region%)"], "region");
    }

    // ── 7 ──

    private void Staff()
    {
        File("person.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" } } }""");
        File("employee.schema.json", """
            { "type": "object", "allOf": [ { "$ref": "person.schema.json" } ], "properties": { "salary": { "type": "integer" } } }
            """);
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S507_AnEmployeeKept_IsAPerson(string place)
    {
        Staff();
        await Made("{name: \"Anna\", salary: 1}", "employee.schema.json");

        await Kept(place);

        await Is("back", "person", true);
        await Is("back", "employee", true);
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S507_ItsFileGone_AskingForTheParent_NamesIt(string place)
    {
        Staff();
        await Made("{name: \"Anna\", salary: 1}", "employee.schema.json");

        await Kept(place, between: () => Delete("employee.schema.json"));

        await Stops(["condition.if(Left=%back%, Operator=\"is\", Right=\"person\") { variable.set(Name=%x%, Value=1) }"],
            "employee.schema.json");
    }
}
