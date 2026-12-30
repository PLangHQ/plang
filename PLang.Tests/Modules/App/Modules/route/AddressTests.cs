namespace PLang.Tests.App.Modules.route;

/// <summary>A route's address is kept as the step writes it: a <c>%name%</c> in it is the request's, so the step reads no
/// variable, whether or not the program has one of that name. The other options read theirs as any step's do.</summary>
public class AddressTests : variable.NeverSetFixture
{
    private async Task<global::app.goal.step.action.@this> Action(string formal)
        => (await Goal("Start", formal)).Step[0].Code.Items().First();

    [Test]
    [Arguments("route.add(Path=\"/product/%id%(number)\", Goal=goal.call(Name=\"/product/Show\"))", false)]
    [Arguments("route.add(Path=\"/product/%id%(number)\", Goal=goal.call(Name=\"/product/Show\"))", true)]
    [Arguments("route.remove(Path=\"/product/%id%(number)\")", false)]
    public async Task ANameInTheAddress_IsKeptAsWritten(string formal, bool isSet)
    {
        if (isSet) await Ctx.Variable.Set("id", 7);
        var action = await Action(formal);

        await Assert.That(await action.Missing(Ctx)).IsNull();
        var address = await action["Path"]!.Data(Ctx).As<global::app.module.route.type.address.@this>().Value();
        await Assert.That(address!.Text).IsEqualTo("/product/%id%(number)");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ANameInAStaticRoutesAddress_IsKeptAsWritten(bool isSet)
    {
        if (isSet) await Ctx.Variable.Set("id", 7);
        var action = await Action("route.static(Path=[\"/robots.txt\", \"/img/%id%/**\"])");

        await Assert.That(await action.Missing(Ctx)).IsNull();
        var (handler, error) = await action.Bind(Ctx);
        await Assert.That(error).IsNull();
        var path = await ((global::app.module.route.Static)handler!).Path.Value();
        await Assert.That(path!.Items().Select(address => address.Text).ToList()).IsEquivalentTo(new[] { "/robots.txt", "/img/%id%/**" });
    }

    [Test]
    public async Task AVariableThatIsTheWholeList_IsAskedFor()
        => await Assert.That((await (await Action("route.static(Path=%files%)")).Missing(Ctx))?.Key).IsEqualTo("VariableNotFound");

    [Test]
    public async Task AVariableInAnotherOption_IsAskedFor()
    {
        var action = await Action("route.add(Path=\"/product/%id%\", Timeout=%time%, Goal=goal.call(Name=\"/product/Show\"))");

        await Assert.That((await action.Missing(Ctx))?.Key).IsEqualTo("VariableNotFound");
    }
}
