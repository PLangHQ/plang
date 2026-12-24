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
        await Run("variable.set(Name=%users%, Value={\"****\": \"someone\", \"a\": \"b\"})");

        await Stopped(step);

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

        await Stopped($"signing.sign(Data=\"an order\", Contracts={contracts})");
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
