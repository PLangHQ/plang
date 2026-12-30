namespace PLang.Tests.App.Core;

/// <summary>
/// A clr carrier stores no context: the Data that navigates it passes its own. %Now% answers through its Data.
/// </summary>
public class ClrStoresNoContextTests
{
    private global::app.@this _app = null!;
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App("/tmp/clrnocontext-" + System.Guid.NewGuid().ToString("N")[..8]).Testing();

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    [Test]
    public async Task Now_AnswersADatetime_ThroughItsData()
    {
        var now = await Ctx.Variable.Get("Now");
        await Assert.That(now.Peek()).IsTypeOf<global::app.type.item.datetime.@this>();
        await Assert.That(now.ToBoolean()).IsTrue();
        await Assert.That(await now.Value()).IsTypeOf<global::app.type.item.datetime.@this>();
    }

    [Test]
    public async Task Clr_DeclaresNoContextMember()
    {
        var members = typeof(global::app.type.clr.@this)
            .GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Where(p => p.PropertyType == typeof(global::app.actor.context.@this));
        await Assert.That(members.Any()).IsFalse();
    }
}
