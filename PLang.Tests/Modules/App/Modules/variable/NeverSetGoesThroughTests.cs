namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// Sections C and D of .bot/never-set/architect/plan/test.md: what is there goes through, and naming a variable
/// without reading it stays outside the rule. C3 and C4 are IfHandlerTests (EqualsNull_AMissingProperty_IsTrue,
/// IsEmpty_AMissingProperty_IsEmpty, Ordering_AMissingProperty_IsVariableNotFound,
/// WriteOut_AMissingProperty_IsVariableNotFound). C9 is QueryToolTests.Query_ParallelTool_ReadsItsModelSuppliedArgument.
/// D6 is OnEventTests (a variable's moments bound before its first set). D7 is OnEventTests.AtBind_AnItemThatIsNotThere_IsUnreached.
/// </summary>
public class NeverSetGoesThroughTests : NeverSetFixture
{
    // C1
    [Test]
    [Arguments("null")]
    [Arguments("empty text")]
    [Arguments("empty list")]
    [Arguments("empty dict")]
    [Arguments("zero")]
    [Arguments("false")]
    public async Task C1_OneSetToNothing_StopsNothing(string held)
    {
        object? value = held switch
        {
            "null" => null,
            "empty text" => "",
            "empty list" => new List<object?>(),
            "empty dict" => new Dictionary<string, object?>(),
            "zero" => 0,
            _ => false,
        };
        await Ctx.Variable.Set("v", value == null ? new global::app.data.@this("v", (object?)null, context: Ctx) : value);
        Listen();

        var result = await Run("output.write(Data=%v%)",
            "condition.if(Left=%v%, Operator=\"==\", Right=%v%) { variable.set(Name=%asked%, Value=true) }",
            "assert.compare(Left=%v%, Operator=\"==\", Right=%v%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("asked")).IsEqualTo("true");
    }

    // C2: `clear %cart%` builds as a set to null
    [Test]
    public async Task C2_AClearedVariable_IsNull()
    {
        var result = await Run("variable.set(Name=%cart%, Value=[\"pear\"])", "variable.set(Name=%cart%, Value=null)",
            "condition.if(Left=%cart%, Operator=\"==\", Right=null) { variable.set(Name=%asked%, Value=true) }");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("asked")).IsEqualTo("true");
    }

    // C3b: %user% holds nothing, so it has no field to ask: the step stops and says %user% is empty
    [Test]
    public async Task C3b_AFieldOfOneHoldingNull_Stops_SayingItIsEmpty()
    {
        var result = await Run("variable.set(Name=%user%, Value=null)",
            "condition.if(Left=%user.phone%, Operator=\"==\", Right=null) { variable.set(Name=%asked%, Value=true) }");

        await Assert.That(result.Success).IsFalse().Because("the step should stop on %user%");
        // the whole words: the ways out name "empty" in every such error
        await Assert.That(result.Error!.Message).Contains("%user% is empty");
        await Assert.That(await IsSet("asked")).IsFalse();
    }

    // D7b: on.event listens to the moment without reading it, so a variable never set is the event unreached
    [Test]
    public async Task D7b_AnEventOnAVariableNeverSet_IsUnreached_NotAReadOfIt()
    {
        await Goal("Log", "output.write(Data=\"ran\")");

        var result = await Run("on.event(Event=%later.on.set%, When=\"after\", Action=goal.call(Name=\"Log\"))");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("EventUnreached").Because(Why(result));
    }

    // C5
    [Test]
    [Arguments("%Now%")]
    [Arguments("%GUID%")]
    [Arguments("%MyIdentity%")]
    public async Task C5_PlangsOwnNames_AreReadAsTheyAre(string name)
    {
        App.TestIdentity();

        var result = await Run($"variable.set(Name=%r%, Value={name})", "assert.compare(Left=%r%, Operator=\"isnotempty\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // C6
    [Test]
    public async Task C6_ANameInAnotherCase_IsFound()
    {
        Listen();

        var result = await Run("variable.set(Name=%City%, Value=\"Reykjavik\")", "output.write(Data=%city%)",
            "output.write(Data=%CITY%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("Reykjavik\nReykjavik\n");
    }

    // C7
    [Test]
    public async Task C7_TheSecondActionReadsWhatTheFirstWrote()
    {
        Listen();

        var result = await Run("variable.set(Name=%a%, Value=1); output.write(Data=%a%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("1\n");
    }

    // C8
    [Test]
    public async Task C8_ATaskReadsItsCallersVariable()
    {
        await Goal("Child", "output.write(Data=%caller%)");
        Listen();

        var result = await Run("variable.set(Name=%caller%, Value=\"mine\")",
            "goal.call(Name=\"Child\", Parallel=true); variable.set(Name=%task%, Value=%!data%)",
            "task.wait(Task=%task%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("mine\n");
    }

    // C10
    [Test]
    public async Task C10_TheItemAndKeyOfALoop_AreFoundInside()
    {
        Listen();

        var result = await Run("loop.foreach(Collection=[\"a\", \"b\"], Item=%item%, Key=%key%); output.write(Data=\"%key%:%item%\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("0:a\n1:b\n");
    }

    // D1
    [Test]
    public async Task D1_Set_WritesOneNeverSet()
    {
        var result = await Run("variable.set(Name=%x%, Value=1)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo("1");
    }

    [Test]
    public async Task D1_WriteTo_WritesOneNeverSet()
    {
        var result = await Run("math.add(A=1, B=2); variable.set(Name=%x%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("x")).IsEqualTo("3");
    }

    [Test]
    public async Task D1_Add_StartsAListOnOneNeverSet()
    {
        var result = await Run("list.add(ListName=%items%, Value=\"x\")", "assert.compare(Left=%items.count%, Operator=\"==\", Right=1)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    public async Task D1_SetAMember_StartsADictOnOneNeverSet()
    {
        var result = await Run("variable.set(Name=%x.a%, Value=1)", "assert.compare(Left=%x.a%, Operator=\"==\", Right=1)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // D2 (check)
    [Test]
    public async Task D2_SetDefaultNull_OnOneNeverSet_ThenAskingIfItIsNull()
    {
        var result = await Run("variable.set(Name=%cc%, Value=null, Default=true)",
            "condition.if(Left=%cc%, Operator=\"==\", Right=null) { variable.set(Name=%asked%, Value=true) }");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("asked")).IsEqualTo("true");
    }

    // D3
    [Test]
    public async Task D3_SetDefaultNull_KeepsWhatItHolds()
    {
        var result = await Run("variable.set(Name=%cc%, Value=\"a@b.is\")", "variable.set(Name=%cc%, Value=null, Default=true)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("cc")).IsEqualTo("a@b.is");
    }

    // D4 and D5
    [Test]
    [Arguments(false, "false")]
    [Arguments(true, "true")]
    public async Task D4_D5_AskingWhetherItExists(bool setToNull, string expected)
    {
        var steps = new List<string>();
        if (setToNull) steps.Add("variable.set(Name=%x%, Value=null)");
        steps.Add("variable.exists(Name=%x%); variable.set(Name=%r%, Value=%!data%)");

        var result = await Run(steps.ToArray());

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("r")).IsEqualTo(expected);
    }
}
