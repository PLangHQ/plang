namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A dict's and a list's letters are its parts' letters, a part nobody opened read as any other: two values that
/// differ only there differ, and read the same whether they were opened or not.</summary>
public class LettersUnreadTests : SensitiveFixture
{
    // the value as another plang sent it, held by a variable: its parts unread
    private async Task Received(string name, string value, bool opened = false)
    {
        App.TestIdentity();
        var action = await Ctx.Action($"output.write(Data={value})");
        using var stream = new System.IO.MemoryStream();
        await (await App.type.list.Plang.Encode(stream, action["Data"]!.Data(Ctx), Ctx, global::app.View.Out)).IsSuccess();
        var received = await App.type.list.Plang.Decode(stream.ToArray(), Ctx, view: global::app.View.Out);
        await received.IsSuccess();
        received.Name = name;
        await Ctx.Variable.Set(received);
        if (opened) await Run($"variable.set(Name=%seen%, Value=%{name}.address.city%)");
    }

    // two that differ only in a part nobody opened
    private async Task Two()
    {
        await Received("a", "{\"user\": \"ingi\", \"address\": {\"city\": \"Kopavogur\"}}");
        await Received("b", "{\"user\": \"ingi\", \"address\": {\"city\": \"Akureyri\"}}");
    }

    private async Task<global::app.data.@this> Out(params string[] steps)
    {
        var result = await Run([.. steps, "variable.set(Name=%out%, Value=%!data%)"]);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
        return await Ctx.Variable.Get("out");
    }

    [Test]
    public async Task Joined_TheyDiffer()
    {
        await Two();

        await Out("variable.set(Name=%list%, Value=[%a%, %b%])", "list.join(ListName=%list%, Separator=\" / \")");

        await Assert.That(await Held("out")).IsEqualTo("{user: ingi, address: {city: Kopavogur}} / {user: ingi, address: {city: Akureyri}}");
    }

    [Test]
    [Arguments("{\"user\": \"ingi\", \"address\": {\"city\": \"Kopavogur\"}}", "{user: ingi, address: {city: Kopavogur}}")]
    [Arguments("{\"n\": [1.2345, true, {\"a\": \"b\"}]}", "{n: [1.2345, true, {a: b}]}")]
    public async Task Joined_ItReadsTheSame_OpenedOrNot(string value, string text)
    {
        await Received("a", value);
        await Received("b", value, opened: true);

        await Out("variable.set(Name=%list%, Value=[%a%, %b%])", "list.join(ListName=%list%, Separator=\"\")");

        await Assert.That(await Held("out")).IsEqualTo(text + text);
    }

    [Test]
    public async Task Grouped_TheyAreTwoGroups()
    {
        await Two();

        var groups = await Out("variable.set(Name=%list%, Value=[{\"who\": %a%, \"n\": 1}, {\"who\": %b%, \"n\": 2}, {\"who\": %a%, \"n\": 3}])",
            "list.query(List=%list%, Query={group: \"who\"})");

        await Assert.That(((global::app.type.item.list.@this)(await groups.Value())!).Items(Ctx).Count()).IsEqualTo(2);
    }

    [Test]
    [Arguments("a", true)]
    [Arguments("b", false)]
    public async Task AContractSignedWithOne_HoldsForThatOneOnly(string contract, bool holds)
    {
        await Two();
        await Out("signing.sign(Data=\"an order\", Contracts=[%a%])");

        var result = await Run($"signing.verify(Data=%out%, Contracts=[%{contract}%])");

        await Assert.That(result.Success).IsEqualTo(holds).Because(Why(result));
        if (!holds) await Assert.That(result.Error!.Key).IsEqualTo("ContractMismatch");
    }

    // the place of the secret, all the way in
    [Test]
    [Arguments("{\"users\": [{\"password\": %password%}]}", "users[0].password")]
    [Arguments("[1, {\"p\": %password%}]", "[1].p")]
    public async Task ASecretInside_IsNamedByItsPlace(string value, string place)
    {
        await Secret("password");

        var result = await Run($"variable.set(Name=%form%, Value={value})", "variable.set(Name=%list%, Value=[%form%])",
            "list.join(ListName=%list%, Separator=\",\")");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains(place);
    }

    // two dicts that name each other have no end to read
    [Test]
    public async Task ValuesThatNameEachOther_AreAnError()
    {
        var a = new global::app.data.@this("a", (await Ctx.Action("output.write(Data={\"x\": %b%})"))["Data"]!.Value!, context: Ctx);
        var b = new global::app.data.@this("b", (await Ctx.Action("output.write(Data={\"x\": %a%})"))["Data"]!.Value!, context: Ctx);
        await Ctx.Variable.Set(a);
        await Ctx.Variable.Set(b);
        var list = new global::app.type.item.list.@this([a], App.type.list["list"]);
        await Ctx.Variable.Set(new global::app.data.@this("list", list, context: Ctx));

        var result = await Run("list.join(ListName=%list%, Separator=\",\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotFound").Because(result.Error.Message);
    }
}
