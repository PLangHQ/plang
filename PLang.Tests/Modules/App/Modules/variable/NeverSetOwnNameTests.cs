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
            $"assert.compare(Left={name}, Operator=\"isempty\")");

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
        var result = await Run("assert.compare(Left=1, Operator=\"==\", Right=1, Message=%!error.message%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // F3c
    [Test]
    public async Task F3c_AMemberOfTheAppHoldingNothing_IsNull()
    {
        var result = await Run("assert.compare(Left=%!test%, Operator=\"isempty\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // F5
    [Test]
    [Arguments("condition.if(Left=%!app.nosuch%, Operator=\"==\", Right=null) { output.write(Data=\"body\") }")]
    [Arguments("assert.compare(Left=%!app.nosuch%, Operator=\"isempty\")")]
    [Arguments("output.write(Data=\"v: %!app.nosuch%\")")]
    [Arguments("variable.set(Name=%x%, Value=%!app.nosuch%)")]
    public async Task F5_ANameOfTheAppThatIsNotThere_Stops(string step)
    {
        Listen();

        var result = await Run(step);

        await Stops(result, "%!app.nosuch%");
        await Assert.That(Output).IsEqualTo("");
    }

    // F5: nothing to suggest for a name of plang's own, a program can't set it
    [Test]
    public async Task F5_ANameOfTheAppThatIsNotThere_HasNoFix()
    {
        var result = await Run("output.write(Data=%!app.nosuch%)");

        await Stops(result, "%!app.nosuch%");
        await Assert.That(((global::app.error.@this)result.Error!).FixSuggestion).IsNull();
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
    public async Task F9_AFieldTheLastAnswerDoesNotHave_Stops()
    {
        var result = await Run("variable.set(Name=%u%, Value={\"name\": \"a\"})",
            "variable.get(Name=%u%); condition.if(Left=%!data.phone%, Operator=\"==\", Right=null) { variable.set(Name=%r%, Value=true) }");

        await Stops(result, "%!data.phone%");
        await Assert.That(await IsSet("r")).IsFalse();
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
            "file.delete(Path=\"/gone.txt\")", "assert.compare(Left=1, Operator=\"==\", Right=1, Message=%f%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // a value whose method counts its calls, and answers what it is told to
    private sealed class Counter(global::app.type.@this type, string answer) : global::app.type.item.@this(type)
    {
        internal int Calls;
        [global::app.LlmBuilder] public global::app.type.item.@this Next()
        {
            Calls++;
            if (answer == "dict")
                return global::app.type.item.@this.Create(new Dictionary<string, object?> { ["a"] = 1 }, Context!);
            return int.TryParse(answer, out var number) ? (global::app.type.item.number.@this)number : (global::app.type.item.text.@this)answer;
        }

        internal global::app.actor.context.@this? Context;
    }

    private async Task<Counter> Counting(string answer)
    {
        var counter = new Counter(App.type.list["item"], answer) { Context = Ctx };
        await Ctx.Variable.Set("counter", counter);
        return counter;
    }

    // G: what runs inside a path of plang's own runs once
    [Test]
    public async Task G6_AMethodInAnAppPathsIndex_IsCalledOnce()
    {
        var counter = await Counting("user");
        Listen();

        var result = await Run("output.write(Data=%!app.actor[%counter.next()%].name%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(counter.Calls).IsEqualTo(1);
    }

    [Test]
    public async Task G7_AShortcutInAnAppPathsIndex_RunsItsGoalOnce()
    {
        var started = 0;
        await App.actor.list.User.@event.Add(new global::app.@event.code.@this(App.type.list["goal"], "start", global::app.@event.When.before,
            (item, result, _) => { if (((global::app.goal.@this)item).Name == "Goal") started++; return Task.FromResult(result); },
            App.actor.list.User, global::app.@event.code.@this.Always));
        await Run("variable.set(Name=%!app.event.setting.goal%, Value=\"all\")");

        var result = await (await Goal("Asks", "variable.set(Name=%seen%, Value=%!app.goal[%!goal.name%].name%)")).Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(started).IsEqualTo(1);
    }

    // G: a required option's variable is read once
    [Test]
    [Arguments("output.write(Data=%items[%counter.next()%]%)")]
    [Arguments("list.any(ListName=%rows%, Key=%items[%counter.next()%]%, Operator=\"==\", Value=\"x\")")]
    public async Task G8_AMethodInARequiredOptionsIndex_IsCalledOnce(string step)
    {
        var counter = await Counting("0");
        Listen();

        var result = await Run("variable.set(Name=%items%, Value=[\"name\"])", "variable.set(Name=%rows%, Value=[{\"name\": \"x\"}])", step);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(counter.Calls).IsEqualTo(1);
    }

    // a read that fails is not read again to say why
    [Test]
    public async Task G9_AFailedReadThroughAMethod_CallsItOnce()
    {
        var counter = await Counting("dict");
        Listen();

        var result = await Run("output.write(Data=\"v: %counter.next().nope%\")");

        await Stops(result, "nope");
        await Assert.That(Output).IsEqualTo("");
        await Assert.That(counter.Calls).IsEqualTo(1);
    }

    // nor is what stands inside an index called to say what isn't there, and a field before it is named
    [Test]
    [Arguments("%d.nope[%counter.next()%]%", 0, "%d% (a dict) has no 'nope'")]
    [Arguments("%d[%counter.next()%]%", 1, "%d[%counter.next()%]%")]
    public async Task G10_AMethodInAnIndex_IsNotCalledToSayWhatIsntThere(string path, int calls, string says)
    {
        var counter = await Counting("0");

        var result = await Run("variable.set(Name=%d%, Value={a: 1})", $"output.write(Data={path})");

        await Stops(result, says);
        await Assert.That(counter.Calls).IsEqualTo(calls);
    }

    [Test]
    [Arguments("%d.nope[%!goal.name%]%", 0, "%d% (a dict) has no 'nope'")]
    [Arguments("%d[%!goal.name%]%", 1, "%d[%!goal.name%]%")]
    public async Task G11_AShortcutInAnIndex_IsNotRunToSayWhatIsntThere(string path, int runs, string says)
    {
        var started = 0;
        await App.actor.list.User.@event.Add(new global::app.@event.code.@this(App.type.list["goal"], "start", global::app.@event.When.before,
            (item, result, _) => { if (((global::app.goal.@this)item).Name == "Goal") started++; return Task.FromResult(result); },
            App.actor.list.User, global::app.@event.code.@this.Always));
        await Run("variable.set(Name=%!app.event.setting.goal%, Value=\"all\")", "variable.set(Name=%d%, Value={a: 1})");

        var result = await (await Goal("Asks", $"output.write(Data={path})")).Start(Ctx);

        await Stops(result, says);
        await Assert.That(started).IsEqualTo(runs);
    }

    // G5: a build reads steps naming variables set only at run
    [Test]
    public async Task G5_AGoalNamingVariablesSetAtRun_Loads()
    {
        var goal = await Goal("Start", "output.write(Data=%later%)", "condition.if(Left=%other%, Operator=\"==\", Right=null) { output.write(Data=%and%) }");

        await Assert.That(goal.Step.Count).IsEqualTo(2);
    }
}
