using PLang.Tests.App.Modules.llm;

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

    // %user% of a schema that says it has a phone, sent with none: a field a schema defines reads as empty. With no
    // schema the caller stops on it instead (stage 4 of schema).
    private string UserWithNoPhone()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "user.schema.json"),
            """{ "type": "object", "properties": { "name": { "type": "string" }, "phone": { "type": "string" } } }""");
        return "variable.set(Name=%user%, Value={\"name\": \"a\"}, Type=\"user.schema.json\")";
    }

    // E4: a missing field given is a value given
    [Test]
    public async Task E4_AMissingFieldGivenToACall_IsNullThere()
    {
        await Foo("condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }");
        Listen();

        var result = await Run(UserWithNoPhone(),
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    // E5: the data had none, so the callee's %phone% has no value
    [Test]
    public async Task E5_InTheCallee_TheMissingFieldGiven_DoesNotExist()
    {
        await Foo("variable.exists(Name=%phone%); output.write(Data=%!data%)");
        Listen();

        var result = await Run(UserWithNoPhone(),
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("false\n");
    }

    // a callee that puts a default on what it was given, and says what it then holds
    private Task<global::app.goal.@this> Defaults() => Foo("variable.set(Name=%phone%, Value=\"none\", Default=true)",
        "condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }; "
        + "condition.else() { output.write(Data=%phone%) }");

    // E11: a default fills what has no value
    [Test]
    public async Task E11_ADefaultOverAMissingFieldGiven_FillsIt()
    {
        await Defaults();
        Listen();

        var result = await Run(UserWithNoPhone(),
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("none\n");
    }

    // E12: a null given on purpose stays
    [Test]
    public async Task E12_ADefaultOverAWrittenNull_LeavesItNull()
    {
        await Defaults();
        Listen();

        var result = await Run("goal.call(Name=\"Foo\", Parameter=[{phone: null}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    [Test]
    public async Task E12_ADefaultOverAVariableHoldingNull_LeavesItNull()
    {
        await Defaults();
        Listen();

        var result = await Run("variable.set(Name=%p%, Value=null)", "goal.call(Name=\"Foo\", Parameter=[{phone: %p%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("null\n");
    }

    // E13: used, a field the schema defines and wasn't sent prints nothing
    [Test]
    public async Task E13_WritingOutAMissingFieldGiven_PrintsNothing()
    {
        await Foo("output.write(Data=%phone%)");
        Listen();

        var result = await Run(UserWithNoPhone(),
            "goal.call(Name=\"Foo\", Parameter=[{phone: %user.phone%}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output.Trim()).IsEqualTo("");
    }

    // E10: the model leaves out an argument the tool declares with no value
    [Test]
    public async Task E10_AnArgumentTheModelLeftOut_HasNoValueInTheTool_NeverTheCallers()
    {
        await Goal("Asks_city",
            "condition.if(Left=%city%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }",
            "variable.set(Name=%city%, Value=\"Oslo\", Default=true)",
            "output.write(Data=%city%)");
        var handler = LlmTestHelper.SetupMockHttp(App);
        var asked = 0;
        handler.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(asked++ == 0
            ? LlmTestHelper.MakeToolCallResponse(("call_1", "Asks_city", "{}"))
            : LlmTestHelper.MakeCompletionResponse("done")));
        await Ctx.Variable.Set("city", "caller's");
        Listen();

        var query = new global::app.module.llm.query(Ctx)
        {
            Message = new List<LlmMessage> { new LlmMessage { Role = "user", Content = "which city?" } }.ToListData<LlmMessage>(Ctx),
            Tool = new List<global::app.goal.step.action.@this>
            {
                Make.Tool(Ctx, "Asks_city", parameter: new List<Data> { new Data("city", null, App.type.list["text"], context: Ctx) })
            }.ToListData(Ctx),
        };
        await query.Attach(null, Ctx);
        var result = await query.Start();

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(handler.CallCount).IsEqualTo(2);
        await Assert.That(Output).IsEqualTo("null\nOslo\n");
        await Assert.That(await Held("city")).IsEqualTo("caller's");
    }

    // E6
    [Test]
    public async Task E6_TheCalleeNeverSeesTheCallersOfThatName()
    {
        await Foo("condition.if(Left=%phone%, Operator=\"==\", Right=null) { output.write(Data=\"null\") }; "
            + "condition.else() { output.write(Data=%phone%) }");
        Listen();

        var result = await Run(UserWithNoPhone(), "variable.set(Name=%phone%, Value=\"caller's\")",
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
