namespace PLang.Tests.App;

/// <summary>A write further in through a member that holds nothing: the member is made, empty, from its own type, and the
/// write lands in it. A value with nowhere to keep the write still refuses.</summary>
public class MemberBirthTests
{
    private static global::app.type.item.variable.@this Variable(string path, global::app.type.list.@this types)
        => new global::app.type.item.variable.parser.@this(path, types).Variable.Single();

    private static async Task<global::app.data.@this> Set(global::app.actor.context.@this ctx, string path, object? value)
        => await Variable(path, ctx.App.type.list).Set(ctx.Ok(value), ctx);

    // an error's variables hold nothing until asked: a write into them makes the dict and lands there
    [Test]
    public async Task AWriteThroughAnEmptyMember_MakesIt_AndLandsInIt()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;
        var error = new global::app.error.@this("m", "Key", 400);
        await ctx.Variable.Set("err", new global::app.data.@this("err", error, context: ctx));

        var set = await Set(ctx, "%err.variables.x%", ctx.Text("1"));

        await set.IsSuccess();
        await Assert.That(error.Variables).IsNotNull();
        await Assert.That(error.Variables!.Has("x")).IsTrue();
    }

    // a type keeps no added member: the write is refused, nothing made on the way
    [Test]
    public async Task AType_KeepsNoWrittenMember()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var ctx = app.actor.list.User.Context;

        var set = await Set(ctx, "%!app.type[\"text\"].mine%", ctx.Text("1"));

        await set.IsFailure();
    }
}
