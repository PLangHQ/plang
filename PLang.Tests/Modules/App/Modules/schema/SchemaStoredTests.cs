namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 5: a value kept and read back is what it was. Each row is asked of the two places a program's
/// value is written in the store's view and made again: the store (a sqlite row) and a snapshot. The llm's kept answer
/// is stage 6's row 12; a setting, a setup record and a permission hold no value of a program's schema.</summary>
public class SchemaStoredTests : SchemaRuleFixture
{
    private const string Store = "store", Snapshot = "snapshot";

    public static IEnumerable<string> Places() => [Store, Snapshot];

    /// <summary><c>%back%</c> is <c>%form%</c> kept in <paramref name="place"/> and read back, by an app that has read
    /// and held nothing. <paramref name="between"/> happens while it is kept. Handed on as it was read back, its content
    /// unread, when <paramref name="isUnread"/>.</summary>
    private async Task Kept(string place, Action? between = null, bool isUnread = false)
    {
        if (place == Store)
        {
            var saved = await App.store.Set("kept", "value", await Ctx.Variable.Get("form"));
            await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");
            between?.Invoke();
            Another();
            var back = await App.store.Get<global::app.type.item.@this>("kept", "value");
            await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
            await Ctx.Variable.Set("back", isUnread ? Unread(back) : await back.Value());
            return;
        }

        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
        between?.Invoke();
        Another();
        await App.Restore(await Ctx.Snapshot(text), Ctx);
        var form = await Ctx.Variable.Get("form");
        await Ctx.Variable.Set("back", isUnread ? Unread(form) : await form.Value());
    }

    // the error of reading it says the name it is asked by
    private global::app.data.@this Unread(global::app.data.@this data)
        => new("back", data.Peek() as global::app.type.item.@this, context: Ctx);

    [Before(Test)]
    public Task OneTestsApp() => AsOneTest();

    private void Delete(string name) => System.IO.File.Delete(At(name));

    // createUser with an age that has a least (test.md's from stage 2)
    private void Adults()
        => File("createUser.schema.json", User.Replace("\"age\":   { \"type\": \"integer\" }", "\"age\": { \"type\": \"integer\", \"minimum\": 18 }"));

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
        Adults();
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

    // ── 13 (92, 115): the fields a `then` or an `else` names ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S513_AFieldAThenOrAnElseNames_ReadsEmpty_WhicheverApplied(string place)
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
        await ReadsEmpty("back.region");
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

    // ── 19 (123): a sender's dict that looks like plang's own row is that dict after a snapshot ──

    private static readonly string[] RowShapes =
    [
        """{"type":{"name":"number"},"value":"42"}""",
        """{"type":{"name":"dict","schema":{"a":"number"}},"value":{"a":"1"}}""",
        """{"type":{"name":"goal"},"value":"/Secret.goal"}""",
    ];

    // 127: `@schema` is plang's marker: such a body is refused where it's read, and the run is still resumed
    [Test]
    [Arguments("""{"@schema":"data","type":{"name":"number"},"value":"42"}""")]
    [Arguments("""{"f":{"@schema":"data","type":{"name":"number"},"value":"42"}}""")]
    [Arguments("""[{"@schema":"data","type":{"name":"number"},"value":"42"}]""")]
    public async Task S519_ABodyWithPlangsMarker_IsRefusedWhereItsRead_AndTheRunIsStillResumed(string body)
    {
        File("body.json", body);
        await Succeeds("variable.set(Name=%kept%, Value=\"here\")", "file.read(Path=\"body.json\"); variable.set(Name=%form%, Value=%!data%)");
        var navigate = body.StartsWith("[") ? "variable.set(Name=%x%, Value=%form[0]%)" : "variable.set(Name=%x%, Value=%form.f%)";

        var before = await Run(navigate);
        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
        Another();
        await App.Restore(await Ctx.Snapshot(text), Ctx);

        await Assert.That(before.Success).IsFalse();
        await Assert.That(before.Error!.ToString()).Contains("@schema");
        await Assert.That(await Text("kept")).IsEqualTo("here");
        var after = await Run(navigate);
        await Assert.That(after.Success).IsFalse();
        await Assert.That(after.Error!.ToString()).Contains("@schema");
    }

    public static IEnumerable<(string shape, string stands)> Lookalikes() =>
        from shape in RowShapes from stands in new[] { "alone", "a field", "a row" } select (shape, stands);

    [Test]
    [MethodDataSource(nameof(Lookalikes))]
    public async Task S519_ADictThatLooksLikeARow_IsThatDict_AfterASnapshot(string shape, string stands)
    {
        // the body is the shape itself; it's read, then put where it stands by a write, so that row 20 has no part
        File("body.json", shape);
        await Succeeds("file.read(Path=\"body.json\"); variable.set(Name=%sent%, Value=%!data%)",
            "variable.set(Name=%read%, Value=%sent.value%)");
        switch (stands)
        {
            case "a field": await Succeeds("variable.set(Name=%form%, Value={f: 0})", "variable.set(Name=%form.f%, Value=%sent%)"); break;
            case "a row": await Succeeds("variable.set(Name=%form%, Value=[])", "list.add(ListName=%form%, Value=%sent%)"); break;
            default: await Succeeds("variable.set(Name=%form%, Value=%sent%)"); break;
        }
        await Succeeds("variable.set(Name=%before%, Value=\"%form%\")");
        var goals = App.goal.list.Items(Ctx).Count();

        await Kept(Snapshot);

        await Succeeds("variable.set(Name=%after%, Value=\"%back%\")");
        await Assert.That(await Text("after")).IsEqualTo(await Text("before"));
        await Assert.That(await Type("back")).StartsWith(stands == "a row" ? "list" : "dict");
        var inside = stands switch { "a field" => "back.f", "a row" => "back[0]", _ => "back" };
        await Assert.That(await Type(inside)).StartsWith("dict");
        await Assert.That(App.goal.list.Items(Ctx).Count()).IsEqualTo(goals);
    }

    // ── 21 (123): a kept type opens a file only if it was read before, or may be read without asking ──

    [Test]
    public async Task S521_AKeptTypeWhoseFileWouldHaveToBeAskedFor_IsNotOpened()
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(folder);
        var outside = System.IO.Path.Combine(folder, "u.schema.json");
        try
        {
            System.IO.File.WriteAllText(outside, User);
            File("u.schema.json", User);
            await Made($"{{{Sent}}}", "u.schema.json");
            // a snapshot anyone could have written: the same, naming a file outside the app's folder
            var text = await App.Snapshot(Ctx).Saved().Text(Ctx);
            await Assert.That(text).Contains("/u.schema.json");
            text = text.Replace("/u.schema.json", "/" + outside);
            Another();
            await App.Restore(await Ctx.Snapshot(text), Ctx);
            Listen();

            var result = await Run("output.write(Data=%form.phone%)");

            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.Error!.Message).Contains("u.schema.json").And.Contains("read");
            await Assert.That(result.Error.Key).IsNotEqualTo("PermissionDenied");
            await Assert.That(Output).DoesNotContain("u.schema.json");

            // once the program has read it, it is known as any other
            await App.Give(global::app.type.item.path.@this.Resolve("/" + outside, Ctx), global::app.type.item.path.verb.read);
            await Succeeds($"variable.set(Name=%other%, Value={{{Sent}}}, Type=\"/{outside}\")");
            await ReadsEmpty("form.phone");
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    // ── 22 (123): a row that isn't of its list's type is not read back as one ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S522_ARowThatStoppedBeingAnOrder_IsNotReadBackAsOne(string place)
    {
        await Made("[{id: 1}]", Orders);
        await Succeeds("variable.set(Name=%plain%, Value={id: \"x\"})");
        // a change nobody checks: the list's own add
        var list = (global::app.type.item.list.@this)(await (await Ctx.Variable.Get("form")).Value())!;
        var plain = (global::app.type.item.@this)(await (await Ctx.Variable.Get("plain")).Value())!;
        await Ctx.Variable.Set("form", list.Add(plain));
        await Is("form[1]", "order", false);

        await Kept(place);

        await Is("back[0]", "order", true);
        await Is("back[1]", "order", false);
        await Assert.That(await Text("back[1].id")).IsEqualTo("x");
    }

    // ── 23 (123): one file, one type, also after the file changed; `as` always checks ──

    [Test]
    public async Task S523_MadeBeforeTheFileChanged_AndAfter_AreOfOneType_AndAsChecksTheNewFile()
    {
        File("age.schema.json", """{ "type": "object", "properties": { "age": { "type": "integer" } } }""");
        await Succeeds("variable.set(Name=%old%, Value={age: 12}, Type=\"age.schema.json\")");
        File("age.schema.json", """{ "type": "object", "properties": { "age": { "type": "integer", "minimum": 18 } } }""");

        await Succeeds("variable.set(Name=%new%, Value={age: 20}, Type=\"age.schema.json\")",
            "variable.set(Name=%same%, Value=false)",
            "condition.if(Left=%old!type%, Operator=\"==\", Right=%new!type%) { variable.set(Name=%same%, Value=true) }");

        await Assert.That(await Text("same")).IsEqualTo("true");
        await Assert.That(await Text("old.age")).IsEqualTo("12");
        await Stops(["variable.set(Name=%x%, Value=%old%, Type=\"age.schema.json\")"], "age");
    }

    // ── 24 (130, 141): a body no reader of plang's can read, never read, is saved as it came ──

    public static IEnumerable<(string place, string body)> Unreadable() =>
        from place in Places()
        // no json at all, and good json nested deeper than plang's readers read
        from body in new[] { "{\"name\": ", new string('[', 100) + new string(']', 100) }
        select (place, body);

    [Test]
    [MethodDataSource(nameof(Unreadable))]
    public async Task S524_ABodyThatCantBeRead_NeverRead_IsSaved_AndReadsAsBefore(string place, string body)
    {
        global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(
            new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json")
            });
        const string ask = "http.request(Url=\"https://service.example/ask\")";
        await Succeeds("variable.set(Name=%rest%, Value=\"here\")",
            ask + "; variable.set(Name=%form%, Value=%!data%)",
            ask + "; variable.set(Name=%other%, Value=%!data%)");
        // the error of reading it, seen on a second one so that %form% is saved unread
        var before = await Run("variable.set(Name=%x%, Value=%other.name%)");
        await Assert.That(before.Success).IsFalse();
        await Succeeds("variable.set(Name=%other%, Value=0)");

        await Kept(place, isUnread: true);

        var after = await Run("variable.set(Name=%x%, Value=%back.name%)");
        await Assert.That(after.Success).IsFalse();
        await Assert.That(after.Error!.Key).IsEqualTo(before.Error!.Key);
        await Assert.That(after.Error.Message).IsEqualTo(before.Error.Message.Replace("other", "back"));
        if (place == Snapshot) await Assert.That(await Text("rest")).IsEqualTo("here");
    }

    // ── 14 (122): the first thing done with a kept value is a write ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S514_FirstAWrite_BelowTheLeast_IsRefused(string place)
    {
        Adults();
        await Made($"{{{Sent}, \"age\": 20}}");

        await Kept(place);

        await Stops(["variable.set(Name=%back.age%, Value=12)"], "age");
        await Assert.That(await Text("back.age")).IsEqualTo("20");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S514_FirstAWrite_OfANameTheFileDoesntHave_IsRefused(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place);

        await Stops(["variable.set(Name=%back.nope%, Value=1)"], "nope");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S514_FirstARow_IntoAListInside_IsChecked(string place)
    {
        await Made("{id: 1, items: [{count: 1}]}", "order.schema.json");

        await Kept(place);

        await Stops(["list.add(ListName=%back.items%, Value={name: \"a\"})"], "count");
        await Succeeds("list.add(ListName=%back.items%, Value={count: \"2\"})");
        await Assert.That(await Text("back.items.count")).IsEqualTo("2");
        await Assert.That(await Type("back.items[1].count")).StartsWith("number");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S514_FirstARow_IntoAKeptListOfOrders_IsChecked(string place)
    {
        await Made("[{id: 1}]", Orders);

        await Kept(place);

        await Stops(["list.add(ListName=%back%, Value={id: \"x\"})"], "id");
        await Succeeds("list.add(ListName=%back%, Value={id: \"2\"})");
        await Assert.That(await Type("back[1]")).IsEqualTo("order");
    }

    // a file whose fields are only under a `then`, or an `anyOf`
    private const string UnderThen = """
        { "type": "object", "if": { "properties": { "n": { "const": 1 } } }, "then": { "properties": { "n": { "type": "integer" } } } }
        """;

    private const string UnderAnyOf = """
        { "type": "object", "anyOf": [ { "properties": { "n": { "type": "integer" } }, "required": ["n"] },
                                       { "properties": { "s": { "type": "string" } }, "required": ["s"] } ] }
        """;

    public static IEnumerable<(string place, string file, string write, string names)> FirstWrites() =>
        from place in Places()
        from file in new[] { UnderThen, UnderAnyOf }
        from write in new[] { ("variable.set(Name=%back.n%, Value=\"x\")", "n"), ("variable.set(Name=%back.nope%, Value=1)", "nope") }
        select (place, file, write.Item1, write.Item2);

    [Test]
    [MethodDataSource(nameof(FirstWrites))]
    public async Task S514_FirstAWrite_WhereOnlyAPartSaysFields_IsChecked(string place, string file, string write, string names)
    {
        File("under.schema.json", file);
        await Made("{n: 1}", "under.schema.json");

        await Kept(place);

        await Stops([write], names);
        await Assert.That(await Text("back.n")).IsEqualTo("1");
    }

    // ── 15 (122): a kept value and a fresh one of one file are of one type ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S515_AKeptOne_AndAFreshOne_AreOfOneType(string place)
    {
        await Made($"{{{Sent}}}");
        await Kept(place);
        await Goal("Show", "variable.set(Name=%seen%, Value=%user!type%)");

        await Succeeds($"variable.set(Name=%fresh%, Value={{{Sent}}}, Type=\"createUser.schema.json\")",
            "variable.set(Name=%same%, Value=false)",
            "condition.if(Left=%back!type%, Operator=\"==\", Right=%fresh!type%) { variable.set(Name=%same%, Value=true) }",
            $"variable.set(Name=%users%, Value=[], Type={Users})",
            "list.add(ListName=%users%, Value=%back%)",
            "goal.call(Name=\"Show\", Parameter=[{user: %back%}])");

        await Assert.That(await Text("same")).IsEqualTo("true");
        await Assert.That(await Type("users[0]")).IsEqualTo("createUser");
        await Assert.That(await Text("users[0].name")).IsEqualTo("Jon");
        await Assert.That(await Text("seen")).IsEqualTo("createUser");
    }

    // ── 16 (122): a list names its file once ──

    private const int Rows = 10_000;

    // the snapshot's text while %form% is `Rows` rows of `type`
    private async Task<string> Snapped(string type)
    {
        await Ctx.Variable.Set("big", "[" + string.Join(",", Enumerable.Range(0, Rows).Select(i => $"{{\"id\":{i}}}")) + "]");
        await Succeeds(Make("%big%", type));
        // what `set as` was made from is kept beside it, in both
        await Succeeds("variable.set(Name=%request%, Value=0)", "variable.set(Name=%big%, Value=0)");
        return await App.Snapshot(Ctx).Saved().Text(Ctx);
    }

    [Test]
    public async Task S516_AKeptListOfOrders_NamesItsFileOnce()
    {
        var plain = await Snapped("list");
        var typed = await Snapped(Orders);

        await Assert.That(typed.Split("order.schema.json").Length - 1).IsEqualTo(1);
        // named in each row it would be 30 bytes a row and more; named once, next to nothing
        await Assert.That((typed.Length - plain.Length) / Rows).IsLessThan(15);
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S516_ARowTakenOut_AndKeptByItself_IsStillAnOrder(string place)
    {
        await Made("[{id: 1}]", Orders);
        await Succeeds("variable.set(Name=%one%, Value=%form[0]%)", "variable.set(Name=%form%, Value=%one%)");

        await Kept(place);

        await Is("back", "order", true);
        await Stops(["variable.set(Name=%back.id%, Value=\"x\")"], "id");
    }

    // ── 17 (122): a type that is a place inside a file is written with the place ──

    private const string Inside = """{ "type": "object", "properties": { "street": { "type": "string" }, "zip": { "type": "string" } } }""";

    // the file, the field of %form% that is a place inside it, how the place is written after `#`
    public static IEnumerable<(string file, string schema, string field, string place)> PlacesInAFile() =>
    [
        ("createUser.schema.json", $$"""{ "type": "object", "properties": { "address": {{Inside}} } }""", "address", "/properties/address"),
        ("createUser.schema.json", $$"""{ "type": "object", "properties": { "home": { "$ref": "#/$defs/place" } }, "$defs": { "place": {{Inside}} } }""",
            "home", "/$defs/place"),
        ("a#b/createUser.schema.json", $$"""{ "type": "object", "properties": { "address": {{Inside}} } }""", "address", "/properties/address"),
        ("createUser.schema.json", $$"""{ "type": "object", "properties": { "a/b": {{Inside}} } }""", "[\"a/b\"]", "/properties/a~1b"),
    ];

    // %form% is the place inside `file`, by itself
    private async Task APlace(string file, string schema, string field)
    {
        File(file, schema);
        var path = field.StartsWith('[') ? "form" + field : "form." + field;
        var name = field.Trim('[', ']', '"');
        await Made($"{{\"{name}\": {{street: \"a\"}}}}", file);
        await Succeeds($"variable.set(Name=%a%, Value=%{path}%)", "variable.set(Name=%form%, Value=%a%)");
    }

    [Test]
    [MethodDataSource(nameof(PlacesInAFile))]
    public async Task S517_ItsTypeIsWritten_WithThePlaceInTheFile(string file, string schema, string field, string place)
    {
        await APlace(file, schema, field);

        var text = await App.Snapshot(Ctx).Saved().Text(Ctx);

        await Assert.That(text).Contains(file + "#" + place);
    }

    [Test]
    [MethodDataSource(nameof(PlacesInAFile))]
    public async Task S517_ReadBack_ItsFieldsAreKnown(string file, string schema, string field, string place)
    {
        foreach (var where in Places())
        {
            await APlace(file, schema, field);

            await Kept(where);

            await ReadsEmpty("back.zip");
            await Stops(["output.write(Data=%back.stret%)"], "stret");
            await Stops(["variable.set(Name=%back.nope%, Value=1)"], "nope");
        }
    }

    [Test]
    [MethodDataSource(nameof(PlacesInAFile))]
    public async Task S517_ThePlaceGoneFromTheFile_TheErrorNamesBoth(string file, string schema, string field, string place)
    {
        await APlace(file, schema, field);

        await Kept(Store, between: () => File(file, "{ \"type\": \"object\" }"));

        await Stops(["output.write(Data=%back.zip%)"], file, place);
    }

    // ── 18 (34, 122): the written form is no way for data or `as %t%` to name a file ──

    [Test]
    public async Task S518_ATypeInAVariable_ThatNamesAFile_IsRefused_AndTheFileNotOpened()
    {
        const string set = "variable.set(Name=%x%, Value={street: \"a\"}, Type=%t%)";
        await Ctx.Variable.Set("sent", "{\"name\":\"dict\",\"schema\":\"/users/createUser.schema.json\"}");
        await Succeeds("variable.set(Name=%t%, Value=%sent%)");

        File("users/createUser.schema.json", Inside);
        var there = await Run(set);
        // a file that would stop whoever opens it answers the same
        File("users/createUser.schema.json", "marker7731 is no schema");
        var broken = await Run(set);

        await Assert.That(there.Success).IsFalse();
        await Assert.That(broken.Success).IsFalse();
        await Assert.That(broken.Error!.Message).IsEqualTo(there.Error!.Message);
    }

    [Test]
    public async Task S518_TheSameDict_InAFile_IsPlainData()
    {
        File("sent.json", "{\"name\":\"dict\",\"schema\":\"/users/createUser.schema.json\"}");

        await Succeeds("file.read(Path=\"sent.json\"); variable.set(Name=%read%, Value=%!data%)");

        await Assert.That(await Text("read.schema")).IsEqualTo("/users/createUser.schema.json");
        await Assert.That(await Type("read")).StartsWith("dict");
    }

    [Test]
    public async Task S518_TheSameDict_InAnHttpAnswer_IsPlainData()
    {
        global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(
            new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new System.Net.Http.StringContent("{\"name\":\"dict\",\"schema\":\"/users/createUser.schema.json\"}",
                    System.Text.Encoding.UTF8, "application/json")
            });

        await Succeeds("http.request(Url=\"https://service.example/ask\"); variable.set(Name=%read%, Value=%!data%)");

        await Assert.That(await Text("read.schema")).IsEqualTo("/users/createUser.schema.json");
        await Assert.That(await Type("read")).StartsWith("dict");
    }
}
