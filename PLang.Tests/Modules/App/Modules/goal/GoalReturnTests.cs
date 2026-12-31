using app.module.goal;

namespace PLang.Tests.App.Modules.goal;

public class GoalReturnTests
{
    private (global::app.actor.context.@this context, global::app.type.item.variable.list.@this memory) CreateContext()
    {
        var app = global::PLang.Tests.Parent.App("/app").Testing();
        return (app.actor.list.User.Context, app.actor.list.User.Context.Variable);
    }

    [Test]
    public async Task Return_NullData_ReturnsOkWithReturnedFlag()
    {
        var (context, _) = CreateContext();
        var action = new Return(context) { Data = null };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(result.Returned).IsTrue();
        await Assert.That(result.ReturnDepth).IsEqualTo(1);
    }

    [Test]
    public async Task Return_WithData_PropagatesValue()
    {
        var (context, _) = CreateContext();
        var data = context.Ok("hello");
        var action = new Return(context) { Data = data };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(result.Returned).IsTrue();
        await Assert.That((await result.Value())!.ToString()).IsEqualTo("hello");
    }

    // Level is the goals above the goal the step is in, and ReturnDepth every goal that ends: that one too
    [Test]
    [Arguments(1, 2)]
    [Arguments(3, 4)]
    [Arguments(int.MaxValue, int.MaxValue)]
    public async Task Return_Level_EndsThatManyGoalsAboveItsOwn(int level, int ends)
    {
        var (context, _) = CreateContext();
        var action = new Return(context) { Data = context.Ok(), Level = (global::app.type.item.number.@this)level };
        var result = await action.Start();

        await Assert.That(result.Returned).IsTrue();
        await Assert.That(result.ReturnDepth).IsEqualTo(ends);
    }

    [Test]
    public async Task Return_LevelZero_EndsItsOwnGoal()
    {
        var (context, _) = CreateContext();
        var action = new Return(context) { Data = context.Ok(), Level = (global::app.type.item.number.@this)0 };
        var result = await action.Start();

        await Assert.That(result.ReturnDepth).IsEqualTo(1);
    }

    [Test]
    public async Task Return_NegativeLevel_EndsItsOwnGoal()
    {
        var (context, _) = CreateContext();
        var action = new Return(context) { Data = context.Ok(), Level = (global::app.type.item.number.@this)(-5) };
        var result = await action.Start();

        await Assert.That(result.ReturnDepth).IsEqualTo(1);
    }

    [Test]
    public async Task Return_FailingData_PropagatesError()
    {
        var (context, _) = CreateContext();
        var error = global::app.data.@this.FromError(
            new global::app.error.@this("something broke", "TestError", 500), context);
        var action = new Return(context) { Data = error };
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Returned).IsTrue();
        await Assert.That(result.Error!.Key).IsEqualTo("TestError");
    }
}
