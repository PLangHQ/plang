namespace PLang.Tests.App.DataTests;

// A list already read that holds variables is walked as it is: each element is read when the loop reaches it, so a
// variable the loop sets while handling one item is seen by the next.
public class ForeachListAlreadyReadTests
{
    [Test] public async Task AListAlreadyRead_EachItemIsReadWhenTheLoopReachesIt()
    {
        await using var app = new global::app.@this("/app", global::PLang.Tests.Parent.Actor).Testing();
        var ctx = app.actor.list.User.Context;
        await ctx.Variable.Set("a", "first");
        await ctx.Variable.Set("b", "before");
        const string slice = "[\"%a%\", \"%b%\"]";
        var type = app.type.list[new global::app.type.@this("list", template: new global::app.type.item.template.kind.plang.@this()), ctx];
        var list = new global::app.type.item.wire.template(slice, type, app.type.list.Plang, global::app.View.Store,
            new global::app.type.item.variable.parser.@this(slice, app.type.list).Variable, built: true).Read(ctx);
        await Assert.That(list).IsTypeOf<global::app.type.item.list.@this>();
        var rows = new global::app.data.@this("rows", list, context: ctx);

        var seen = new List<string?>();
        foreach (var (_, item) in await rows.EnumerateItems())
        {
            seen.Add((await item.Value())?.ToString());
            // the loop's body, handling the first item, sets %b%
            await ctx.Variable.Set("b", "set by the loop");
        }

        await Assert.That(seen).IsEquivalentTo(new[] { "first", "set by the loop" });
    }
}
