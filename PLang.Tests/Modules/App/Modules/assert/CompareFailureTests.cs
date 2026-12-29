using app.error;
using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.assert;

/// <summary>What <c>assert.compare</c> says when it doesn't hold, and what it answers when it can't be asked.</summary>
public class CompareFailureTests : NeverSetFixture
{
    [Test]
    [Arguments("Left=%x%, Operator=\">=\", Right=0", "Expected: >= 0, Actual: -1")]
    [Arguments("Left=%x%, Operator=\"isempty\"", "Expected: isempty, Actual: -1")]
    [Arguments("Left=%no%", "Expected: true, Actual: false")]
    [Arguments("Left=%x%, Operator=\">=\", Right=0, Message=\"below %no%\"", "below false — Expected: >= 0, Actual: -1")]
    [Arguments("Left=%x%, Operator=%op%, Right=5", "Expected: == 5, Actual: -1")]
    public async Task TheFailure_ShowsWhatWasAsked_AndWhatWasMet(string properties, string message)
    {
        var result = await Run("variable.set(Name=%x%, Value=-1)", "variable.set(Name=%no%, Value=false)",
            "variable.set(Name=%op%, Value=\"==\")", $"assert.compare({properties})");

        await Assert.That(result.Error).IsTypeOf<AssertionError>().Because(Why(result));
        await Assert.That(result.Error!.Message).IsEqualTo(message);
    }

    // %two.random% is picked anew at every read: were the text rendered again for the failure, one of the 60 would show
    // the value that holds
    [Test]
    public async Task ATextHoldingAVariable_IsRenderedOnce_AndShownAsItWasRead()
    {
        await (await Run("variable.set(Name=%two%, Value=[1, 2])")).IsSuccess();
        var failures = new List<string>();

        for (var run = 0; run < 60; run++)
            if ((await Run("assert.compare(Left=\"no %two.random%\", Operator=\"==\", Right=\"no 1\")")).Error is { } error)
                failures.Add(error.Message);

        await Assert.That(failures.Count).IsBetween(1, 59);
        await Assert.That(string.Join(" | ", failures.Distinct())).IsEqualTo("Expected: == \"no 1\", Actual: \"no 2\"");
    }

    [Test]
    [Arguments("Left=%pw%, Operator=\"==\", Right=\"other\"")]
    [Arguments("Left=\"other\", Operator=\"==\", Right=%pw%")]
    public async Task ASecret_IsShownMasked(string properties)
    {
        await Ctx.Variable.Set(new Data("pw", new global::app.type.item.sensitive.@this("hunter2",
            App.type.list[typeof(global::app.type.item.sensitive.@this)]), context: Ctx));

        var result = await Run($"assert.compare({properties})");

        await Assert.That(result.Error).IsTypeOf<AssertionError>().Because(Why(result));
        await Assert.That(result.Error!.Message).Contains("****");
        await Assert.That(result.Error.Message).DoesNotContain("hunter2");
    }

    [Test]
    [Arguments("Left=%never%")]
    [Arguments("Left=%never%, Operator=\"isempty\"")]
    [Arguments("Left=%never%, Operator=\"==\", Right=5")]
    [Arguments("Left=5, Operator=\"==\", Right=%never%")]
    public async Task AVariableNeverSet_Stops_AsInAnIf(string properties)
        => await Stops(await Run($"assert.compare({properties})"), "%never%");

    // a variable asked about is left as an if with the same words leaves it: opened where it is, or not opened at all,
    // whether the assertion holds or fails
    [Test]
    [Arguments("Left=%back%, Operator=\"==\", Right=5", "number")]
    [Arguments("Left=%back%, Operator=\"==\", Right=6", "number")]
    [Arguments("Left=5, Operator=\"==\", Right=%back%", "number")]
    [Arguments("Left=%back%, Operator=\">\", Right=3", "number")]
    [Arguments("Left=%back%, Operator=\"isempty\"", "number")]
    [Arguments("Left=%back%, Operator=\"isnotempty\"", "number")]
    [Arguments("Left=%back%", "number")]
    [Arguments("Left=%back%, Operator=\"is\", Right=\"number\"", "number")]
    [Arguments("Left=%back%, Operator=\"is\", Right=\"file\"", "file")]
    [Arguments("Left=%back%, Operator=\"isnot\", Right=\"file\"", "file")]
    public async Task AFileAskedAbout_IsLeftAsAnIfLeavesIt(string properties, string type)
    {
        foreach (var action in (string[])["condition.if", "assert.compare"])
        {
            await Read();

            var result = await Run($"{action}({properties})");

            await Assert.That(result.Error is null or AssertionError).IsTrue().Because(Why(result));
            await Assert.That((await Ctx.Variable.Get("back")).Type.Name).IsEqualTo(type).Because(action);
        }
    }

    // the second is asked of what the first one read: the file is another by then
    [Test]
    public async Task AFileAssertedTwice_IsReadOnce()
    {
        await Read();
        await (await Run("assert.compare(Left=%back%, Operator=\"==\", Right=5)")).IsSuccess();
        await (await Run("file.save(Path=\"number.plang\", Value=6)")).IsSuccess();

        await (await Run("assert.compare(Left=%back%, Operator=\"==\", Right=5)")).IsSuccess();
    }

    // %back%, a file of the number 5 not opened yet
    private async Task Read()
        => await (await Run("file.save(Path=\"number.plang\", Value=5)",
            "file.read(Path=\"number.plang\"); variable.set(Name=%back%, Value=%!data%)")).IsSuccess();

    // no order between them: the operator's own error, not an assertion that failed
    [Test]
    public async Task WhatCantBeAsked_IsTheOperatorsError()
    {
        var result = await Run("variable.set(Name=%x%, Value={\"a\": 1})", "assert.compare(Left=%x%, Operator=\">\", Right=5)");

        await Assert.That(result.Error!.Key).IsEqualTo("EvaluationError").Because(Why(result));
    }

    // what the build drops from an answer (a null the step didn't need to write) is never an operand
    [Test]
    [Arguments("condition.if")]
    [Arguments("condition.compare")]
    [Arguments("assert.compare")]
    public async Task ANullWrittenAsAnOperand_IsKeptByTheBuild(string name)
    {
        var action = await Ctx.Action($"{name}(Left=%x%, Operator=\"==\", Right=null)");

        await action.Reduce(Ctx);

        await Assert.That(action.Property["Right"]).IsNotNull();
        await Assert.That((await action.Build(Ctx))?.Message).IsNull();
    }

    [Test]
    [Arguments("Left=%x%, Operator=\"isempty\", Right=5", "OperandExtra")]
    [Arguments("Left=%x%, Operator=\"==\"", "OperandMissing")]
    [Arguments("Left=%x%, Right=5", "OperandExtra")]
    public async Task OperandsTheOperatorDoesntTake_AreRefusedByTheBuild(string properties, string key)
    {
        var refused = await (await Ctx.Action($"assert.compare({properties})")).Build(Ctx);

        await Assert.That(refused).IsNotNull();
        await Assert.That(refused!.list.Select(cause => cause.Key).Append(refused.Key)).Contains(key);
    }
}
