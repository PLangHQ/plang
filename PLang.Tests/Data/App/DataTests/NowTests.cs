namespace PLang.Tests.App.DataTests;

public class NowTests
{
    // %Now% is found fresh at each read, built with the asker's context.
    [Test] public async Task Now_IsFoundAtEachRead()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;
        var first = ((global::app.type.item.datetime.@this)(await ctx.Variable.Get("Now")).Peek()).Value;
        await Task.Delay(5);
        var second = ((global::app.type.item.datetime.@this)(await ctx.Variable.Get("Now")).Peek()).Value;

        await Assert.That(second).IsGreaterThan(first);
    }
}
