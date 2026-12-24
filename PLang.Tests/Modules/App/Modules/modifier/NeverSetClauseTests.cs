using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.modifier;

/// <summary>Sections H and K of .bot/never-set/architect/plan/test.md: clauses, and an option its type refuses.</summary>
public class NeverSetClauseTests : NeverSetFixture
{
    private const string Boom = "error.throw(Message=\"boom\", Key=\"Boom\")";
    private const string Handled = "Recovery=[variable.set(Name=%handled%, Value=true)]";

    private static IEnumerable<string> Keys(global::app.data.@this result)
        => ((global::app.error.@this)result.Error!).list.Select(error => error.Key);

    private static async Task HasInItsList(global::app.data.@this result, string variable)
    {
        var errors = ((global::app.error.@this)result.Error!).list;
        await Assert.That(errors.Any(error => error.Key == "VariableNotFound" && error.Message.Contains(variable))).IsTrue()
            .Because($"the error's list should hold the missing {variable}, it holds: {string.Join(" | ", errors.Select(error => error.Key))}");
    }

    // H1 and H2: the action's own error is the answer, the handler didn't run, the missing variable is in that error's list
    [Test]
    [Arguments("Key=%k%", "%k%")]
    [Arguments("Status=%s%", "%s%")]
    [Arguments("Message=%m%", "%m%")]
    public async Task H1_H2_AFilterNamingOneNeverSet_KeepsTheActionsError(string filter, string variable)
    {
        var result = await Run($"{Boom}; on.error({filter}, {Handled})");

        await Assert.That(result.Error!.Key).IsEqualTo("Boom").Because(Why(result));
        await Assert.That(await IsSet("handled")).IsFalse();
        await HasInItsList(result, variable);
    }

    // H2
    [Test]
    public async Task H2_ARetryCountNeverSet_KeepsTheActionsError()
    {
        await Goal("Flaky", "output.write(Data=\"try\"); error.throw(Message=\"boom\", Key=\"Boom\")");
        Listen();

        var result = await Run("goal.call(Name=\"Flaky\"); on.error(RetryCount=%n%)");

        await Assert.That(result.Error!.Key).IsEqualTo("Boom").Because(Why(result));
        await Assert.That(Output).IsEqualTo("try\n");
        await HasInItsList(result, "%n%");
    }

    // H3
    [Test]
    public async Task H3_AnActionThatSucceeds_AsksNothingOfItsOnError()
    {
        var result = await Run($"output.write(Data=\"ok\"); on.error(Key=%k%, {Handled})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // H4: the count is set after the step was bound and before the action failed
    [Test]
    public async Task H4_ACountSetBeforeTheFailure_Retries()
    {
        await Goal("Flaky", "output.write(Data=\"try\"); error.throw(Message=\"boom\", Key=\"Boom\")");
        Listen();

        var result = await Run("variable.set(Name=%n%, Value=2); goal.call(Name=\"Flaky\"); on.error(RetryCount=%n%, Ignore=true)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("try\ntry\ntry\n");
    }

    // H5
    [Test]
    public async Task H5_ATimeoutNeverSet_StopsBeforeTheAction()
    {
        Listen();

        var result = await Run("output.write(Data=\"ran\"); on.timeout(After=%t%)");

        await Stops(result, "%t%");
        await Assert.That(Output).IsEqualTo("");
    }

    // H6
    [Test]
    public async Task H6_ACacheKeyNamingOneNeverSet_StopsBeforeTheAction()
    {
        Listen();

        var result = await Run("output.write(Data=\"ran\"); on.cache(Duration=\"60s\", Key=%k%)");

        await Stops(result, "%k%");
        await Assert.That(Output).IsEqualTo("");
    }

    // H7
    [Test]
    [Arguments("on.timeout(After=%t%)")]
    [Arguments("on.cache(Duration=\"60s\", Key=%t%)")]
    public async Task H7_TheStepsOnError_TakesTheClausesStop(string clause)
    {
        Listen();

        var result = await Run($"output.write(Data=\"ran\"); {clause}; on.error(Recovery=[variable.set(Name=%k%, Value=%!error.key%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("k")).IsEqualTo("VariableNotFound");
        await Assert.That(Output).IsEqualTo("");
    }

    // a timeout's %t% that the action itself removes: the clause was asked before, so its deadline still ends
    [Test]
    public async Task ATimeoutsVariable_RemovedByTheAction_StillEndsItsDeadline()
    {
        var token = Ctx.CancellationToken;

        var result = await Run("variable.set(Name=%t%, Value=\"30s\")", "variable.remove(Name=%t%); on.timeout(After=%t%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet("t")).IsFalse();
        await Assert.That(Ctx.CancellationToken).IsEqualTo(token);
    }

    // ---- K: an option its type refuses (stage 3) ----

    // K1
    [Test]
    public async Task K1_WaitingWhatIsNoDuration_IsDurationParseFailed()
    {
        var result = await Run("variable.set(Name=%t%, Value=\"abc\")", "timer.sleep(Duration=%t%)");

        await Assert.That(result.Error!.Key).IsEqualTo("DurationParseFailed").Because(Why(result));
        // the fault is recorded on the action's frame before the refusal, and the refusal isn't changed by it
        await Assert.That(((global::app.error.@this)result.Error).list.Any()).IsFalse().Because("the refusal is answered as it is");
        var recorded = Ctx.call.Audit.ToList();
        var fault = recorded.FindIndex(error => error.Message.Contains("NullReference"));
        var refusal = recorded.FindIndex(error => error.Key == "DurationParseFailed");
        await Assert.That(fault).IsGreaterThanOrEqualTo(0).Because("the C# fault is recorded: " + string.Join(" | ", recorded.Select(e => e.Key + " " + e.Message)));
        await Assert.That(fault).IsLessThan(refusal);
    }

    // K8: a variable holding a failed result, on a handler that ends in a C# fault: that failure, unchanged
    [Test]
    public async Task K8_AFailedResultInAnOption_IsAnsweredAsItIs_HoweverOftenItRuns()
    {
        var held = new global::app.error.@this("earlier", "Earlier", 500);
        await Ctx.Variable.Set("t", Ctx.Error(held));
        var goal = await Goal("Start", "timer.sleep(Duration=%t%)");

        for (var i = 0; i < 3; i++)
        {
            var result = await goal.Start(Ctx);
            await Assert.That(result.Error!.Key).IsEqualTo("Earlier").Because(Why(result));
        }

        await Assert.That(held.list.Count()).IsEqualTo(0).Because("a value never changes");
    }

    // K2
    [Test]
    [Arguments("math.add(A=1, B=2, Overflow=%o%)")]
    [Arguments("math.add(A=1, B=2, Precision=%o%)")]
    [Arguments("math.subtract(A=1, B=2, Overflow=%o%)")]
    [Arguments("math.subtract(A=1, B=2, Precision=%o%)")]
    public async Task K2_AChoiceThatIsNone_IsChoiceInvalid(string step)
    {
        var result = await Run("variable.set(Name=%o%, Value=\"abc\")", step);

        await Assert.That(result.Error!.Key).IsEqualTo("ChoiceInvalid").Because(Why(result));
    }

    // K3: an action that fails in its own words while another option was refused keeps its own error
    [Test]
    public async Task K3_AnActionsOwnError_StaysAsItIs()
    {
        // foreach goes on without a Parallel it can't read; the error is its body's own
        var result = await Run("variable.set(Name=%o%, Value=\"abc\")",
            "loop.foreach(Collection=[1], Parallel=%o%); error.throw(Message=\"boom\", Key=\"Boom\")");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("Boom").Because(Why(result));
    }

    // K4
    [Test]
    public async Task K4_ATimeoutThatIsNoDuration_IsDurationParseFailed()
    {
        Listen();

        var result = await Run("variable.set(Name=%t%, Value=\"abc\")", "output.write(Data=\"ran\"); on.timeout(After=%t%)");

        await Assert.That(result.Error!.Key).IsEqualTo("DurationParseFailed").Because(Why(result));
        await Assert.That(Output).IsEqualTo("");
    }

    // an option the .pr holds in a form its type can't read answers the option's own refusal, not a C# fault
    [Test]
    public async Task K7_AnOptionThePrHoldsInAFormItsTypeCantRead_IsItsRefusal()
    {
        // in a clause, so the step's on.error shows the refusal came as an answer and not as a C# fault
        var result = await Run("output.write(Data=\"ran\"); on.timeout(After=60000); on.error(Recovery=[variable.set(Name=%k%, Value=%!error.key%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("k")).IsEqualTo("MaterializeFailed");
    }

    // K5
    [Test]
    public async Task K5_ACacheDurationThatIsNone_StopsBeforeTheActionAndKeepsNothing()
    {
        Listen();

        var result = await Run("variable.set(Name=%t%, Value=\"abc\")", "output.write(Data=\"ran\"); on.cache(Duration=%t%, Key=\"k5\")");

        await Assert.That(result.Error!.Key).IsEqualTo("DurationParseFailed").Because(Why(result));
        await Assert.That(Output).IsEqualTo("");

        // nothing was kept under the key: the same key with a duration runs the action
        var again = await (await Goal("Again", "output.write(Data=\"ran\"); on.cache(Duration=\"60s\", Key=\"k5\")")).Start(Ctx);
        await Assert.That(again.Success).IsTrue().Because(Why(again));
        await Assert.That(Output).IsEqualTo("ran\n");
    }

    // K6
    [Test]
    [Arguments("on.timeout(After=%t%)")]
    [Arguments("on.cache(Duration=%t%, Key=\"k6\")")]
    public async Task K6_TheStepsOnError_TakesARefusedClauseDuration(string clause)
    {
        var result = await Run("variable.set(Name=%t%, Value=\"abc\")",
            $"output.write(Data=\"ran\"); {clause}; on.error(Recovery=[variable.set(Name=%k%, Value=%!error.key%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("k")).IsEqualTo("DurationParseFailed");
    }

    // added (mine): inside a recovery the clause's own refusal is the error in play, not a quiet null
    [Test]
    public async Task Added_InsideTheRecovery_TheClausesStopIsTheErrorInPlay()
    {
        var result = await Run("output.write(Data=\"ran\"); on.timeout(After=%t%); "
            + "on.error(Recovery=[variable.set(Name=%m%, Value=%!error.message%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("m")).Contains("%t%");
    }
}
