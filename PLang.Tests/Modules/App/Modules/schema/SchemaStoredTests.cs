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
    protected async Task Kept(string place, Action? between = null, bool isUnread = false)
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

    // ── 23 (143): two values at one place are of one type, also where a `then` gave one a field more ──

    private const string Country = """
        { "type": "object",
          "properties": { "country": { "type": "string" }, "address": { "type": "object", "properties": { "street": { "type": "string" } } } },
          "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
          "then": { "properties": { "address": { "properties": { "state": { "type": "string" } } } } } }
        """;

    private async Task Country_(string name, string country)
        => await Succeeds($"variable.set(Name=%{name}%, Value={{country: \"{country}\", address: {{street: \"a\"}}}}, Type=\"country.schema.json\")");

    private async Task SameAddress(string one, string other)
    {
        await Succeeds("variable.set(Name=%same%, Value=false)",
            $"condition.if(Left=%{one}.address!type%, Operator=\"==\", Right=%{other}.address!type%) {{ variable.set(Name=%same%, Value=true) }}");
        await Assert.That(await Text("same")).IsEqualTo("true").Because($"%{one}.address% and %{other}.address% are at one place");
    }

    [Test]
    public async Task S523_TwoAddresses_OneGivenAFieldMore_AreOfOneType_AlsoAfterTheFileIsReadAgain()
    {
        File("country.schema.json", Country);
        await Country_("us", "US");
        await Country_("is", "IS");
        await SameAddress("us", "is");

        // a changed file is read again
        File("country.schema.json", Country.Replace("\"street\": { \"type\": \"string\" }", "\"street\": { \"type\": \"string\", \"maxLength\": 90 }"));
        await Country_("after", "IS");

        await SameAddress("us", "after");
        await SameAddress("is", "after");
    }

    public static IEnumerable<(string place, string kept, string other)> EitherKept() =>
        from place in Places() from kept in new[] { "US", "IS" } select (place, kept, kept == "US" ? "IS" : "US");

    [Test]
    [MethodDataSource(nameof(EitherKept))]
    public async Task S523_TwoAddresses_EitherKept_AreOfOneType(string place, string kept, string other)
    {
        File("country.schema.json", Country);
        await Country_("form", kept);

        await Kept(place);
        await Country_("fresh", other);

        await SameAddress("back", "fresh");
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

    // a file whose fields are only under a `then`, or an `anyOf`. The `if` asks another field than the one written, so
    // the `then` still applies after the write (148)
    private const string UnderThen = """
        { "type": "object", "if": { "properties": { "k": { "const": 1 } } }, "then": { "properties": { "n": { "type": "integer" } } } }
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
        await Made(file == UnderThen ? "{k: 1, n: 1}" : "{n: 1}", "under.schema.json");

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
        var rows = "[" + string.Join(",", Enumerable.Range(0, Rows).Select(i => $"{{\"id\":{i}}}")) + "]";
        if (type == PlainRows)
        {
            File("rows.json", rows);
            await Succeeds("file.read(Path=\"rows.json\"); variable.set(Name=%big%, Value=%!data%)");
        }
        else await Ctx.Variable.Set("big", rows);
        await Succeeds(Make("%big%", type));
        // what `set as` was made from is kept beside it, in both
        await Succeeds("variable.set(Name=%request%, Value=0)", "variable.set(Name=%big%, Value=0)");
        await Assert.That(await Text("form.count")).IsEqualTo(Rows.ToString());
        if (type == PlainRows) await ReadAll(await (await Ctx.Variable.Get("form")).Value() as global::app.type.item.@this);
        return await App.Snapshot(Ctx).Saved().Text(Ctx);
    }

    [Test]
    public async Task S516_AKeptListOfOrders_NamesItsFileOnce()
    {
        // beside a `list of dict` that has been read: one nobody has read is saved as its json text
        var plain = await Snapped(PlainRows);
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

    // ── 26 (142): what is opened for a value is the type of that value, the option it is with it ──

    private const string CardOption = """{ "required": ["card"], "properties": { "holder": { "type": "string" }, "card": { "type": "object", "properties": { "number": { "type": "string" }, "note": { "type": "string" } } } } }""";
    private const string IbanOption = """{ "required": ["iban"], "properties": { "iban": { "type": "string" } } }""";

    public static IEnumerable<(string place, bool hasFields)> Options() =>
        from place in Places() from hasFields in new[] { true, false } select (place, hasFields);

    // what a `pay` of the card option answers, asked of the variable `name`: the same before it is kept and after
    private async Task ACardAnswers(string name)
    {
        await ReadsEmpty(name + ".holder");
        await Stops([$"output.write(Data=%{name}.iban%)"], "iban");
        await Succeeds($"variable.set(Name=%{name}.card.note%, Value=\"a\")");
        await Assert.That(await Text(name + ".card.note")).IsEqualTo("a");
        await Is(name, "pay", true);
        await Is(name + ".card", "dict", true);
    }

    [Test]
    [MethodDataSource(nameof(Options))]
    public async Task S526_AKeptOptionsFields_AreStillKnown_AndAWriteInsideKeepsTheType(string place, bool hasFields)
    {
        var fields = hasFields ? """ "properties": { "id": { "type": "integer" } }, """ : "";
        File("pay.schema.json", "{ \"type\": \"object\", " + fields + " \"anyOf\": [ " + CardOption + ", " + IbanOption + " ] }");
        await Made("{card: {number: \"4\"}}", "pay.schema.json");
        await Succeeds("variable.set(Name=%fresh%, Value=%form%)");
        await ACardAnswers("fresh");

        await Kept(place);

        await ACardAnswers("back");
    }

    // the file says of `address` its street, an option says of it its company (143); `company` in the file's `address`
    // too when `saidByTheFile` (146)
    private void CompanyFile(bool saidByTheFile)
    {
        var company = saidByTheFile ? """, "company": { "type": "string" }""" : "";
        File("pay.schema.json", "{ \"type\": \"object\", \"properties\": { \"address\": { \"type\": \"object\", \"properties\": { \"street\": { \"type\": \"string\" }"
            + company + " } } }, \"anyOf\": [ "
            + """{ "required": ["address"], "properties": { "address": { "type": "object", "properties": { "company": { "type": "string" } } } } }, """
            + IbanOption + " ] }");
    }

    private async Task AnAddressAnswers(string name)
    {
        await ReadsEmpty(name + ".address.company");
        await Stops([$"output.write(Data=%{name}.address.nope%)"], "nope");
        await Succeeds($"variable.set(Name=%{name}.address.company%, Value=\"c\")");
        await Assert.That(await Text(name + ".address.company")).IsEqualTo("c");
        await Is(name, "pay", true);
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S526_AFieldOnlyTheOptionSays_OfAnObjectTheFileSaysToo_IsAsBeforeItWasKept(string place)
    {
        CompanyFile(saidByTheFile: false);
        await Made("{address: {street: \"a\"}}", "pay.schema.json");
        await Succeeds("variable.set(Name=%fresh%, Value=%form%)");
        await AnAddressAnswers("fresh");

        await Kept(place);

        await AnAddressAnswers("back");
    }

    // ── 26a (150): the first thing done with a kept value is a write inside it ──

    public static IEnumerable<(string place, string part, string write)> FirstInside() =>
        from place in Places()
        from part in new[] { "then", "else", "anyOf", "allOf" }
        from write in new[] { "a.q", "rows[0].q" }
        select (place, part, write);

    // `q` is a text in `a` and in each row; `part` gives both a `maxLength` of 2
    private void Short(string part)
    {
        const string said = """{ "properties": { "a": { "properties": { "q": { "maxLength": 2 } } }, "rows": { "items": { "properties": { "q": { "maxLength": 2 } } } } } }""";
        var says = part switch
        {
            "then" => $$""" "if": { "properties": { "k": { "const": "1" } }, "required": ["k"] }, "then": {{said}} """,
            "else" => $$""" "if": { "properties": { "k": { "const": "0" } }, "required": ["k"] }, "then": {}, "else": {{said}} """,
            "anyOf" => $$""" "anyOf": [ {{said}}, { "properties": { "iban": { "type": "string" } }, "required": ["iban"] } ] """,
            _ => $$""" "allOf": [ {{said}} ] """,
        };
        File("short.schema.json", "{ \"type\": \"object\", \"properties\": { \"k\": { \"type\": \"string\" }, "
            + "\"a\": { \"type\": \"object\", \"properties\": { \"q\": { \"type\": \"string\" } } }, "
            + "\"rows\": { \"type\": \"array\", \"items\": { \"type\": \"object\", \"properties\": { \"q\": { \"type\": \"string\" } } } } }, "
            + says + " }");
    }

    [Test]
    [MethodDataSource(nameof(FirstInside))]
    public async Task S526a_AFirstWriteInsideAKeptValue_ThatAPartRefuses_IsRefused(string place, string part, string write)
    {
        Short(part);
        await Made("{k: \"1\", a: {q: \"a\"}, rows: [{q: \"a\"}]}", "short.schema.json");
        await Succeeds("variable.set(Name=%fresh%, Value=%form%)");
        await Stops([$"variable.set(Name=%fresh.{write}%, Value=\"long\")"], "q");

        await Kept(place);

        await Stops([$"variable.set(Name=%back.{write}%, Value=\"long\")"], "q");
        await Assert.That(await Text("back." + write)).IsEqualTo("a");
    }

    // ── 16a (150): a row whose own fields are called `type` and `value` is a row, not a typed value ──

    public static IEnumerable<(string place, bool isObject)> OwnNames() =>
        from place in Places() from isObject in new[] { false, true } select (place, isObject);

    [Test]
    [MethodDataSource(nameof(OwnNames))]
    public async Task S516a_RowsWithFieldsCalledTypeAndValue_ComeBackAsTheSameRows(string place, bool isObject)
    {
        var type = isObject ? """{ "type": "object", "properties": { "name": { "type": "string" } } }""" : """{ "type": "string" }""";
        File("payment.schema.json", "{ \"type\": \"object\", \"properties\": { \"type\": " + type + ", \"value\": { \"type\": \"string\" } } }");
        File("payments.schema.json", """{ "type": "array", "items": { "$ref": "payment.schema.json" } }""");
        // names a typed value's own would have
        var (one, two) = isObject ? ("{name: \"number\"}", "{name: \"dict\"}") : ("\"number\"", "\"dict\"");
        // the rows come from a file, as data does: not from a step's own literal
        File("body.json", $"[{{\"type\": {one.Replace("name", "\"name\"")}, \"value\": \"1\"}}, {{\"type\": {two.Replace("name", "\"name\"")}, \"value\": \"x\"}}]");
        await Succeeds("file.read(Path=\"body.json\"); variable.set(Name=%request%, Value=%!data%)",
            "variable.set(Name=%form%, Value=%request%, Type=\"payments.schema.json\")");

        await Kept(place);

        var inside = isObject ? ".name" : "";
        await Assert.That(await Text("back.count")).IsEqualTo("2");
        foreach (var (at, named, value) in new[] { (0, "number", "1"), (1, "dict", "x") })
        {
            await Assert.That(await Type($"back[{at}]")).IsEqualTo("payment");
            await Assert.That(await Text($"back[{at}].type{inside}")).IsEqualTo(named);
            await Assert.That(await Text($"back[{at}].value")).IsEqualTo(value);
            await Assert.That(await Type($"back[{at}].value")).StartsWith("text");
        }
    }

    // ── 33 (150): a change to a list inside a value is made once, kept or not ──

    private static readonly string[] States = ["never kept", Store, Snapshot];
    private static readonly string[] Changes = ["add", "insert", "remove", "reverse", "sort", "set", "a refused row", "runs at once"];

    public static IEnumerable<(string state, string part, string change)> ListChanges() =>
        from state in States
        from part in new[] { "then", "else", "anyOf", "a plain dict" }
        from change in Changes
        where !(part == "a plain dict" && change == "a refused row")
        select (state, part, change);

    // %form% holds `items`, three rows, two of them equal. `part` says more of the rows: `q` is at most 2 long
    private async Task Items(string part, string rows)
    {
        if (part == "a plain dict")
        {
            await Succeeds($"variable.set(Name=%form%, Value={{kind: \"1\", items: {rows}}})");
            return;
        }
        const string said = """{ "properties": { "items": { "items": { "properties": { "q": { "maxLength": 2 } } } } } }""";
        var says = part switch
        {
            "then" => $$""" "if": { "properties": { "kind": { "const": "1" } }, "required": ["kind"] }, "then": {{said}} """,
            "else" => $$""" "if": { "properties": { "kind": { "const": "0" } }, "required": ["kind"] }, "then": {}, "else": {{said}} """,
            _ => $$""" "anyOf": [ {{said}}, { "properties": { "iban": { "type": "string" } }, "required": ["iban"] } ] """,
        };
        File("items.schema.json", "{ \"type\": \"object\", \"properties\": { \"kind\": { \"type\": \"string\" }, \"note\": { \"type\": \"string\" }, "
            + "\"items\": { \"type\": \"array\", \"items\": { \"type\": \"object\", \"properties\": { \"id\": { \"type\": \"integer\" }, \"q\": { \"type\": \"string\" } } } } }, "
            + says + " }");
        await Made($"{{kind: \"1\", items: {rows}}}", "items.schema.json");
    }

    private async Task<string> Ids(string name)
    {
        var count = int.Parse(await Text(name + ".items.count") ?? "0");
        var ids = new List<string>();
        for (var at = 0; at < count; at++) ids.Add(await Text($"{name}.items[{at}].id") ?? "");
        return string.Join(",", ids);
    }

    [Test]
    [MethodDataSource(nameof(ListChanges))]
    public async Task S533_AChangeToAListInside_IsMadeOnce(string state, string part, string change)
    {
        await Items(part, change == "sort" ? "[{id: 2}, {id: 1}, {id: 2}]" : "[{id: 1}, {id: 2}, {id: 2}]");
        var name = "form";
        if (state != "never kept")
        {
            await Kept(state);
            name = "back";
        }
        var list = $"%{name}.items%";

        switch (change)
        {
            case "add": await Succeeds($"list.add(ListName={list}, Value={{id: 3}})"); break;
            case "insert": await Succeeds($"list.add(ListName={list}, Value={{id: 9}}, At=0)"); break;
            case "remove": await Succeeds($"list.remove(ListName={list}, Value={{id: 2}})"); break;
            case "reverse": await Succeeds($"list.reverse(ListName={list})"); break;
            case "sort": await Succeeds($"list.query(List={list}, Query={{order: \"id\"}}); variable.set(Name={list}, Value=%!data%)"); break;
            case "set": await Succeeds($"list.set(ListName={list}, Index=0, Value={{id: 7}})"); break;
            case "a refused row": await Stops([$"list.add(ListName={list}, Value={{id: 4, q: \"long\"}})"], "q"); break;
            default:
                // another writes the same variable while each row is added
                var note = new global::app.type.item.variable.parser.@this($"%{name}.note%", App.type.list).Whole!;
                for (var i = 10; i < 18; i++)
                {
                    var add = await Goal($"Add{i}", $"list.add(ListName={list}, Value={{id: {i}}})");
                    var said = i.ToString();
                    var results = await Task.WhenAll(Task.Run(() => add.Start(Ctx)),
                        Task.Run(async () => await note.Set(Ctx.Ok(said), Ctx)));
                    foreach (var result in results) await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
                    await Assert.That(await Text(name + ".note")).IsEqualTo(said);
                }
                break;
        }

        var ids = await Ids(name);
        await Assert.That(ids).IsEqualTo(change switch
        {
            "add" => "1,2,2,3",
            "insert" => "9,1,2,2",
            "remove" => "1,2",
            "reverse" => "2,2,1",
            "sort" => "1,2,2",
            "set" => "7,2,2",
            "a refused row" => "1,2,2",
            _ => "1,2,2,10,11,12,13,14,15,16,17",
        });
    }

    // ── 29 (150): which parts apply to the whole is settled once, however many of its rows are asked ──

    // bytes allocated an ask, of a kept form of `rows` rows, by reading a field not sent: of a row each time, or of the
    // form itself. The first read is apart
    private async Task<long> AllocatedAnAsk(int rows, bool ofTheForm)
    {
        Another();
        File("form.schema.json", """
            { "type": "object", "properties": { "kind": { "type": "string" }, "orders": { "type": "array", "items": { "type": "object", "properties": { "id": { "type": "integer" } } } } },
              "if": { "required": ["kind"], "properties": { "orders": { "items": { "properties": { "id": { "type": "integer" } }, "required": ["id"] } } } },
              "then": { "properties": { "extra": { "type": "string" }, "orders": { "items": { "properties": { "note": { "type": "string" } } } } } } }
            """);
        await Ctx.Variable.Set("big", "{\"kind\":\"1\",\"orders\":[" + string.Join(",", Enumerable.Range(0, rows).Select(i => $"{{\"id\":{i}}}")) + "]}");
        await Succeeds(Make("%big%", "form.schema.json"));
        await Succeeds("variable.set(Name=%big%, Value=0)");
        await Kept(Snapshot);
        await ReadsEmpty(ofTheForm ? "back.extra" : "back.orders[0].note");

        const int Asked = 100;
        var before = System.GC.GetTotalAllocatedBytes(precise: true);
        for (var row = 1; row <= Asked; row++)
        {
            var read = await Read(ofTheForm ? "back.extra" : $"back.orders[{row}].note");
            await Assert.That(read.Success).IsTrue().Because(read.Error?.Message ?? "");
        }
        return (System.GC.GetTotalAllocatedBytes(precise: true) - before) / Asked;
    }

    [Test, NotInParallel]
    public async Task S529_WhichPartsApply_IsSettledOnce_HoweverManyRowsAreAsked()
    {
        var few = await AllocatedAnAsk(1_000, ofTheForm: false);
        var many = await AllocatedAnAsk(10_000, ofTheForm: false);

        // settled again for each row, a row of ten times as many would cost about ten times as much
        await Assert.That(many).IsLessThan(few * 3 + 2_000).Because($"a row costs {few} bytes of 1,000 rows and {many} of 10,000");
    }

    [Test, NotInParallel]
    public async Task S529_WhichPartsApply_IsSettledOnce_HoweverManyTimesTheFormIsAsked()
    {
        var few = await AllocatedAnAsk(1_000, ofTheForm: true);
        var many = await AllocatedAnAsk(10_000, ofTheForm: true);

        // settled again at each ask, the whole form is walked: ten times as many rows, about ten times the bytes
        await Assert.That(many).IsLessThan(few * 3 + 2_000).Because($"an ask costs {few} bytes beside 1,000 rows and {many} beside 10,000");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S526_AFieldTheFileSaysToo_ReadsEmptyAndIsWritten_BeforeAndAfterItIsKept(string place)
    {
        CompanyFile(saidByTheFile: true);
        await Made("{address: {street: \"a\"}}", "pay.schema.json");
        await Succeeds("variable.set(Name=%fresh%, Value=%form%)");
        await AnAddressAnswers("fresh");

        await Kept(place);

        await AnAddressAnswers("back");
    }

    // ── 27 (142): a `$defs` type that a `then` gives one more field keeps its name and the field ──

    private const string Bank = """
        { "type": "object", "properties": { "kind": { "type": "string" }, "payment": { "$ref": "#/$defs/bank" } },
          "$defs": { "bank": { "type": "object", "properties": { "iban": { "type": "string" } } } },
          "if": { "required": ["kind"] }, "then": { "properties": { "payment": { "properties": { "extra": { "type": "string" } } } } } }
        """;

    private async Task ABankAnswers(string name)
    {
        await Assert.That(await Type(name)).IsEqualTo("bank");
        await Is(name, "bank", true);
        await ReadsEmpty(name + ".extra");
        await Stops([$"output.write(Data=%{name}.nope%)"], "nope");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S527_ADefsTypeAThenAddedTo_KeepsItsNameAndTheField(string place)
    {
        File("shop.schema.json", Bank);
        await Made("{kind: \"b\", payment: {iban: \"x\"}}", "shop.schema.json");
        await ABankAnswers("form.payment");

        await Kept(place);

        await ABankAnswers("back.payment");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S527_ThatField_KeptByItself_IsStillWhatItWas(string place)
    {
        File("shop.schema.json", Bank);
        await Made("{kind: \"b\", payment: {iban: \"x\"}}", "shop.schema.json");
        await Succeeds("variable.set(Name=%one%, Value=%form.payment%)", "variable.set(Name=%form%, Value=%one%)");
        await ABankAnswers("form");

        await Kept(place);

        await ABankAnswers("back");
    }

    // ── 28 (142): a word of plang's own opens no file ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S528_IsAWordOfPlangsOwn_OfAKeptValueWhoseFileIsGone_OpensNothing(string place)
    {
        await Made($"{{{Sent}}}");

        await Kept(place, between: () => Delete("createUser.schema.json"));

        await Is("back", "number", false);
        await Is("back", "list", false);
        await Is("back", "text", false);
        await Is("back", "dict", true);
    }

    // ── 29 (142): a value in memory answers the same when its file changes, and the file is looked at once ──

    [Test]
    public async Task S529_AValueNeverKept_AnswersTheSame_WhenItsFileChanges()
    {
        await Made($"{{{Sent}}}");
        await ReadsEmpty("form.phone");

        File("createUser.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" }, "email": { "type": "string" } } }""");

        await ReadsEmpty("form.phone");
    }

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S529_AKeptValue_AnswersTheSame_WhenItsFileChanges(string place)
    {
        await Made($"{{{Sent}}}");
        await Kept(place);
        await ReadsEmpty("back.phone");

        File("createUser.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" }, "email": { "type": "string" } } }""");

        await ReadsEmpty("back.phone");
    }

    // there is no count of looks to ask: after the first row, the file no longer has the field, so a row that looked
    // again would stop
    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S529_TenThousandKeptOrders_TheFileIsLookedAtOnce(string place)
    {
        await Ctx.Variable.Set("big", "[" + string.Join(",", Enumerable.Range(0, Rows).Select(i => $"{{\"id\":{i}}}")) + "]");
        await Succeeds(Make("%big%", Orders));
        await Kept(place);
        await ReadsEmpty("back[0].items");

        File("order.schema.json", """{ "type": "object", "properties": { "id": { "type": "integer" } } }""");

        // a step that uses the field stops at a row that no longer has it, as it would had the file been looked at again
        await Succeeds("loop.foreach(Collection=%back%, Item=%row%); variable.set(Name=%x%, Value=\"<%row.items%>\")");
        await Assert.That(await Text("x")).IsEqualTo("<>");
        // and it does stop on a name that is none
        await Stops(["loop.foreach(Collection=%back%, Item=%row%); variable.set(Name=%x%, Value=\"<%row.nope%>\")"], "nope");
    }

    // ── 30 (142): a list that takes null keeps its null; and bytes a row, printed for the coder ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S530_AKeptListThatTakesNull_KeepsIt(string place)
    {
        File("maybe.schema.json", """{ "type": "array", "items": { "type": ["object", "null"], "properties": { "id": { "type": "integer" }, "note": { "type": "string" } } } }""");
        await Made("[{id: 1}, null, {id: 3}]", "maybe.schema.json");
        await ReadsEmpty("form[2].note");

        await Kept(place);

        await Assert.That(await Text("back.count")).IsEqualTo("3");
        await ReadsEmpty("back[1]");
        await ReadsEmpty("back[2].note");
        await Assert.That(await Type("back[2].id")).StartsWith("number");
    }

    // a snapshot of `Rows` rows made as `type`: its length, and what restoring it allocates
    private async Task<(int saved, long restored)> Cost(Func<int, string> row, string type)
    {
        var text = await SavedRows(row, type);
        Another();
        var before = System.GC.GetTotalAllocatedBytes(precise: true);
        await App.Restore(await Ctx.Snapshot(text), Ctx);
        await (await Ctx.Variable.Get("form")).Value();
        return (text.Length, System.GC.GetTotalAllocatedBytes(precise: true) - before);
    }

    // that snapshot's text
    private async Task<string> SavedRows(Func<int, string> row, string type)
    {
        Another();
        var rows = "[" + string.Join(",", Enumerable.Range(0, Rows).Select(row)) + "]";
        if (type == PlainRows)
        {
            // a file that is no schema's is read into its rows; a text as `list of dict` would be one row
            File("rows.json", rows);
            await Succeeds("file.read(Path=\"rows.json\"); variable.set(Name=%big%, Value=%!data%)");
        }
        else await Ctx.Variable.Set("big", rows);
        await Succeeds(Make("%big%", type));
        await Succeeds("variable.set(Name=%request%, Value=0)", "variable.set(Name=%big%, Value=0)");
        await Assert.That(await Text("form.count")).IsEqualTo(Rows.ToString());
        // the plain list beside is one that has been read, all the way in: unread, it is saved as one text
        if (type == PlainRows) await ReadAll(await (await Ctx.Variable.Get("form")).Value() as global::app.type.item.@this);
        return await App.Snapshot(Ctx).Saved().Text(Ctx);
    }

    // ── 35 (152): 10,000 kept orders used, beside a kept `list of dict` of the same rows. Numbers, no pin ──

    [Test, Explicit]
    public async Task S535_KeptOrdersUsed_Printed()
    {
        File("order35.schema.json", """{ "type": "object", "properties": { "id": { "type": "integer" }, "note": { "type": "string" }, "sku": { "type": "string" } } }""");
        File("orders35.schema.json", """{ "type": "array", "items": { "$ref": "order35.schema.json" } }""");
        Func<int, string> row = i => $"{{\"id\":{Rows - i},\"note\":\"n\",\"sku\":\"s{i}\"}}";

        const string walk = "loop.foreach(Collection=%form%, Item=%order%); variable.set(Name=%out%, Value=%order.id%)";
        var uses = new (string name, string[] steps)[]
        {
            ("gone through once", [walk]),
            ("gone through twice", [walk, walk]),
            ("orders[0].id then orders[0].note", ["variable.set(Name=%out%, Value=%form[0].id%)", "variable.set(Name=%out%, Value=%form[0].note%)"]),
            ("sorted by id", ["list.query(List=%form%, Query={order: \"id\"}); variable.set(Name=%out%, Value=%!data%)"]),
            ("written out as json", ["file.save(Path=\"out.json\", Value=%form%)"]),
        };

        foreach (var (kind, type) in new[] { ("list of dict", PlainRows), ("list of order", "orders35.schema.json") })
        {
            var text = await SavedRows(row, type);
            foreach (var (name, steps) in uses)
            {
                // restored anew for each, so no row has been read
                Another();
                await App.Restore(await Ctx.Snapshot(text), Ctx);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var before = System.GC.GetTotalAllocatedBytes(precise: true);
                await Succeeds(steps);
                var bytes = System.GC.GetTotalAllocatedBytes(precise: true) - before;
                Console.WriteLine($"BYTES35 {kind} | {name}: {bytes / Rows} bytes a row, {clock.ElapsedMilliseconds} ms");
                await Assert.That(await Text("form.count")).IsEqualTo(Rows.ToString());
            }
        }
    }

    // ── 36 (152): what a `foreach` over kept orders does to the item ──

    [Test]
    [MethodDataSource(nameof(Places))]
    public async Task S536_AForeachOverKeptOrders_DoesToTheItem_WhatItDoesOverOnesNeverKept(string place)
    {
        File("order36.schema.json", """{ "type": "object", "properties": { "id": { "type": "integer" }, "note": { "type": "string" } } }""");
        await Made("[{id: 1}, {id: 2}]", "{name: \"list\", kind: \"order36.schema.json\"}");
        var fresh = await Walked("form");
        // the body sees its own writes, and the list's rows have none of them
        await Assert.That(fresh).Contains(";1 x true;2 x true");
        await Assert.That(fresh).DoesNotContain("[0].note x");

        await Kept(place);

        await Assert.That(await Walked("back")).IsEqualTo(fresh);
    }

    // what the body sees of %order% after it writes to it, and what %name[0]% and %name[1]% say after the loop
    private async Task<string> Walked(string name)
    {
        await Succeeds("variable.set(Name=%seen%, Value=\"\")",
            $"loop.foreach(Collection=%{name}%, Item=%order%); variable.set(Name=%order.note%, Value=\"x\"); variable.set(Name=%order!seen%, Value=true); variable.set(Name=%seen%, Value=\"%seen%;%order.id% %order.note% %order!seen%\")");
        var said = "body " + await Text("seen");
        foreach (var path in new[] { "[0]", "[0].note", "[0]!seen", "[1].note" })
        {
            var read = await Read(name + path);
            said += $" | {path} " + (!read.Success ? "error " + read.Error!.Key : await Text(name + path) ?? "empty");
        }
        return said;
    }

    // ── 37 (153): a row taken out of a kept list, and the list dropped, holds the row and not the list ──

    // the bytes in use once everything that can be is collected
    private static long InUse()
    {
        var least = long.MaxValue;
        for (var i = 0; i < 3; i++)
        {
            System.GC.WaitForPendingFinalizers();
            least = Math.Min(least, System.GC.GetTotalMemory(forceFullCollection: true));
        }
        return least;
    }

    // what %one%, a row out of a kept list of `rows` rows, holds once nothing else has the list
    private async Task<long> Held(string place, string kind, int rows)
    {
        Another();
        File("order37.schema.json", """{ "type": "object", "properties": { "id": { "type": "integer" }, "note": { "type": "string" } } }""");
        File("orders37.schema.json", """{ "type": "array", "items": { "$ref": "order37.schema.json" } }""");
        File("then37.schema.json", """
            { "type": "array", "items": { "$ref": "order37.schema.json" },
              "if": { "minItems": 1 }, "then": { "items": { "properties": { "extra": { "type": "string" } } } } }
            """);
        File("form37.schema.json", """{ "type": "object", "properties": { "orders": { "type": "array", "items": { "$ref": "order37.schema.json" } } } }""");
        var list = "[" + string.Join(",", Enumerable.Range(0, rows).Select(i => $"{{\"id\":{i},\"note\":\"n\"}}")) + "]";
        if (kind == "plain")
        {
            File("rows.json", list);
            await Succeeds("file.read(Path=\"rows.json\"); variable.set(Name=%big%, Value=%!data%)");
            await Succeeds(Make("%big%", PlainRows));
            await ReadAll(await (await Ctx.Variable.Get("form")).Value() as global::app.type.item.@this);
        }
        else
        {
            await Ctx.Variable.Set("big", kind == "in a form" ? "{\"orders\":" + list + "}" : list);
            // a `list of order` has no schema of its own; a file that says an array is a list's schema (153)
            await Succeeds(Make("%big%", kind switch
            {
                "list of order" => "{name: \"list\", kind: \"order37.schema.json\"}",
                "an array file" => "orders37.schema.json",
                "with a then" => "then37.schema.json",
                _ => "form37.schema.json",
            }));
        }
        await Succeeds("variable.set(Name=%request%, Value=0)", "variable.set(Name=%big%, Value=0)");
        await Kept(place);

        var row = kind == "in a form" ? "back.orders[1]" : "back[1]";
        await Succeeds($"variable.set(Name=%one%, Value=%{row}%)", "variable.set(Name=%back%, Value=0)", "variable.set(Name=%form%, Value=0)");
        // it is still the row
        await Assert.That(await Text("one.id")).IsEqualTo("1");
        var with = InUse();
        await Succeeds("variable.set(Name=%one%, Value=0)");
        return with - InUse();
    }

    // numbers only (160): it is the whole process's memory, which what else runs can move by megabytes
    [Test, Explicit, NotInParallel]
    [MethodDataSource(nameof(Places))]
    public async Task S537_WhatARowTakenOutHolds_Printed(string place)
    {
        var said = new System.Text.StringBuilder();
        foreach (var kind in new[] { "plain", "list of order", "an array file", "with a then", "in a form" })
            foreach (var rows in new[] { 500, 2_000 })
                said.Append($"{kind} of {rows}: {await Held(place, kind, rows)} bytes; ");
        Console.WriteLine($"BYTES37 {place}: {said}");
    }

    // what is pinned is what is let go (160). A `list of order` whose row was never asked is S529's
    public static IEnumerable<(string place, string kind)> Taken() =>
        from place in Places() from kind in new[] { "in a form", "an array file" } select (place, kind);

    [Test]
    [MethodDataSource(nameof(Taken))]
    public async Task S537_ARowTakenOut_HoldsNeitherTheValue_NorARowSomebodyRead(string place, string kind)
    {
        const string then = """ "if": { "minItems": 1 }, "then": { "items": { "properties": { "extra": { "type": "string" } } } } """;
        const string items = """ "items": { "type": "object", "properties": { "id": { "type": "integer" } } } """;
        File("taken.schema.json", kind == "an array file"
            ? "{ \"type\": \"array\", " + items + ", " + then + " }"
            : "{ \"type\": \"object\", \"properties\": { \"orders\": { \"type\": \"array\", " + items + " } }, "
              + "\"if\": { \"required\": [\"orders\"] }, \"then\": { \"properties\": { \"orders\": { \"items\": { \"properties\": { \"extra\": { \"type\": \"string\" } } } } } } }");
        var rows = "[{id: 0}, {id: 1}]";
        await Made(kind == "an array file" ? rows : $"{{orders: {rows}}}", "taken.schema.json");
        await Kept(place);

        var list = kind == "an array file" ? "back" : "back.orders";
        // another row, that somebody has read
        await Assert.That(await Text(list + "[0].id")).IsEqualTo("0");
        var held = await Weak("back", list, list + "[0]");
        await Assert.That(held.TrueForAll(one => one.IsAlive)).IsTrue();

        await Succeeds($"variable.set(Name=%one%, Value=%{list}[1]%)", "variable.set(Name=%back%, Value=0)",
            "variable.set(Name=%form%, Value=0)");
        await Assert.That(await Alive(held)).IsEqualTo("").Because("the row was never asked for a field it lacks");

        await ReadsEmpty("one.extra");
        await Assert.That(await Alive(held)).IsEqualTo("").Because("the row has been asked for a field it lacks");
        await Assert.That(await Text("one.id")).IsEqualTo("1");
    }

    // a weak reference to what each path holds; made apart, so nothing here holds it
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<List<WeakReference>> Weak(params string[] paths)
    {
        var held = new List<WeakReference>();
        foreach (var path in paths) held.Add(new(await (await Read(path)).Value()));
        return held;
    }

    // which of them are still there once everything that can be is collected: the value, the list, the other row
    private static async Task<string> Alive(List<WeakReference> held)
    {
        for (var at = 0; at < 40 && held.Any(one => one.IsAlive); at++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(50);
        }
        return string.Join(" ", new[] { "value", "list", "row" }.Where((_, at) => held[at].IsAlive));
    }

    // ── 38 (152): a row nobody has read, in a kept list that is changed, is still of its file and of the `then` ──

    public static IEnumerable<(string place, string change)> Unread() =>
        from place in Places()
        from change in new[] { "add", "insert", "remove", "reverse", "set", "plain, one removed", "plain, reversed", "plain, sorted" }
        select (place, change);

    [Test]
    [MethodDataSource(nameof(Unread))]
    public async Task S538_AnUnreadRow_OfAChangedKeptList_IsStillOfTheThen(string place, string change)
    {
        File("order38.schema.json", """{ "type": "object", "properties": { "id": { "type": "integer" }, "q": { "type": "string" } } }""");
        File("orders38.schema.json", """
            { "type": "array", "items": { "$ref": "order38.schema.json" },
              "if": { "minItems": 1 }, "then": { "items": { "properties": { "q": { "maxLength": 2 }, "note": { "type": "string" } } } } }
            """);
        await Made("[{id: 1, q: \"a\"}, {id: 2, q: \"a\"}, {id: 3, q: \"a\"}]", "orders38.schema.json");
        await Kept(place);

        // nothing of the list has been read; `row` is where the order of id 2 stands after the change
        const string more = "{id: 4, q: \"a\"}";
        var row = "back[1]";
        switch (change)
        {
            case "add": await Succeeds($"list.add(ListName=%back%, Value={more})"); break;
            case "insert": await Succeeds($"list.add(ListName=%back%, Value={more}, At=0)"); row = "back[2]"; break;
            case "remove": await Succeeds("list.remove(ListName=%back%, At=0)"); row = "back[0]"; break;
            case "reverse": await Succeeds("list.reverse(ListName=%back%)"); break;
            case "set": await Succeeds($"list.set(ListName=%back%, Index=0, Value={more})"); break;
            default:
                // the plain list is then [0, 1, 2, 3] by id
                await Succeeds("variable.set(Name=%all%, Value=[{id: 0, q: \"a\"}])", "list.add(ListName=%all%, Value=%back%)");
                await Assert.That(await Text("all.count")).IsEqualTo("4");
                switch (change)
                {
                    case "plain, one removed": await Succeeds("list.remove(ListName=%all%, At=1)"); row = "all[1]"; break;
                    case "plain, reversed": await Succeeds("list.reverse(ListName=%all%)"); row = "all[1]"; break;
                    default:
                        await Succeeds("list.reverse(ListName=%all%)",
                            "list.query(List=%all%, Query={order: \"id\"}); variable.set(Name=%all%, Value=%!data%)");
                        row = "all[2]";
                        break;
                }
                break;
        }

        await Assert.That(await Text(row + ".id")).IsEqualTo("2");
        await ReadsEmpty(row + ".note");
        await Stops([$"variable.set(Name=%{row}.q%, Value=\"long\")"], "q");
        await Assert.That(await Text(row + ".q")).IsEqualTo("a");
    }

    private const string PlainRows = "{name: \"list\", kind: \"dict\"}";

    private async Task ReadAll(global::app.type.item.@this? item)
    {
        if (item is global::app.type.item.dict.@this dict)
            foreach (var entry in dict.Entries(Ctx).ToList()) await ReadAll(await entry.Value());
        else if (item is global::app.type.item.list.@this list)
            foreach (var row in list.Items(Ctx).ToList()) await ReadAll(await row.Value());
    }

    [Test, Explicit]
    public async Task S530_BytesARow_Printed()
    {
        File("sends.schema.json", """{ "type": "array", "items": { "type": "object", "properties": { "id": { "type": "integer" }, "shipping": { "$ref": "shipping.schema.json" } } } }""");
        File("payments.schema.json", "{ \"type\": \"array\", \"items\": { \"type\": \"object\", \"anyOf\": [ " + CardOption + ", " + IbanOption + " ] } }");
        Func<int, string> order = i => $"{{\"id\":{i},\"shipping\":{{\"name\":\"n\",\"address\":{{\"street\":\"s\"}}}}}}";
        Func<int, string> payment = i => i % 2 == 0 ? "{\"card\":{\"number\":\"4\"}}" : "{\"iban\":\"x\"}";

        foreach (var (name, row, file) in new[] { ("orders with shipping", order, "sends.schema.json"), ("payments", payment, "payments.schema.json") })
        {
            var plain = await Cost(row, PlainRows);
            var typed = await Cost(row, file);
            Console.WriteLine($"BYTES {name}: saved {typed.saved / Rows} a row beside {plain.saved / Rows}; " +
                $"restored {typed.restored / Rows} allocated a row beside {plain.restored / Rows}");
        }
    }

    // ── 32 (148): a kept value whose file isn't read yet, given to what expects something else ──

    private static readonly System.Collections.Generic.Dictionary<string, string[]> Uses = new()
    {
        ["foreach"] = ["variable.set(Name=%out%, Value=\"\")",
            "loop.foreach(Collection=%V%, Item=%i%, Key=%key%); variable.set(Name=%out%, Value=\"%out%;%key%=%i%\")"],
        ["sort"] = ["list.query(List=%V%, Query={order: {}}); variable.set(Name=%out%, Value=%!data%)"],
        ["add to a list of text"] = ["variable.set(Name=%out%, Value=[\"a\"], Type={name: \"list\", kind: \"text\"})",
            "list.add(ListName=%out%, Value=%V%)"],
        ["join"] = ["list.join(ListName=%V%, Separator=\",\"); variable.set(Name=%out%, Value=%!data%)"],
        ["as list"] = ["variable.set(Name=%out%, Value=%V%, Type=\"list\")"],
        ["as image"] = ["variable.set(Name=%out%, Value=%V%, Type=\"image\")"],
        ["as path"] = ["variable.set(Name=%out%, Value=%V%, Type=\"path\")"],
        ["as url"] = ["variable.set(Name=%out%, Value=%V%, Type=\"url\")"],
        ["a list property"] = ["list.query(List=%V%, Query={}); variable.set(Name=%out%, Value=%!data%)"],
        ["a path property"] = ["file.exists(Path=%V%); variable.set(Name=%out%, Value=%!data%)"],
        ["a url property"] = ["http.request(Url=\"/ask\", BaseUrl=%V%); variable.set(Name=%out%, Value=%!data%)"],
    };

    public static IEnumerable<(string place, string use)> Given() =>
        from place in Places() from use in Uses.Keys select (place, use);

    // what the use answers for the variable `name`: what it left, or the error's key. Never a C# error
    private async Task<string> Used(string use, string name)
    {
        global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(App).Handler = _ => Task.FromResult(
            global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse("{}"));
        await Succeeds("variable.set(Name=%out%, Value=0)");
        var result = await Run(Uses[use].Select(step => step.Replace("%V%", $"%{name}%")).ToArray());
        if (!result.Success) await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        var answer = result.Success ? "left " + await Text("out") : "error " + result.Error!.Key;
        await Succeeds("variable.set(Name=%out%, Value=0)");
        return answer;
    }

    [Test]
    [MethodDataSource(nameof(Given))]
    public async Task S532_AKeptValue_GivenToWhatExpectsSomethingElse_AnswersAsOneNeverKept(string place, string use)
    {
        await Made($"{{{Sent}}}");
        var fresh = await Used(use, "form");

        await Kept(place);

        await Assert.That(await Used(use, "back")).IsEqualTo(fresh);
    }

    // ── 9 (148): a kept value goes out as the same bytes as a plain dict's. A debug dump alone shows its schema ──

    private static readonly string[] Outs = ["written out", "a json file", "an http body", "sent as plang", "a log line"];

    public static IEnumerable<(string place, string way)> GoingOut() =>
        from place in Places() from way in Outs select (place, way);

    private System.IO.MemoryStream? _log;
    private string _body = "";

    // what %name% is on the way out. A plang body is signed anew each time: what differs by the signing alone is left out
    private async Task<string> Out(string way, string name)
    {
        switch (way)
        {
            case "written out":
                var had = Output.Length;
                await Succeeds($"output.write(Data=%{name}%)");
                return Output[had..];
            case "a json file":
                await Succeeds($"file.save(Path=\"{name}.json\", Value=%{name}%)");
                return System.Convert.ToBase64String(System.IO.File.ReadAllBytes(At(name + ".json")));
            case "a log line":
                if (_log == null)
                {
                    _log = new();
                    App.actor.list.User.Channel.Register(new global::app.channel.type.stream.@this(App.actor.list.User.Channel,
                        "log", _log, global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
                }
                var at = (int)_log.Length;
                await Succeeds($"output.write(Data=%{name}%, Channel=\"log\")");
                return System.Text.Encoding.UTF8.GetString(_log.ToArray()[at..]);
            default:
                global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(App).Handler = async request =>
                {
                    _body = await request.Content!.ReadAsStringAsync();
                    return global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse("{}");
                };
                var header = way == "sent as plang" ? ", Header={\"Content-Type\": \"application/plang\"}" : "";
                await Succeeds($"http.request(Url=\"https://service.example/take\", Method=\"POST\", Body=%{name}%{header})");
                return way == "sent as plang"
                    ? System.Text.RegularExpressions.Regex.Replace(_body, "\"(nonce|created|signature)\":\"[^\"]*\"", "\"$1\":\"\"")
                    : _body;
        }
    }

    [Test]
    [MethodDataSource(nameof(GoingOut))]
    public async Task S509_AKeptValue_GoesOutAsAPlainDictDoes(string place, string way)
    {
        await Made($"{{{Sent}}}");
        await Kept(place);
        await Succeeds($"variable.set(Name=%plain%, Value={{{Sent}}})");

        var plain = await Out(way, "plain");

        await Assert.That(plain).IsNotEqualTo("");
        await Assert.That(await Out(way, "back")).IsEqualTo(plain);
    }

    // ── 39 (158): rows that are texts with a rule come back letter for letter ──

    // texts that look like something else: a number, a bool, a null, a container, a record of plang's own
    private static readonly string[] Alike =
    [
        "a", "5", "true", "null", "{}", "[1]", "", "a \"b\"\nc",
        "{\"type\":\"number\",\"value\":1}", "{\"@schema\":\"signature\",\"type\":\"text\",\"value\":\"x\"}",
    ];

    public static IEnumerable<(string place, string shape, string rule)> Ruled() =>
        from place in Places()
        from shape in new[] { "an array file", "a list of", "a dict", "a field" }
        from rule in new[] { "maxLength", "enum", "pattern", "minimum", "text", "number", "text or number" }
        select (place, shape, rule);

    [Test]
    [MethodDataSource(nameof(Ruled))]
    public async Task S539_RowsWithARule_ComeBackLetterForLetter(string place, string shape, string rule)
    {
        var row = rule switch
        {
            "maxLength" => """{ "type": "string", "maxLength": 100 }""",
            "enum" => "{ \"type\": \"string\", \"enum\": " + System.Text.Json.JsonSerializer.Serialize(Alike) + " }",
            "pattern" => """{ "type": "string", "pattern": "^[^#]*$" }""",
            "minimum" => """{ "type": "number", "minimum": 0 }""",
            "text" => """{ "type": "string" }""",
            "number" => """{ "type": "number" }""",
            _ => """{ "anyOf": [ { "type": "string" }, { "type": "number" } ] }""",
        };
        // in the union a `5` sent as a text stays a text, beside a 5 sent as a number
        object[] sent = rule switch { "minimum" or "number" => [0, 5, 1.5], "text or number" => [.. Alike, 5, 1.5], _ => [.. Alike] };
        // a plain text or number takes anything of its kind: what it refuses is a container, or a word
        object bad = rule switch { "minimum" => -1, "number" => "two", "enum" => "zzz", "pattern" => "#", _ => new string('x', 101) };

        var rows = System.Text.Json.JsonSerializer.Serialize(sent);
        var type = "\"r.schema.json\"";
        Func<string, int, string> at = (of, i) => $"{of}[{i}]";
        switch (shape)
        {
            case "an array file": File("r.schema.json", "{ \"type\": \"array\", \"items\": " + row + " }"); break;
            case "a list of": File("r.schema.json", row); type = "{name: \"list\", kind: \"r.schema.json\"}"; break;
            case "a dict":
                File("r.schema.json", "{ \"type\": \"object\", \"additionalProperties\": " + row + " }");
                rows = System.Text.Json.JsonSerializer.Serialize(sent.Select((one, i) => (one, i)).ToDictionary(each => "r" + each.i, each => each.one));
                at = (of, i) => $"{of}.r{i}";
                break;
            default:
                File("r.schema.json", "{ \"type\": \"object\", \"properties\": { \"rows\": { \"type\": \"array\", \"items\": " + row + " } } }");
                rows = "{\"rows\":" + rows + "}";
                at = (of, i) => $"{of}.rows[{i}]";
                break;
        }
        File("body.json", rows);
        await Succeeds("file.read(Path=\"body.json\"); variable.set(Name=%request%, Value=%!data%)",
            $"variable.set(Name=%form%, Value=%request%, Type={type})");
        var types = new List<string>();
        for (var i = 0; i < sent.Length; i++) types.Add(await Type(at("form", i)));

        await Kept(place);

        var wrong = new List<string>();
        for (var i = 0; i < sent.Length; i++)
        {
            var expected = System.Convert.ToString(sent[i], System.Globalization.CultureInfo.InvariantCulture)!;
            var read = await Read(at("back", i));
            await read.Value();
            if (!read.Success) { wrong.Add($"row {i} [{expected}]: {read.Error!.Key}: {read.Error.Message}"); continue; }
            var (text, its) = (await Text(at("back", i)), await Type(at("back", i)));
            if (text != expected || its != types[i]) wrong.Add($"row {i} [{expected}] ({types[i]}) came back [{text}] ({its})");
        }
        await Assert.That(string.Join("\n", wrong)).IsEqualTo("");

        // a plain text takes any text: there is nothing for it to refuse
        if (rule == "text") return;
        if (rule == "text or number") await Succeeds("variable.set(Name=%bad%, Value={a: 1})");
        else await Ctx.Variable.Set("bad", bad);
        await Stops([$"variable.set(Name=%{at("back", 0)}%, Value=%bad%)"]);
    }

    // ── 40 (158): a kept list of whole numbers refuses what one never kept does ──

    public static IEnumerable<(string place, string shape)> WholeRows() =>
        from place in Places()
        from shape in new[] { "an array file", "a list of", "a field", "a list of int" }
        select (place, shape);

    [Test]
    [MethodDataSource(nameof(WholeRows))]
    public async Task S540_AKeptListOfWholeNumbers_RefusesWhatOneNeverKeptDoes(string place, string shape)
    {
        var (file, type, value, rows) = shape switch
        {
            "an array file" => ("""{ "type": "array", "items": { "type": "integer" } }""", "\"n.schema.json\"", "[1]", ""),
            "a list of" => ("""{ "type": "integer" }""", "{name: \"list\", kind: \"n.schema.json\"}", "[1]", ""),
            "a field" => ("""{ "type": "object", "properties": { "rows": { "type": "array", "items": { "type": "integer" } } } }""",
                "\"n.schema.json\"", "{rows: [1]}", ".rows"),
            _ => ("{}", "{name: \"list\", kind: \"number<int>\"}", "[1]", ""),
        };
        File("n.schema.json", file);
        await Made(value, type.Trim('"'));

        // what each add is answered, and the rows it leaves
        async Task<string> Changes(string of)
        {
            var said = "";
            foreach (var added in new[] { "1.5", "\"two\"", "2" })
            {
                var result = await Run($"list.add(ListName=%{of}{rows}%, Value={added})");
                if (!result.Success) await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
                said += $"{added} {(result.Success ? "taken" : "refused")}; ";
            }
            var count = int.Parse((await Text($"{of}{rows}.count"))!);
            for (var i = 0; i < count; i++) said += $"[{await Text($"{of}{rows}[{i}]")} {await Type($"{of}{rows}[{i}]")}]";
            return said;
        }

        // a copy of the variable is changed: %form% is kept as made
        await Succeeds("variable.set(Name=%fresh%, Value=%form%)");
        var fresh = await Changes("fresh");
        // `number<int>` takes a fraction as it takes any number; a file's whole number doesn't
        if (shape != "a list of int") await Assert.That(fresh).StartsWith("1.5 refused; \"two\" refused; 2 taken; ");

        await Kept(place);

        await Assert.That(await Changes("back")).IsEqualTo(fresh);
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
