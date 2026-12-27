namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, a schema's name (rows 35-41) and the other two forms (rows 42-45).</summary>
public class SchemaNameTests : SchemaFixture
{
    /// <summary><c>%answer%</c> is what <c>if %name% is type</c> says.</summary>
    private async Task Is(string name, string type, bool answer)
    {
        await Succeeds("variable.set(Name=%answer%, Value=false)",
            $"condition.if(Left=%{name}%, Operator=\"is\", Right=\"{type}\") {{ variable.set(Name=%answer%, Value=true) }}");
        await Assert.That(await Text("answer")).IsEqualTo(answer ? "true" : "false").Because($"%{name}% is {type}");
    }

    [Test] // 35
    public async Task S35_TheTypeIsTheFilesName()
    {
        await Made($"{{{Sent}}}");

        await Assert.That(await Type("form")).IsEqualTo("createUser");
    }

    [Test] // 35
    public async Task S35_AListOfOrders_SaysSo()
    {
        await Made("[{\"id\": 1}]", Orders);

        await Assert.That(await Type("form")).IsEqualTo("list<order>");
    }

    [Test] // 36
    public async Task S36_ItIsItsSchema_ADict_AndAnItem_NotAText()
    {
        await Made($"{{{Sent}}}");

        await Is("form", "createUser", true);
        await Is("form", "dict", true);
        await Is("form", "item", true);
        await Is("form", "text", false);
    }

    [Test] // 37
    public async Task S37_APlainDictWithTheSameFields_IsNotOne()
    {
        await Succeeds($"variable.set(Name=%plain%, Value={{{Sent}}})");

        await Is("plain", "createUser", false);
    }

    [Test] // 38
    public async Task S38_AMisspelledName_IsAnUnknownType()
    {
        await Made($"{{{Sent}}}", "dict");

        await Stops(["condition.if(Left=%form%, Operator=\"is\", Right=\"creatUser\") { variable.set(Name=%ran%, Value=true) }"], "creatUser");
    }

    private void TwoLines()
    {
        File("line.schema.json", "{\"type\":\"object\",\"properties\":{\"count\":{\"type\":\"integer\"}}}");
        File("orders/line.schema.json", "{\"type\":\"object\",\"properties\":{\"sku\":{\"type\":\"string\"}}}");
    }

    [Test] // 39
    public async Task S39_TwoFilesOfOneName_TheNameIsBoth_ThePathIsOne()
    {
        TwoLines();
        await Made("{\"sku\": \"a\"}", "orders/line.schema.json");

        await Is("form", "line", true);
        await Is("form", "orders/line.schema.json", true);

        await Made("{\"count\": 1}", "line.schema.json");
        await Is("form", "line", true);
        await Is("form", "orders/line.schema.json", false);
    }

    [Test] // 40
    public async Task S40_IsOnAnotherValue_DoesntHangOnWhatWasRead()
    {
        File("elsewhere/line.schema.json", "{\"type\":\"object\",\"properties\":{\"count\":{\"type\":\"integer\"}}}");
        await Succeeds("variable.set(Name=%plain%, Value={\"count\": 1})");

        await Is("plain", "line", false);
        await Made("{\"count\": 1}", "elsewhere/line.schema.json");
        await Is("plain", "line", false);
    }

    [Test] // 41
    public async Task S41_ATextSchema_IsATextAndItself()
    {
        File("phone.schema.json", "{\"type\":\"string\"}");
        await Made("\"5551234\"", "phone.schema.json");

        await Is("form", "phone", true);
        await Is("form", "text", true);
        await Succeeds("variable.set(Name=%has%, Value=false)",
            "condition.if(Left=%form%, Operator=\"startswith\", Right=\"555\") { variable.set(Name=%has%, Value=true) }",
            "variable.set(Name=%said%, Value=\"Call %form%\")");
        await Assert.That(await Text("has")).IsEqualTo("true");
        await Assert.That(await Text("said")).IsEqualTo("Call 5551234");
    }

    // mine: the schema goes with the value wherever it goes
    [Test]
    [Arguments("variable.set(Name=%other%, Value=%form%)")]
    [Arguments("variable.set(Name=%other%, Value=%form%, Type=\"dict\")")]
    [Arguments("variable.set(Name=%other%, Value=%form%, Type=\"createUser.schema.json\")")]
    [Arguments("variable.set(Name=%box%, Value={user: \"%form%\"}); variable.set(Name=%other%, Value=%box.user%)")]
    [Arguments("list.add(ListName=%rows%, Value=%form%); variable.set(Name=%other%, Value=%rows[0]%)")]
    public async Task Mine_AValueMoved_KeepsItsSchema(string move)
    {
        await Made($"{{{Sent}}}");

        await Succeeds(move);

        await Assert.That(await Type("other")).IsEqualTo("createUser");
        await ReadsEmpty("other.phone");
        await Stops(["output.write(Data=%other.phnoe%)"], "phnoe");
    }

    [Test] // mine: a goal handed the value
    public async Task Mine_AGoalHandedTheValue_KnowsItsFields()
    {
        await Made($"{{{Sent}}}");
        await Goal("Told", "variable.set(Name=%told%, Value=\"%user!type%:%user.phone%\")");

        await Succeeds("goal.call(Name=\"Told\", Parameter=[{user: %form%}]); variable.set(Name=%done%, Value=true)");

        await Assert.That(await Text("told")).IsEqualTo("createUser:");
    }

    // ── the other two forms ──

    [Test] // 42
    public async Task S42_TheShortForm_MakesItsFields()
    {
        await Made("{\"age\": \"30\"}", "{name: \"dict\", schema: {name: \"text\", age: \"number\"}}");

        await Assert.That(await Type("form")).IsEqualTo("dict");
        await Assert.That(await Type("form.age")).StartsWith("number");
        await ReadsEmpty("form.name");
        await Stops(["output.write(Data=%form.nmae%)"], "nmae");
    }

    [Test] // 43
    public async Task S43_AList_ADict_AndAFile_InTheShortForm()
    {
        File("address.schema.json", "{\"type\":\"object\",\"properties\":{\"street\":{\"type\":\"string\"},\"no\":{\"type\":\"integer\"}}}");

        await Made("{\"tags\": [1, 2], \"at\": {\"street\": 5}, \"billing\": {\"no\": \"7\"}}",
            "{name: \"dict\", schema: {tags: {name: \"list\", kind: \"text\"}, at: {name: \"dict\", schema: {street: \"text\"}}, billing: \"address.schema.json\"}}");

        await Assert.That(await Type("form.tags[0]")).IsEqualTo("text");
        await Assert.That(await Type("form.at.street")).IsEqualTo("text");
        await Assert.That(await Type("form.billing")).IsEqualTo("address");
        await Assert.That(await Type("form.billing.no")).StartsWith("number");
    }

    // 43a: a list of one would hide the sender's mistake (34)
    [Test]
    [Arguments("{name: \"dict\", schema: {tags: {name: \"list\", kind: \"text\"}}}")]
    [Arguments("tags.schema.json")]
    public async Task S43a_AListFieldSentOneText_IsAProblem(string type)
    {
        File("tags.schema.json", """{ "type": "object", "properties": { "tags": { "type": "array", "items": { "type": "string" } } } }""");

        await Refused("{tags: \"sent-red-7731\"}", type, "sent-red-7731");

        await HasProblem("tags", "type");
    }

    // ── 45l: a type held in a variable: the short form works, and it never names a file (34) ──

    [Test]
    public async Task S45l_ATypeInAVariable_WithTheShortFormsFields_Works()
    {
        await Succeeds("variable.set(Name=%t%, Value={name: \"dict\", schema: {age: \"number\"}})",
            "variable.set(Name=%request%, Value={age: \"3\"})",
            "variable.set(Name=%form%, Value=%request%, Type=%t%)");

        await Assert.That(await Type("form.age")).StartsWith("number");
    }

    [Test] // the file has a word no schema has: an error that names it would show the file was read
    [Arguments("\"marked.schema.json\"", "{a: \"1\"}")]
    [Arguments("{name: \"marked.schema.json\"}", "{a: \"1\"}")]
    [Arguments("{name: \"list\", kind: \"marked.schema.json\"}", "[{a: \"1\"}]")]
    [Arguments("{name: \"dict\", schema: {a: \"marked.schema.json\"}}", "{a: {}}")] // mine: a field's type in it
    public async Task S45l_AFileNamedByAVariable_Stops_AndIsNotRead(string type, string value)
    {
        File("marked.schema.json", "{ \"type\": \"object\", \"marker7731\": 1 }");
        await Succeeds($"variable.set(Name=%t%, Value={type})", $"variable.set(Name=%request%, Value={value})");

        var result = await Run("variable.set(Name=%form%, Value=%request%, Type=%t%)");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.ToString()).DoesNotContain("marker7731");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    [Test] // mine (34, the coder's): a file named by a text that holds a variable is named by the variable too
    public async Task Mine_AFileNamedByATextHoldingAVariable_Stops_AndIsNotRead()
    {
        File("marked.schema.json", "{ \"type\": \"object\", \"marker7731\": 1 }");
        await Succeeds("variable.set(Name=%x%, Value=\"marked\")", "variable.set(Name=%request%, Value={a: \"1\"})");

        var result = await Run("variable.set(Name=%form%, Value=%request%, Type=\"%x%.schema.json\")");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
        await Assert.That(result.Error.ToString()).DoesNotContain("marker7731");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    [Test] // 44
    public async Task S44_AnUnknownTypeInTheShortForm_NamesItAndItsField()
    {
        await Stops(Make("{\"name\": \"a\"}", "{name: \"dict\", schema: {name: \"txet\"}}"), "txet", "name");
    }

    [Test] // 45
    public async Task S45_ADictOfNumber_TakesAnyName()
    {
        await Made("{\"apple\": \"3\"}", Numbers);

        await Assert.That(await Type("form.apple")).StartsWith("number");
        await ReadsEmpty("form.pear");
    }

    // ── 45af: a file named as one of plang's types goes by its whole file name; the word alone stays plang's (73) ──

    private const string OneId = "{\"type\": \"object\", \"properties\": {\"id\": {\"type\": \"integer\"}}}";

    private Task MadeNamed(string name)
    {
        File($"{name}.schema.json", OneId);
        return Made("{id: \"1\"}", $"{name}.schema.json");
    }

    [Test]
    [Arguments("event")]
    [Arguments("message")]
    [Arguments("file")]
    [Arguments("image")]
    [Arguments("goal")]
    [Arguments("text")]
    public async Task S45af_AValueGoesByTheWholeFileName_AndIsADict(string name)
    {
        await MadeNamed(name);

        await Is("form", $"{name}.schema.json", true);
        await Is("form", name, false);
        await Is("form", "dict", true);
        await Assert.That(await Type("form")).IsEqualTo($"{name}.schema.json");
    }

    [Test] // red until a type is compared with a text (52), whatever the file is named
    [Arguments("event")]
    [Arguments("text")]
    public async Task Waits52_S45af_ItsTypeEqualsTheFileName(string name)
    {
        await MadeNamed(name);

        await Succeeds("variable.set(Name=%same%, Value=false)",
            $"condition.if(Left=%form!type%, Operator=\"==\", Right=\"{name}.schema.json\") {{ variable.set(Name=%same%, Value=true) }}");
        await Assert.That(await Text("same")).IsEqualTo("true");
    }

    [Test]
    [Arguments("event")]
    [Arguments("message")]
    [Arguments("file")]
    [Arguments("image")]
    [Arguments("goal")]
    [Arguments("text")]
    public async Task S45af_ARowOfAListOfThem_GoesByItToo(string name)
    {
        File($"{name}.schema.json", OneId);
        await Made("[{id: \"1\"}]", $"{{name: \"list\", kind: \"{name}.schema.json\"}}");

        await Is("form[0]", $"{name}.schema.json", true);
        await Is("form[0]", name, false);
        await Assert.That(await Type("form[0]")).IsEqualTo($"{name}.schema.json");
    }

    // stage 5, not 73: the store doesn't give a schema's value its type back yet, whatever the file is named
    [Test]
    [Arguments("event")]
    [Arguments("message")]
    [Arguments("file")]
    [Arguments("image")]
    [Arguments("goal")]
    [Arguments("text")]
    public async Task Stage5_S45af_SavedToTheStoreAndReadBack_ItIsTheSame(string name)
    {
        await MadeNamed(name);

        var saved = await App.store.Set("kept", name, await Ctx.Variable.Get("form"));
        await Assert.That(saved.Success).IsTrue().Because(saved.Error?.Message ?? "");
        var back = await App.store.Get<global::app.type.item.dict.@this>("kept", name);
        await Assert.That(back.Success).IsTrue().Because(back.Error?.Message ?? "");
        await Ctx.Variable.Set("back", await back.Value());

        await Is("back", $"{name}.schema.json", true);
        await Is("back", name, false);
    }

    [Test] // plang's own image never becomes one of the file's
    public async Task S45af_AnImageOfPlangsOwn_IsNotTheFiles()
    {
        File("image.schema.json", OneId);
        System.IO.File.WriteAllBytes(At("photo.png"), [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D]);
        await Succeeds("file.read(Path=\"/photo.png\"); variable.set(Name=%photo%, Value=%!data%)");

        await Is("photo", "image", true);
        await Is("photo", "image.schema.json", false);
    }

    [Test]
    public async Task S45af_ATextOfPlangsOwn_IsNotTheFiles()
    {
        File("text.schema.json", OneId);
        await Succeeds("variable.set(Name=%word%, Value=\"abc\")");

        await Is("word", "text", true);
        await Is("word", "text.schema.json", false);
    }

    [Test] // and a value of the file's is never taken for an image: as a text it is any dict
    public async Task S45af_AValueOfImageSchema_AsText_IsWrittenAsAnyDict()
    {
        await MadeNamed("image");
        Listen();

        await Succeeds("variable.set(Name=%t%, Value=%form%, Type=\"text\")", "output.write(Data=%t%)");

        await Assert.That(Output.Replace(" ", "").Replace("\n", "").Replace("\r", "")).Contains("{\"id\":1}");
    }

    // ── 45ad: a schema file may have the name of one of plang's kinds (70) ──

    [Test]
    [Arguments("order")]
    [Arguments("group")]
    [Arguments("json")]
    public async Task S45ad_AValueOfASchemaNamedAsAPlangKind_IsIt_AndAPlainDictIsNot(string name)
    {
        File($"{name}.schema.json", "{\"type\": \"object\", \"properties\": {\"id\": {\"type\": \"integer\"}}}");
        await Made("{id: \"1\"}", $"{name}.schema.json");

        await Is("form", name, true);
        await Is("request", name, false);
    }

    [Test]
    [Arguments("order")]
    [Arguments("group")]
    [Arguments("json")]
    public async Task S45ad_ARowOfAListOfIt_IsIt(string name)
    {
        File($"{name}.schema.json", "{\"type\": \"object\", \"properties\": {\"id\": {\"type\": \"integer\"}}}");
        await Made("[{id: \"1\"}]", $"{{name: \"list\", kind: \"{name}.schema.json\"}}");

        await Is("form[0]", name, true);
    }

    // ── 45ae: a text with a whole value in it, inside a foreach ──

    [Test]
    [Arguments("{name: \"list\", kind: \"order.schema.json\"}", "type order")]
    [Arguments("{name: \"list\", kind: \"dict\"}", "type dict")]
    public async Task S45ae_ATextWithAWholeValueInIt_InAForeach_HoldsItAsJson(string type, string said)
    {
        await Made("[{id: 1}, {id: 3}]", type);
        Listen();

        await Succeeds("loop.foreach(Collection=%form%, Item=%order%); output.write(Data=\"row %order% type %order!type%\")");

        var output = Output.Replace(" ", "").Replace("\n", "").Replace("\r", "");
        await Assert.That(output).Contains("row{\"id\":1}" + said.Replace(" ", ""));
        await Assert.That(output).Contains("row{\"id\":3}" + said.Replace(" ", ""));
    }

    // the part that failed for the builder: a second whole value in the same text, plain dicts too
    [Test]
    [Arguments("{name: \"list\", kind: \"order.schema.json\"}")]
    [Arguments("{name: \"list\", kind: \"dict\"}")]
    public async Task S45ae_TwoWholeValuesInOneText_AreBothThere(string type)
    {
        await Made("[{id: 1}, {id: 3}]", type);
        Listen();

        await Succeeds("output.write(Data=\"%form[0]% and %form[1]%\")");

        var output = Output.Replace(" ", "").Replace("\n", "").Replace("\r", "");
        await Assert.That(output).Contains("{\"id\":1}and{\"id\":3}");
    }

    [Test] // 45
    public async Task S45_ADictOfNumber_RefusesAText()
    {
        await Refused("{\"apple\": \"sent-abc-7731\"}", Numbers, "sent-abc-7731");

        await HasProblem("apple", "type");
    }

    [Test] // 45a
    public async Task S45a_FieldsNamedAsATypesWords_AreOrdinaryFields()
    {
        await Made("{\"name\": \"a\", \"kind\": \"2\", \"strict\": \"c\", \"template\": \"d\"}",
            "{name: \"dict\", schema: {name: \"text\", kind: \"number\", strict: \"text\", template: \"text\"}}");

        await Assert.That(await Type("form")).IsEqualTo("dict");
        await Assert.That(await Text("form.name")).IsEqualTo("a");
        await Assert.That(await Type("form.kind")).StartsWith("number");
        await Assert.That(await Text("form.strict")).IsEqualTo("c");
        await Assert.That(await Text("form.template")).IsEqualTo("d");
        await Assert.That(await Text("form.count")).IsEqualTo("4");
    }

    [Test] // 45b
    public async Task S45b_AWordTypesDontHave_IsNamed()
    {
        await Stops(Make("{\"phone\": \"1\"}", "{name: \"text\", phone: \"text\"}"), "phone");
    }

    [Test] // 45c
    public async Task S45c_AListOfASchema_OnADict_IsRefused()
    {
        await Refused("{\"id\": \"sent-id-7731\"}", Orders, "sent-id-7731");

        var problems = await Problems();
        await Assert.That(problems.Count).IsEqualTo(1);
        await Assert.That(problems[0].Field).IsEqualTo("");
    }

    // 45e: a dict is no number and no list, a list no dict: the set stops, as a text's does
    [Test]
    [Arguments("{\"a\": 1}", "{name: \"number\"}", "number")]
    [Arguments("{\"a\": 1}", "{name: \"list\"}", "list")]
    [Arguments("[1]", "{name: \"dict\"}", "dict")]
    public async Task S45e_AContainerAsAnotherType_Stops(string value, string type, string named)
    {
        await Stops(Make(value, type), named);

        await Assert.That(await IsSet("form")).IsFalse();
    }

    // 45f: what can't be made a secret says so: left as it was, the program would think it hidden and it would show
    [Test]
    [Arguments("variable.set(Name=%request%, Value={\"a\": \"sent-secret-7731\"})")]
    [Arguments("variable.set(Name=%request%, Value=[\"sent-secret-7731\"])")]
    [Arguments("crypto.hash(Data=\"sent-secret-7731\"); variable.set(Name=%request%, Value=%!data%)")]
    public async Task S45f_AsSensitive_OnADictAListOrAHash_Stops(string value)
    {
        var result = await Run(value, "variable.set(Name=%form%, Value=%request%, Type=\"sensitive\")");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains("sensitive");
        await Assert.That(result.Error.ToString()).DoesNotContain("sent-secret-7731");
        await Assert.That(await IsSet("form")).IsFalse();
    }

    // 45g: a dict or a list as text is the text a template gives for it
    [Test]
    [Arguments("{\"name\": \"a\", \"age\": 1}")]
    [Arguments("{\"at\": {\"street\": \"s\"}, \"tags\": [1, 2]}")]
    [Arguments("[1, \"two\"]")]
    [Arguments("[{\"a\": 1}, 2]")]
    [Arguments("{}")]
    [Arguments("[]")]
    public async Task S45g_AContainerAsText_IsTheTextATemplateGives(string value)
    {
        await Succeeds($"variable.set(Name=%request%, Value={value})",
            "variable.set(Name=%said%, Value=\"form: %request%\")",
            "variable.set(Name=%form%, Value=%request%, Type=\"text\")");

        await Assert.That(await Type("form")).IsEqualTo("text");
        await Assert.That("form: " + await Text("form")).IsEqualTo(await Text("said"));
    }

    // 45i: only `as` changes: a dict beside its own json is still not comparable (green, must stay)
    [Test]
    public async Task S45i_ADictBesideItsJson_AnswersAsBefore()
    {
        // a lone "%form%" is the dict itself, so the text is taken from beside a word
        await Succeeds("variable.set(Name=%form%, Value={\"a\": 1})", "variable.set(Name=%said%, Value=\"form: %form%\")",
            "variable.set(Name=%ran%, Value=false)");
        await Ctx.Variable.Set("json", (await Text("said"))!["form: ".Length..]);
        await Assert.That(await Type("json")).IsEqualTo("text");

        await Stops(["condition.if(Left=%form%, Operator=\"==\", Right=%json%) { variable.set(Name=%ran%, Value=true) }"],
            "cannot be compared");

        await Assert.That(await Text("ran")).IsEqualTo("false");
    }

    // 45j: plang writes no dict as md, and says which it was asked for
    [Test]
    [Arguments("md")]
    public async Task S45j_ADictAsATextOfAKindItCantBeWrittenIn_Stops(string kind)
    {
        await Stops(Make("{\"a\": 1}", $"{{name: \"text\", kind: \"{kind}\"}}"), kind);

        await Assert.That(await IsSet("form")).IsFalse();
    }

    private async Task<string> Formal(global::app.goal.@this goal)
    {
        var lines = new List<string>();
        foreach (var row in goal.Step.Items(Ctx))
        {
            var writer = new global::app.goal.step.action.formal.Writer(Ctx);
            await ((global::app.goal.step.@this)row.Peek()).Code.Output(writer);
            lines.Add(writer.ToString()!);
        }
        return string.Join("\n", lines);
    }

    [Test] // 45d: written to a .pr and read back (Goal does), then its formal read again
    [Arguments("{\"name\": \"a\", \"email\": \"b\"}", "createUser.schema.json", "createUser", "createUser.schema.json")]
    [Arguments("[{\"id\": 1}]", "{name: \"list\", kind: \"order.schema.json\"}", "list<order>", "order.schema.json")]
    [Arguments("{\"a\": 1}", "{name: \"dict\", kind: \"number\"}", "dict<number>", "number")]
    [Arguments("{\"name\": \"a\"}", "{name: \"dict\", schema: {name: \"text\", phone: \"text\"}}", "dict", "phone")]
    [Arguments("{\"at\": {\"street\": \"s\"}}", "{name: \"dict\", schema: {tags: {name: \"list\", kind: \"text\"}, at: {name: \"dict\", schema: {street: \"text\"}}}}", "dict", "tags")]
    public async Task S45d_AType_IsTheSame_ThroughThePrAndTheFormal(string value, string type, string made, string written)
    {
        var goal = await Goal("Start", Make(value, type));

        var formal = await Formal(goal);
        await Assert.That(formal).Contains(written);

        var again = await Goal("Start", formal.Split('\n'));
        await Assert.That(await Formal(again)).IsEqualTo(formal);

        var result = await again.Start(Ctx);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Type("form")).IsEqualTo(made);
    }
}
