namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 1, <c>default</c> (rows 21-25) and reading a field (rows 26-34).</summary>
public class SchemaFieldTests : SchemaFixture
{
    private const string Page = "{\"type\":\"object\",\"properties\":{\"page\":{\"type\":\"integer\",\"default\":1},\"q\":{\"type\":\"string\"}}}";

    private Task Paged(string value)
    {
        File("page.schema.json", Page);
        return Made(value, "page.schema.json");
    }

    [Test] // 21
    public async Task S21_ADefault_FillsAFieldNotSent()
    {
        await Paged("{\"q\": \"x\"}");
        Listen();

        await Succeeds("variable.exists(Name=%form.page%); variable.set(Name=%there%, Value=%!data%)", "output.write(Data=%form%)");

        await Assert.That(await Text("form.page")).IsEqualTo("1");
        await Assert.That(await Text("there")).IsEqualTo("true");
        await Assert.That(Output).Contains("page");
    }

    [Test] // what a person sees of a written value: its fields, nothing about its schema
    public async Task Mine_AFormWrittenOut_IsItsPlainData()
    {
        await Made($"{{{Sent}}}");
        Listen();

        await Succeeds("output.write(Data=%form%)");

        await Assert.That(Output).Contains("jon@example.com");
        await Assert.That(Output).DoesNotContain("createUser");
    }

    [Test] // 22
    public async Task S22_ASentField_IsNotFilled()
    {
        await Paged("{\"page\": 7}");

        await Assert.That(await Text("form.page")).IsEqualTo("7");
    }

    [Test] // 23
    public async Task S23_ARequiredFieldWithADefault_IsFilled_NoProblem()
    {
        File("must.schema.json", "{\"type\":\"object\",\"properties\":{\"page\":{\"type\":\"integer\",\"default\":1}},\"required\":[\"page\"]}");

        await Made("{}", "must.schema.json");

        await Assert.That(await Text("form.page")).IsEqualTo("1");
    }

    [Test] // 24
    public async Task S24_ADefaultItsTypeRefuses_IsAnErrorInTheFile()
    {
        File("bad.schema.json", "{\"type\":\"object\",\"properties\":{\"page\":{\"type\":\"integer\",\"default\":\"abc\"}}}");

        await Stops(Make("{}", "bad.schema.json"), "bad.schema.json", "default");
    }

    [Test] // 25
    public async Task S25_InsideAnAddressNotSent_NothingIsFilled()
    {
        await Made("{\"name\": \"Jon\"}", "shipping.schema.json");

        await Assert.That(await Text("form.address.country")).IsNull();
    }

    private Task Jon(string more = "") => Made($"{{{Sent}{more}}}");

    [Test] // 26
    public async Task S26_AFieldNotSent_PrintsNothing_IsEmpty_AndIsBlankInAText()
    {
        await Jon();
        Listen();

        await Succeeds("output.write(Data=%form.phone%)");
        await Assert.That(Output.Trim()).IsEqualTo("");

        await Succeeds("variable.set(Name=%empty%, Value=false)",
            "condition.if(Left=%form.phone%, Operator=\"isempty\") { variable.set(Name=%empty%, Value=true) }",
            "variable.set(Name=%text%, Value=\"Call %form.phone%.\")");
        await Assert.That(await Text("empty")).IsEqualTo("true");
        await Assert.That(await Text("text")).IsEqualTo("Call .");
    }

    [Test] // 27
    [Arguments("output.write(Data=%form.phnoe%)")]
    [Arguments("condition.if(Left=%form.phnoe%, Operator=\"isempty\") { variable.set(Name=%ran%, Value=true) }")]
    [Arguments("variable.set(Name=%text%, Value=\"Call %form.phnoe%\")")]
    public async Task S27_AFieldNeitherHas_Stops_NamingIt(string step)
    {
        await Jon();

        await Stops([step], "phnoe", "createUser");
    }

    [Test] // 28
    public async Task S28_AFieldInsideAnAddressNotSent_IsEmpty()
    {
        await Made("{\"name\": \"Jon\"}", "shipping.schema.json");
        Listen();

        await Succeeds("output.write(Data=%form.address.street%)");

        await Assert.That(Output.Trim()).IsEqualTo("");
    }

    [Test] // 29
    public async Task S29_AnUndefinedFieldInsideAnAddressNotSent_Stops()
    {
        await Made("{\"name\": \"Jon\"}", "shipping.schema.json");

        await Stops(["output.write(Data=%form.address.stret%)"], "stret");
    }

    [Test] // 30
    [Arguments("{\"count\": 7}", "7")]
    [Arguments("{\"name\": \"a\"}", null)]
    public async Task S30_AFieldCalledCount_IsTheField(string value, string? count)
    {
        File("counter.schema.json", "{\"type\":\"object\",\"properties\":{\"name\":{\"type\":\"string\"},\"count\":{\"type\":\"integer\"}}}");
        await Made(value, "counter.schema.json");

        await Assert.That(await Text("form.count")).IsEqualTo(count);
    }

    [Test] // 31
    [Arguments("", "false")]
    [Arguments(", \"phone\": \"5551234\"", "true")]
    [Arguments(", \"phone\": \"\"", "true")]
    public async Task S31_Exists_AsksIfTheFieldIsThere(string more, string there)
    {
        await Jon(more);

        await Succeeds("variable.exists(Name=%form.phone%); variable.set(Name=%there%, Value=%!data%)");

        await Assert.That(await Text("there")).IsEqualTo(there);
    }

    [Test] // 32
    [Arguments("", "none")]
    [Arguments(", \"phone\": \"5551234\"", "5551234")]
    public async Task S32_SetDefault_WritesAFieldNotSent(string more, string phone)
    {
        await Jon(more);

        await Succeeds("variable.set(Name=%form.phone%, Value=\"none\", Default=true)");

        await Assert.That(await Text("form.phone")).IsEqualTo(phone);
    }

    [Test] // 33
    public async Task S33_WhereAFieldIsEmpty_OverRowsWithoutIt_IsEveryRow()
    {
        await Made($"[{{{Sent}}}, {{{Sent}}}]", Users);

        await Succeeds("list.query(List=%form%, Query={where: {field: \"phone\", op: \"isempty\"}}); variable.set(Name=%kept%, Value=%!data%)");

        await Assert.That(await Text("kept.count")).IsEqualTo("2");
    }

    [Test] // 34
    public async Task S34_TheNamesAndTheCount_AreOfWhatIsThere()
    {
        await Jon();

        await Succeeds("variable.set(Name=%names%, Value=%form!key.list%)");

        await Assert.That(await Text("form.count")).IsEqualTo("2");
        await Assert.That(await Text("names.count")).IsEqualTo("2");
    }

    // 34a: a field the schema has, not sent, given to a call: the name with nothing in it, never the caller's
    [Test]
    [Arguments("condition.if(Left=%phone%, Operator=\"isempty\") { output.write(Data=\"true\") }", "true")]
    [Arguments("output.write(Data=%phone%); output.write(Data=\"ran\")", "ran")]
    [Arguments("variable.exists(Name=%phone%); output.write(Data=%!data%)", "false")]
    [Arguments("variable.set(Name=%phone%, Value=\"none\", Default=true); output.write(Data=%phone%)", "none")]
    public async Task S34a_AFieldNotSent_GivenToACall_IsEmptyThere(string inFoo, string printed)
    {
        foreach (var callerHasItsOwn in new[] { false, true })
        {
            await Jon();
            await Goal("Foo", inFoo);
            if (callerHasItsOwn) await Succeeds("variable.set(Name=%phone%, Value=\"caller's\")");
            Listen();
            var from = Output.Length;

            await Succeeds("goal.call(Name=\"Foo\", Parameter=[{phone: %form.phone%}])");

            await Assert.That(Output[from..].Trim()).IsEqualTo(printed).Because($"the caller has its own: {callerHasItsOwn}");
            if (callerHasItsOwn) await Assert.That(await Text("phone")).IsEqualTo("caller's");
        }
    }

    // 34b: a field not sent, set to another variable, is as after a call (waits on decision 35, as 34a does)
    [Test]
    [Arguments("condition.if(Left=%y%, Operator=\"isempty\") { output.write(Data=\"true\") }", "true")]
    [Arguments("variable.set(Name=%y%, Value=\"none\", Default=true); output.write(Data=%y%)", "none")]
    public async Task S34b_AFieldNotSent_SetToAVariable_IsEmptyThere(string then, string printed)
    {
        await Jon();
        Listen();

        await Succeeds("variable.set(Name=%y%, Value=%form.phone%)", then);

        await Assert.That(Output.Trim()).IsEqualTo(printed);
    }
}
