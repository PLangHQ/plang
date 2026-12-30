using app.module.condition.code;
using PLang.Tests.App.Modules.variable;
using Bool = global::app.type.item.@bool.@this;
using Operator = global::app.data.Operator;

namespace PLang.Tests.App.Modules.condition;

/// <summary>An <c>if</c>, an <c>elseif</c>, a <c>compare</c> and an <c>assert</c> ask one evaluator, the app's.</summary>
public class OneEvaluatorTests : NeverSetFixture
{
    // answers no to everything, and keeps the operators it was asked by
    private sealed class No : IEvaluator
    {
        public string Name => "no";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }
        public List<string> Asked { get; } = [];

        public async Task<global::app.data.@this<Bool>> Evaluate(
            global::app.data.@this<global::app.type.item.choice.@this<Operator>>? op, global::app.data.@this? left,
            global::app.data.@this? right, global::app.actor.context.@this context)
        {
            Asked.Add(op is { IsInitialized: true } ? (await op.Value())!.ToString()! : "");
            return context.Ok<Bool>(false);
        }

        public Task<global::app.error.@this?> Operands(
            global::app.data.@this<global::app.type.item.choice.@this<Operator>>? op, global::app.data.@this? right)
            => Task.FromResult<global::app.error.@this?>(null);
    }

    [Test]
    [Arguments("condition.if(Left=%x%, Operator=\"==\", Right=1) { variable.set(Name=%seen%, Value=1) }", "==")]
    [Arguments("condition.if(Left=%x%) { variable.set(Name=%seen%, Value=1) }", "")]
    [Arguments("condition.compare(Left=%x%, Operator=\"==\", Right=1); variable.set(Name=%no%, Value=%!data%)", "==")]
    [Arguments("assert.compare(Left=%x%, Operator=\"==\", Right=1)", "==")]
    [Arguments("assert.compare(Left=%x%)", "")]
    public async Task EachAction_AsksTheAppsEvaluator(string step, string asked)
    {
        var no = new No();
        App.Code.Register<IEvaluator>(no);
        App.Code.SetDefault<IEvaluator>("no");

        var result = await Run("variable.set(Name=%x%, Value=1)", step);

        await Assert.That(string.Join(",", no.Asked)).IsEqualTo(asked);
        await Assert.That(no.Asked.Count).IsEqualTo(1);
        await Assert.That(await IsSet("seen")).IsFalse();
        if (step.StartsWith("assert")) await Assert.That(result.Error?.Key).IsEqualTo("AssertionFailed");
        else await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    public async Task AnElseif_AsksTheAppsEvaluator()
    {
        var no = new No();
        App.Code.Register<IEvaluator>(no);
        App.Code.SetDefault<IEvaluator>("no");

        var result = await Run("variable.set(Name=%x%, Value=1)",
            "condition.if(Left=%x%) { variable.set(Name=%seen%, Value=1) }; condition.elseif(Left=%x%, Operator=\"==\", Right=1) { variable.set(Name=%seen%, Value=2) }");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(string.Join(",", no.Asked)).IsEqualTo(",==");
        await Assert.That(await IsSet("seen")).IsFalse();
    }
}
