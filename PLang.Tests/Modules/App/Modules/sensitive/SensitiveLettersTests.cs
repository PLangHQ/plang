namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A step that works with a value's letters (a join, a group, an index, a base64, a contract) asks the value for
/// them: a secret, and a dict or a list that holds one, stops there. Without one the step answers what it always
/// did.</summary>
public class SensitiveLettersTests : SensitiveFixture
{
    private async Task Holding(string form = "{\"p\": %password%}")
    {
        await Secret("password");
        await Run($"variable.set(Name=%form%, Value={form})");
    }

    // the step stops, nothing is written, and neither the error nor the result shows the secret
    private async Task<global::app.data.@this> Stopped(params string[] steps)
    {
        var result = await Run([.. steps, "variable.set(Name=%out%, Value=%!data%)"]);
        await StopsKeeping(result);
        await Assert.That(await IsSet("out")).IsFalse();
        return result;
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("\"Bearer %password%\"")]
    [Arguments("%form%")]
    [Arguments("[%password%]")]
    public async Task Join_OfASecret_Stops_AndSaysToWriteOneText(string element)
    {
        await Holding();
        await Run($"variable.set(Name=%list%, Value=[\"salt-\", {element}])");

        var result = await Stopped("list.join(ListName=%list%, Separator=\",\")");

        await Assert.That(result.Error!.Message).Contains("\"%salt%%password%\"");
    }

    // what goes between the elements is text too
    [Test]
    [Arguments("%password%")]
    [Arguments("\"-%password%-\"")]
    [Arguments("%form%")]
    public async Task Join_WithASecretBetween_Stops(string separator)
    {
        await Holding();
        await Run("variable.set(Name=%list%, Value=[\"a\", \"b\"])");

        await Stopped($"list.join(ListName=%list%, Separator={separator})");
    }

    [Test]
    [Arguments("5", "a5b")]
    [Arguments("true", "atrueb")]
    [Arguments("\"comma\"", "a,b")]
    [Arguments("\" - \"", "a - b")]
    public async Task Join_WithATextBetween_IsAsItWas(string separator, string text)
    {
        var result = await Run($"variable.set(Name=%between%, Value={separator})", "variable.set(Name=%list%, Value=[\"a\", \"b\"])",
            "list.join(ListName=%list%, Separator=%between%)", "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("out")).IsEqualTo(text);
    }

    // an element that can't be read is the join's error, whole, and no advice about secrets; one that holds nothing is
    // an empty text
    [Test]
    public async Task Join_OfAnElementThatCantBeRead_SaysWhy()
    {
        await Unreadable();

        var result = await Run("list.join(ListName=%list%, Separator=\",\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("Broken");
        await Assert.That(result.Error.Message).DoesNotContain("secret");
    }

    [Test]
    public async Task Group_ByAFieldThatCantBeRead_SaysWhy()
    {
        await Unreadable();

        var result = await Run("list.query(List=%rows%, Query={group: \"name\"})");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("it broke");
    }

    [Test]
    public async Task AContract_ThatCantBeRead_SaysWhy()
    {
        App.TestIdentity();
        await Unreadable();

        var result = await Run("signing.sign(Data=\"an order\", Contracts=%list%)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("Broken");
    }

    // %list% whose second element's read failed, and %rows% whose name did
    private async Task Unreadable()
    {
        var broken = Ctx.Error(new global::app.error.@this("it broke", "Broken", 500));
        var type = App.type.list["list"];
        await Ctx.Variable.Set(new global::app.data.@this("list", new global::app.type.item.list.@this(new List<object?> { "a", broken }, type), context: Ctx));
        var row = new global::app.type.item.dict.@this(App.type.list["dict"]).Set("name", broken);
        await Ctx.Variable.Set(new global::app.data.@this("rows", new global::app.type.item.list.@this(new List<object?> { row }, type), context: Ctx));
    }

    [Test]
    public async Task Join_OfAnElementThatHoldsNothing_IsAsItWas()
    {
        var result = await Run("variable.set(Name=%list%, Value=[\"a\", null, \"b\"])", "list.join(ListName=%list%, Separator=\",\")",
            "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("out")).IsEqualTo("a,null,b");
    }

    // a field's name is text: a secret there would name the field ****
    [Test]
    [Arguments("{group: %password%}")]
    [Arguments("{order: %password%}")]
    [Arguments("{order: {field: %password%, desc: true}}")]
    [Arguments("{where: {field: %password%, op: \"==\", value: 1}}")]
    [Arguments("{where: {field: \"****\", op: %password%, value: 1}}")]
    [Arguments("{group: \"x%password%\"}")]
    [Arguments("{group: %form%}")]
    [Arguments("{where: {field: %form%, op: \"==\", value: 1}}")]
    public async Task AQuery_NamingAFieldByASecret_Stops(string query)
    {
        await Holding();
        await Run("variable.set(Name=%list%, Value=[{\"****\": 1, \"x****\": 1, \"{p: ****}\": 1}, {\"****\": 2, \"x****\": 2, \"{p: ****}\": 2}])");

        await Stopped($"list.query(List=%list%, Query={query})");
    }

    [Test]
    [Arguments("{group: %name%}")]
    [Arguments("{order: %name%}")]
    [Arguments("{where: {field: %name%, op: \"==\", value: 1}}")]
    [Arguments("{group: 7}")]
    [Arguments("{where: {field: 7, op: \"==\", value: 1}}")]
    public async Task AQuery_NamingAFieldByAVariable_IsAsItWas(string query)
    {
        var result = await Run("variable.set(Name=%name%, Value=\"n\")", "variable.set(Name=%list%, Value=[{\"n\": 1, \"7\": 1}])",
            $"list.query(List=%list%, Query={query})", "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(((global::app.type.item.list.@this)(await (await Ctx.Variable.Get("out")).Value())!).Items(Ctx).Count()).IsEqualTo(1);
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("%form%")]
    public async Task ADict_AskedWhetherItHasASecretAsAKey_Stops(string key)
    {
        await Holding();
        await Run("variable.set(Name=%users%, Value={\"****\": 1, \"{p: ****}\": 1})");

        var result = await Stopped($"condition.if(Left=%users%, Operator=\"contains\", Right={key}) {{ variable.set(Name=%ran%, Value=true) }}");

        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside");
        await Assert.That(await IsSet("ran")).IsFalse();
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("%form%")]
    public async Task ADirectory_AskedWhetherItHoldsASecret_Stops(string name)
    {
        await Holding();
        await Directory();

        await Stopped($"condition.if(Left=%dir%, Operator=\"contains\", Right={name}) {{ variable.set(Name=%ran%, Value=true) }}");

        await Assert.That(await IsSet("ran")).IsFalse();
    }

    [Test]
    [Arguments("\"notes\"", true)]
    [Arguments("2024", true)]
    [Arguments("\"nothing-like-it\"", false)]
    public async Task ADirectory_AskedWhetherItHoldsAName_IsAsItWas(string name, bool answer)
    {
        await Directory();

        await Answers($"Left=%dir%, Operator=\"contains\", Right={name}", answer);
    }

    // %dir%, holding notes-2024.txt and ****.txt
    private async Task Directory()
    {
        var folder = System.IO.Path.Combine(Dir, "held");
        System.IO.Directory.CreateDirectory(folder);
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(folder, "notes-2024.txt"), "a");
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(folder, "{p ****}.txt"), "a");
        await Ctx.Variable.Set(new global::app.data.@this("dir", new global::app.type.item.directory.@this(
            global::app.type.item.path.@this.Resolve("/held", Ctx), App.type.list[typeof(global::app.type.item.directory.@this)]), context: Ctx));
    }

    // a path's letters are where it is: its file is never read for them
    [Test]
    public async Task APath_AskedHowItStarts_ReadsNoFile()
    {
        await Ctx.Variable.Set(new global::app.data.@this("path",
            global::app.type.item.path.@this.Resolve("/not/there.txt", Ctx), context: Ctx));
        var written = (await (await Ctx.Variable.Get("path")).Value())!.ToString()!;

        await Answers($"Left=%path%, Operator=\"startswith\", Right=\"{written[..4]}\"", true);
        await Answers("Left=%path%, Operator=\"startswith\", Right=\"zzz\"", false);
    }

    [Test]
    [Arguments("[1.2345, \"a\", true]", "1.2345,a,true")]
    [Arguments("[{\"a\": 1}, [1, 2]]", "{a: 1},[1, 2]")]
    public async Task Join_WithoutASecret_IsAsItWas(string list, string text)
    {
        var result = await Run($"variable.set(Name=%list%, Value={list})", "list.join(ListName=%list%, Separator=\",\")",
            "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("out")).IsEqualTo(text);
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("%form%")]
    public async Task Group_ByAFieldHoldingASecret_Stops(string field)
    {
        await Holding();
        await Run($"variable.set(Name=%list%, Value=[{{\"name\": {field}, \"n\": 1}}, {{\"name\": \"a\", \"n\": 2}}])");

        await Stopped("list.query(List=%list%, Query={group: \"name\"})");
    }

    [Test]
    public async Task Group_WithoutASecret_IsAsItWas()
    {
        var result = await Run("variable.set(Name=%list%, Value=[{\"name\": 1.5, \"n\": 1}, {\"name\": \"a\", \"n\": 2}, {\"name\": 1.5, \"n\": 3}])",
            "list.query(List=%list%, Query={group: \"name\"})", "variable.set(Name=%out%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var groups = (global::app.type.item.list.@this)(await (await Ctx.Variable.Get("out")).Value())!;
        await Assert.That(groups.Items(Ctx).Count()).IsEqualTo(2);
        await Assert.That(await Written(await Ctx.Variable.Get("out"), global::app.View.Out)).Contains("1.5");
    }

    // read and written: two secrets would share one slot, "****"
    [Test]
    [Arguments("variable.set(Name=%x%, Value=%users[%password%]%)")]
    [Arguments("variable.set(Name=%users[%password%]%, Value=1)")]
    [Arguments("variable.set(Name=%users[%password%].name%, Value=1)")]
    [Arguments("variable.set(Name=%x%, Value=%users[%form%]%)")]
    [Arguments("variable.set(Name=%users[%form%]%, Value=1)")]
    public async Task AnIndex_ThatIsASecret_Stops(string step)
    {
        await Holding();
        // each key as it would show, holding a dict: without the stop the step reads or writes it
        await Run("variable.set(Name=%users%, Value={\"****\": {\"name\": \"someone\"}, \"{p: ****}\": {\"name\": \"other\"}})");

        var result = await Stopped(step);

        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside").Because(result.Error.Message);
        await Assert.That(await IsSet("x")).IsFalse();
        await Assert.That(await Written(await Ctx.Variable.Get("users"), global::app.View.Out)).Contains("someone");
    }

    [Test]
    [Arguments("\"a\"", "b")]
    [Arguments("1", "one")]
    public async Task AnIndex_WithoutASecret_IsAsItWas(string key, string value)
    {
        var result = await Run($"variable.set(Name=%key%, Value={key})", "variable.set(Name=%users%, Value={\"a\": \"b\", \"1\": \"one\"})",
            "variable.set(Name=%x%, Value=%users[%key%]%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo(value);
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("\"user:%password%\"")]
    public async Task Base64_OfASecret_StopsWhereItIsUsed(string value)
    {
        Listen();
        await Holding();
        await Run($"variable.set(Name=%b%, Value={value}, Type=\"base64\")");

        var result = await Run("output.write(Data=%b%)");

        await StopsKeeping(result);
        // the base64 of what a secret shows
        await Assert.That(Output).DoesNotContain("KioqKg");
        await Stopped("crypto.hash(Data=%b%)");
    }

    [Test]
    public async Task Base64_WithoutASecret_IsAsItWas()
    {
        Listen();

        var result = await Run("variable.set(Name=%b%, Value=\"abc\", Type=\"base64\")", "output.write(Data=%b%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("YWJj");
    }

    // a dict or a list a base64 is made from is written as its json, indented
    [Test]
    [Arguments("{\"p\": %password%}", null)]
    [Arguments("[1, %password%]", null)]
    [Arguments("{\"a\": 1}", "ewogICJhIjogMQp9")]
    public async Task Base64_OfAValue_IsItsJson_AndStopsAtASecret(string value, string? text)
    {
        await Holding(value);
        var held = await (await Ctx.Variable.Get("form")).Value();
        var data = new global::app.data.@this("b", global::app.type.item.base64.@this.Create(held,
            App.type.list[typeof(global::app.type.item.base64.@this)], Ctx.Ok("")), context: Ctx);

        var read = await data.Value();

        if (text != null) await Assert.That(read!.ToString()).IsEqualTo(text);
        else await StopsKeeping(data);
    }

    // a contract goes out readable, and two secrets shown would be one contract
    [Test]
    [Arguments("[%password%]")]
    [Arguments("[\"C0\", \"for %password%\"]")]
    [Arguments("[%form%]")]
    public async Task AContract_ThatIsASecret_Stops_Signing(string contracts)
    {
        App.TestIdentity();
        await Holding();

        var result = await Stopped($"signing.sign(Data=\"an order\", Contracts={contracts})");

        await Assert.That(result.Error!.Message).Contains("contract");
        await Assert.That(result.Error.Message).DoesNotContain("an order");
    }

    // the data is a variable, and the secret is in the contract: the data is not what is named
    [Test]
    public async Task ASecretContract_IsNotSaidToBeInTheData()
    {
        App.TestIdentity();
        await Holding();
        await Run("variable.set(Name=%order%, Value={\"id\": 1})");

        var result = await Stopped("signing.sign(Data=%order%, Contracts=[%form%])");

        await Assert.That(result.Error!.Message).DoesNotContain("order");
        await Assert.That(result.Error.Message).Contains("contract");
    }

    [Test]
    [Arguments("[%password%]")]
    [Arguments("[\"C0\", \"for %password%\"]")]
    [Arguments("[%form%]")]
    public async Task AContract_ThatIsASecret_Stops_Verifying(string contracts)
    {
        App.TestIdentity();
        await Holding();
        var signed = await Run("signing.sign(Data=\"an order\", Contracts=[\"****\"])", "variable.set(Name=%signed%, Value=%!data%)");
        await Assert.That(signed.Success).IsTrue().Because(Why(signed));

        var result = await Run($"signing.verify(Data=%signed%, Contracts={contracts})");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsNotEqualTo("ContractMismatch");
    }

    [Test]
    [Arguments("[\"c0\"]", true)]
    [Arguments("[\"C1\"]", false)]
    public async Task AContract_WithoutASecret_IsAsItWas(string contracts, bool holds)
    {
        App.TestIdentity();

        var result = await Run("signing.sign(Data=\"an order\", Contracts=[\"C0\"])", "variable.set(Name=%signed%, Value=%!data%)",
            $"signing.verify(Data=%signed%, Contracts={contracts})");

        await Assert.That(result.Success).IsEqualTo(holds).Because(Why(result));
        if (!holds) await Assert.That(result.Error!.Key).IsEqualTo("ContractMismatch");
    }
}
