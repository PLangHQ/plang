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
    public async Task AVariableInAnotherOption_IsAskedFor()
    {
        var action = await Action("route.add(Path=\"/product/%id%\", Timeout=%time%, Goal=goal.call(Name=\"/product/Show\"))");

        await Assert.That((await action.Missing(Ctx))?.Key).IsEqualTo("VariableNotFound");
    }
}
