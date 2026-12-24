namespace PLang.Tests.App.Modules.variable;

/// <summary>Section E of .bot/never-set/architect/plan/test.md: calls.</summary>
public class NeverSetCallTests : NeverSetFixture
{
    private const string Call = "goal.call(Name=\"Foo\", Parameter=[{cc: %cc%}])";

    private Task<global::app.goal.@this> Foo(params string[] steps) => Goal("Foo", steps);

    // E1
    [Test]
    public async Task E1_ACallNamingOneNeverSet_StopsInTheCaller()
    {
        await Foo("output.write(Data=\"foo ran\")");
        Listen();

        var result = await Run(Call);

        await Stops(result, "%cc%");
        await Assert.That(Output).IsEqualTo("");
    }

    // E2: at the call, never later in the task
    [Test]
    public async Task E2_ACallInParallel_StopsAtTheCall()
    {
        await Foo("output.write(Data=\"foo ran\")");
        Listen();

        var result = await Run("goal.call(Name=\"Foo\", Parameter=[{cc: %cc%}], Parallel=true); variable.set(Name=%task%, Value=%!data%)");

        await Stops(result, "%cc%");
        await Assert.That(await IsSet("task")).IsFalse();
        await Assert.That(Output).IsEqualTo("");
    }

    // E3 (check)
    [Test]
    public async Task E3_ACallOfAGoalNeverSet_Stops()
    {
        var result = await Run("goal.call(Name=%goal%)");

        await Stops(result, "%goal%");
    }

    // E4: a missing field given is a value given
    [Test]
    public async Task E4_AMissingFieldGivenToACall_IsNullThere()
    {
        await Foo("condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }");
        Listen();

        var result = await Run("variable.set(Name=%user%, Value={\"name\": \"a\"})",
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    // E5
    [Test]
    public async Task E5_InTheCallee_TheMissingFieldGiven_Exists()
    {
        await Foo("variable.exists(Name=%phone%); output.write(Data=%!data%)");
        Listen();

        var result = await Run("variable.set(Name=%user%, Value={\"name\": \"a\"})",
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("true\n");
    }

    // E6
    [Test]
    public async Task E6_TheCalleeNeverSeesTheCallersOfThatName()
    {
        await Foo("condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }; "
            + "condition.else() { output.write(Data=%phone%) }");
        Listen();

        var result = await Run("variable.set(Name=%user%, Value={\"name\": \"a\"})", "variable.set(Name=%phone%, Value=\"caller's\")",
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    // E8: a null written in the call is given
    [Test]
    public async Task E8_ANullWrittenInTheCall_IsNullThere()
    {
        await Foo("condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }");
        Listen();

        var result = await Run("goal.call(Name=\"Foo\", Parameter=[{phone: null}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    // E9
    [Test]
    public async Task E9_ANullGiven_IsNeverTheCallersOfThatName()
    {
        await Foo("condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }; "
            + "condition.else() { output.write(Data=%phone%) }");
        Listen();

        var result = await Run("variable.set(Name=%phone%, Value=\"caller's\")", "goal.call(Name=\"Foo\", Parameter=[{phone: null}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    // added (mine): the other call that binds a name, an event's action
    [Test]
    public async Task Added_AnEventsCallNamingOneNeverSet_FailsItsStep()
    {
        await Goal("Log", "output.write(Data=\"logged\")");
        Listen();

        var result = await Run(
            "on.event(Event=%!app.variable[\"x\"].on.set%, When=\"after\", Action=goal.call(Name=\"Log\", Parameter=[{a: %nme%}]))",
            "variable.set(Name=%x%, Value=1)");

        await Stops(result, "%nme%");
        await Assert.That(Output).IsEqualTo("");
    }
}
