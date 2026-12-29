using PLang.Tests.App.Modules.variable;
using Number = global::app.type.item.number.@this;

namespace PLang.Tests.App.Modules.option;

/// <summary>An option already judged unreadable, as an action's first run judges its literals, stops in <c>Use</c> as in
/// any other read. A plain Data answers the error it holds.</summary>
public class OptionUseTests : NeverSetFixture
{
    private global::app.data.@this Given => new("count", "banana", context: Ctx);

    [Test]
    public async Task AnOptionJudgedUnreadable_StopsInUse_WithTheSameError()
    {
        var option = Given.Option<Number>(await Ctx.Action("timer.start()"), "count");
        await Assert.That((await option.Given())!.Success).IsFalse();
        var why = option.Error;
        var used = false;

        var stop = await Assert.ThrowsAsync<global::app.error.AppException>(async () =>
            await option.Use(_ => { used = true; return Task.FromResult(Ctx.Ok()); }));

        await Assert.That(stop!.Error).IsSameReferenceAs(why);
        await Assert.That(used).IsFalse();
    }

    [Test]
    public async Task APlainDataThatFailed_AnswersTheErrorItHolds()
    {
        var data = Given.As<Number>();
        await data.Value();
        var why = data.Error;
        var used = false;

        var answer = await data.Use(_ => { used = true; return Task.FromResult(Ctx.Ok()); });

        await Assert.That(why).IsNotNull();
        await Assert.That(answer.Error).IsSameReferenceAs(why);
        await Assert.That(used).IsFalse();
    }
}
