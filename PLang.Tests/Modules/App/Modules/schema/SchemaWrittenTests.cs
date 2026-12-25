namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, row 45r: a word beside a schema that doesn't go with one is refused, never passed over; and
/// an app makes nothing of schemas before a step asks for one.</summary>
public class SchemaWrittenTests : SchemaFixture
{
    [Test] // 45r
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, strict: true}", "strict")]
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, strict: false}", "strict")]
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, template: \"plang\"}", "template")]
    [Arguments("{name: \"dict\", schema: {v: \"text\"}, kind: \"number\"}", "kind")]
    [Arguments("{name: \"createUser.schema.json\", strict: true}", "strict")]
    [Arguments("{name: \"createUser.schema.json\", template: \"plang\"}", "template")]
    [Arguments("{name: \"createUser.schema.json\", kind: \"number\"}", "kind")]
    [Arguments("{name: \"createUser.schema.json\", schema: {v: \"text\"}}", "schema")]
    [Arguments("{name: \"list\", kind: \"order.schema.json\", strict: true}", "strict")]
    [Arguments("{name: \"list\", kind: {name: \"dict\", schema: {v: \"text\"}, strict: true}}", "strict")]
    public async Task S45r_AWordThatDoesntGoWithASchema_IsRefusedByName(string type, string word)
    {
        await Stops(Make("{\"name\": \"a\", \"email\": \"b\"}", type), $"'{word}'");
    }

    [Test] // mine: a type held in a variable is read as strictly as one in the step
    public async Task Mine_ATypeInAVariable_WithAWordTypesDontHave_IsRefusedByName()
    {
        await Succeeds("variable.set(Name=%t%, Value={name: \"text\", phone: \"text\"})", "variable.set(Name=%request%, Value=\"a\")");

        await Stops(["variable.set(Name=%form%, Value=%request%, Type=%t%)"], "'phone'");
    }

    [Test] // mine: a file whose whole is one value names it too, sent as its text or as itself
    [Arguments("integer", "\"42\"", "number")]
    [Arguments("integer", "42", "number")]
    [Arguments("number", "1.5", "number")]
    [Arguments("boolean", "\"true\"", "bool")]
    [Arguments("boolean", "true", "bool")]
    [Arguments("string", "42", "text")]
    [Arguments("array", "[1]", "list")]
    public async Task Mine_AFileOfOneValue_NamesIt(string json, string value, string made)
    {
        File("whole.schema.json", $"{{\"type\": \"{json}\"}}");
        await Made(value, "whole.schema.json");

        await Assert.That(await Type("form")).IsEqualTo("whole");
        await Assert.That(await Text("form")).IsEqualTo(value.Trim('"'));
        foreach (var word in new[] { "whole", "whole.schema.json", made })
        {
            await Succeeds("variable.set(Name=%is%, Value=false)",
                $"condition.if(Left=%form%, Operator=\"is\", Right=\"{word}\") {{ variable.set(Name=%is%, Value=true) }}");
            await Assert.That(await Text("is")).IsEqualTo("true").Because(word);
        }
    }

    [Test] // mine: what is worked out from a value of a schema was never checked by it
    [Arguments("math.add(A=%form%, B=1)")]
    [Arguments("math.add(A=1, B=%form%)")]
    [Arguments("math.add(A=%form%, B=%form%)")]
    public async Task Mine_ASumOfASchemasNumber_IsAPlainNumber(string sum)
    {
        File("whole.schema.json", "{\"type\": \"integer\"}");
        await Made("42", "whole.schema.json");

        await Succeeds($"{sum}; variable.set(Name=%sum%, Value=%!data%)");

        await Assert.That(await Type("sum")).StartsWith("number");
    }

    [Test] // mine: a word a variable is written into is from a variable too; a file read before is known by its path
    public async Task Mine_AWordAfterIs_WithAVariableInIt_IsNeverLookedFor()
    {
        File("unread.schema.json", "{\"type\": \"object\"}");
        await Made("{\"name\": \"a\"}", "shipping.schema.json");
        await Made("{\"name\": \"a\", \"email\": \"b\"}");
        const string then = " { variable.set(Name=%is%, Value=true) }";
        await Succeeds("variable.set(Name=%kind%, Value=\"unread\")", "variable.set(Name=%is%, Value=false)");

        await Stops(["condition.if(Left=%form%, Operator=\"is\", Right=\"%kind%\")" + then], "Unknown type");
        await Stops(["condition.if(Left=%form%, Operator=\"is\", Right=\"%kind%.schema.json\")" + then], "Unknown type");

        await Succeeds("variable.set(Name=%kind%, Value=\"shipping\")",
            "condition.if(Left=%form%, Operator=\"is\", Right=\"%kind%.schema.json\")" + then);
        await Assert.That(await Text("is")).IsEqualTo("false");
    }

    [Test] // mine: a file somewhere in the app is known until it is gone, and found again where it is then
    public async Task Mine_AFileFoundByItsName_IsKnownUntilItIsGone()
    {
        File("deep/far.schema.json", "{\"type\": \"object\"}");
        await Made("{\"name\": \"a\", \"email\": \"b\"}");
        const string ask = "condition.if(Left=%form%, Operator=\"is\", Right=\"far\") { variable.set(Name=%is%, Value=true) }";
        await Succeeds("variable.set(Name=%is%, Value=false)", ask);

        // one the search would find now, were it asked again
        System.IO.File.Delete(At("deep/far.schema.json"));
        await Stops([ask], "Unknown type");
        File("other/far.schema.json", "{\"type\": \"object\"}");
        // the one step, run again and again
        await Goal("Ask", ask);
        await Succeeds("goal.call(Name=\"Ask\")", "goal.call(Name=\"Ask\")", "goal.call(Name=\"Ask\")");
        await Assert.That(await Text("is")).IsEqualTo("false");
    }

    [Test] // mine: a number json can't write is a problem whatever its kind
    [Arguments("double")]
    [Arguments("float")]
    public async Task Mine_ANumberJsonCantWrite_OfAKind_IsAProblem(string kind)
    {
        await Refused("{v: \"NaN\"}", $"{{name: \"dict\", schema: {{v: {{name: \"number\", kind: \"{kind}\"}}}}}}");

        await HasProblem("v", "type");
    }

    [Test] // mine: a row that wasn't sent the field is in no comparison, and last in an order
    public async Task Mine_ARowWithoutTheField_IsLeftOutOfAComparison_AndLastInAnOrder()
    {
        await Made("[{\"name\": \"a\", \"email\": \"a\"}, {\"name\": \"b\", \"email\": \"b\", \"age\": 30}, {\"name\": \"c\", \"email\": \"c\", \"age\": 10}]", Users);

        await Succeeds("list.query(List=%form%, Query={where: {field: \"age\", op: \">\", value: 20}}); variable.set(Name=%old%, Value=%!data%)",
            "list.query(List=%form%, Query={order: \"age\"}); variable.set(Name=%order%, Value=%!data%)");

        await Assert.That(await Text("old.count")).IsEqualTo("1");
        await Assert.That(await Text("order[0].name")).IsEqualTo("c");
        await Assert.That(await Text("order[2].name")).IsEqualTo("a");
        // a name that is no field of the schema is still the misspelling
        await Stops(["list.query(List=%form%, Query={where: {field: \"agee\", op: \"isempty\"}})"], "agee");
    }

    [Test] // mine: what stops and what goes on around a field that wasn't sent
    public async Task Mine_AFieldNotSent_IsNotAskedForTwice_AndAnUnsetVariableStillStops()
    {
        await Made("{\"name\": \"a\", \"email\": \"b\"}");

        await Assert.That(await Text("form.phone")).IsNull();
        await Stops(["variable.set(Name=%text%, Value=\"Call %fomr.phone%\")"], "fomr");
        await Stops(["variable.set(Name=%y%, Value=%form.phone.nope%); variable.set(Name=%text%, Value=\"%y%\")"], "nope");
        // a dict of no schema is as it was
        await Succeeds("variable.set(Name=%plain%, Value={a: 1})");
        await Stops(["variable.set(Name=%text%, Value=\"%plain.b%\")"], "b");
    }

    [Test] // mine: a field that may hold any value reads as empty too when it wasn't sent
    public async Task Mine_AFieldOfAnyValue_NotSent_IsEmpty()
    {
        File("note.schema.json", "{\"type\": \"object\", \"properties\": {\"name\": {\"type\": \"string\"}, \"extra\": {}}}");
        await Made("{\"name\": \"a\"}", "note.schema.json");

        await Succeeds("variable.set(Name=%text%, Value=\"[%form.extra%]\")", "variable.set(Name=%y%, Value=%form.extra%)",
            "variable.set(Name=%copy%, Value=\"[%y%]\")", "variable.exists(Name=%form.extra%); variable.set(Name=%there%, Value=%!data%)");

        await Assert.That(await Text("text")).IsEqualTo("[]");
        await Assert.That(await Text("copy")).IsEqualTo("[]");
        await Assert.That(await Text("there")).IsEqualTo("false");
    }

    [Test] // each type a field may have refuses by answering, so a value it can't take is a problem and no fault
    [Arguments("number")]
    [Arguments("bool")]
    [Arguments("date")]
    [Arguments("datetime")]
    [Arguments("time")]
    [Arguments("duration")]
    [Arguments("guid")]
    [Arguments("binary")]
    [Arguments("dict")]
    [Arguments("list")]
    public async Task Mine_AValueTheTypeCantTake_IsAProblem(string type)
    {
        foreach (var value in new[] { "\"sent-7731 !\"", "\"\"", "-5.5", "99999999999999999999999999", "true", "[1]", "{b: 1}" })
        {
            var result = await Run(Make($"{{v: {value}}}", $"{{name: \"dict\", schema: {{v: \"{type}\"}}}}"));

            if (!result.Success) await Assert.That(result.Error!.Key).IsEqualTo("ValidationError").Because($"{value} as {type}: {result.Error}");
        }
        // any text is bytes
        if (type == "binary") return;
        await Refused("{v: \"sent-7731 !\"}", $"{{name: \"dict\", schema: {{v: \"{type}\"}}}}", "sent-7731");
        await HasProblem("v", "type");
    }

    [Test] // mine: a list or a dict of plain types, written nested, checks what is in it
    public async Task Mine_ADictOfListsOfNumber_IsADict()
    {
        await Made("{\"a\": [1, 2]}", "{name: \"dict\", kind: {name: \"list\", kind: \"number\"}}");

        await Assert.That(await Type("form")).StartsWith("dict");
        await Refused("{\"a\": 5}", "{name: \"dict\", kind: {name: \"list\", kind: \"number\"}}");
        await HasProblem("a", "type");
    }
}
