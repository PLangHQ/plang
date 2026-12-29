using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.option;

/// <summary>An <c>on.error</c> that does nothing is refused at the build; one whose retry or ignore a %variable% holds does
/// something, and only the run knows what.</summary>
public class OnErrorDoesTests : NeverSetFixture
{
    [Test]
    [Arguments("Ignore=%unknown%", true)]
    [Arguments("RetryCount=%unknown%", true)]
    [Arguments("Ignore=%off%", true)]
    [Arguments("RetryCount=%zero%", true)]
    [Arguments("Ignore=true", true)]
    [Arguments("RetryCount=2", true)]
    [Arguments("", false)]
    [Arguments("Status=404", false)]
    [Arguments("Key=%unknown%", false)]
    [Arguments("Ignore=false", false)]
    [Arguments("RetryCount=0", false)]
    public async Task AClause_BuildsOnlyWhenItDoesSomething(string options, bool builds)
    {
        var formal = $"output.write(Data=\"a\"); on.error({options})";
        var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
        var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
        await read.IsSuccess();
        using var scratch = new global::app.actor.context.@this(App, App.actor.list.System);
        await scratch.Variable.Set("off", false);
        await scratch.Variable.Set("zero", 0);

        var refused = await ((global::app.goal.step.action.list.@this)read.Peek()).Items().Last().Build(scratch);

        if (builds) await Assert.That(refused?.Message).IsNull();
        await Assert.That(refused?.Message.Contains("on.error does nothing") == true).IsEqualTo(!builds).Because(refused?.Message ?? "it builds");
    }
}
