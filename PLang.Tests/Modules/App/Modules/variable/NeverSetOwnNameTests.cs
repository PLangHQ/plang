namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// Sections F and G of .bot/never-set/architect/plan/test.md: names of plang's own, and asking does nothing.
/// F4 is ErrorInPlayTests.ErrorInPlay_DuringRecovery_IsTheErrorBeingRecovered; F6 is AddedPropertyTests;
/// G1 is SetTests.Set_OfAShortcut_RunsItsGoalOnce and SystemGoalsLeftAlone; G2 is
/// RequiredVariableTests.ARequiredVariableThatCallsAMethod_RunsItOnce; G4 is the terminal PermissionTests'
/// PermissionInvalid rows.
/// </summary>
public class NeverSetOwnNameTests : NeverSetFixture
{
    private const string Error = "%!error%";

    // F1
    [Test]
    [Arguments("%!error%")]
    [Arguments("%!error.message%")]
    [Arguments("%!event%")]
    [Arguments("%!event.name%")]
    [Arguments("%!app.error.message%")]
    [Arguments("%!app.error.current.message%")]
    public async Task F1_WithNoneInPlay_ItIsNull(string name)
    {
        var result = await Run($"condition.compare(Left={name}, Operator=\"==\", Right=null); variable.set(Name=%r%, Value=%!data%)",
            $"assert.isNull(Value={name})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("r")).IsEqualTo("true");
    }

    // F2
    [Test]
    [Arguments("Last error: %!error%", "Last error: ")]
    [Arguments("Failed: %!error.message%", "Failed: ")]
    [Arguments("Event: %!event%", "Event: ")]
    [Arguments("At: %!app.error.message%", "At: ")]
    public async Task F2_WithNoneInPlay_ATextPrintsNothingThere(string text, string expected)
    {
        Listen();

        var result = await Run($"output.write(Data=\"{text}\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo(expected + "\n");
    }

    // F3
    [Test]
    [Arguments("%!error%")]
    [Arguments("%!error.callback%")]
    [Arguments("%!app.error.current%")]
    public async Task F3_SettingFromOneWithNoneInPlay_SetsNull(string name)
    {
        var result = await Run($"variable.set(Name=%y%, Value={name})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet("y")).IsTrue();
        await Assert.That((await Ctx.Variable.Get("y")).Peek().IsNull).IsTrue();
    }

    // F3b (check): an option that takes nothing for "left out"
    [Test]
    public async Task F3b_AnOptionThatMayBeLeftOut_NamingOne_GoesThrough()
    {
        var result = await Run("assert.equals(Expected=1, Actual=1, Message=%!error.message%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // F3c
    [Test]
    public async Task F3c_AnAppsVersionItDoesNotHave_IsNull()
    {
        var result = await Run("assert.isNull(Value=%!version%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // F5
    [Test]
    [Arguments("condition.if(Left=%!app.nosuch%, Operator=\"==\", Right=null) { output.write(Data=\"body\") }")]
    [Arguments("assert.isNull(Value=%!app.nosuch%)")]
    [Arguments("output.write(Data=\"v: %!app.nosuch%\")")]
    [Arguments("variable.set(Name=%x%, Value=%!app.nosuch%)")]
    public async Task F5_ANameOfTheAppThatIsNotThere_Stops(string step)
    {
        Listen();

        var result = await Run(step);

        await Stops(result, "%!app.nosuch%");
        await Assert.That(Output).IsEqualTo("");
    }

    // F7
    [Test]
    public async Task F7_AskingWhetherAnAppNameThatIsNotThereExists_IsFalse()
    {
        var result = await Run("variable.exists(Name=%!app.nosuch%); variable.set(Name=%r%, Value=%!data%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("r")).IsEqualTo("false");
    }

    // F8 (check)
    [Test]
    public async Task F8_DataBeforeAnythingRan_Stops()
    {
        Listen();

        var result = await Run("output.write(Data=%!data%)");

        await Stops(result, "%!data%");
    }

    // F9
    [Test]
    public async Task F9_AFieldTheLastAnswerDoesNotHave_IsNull()
    {
        var result = await Run("variable.set(Name=%u%, Value={\"name\": \"a\"})",
            "variable.get(Name=%u%); condition.if(Left=%!data.phone%, Operator=\"==\", Right=null) { variable.set(Name=%r%, Value=true) }");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("r")).IsEqualTo("true");
    }

    // F10: the node's own error, as it is today
    [Test]
    public async Task F10_AGoalTheAppDoesNotHave_AnswersTheNodesError()
    {
        var result = await Run("variable.set(Name=%x%, Value=%!app.goal[\"Nosuch\"]%)");

        await Assert.That(result.Success).IsFalse().Because("today it refuses");
        await Assert.That(result.Error!.Key).IsNotEqualTo("");
        await Assert.That(result.Error.Message).Contains("Nosuch");
    }

    // G3: a passing assertion opens no file its message names
    [Test]
    public async Task G3_APassingAssertionNamingAGoneFile_Passes()
    {
        var result = await Run("file.save(Path=\"/gone.txt\", Value=\"x\")", "file.read(Path=\"/gone.txt\"); variable.set(Name=%f%, Value=%!data%)",
            "file.delete(Path=\"/gone.txt\")", "assert.equals(Expected=1, Actual=1, Message=%f%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // G5: a build reads steps naming variables set only at run
    [Test]
    public async Task G5_AGoalNamingVariablesSetAtRun_Loads()
    {
        var goal = await Goal("Start", "output.write(Data=%later%)", "condition.if(Left=%other%, Operator=\"==\", Right=null) { output.write(Data=%and%) }");

        await Assert.That(goal.Step.Count).IsEqualTo(2);
    }
}
