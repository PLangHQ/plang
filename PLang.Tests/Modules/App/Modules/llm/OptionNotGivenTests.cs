using global::app.module.llm.code;

namespace PLang.Tests.App.Modules.llm;

/// <summary>An option the step left out is never why its action failed: a C# fault in the action is reported as
/// itself.</summary>
public class OptionNotGivenTests : variable.NeverSetFixture
{
    // reads two options, then breaks
    private sealed class Broken : ILlm
    {
        public string Name => "broken";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public async Task<global::app.data.@this> Query(global::app.module.llm.query action)
        {
            await action.IsStreamed();
            if (action.Model != null) await action.Model.Value();
            throw new System.InvalidOperationException("it broke in here");
        }
    }

    [Test]
    public async Task AFaultInAnAction_WithAnOptionNobodyGave_IsReportedAsItself()
    {
        App.Code.Register<ILlm>(new Broken());
        App.Code.SetDefault<ILlm>("broken");

        var result = await Run("llm.query(Message=[{Role: \"user\", Content: \"hi\"}])");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("it broke in here");
        await Assert.That(result.Error.Message).DoesNotContain("onstream");
    }

    // one that was given and can't be read is still the answer
    [Test]
    public async Task AFaultInAnAction_WithAnOptionThatCantBeRead_IsThatOptions()
    {
        App.Code.Register<ILlm>(new Broken());
        App.Code.SetDefault<ILlm>("broken");

        var result = await Run("llm.query(Message=[{Role: \"user\", Content: \"hi\"}], Model=%nope%)");

        await Stops(result, "%nope%");
    }
}
