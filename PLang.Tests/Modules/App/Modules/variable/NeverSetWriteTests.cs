namespace PLang.Tests.App.Modules.variable;

/// <summary>Section J of .bot/never-set/architect/plan/test.md: a failed write changes nothing.
/// J7 is BirthTests (a set of %Now%).</summary>
public class NeverSetWriteTests : NeverSetFixture
{
    // J1
    [Test]
    public async Task J1_AWriteTwoDeepOnOneNeverSet_LeavesItNotThere()
    {
        var result = await Run("variable.set(Name=%x.apple.count%, Value=2)");

        await Assert.That(result.Success).IsFalse().Because("there's nowhere to write it");
        await Assert.That(await IsSet("x")).IsFalse().Because("a failed write changes nothing");
    }

    // J2
    [Test]
    public async Task J2_TheSetEvent_RunsOnceWithTheFinishedValue()
    {
        await Goal("Log", "output.write(Data=%x%)");
        Listen();

        var result = await Run("on.event(Event=%!app.variable[\"x\"].on.set%, When=\"after\", Action=goal.call(Name=\"Log\"))",
            "variable.set(Name=%x.apple%, Value=2)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output.Replace(" ", "")).IsEqualTo("{\"apple\":2}\n");
    }

    // J3 (check)
    [Test]
    public async Task J3_ARefusedSet_LeavesItNotThere()
    {
        var result = await Run("on.event(Event=%!app.variable[\"x\"].on.set%, When=\"before\", Action=error.throw(Message=\"no\", Key=\"No\"))",
            "variable.set(Name=%x.apple%, Value=2)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(await IsSet("x")).IsFalse();
    }

    // J4
    [Test]
    public async Task J4_TwoWritesAtOnce_AreBothThere()
    {
        // each write through the door a variable's write goes: the parsed path's Set
        async Task Write(string path, long value)
            => await (await new global::app.type.item.variable.parser.@this(path, App.type.list).Whole!.Set(Ctx.Ok(value), Ctx)).IsSuccess();

        for (var i = 0; i < 100; i++)
        {
            await Ctx.Variable.Remove("x");
            await Task.WhenAll(Task.Run(() => Write("%x.a%", 1)), Task.Run(() => Write("%x.b%", 2)));
            await Assert.That(await Field("%x.a%")).IsEqualTo("1");
            await Assert.That(await Field("%x.b%")).IsEqualTo("2");
        }
    }

    // a field is read through the variable: the store takes whole names only
    private async Task<string?> Field(string path)
        => (await (await new global::app.type.item.variable.parser.@this(path, App.type.list).Whole!.Start(Ctx)).Value())?.ToString();

    // J5
    [Test]
    [Arguments("list.add(ListName=%Now%, Value=\"x\")")]
    [Arguments("variable.set(Name=%Now.zz%, Value=1)")]
    public async Task J5_AWriteOnPlangsOwnAnswer_IsNotWritable(string step)
    {
        var result = await Run(step);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotWritable").Because(Why(result));
    }

    // J6: a write refused and ignored leaves %Now% telling the time
    [Test]
    [Arguments("list.add(ListName=%Now%, Value=\"x\")")]
    [Arguments("variable.set(Name=%Now.zz%, Value=1)")]
    public async Task J6_AfterAnIgnoredWrite_NowStillMoves(string step)
    {
        var result = await Run($"{step}; on.error(Ignore=true)");
        await Assert.That(result.Success).IsTrue().Because(Why(result));

        var first = await Held("Now");
        await Task.Delay(30);
        var second = await Held("Now");

        await Assert.That(second).IsNotEqualTo(first);
    }

    // J9: a write into what plang answers for a ! name lands nowhere, so it is refused
    [Test]
    [Arguments("%!error.x%")]
    [Arguments("%!test.x%")]
    [Arguments("%!event.x%")]
    [Arguments("%!error.message%")]
    public async Task J9_AWriteIntoPlangsOwnAnswer_IsNotWritable(string name)
    {
        var result = await Run($"variable.set(Name={name}, Value=1)");

        await Assert.That(result.Success).IsFalse().Because("it answered OK and kept nothing");
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotWritable").Because(Why(result));
    }

    // J9b: a goal takes a program's own property
    [Test]
    public async Task J9b_AGoalKeepsAPropertyTheProgramPutsOnIt()
    {
        Listen();

        var result = await Run("variable.set(Name=%!goal.x%, Value=1)", "output.write(Data=%!goal.x%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("1\n");
    }

    // J9b: the write reads the shortcut once, to land on what it answers
    [Test]
    public async Task J9b_AWriteThroughAShortcut_RunsItsGoalOnce()
    {
        var started = 0;
        await App.actor.list.User.@event.Add(new global::app.@event.code.@this(App.type.list["goal"], "start", global::app.@event.When.before,
            (item, result, _) => { if (((global::app.goal.@this)item).Name == "Goal") started++; return Task.FromResult(result); },
            App.actor.list.User, global::app.@event.code.@this.Always));
        await Run("variable.set(Name=%!app.event.setting.goal%, Value=\"all\")");

        var result = await (await Goal("Writes", "variable.set(Name=%!goal.x%, Value=1)")).Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(started).IsEqualTo(1);
    }

    // J13: a write on a binding property of one never set stops as any read of it does
    [Test]
    [Arguments("%x!format%", "%x%")]
    [Arguments("%!foo!x%", "%!foo%")]
    public async Task J13_WritingAPropertyOfOneNeverSet_IsVariableNotFound_404(string name, string missing)
    {
        var result = await Run($"variable.set(Name={name}, Value=1)");

        await Stops(result, missing);
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(404);
    }

    // J10: a failed deep write on a ! name keeps nothing; a shallow one is kept
    [Test]
    public async Task J10_AFailedDeepWriteOnABangName_LeavesItNotThere()
    {
        var result = await Run("variable.set(Name=%!foo.a.b%, Value=1)");

        await Assert.That(result.Success).IsFalse();
        var asked = await (await Goal("Ask", "variable.exists(Name=%!foo%); variable.set(Name=%r%, Value=%!data%)")).Start(Ctx);
        await Assert.That(asked.Success).IsTrue().Because(Why(asked));
        await Assert.That(await Held("r")).IsEqualTo("false");
    }

    [Test]
    public async Task J10_AShallowWriteOnABangName_IsKept()
    {
        Listen();

        var result = await Run("variable.set(Name=%!foo.a%, Value=1)", "output.write(Data=%!foo.a%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("1\n");
    }

    // J11: a write through an index variable never set stops as a read of it does
    [Test]
    [Arguments("variable.set(Name=%items[i]%, Value=1)")]
    [Arguments("list.add(ListName=%items[i]%, Value=1)")]
    public async Task J11_AWriteThroughAnIndexNeverSet_Stops_NamingIt(string step)
    {
        var result = await Run("variable.set(Name=%items%, Value=[\"a\"])", step);

        await Stops(result, "%i%");
        Listen();
        var after = await (await Goal("After", "output.write(Data=%items%)")).Start(Ctx);
        await Assert.That(after.Success).IsTrue().Because(Why(after));
        await Assert.That(Output.Replace(" ", "")).IsEqualTo("[\"a\"]\n");
    }

    // J8
    [Test]
    public async Task J8_AWriteInATask_LeavesTheCallersAsItWas()
    {
        await Goal("Child", "variable.set(Name=%x.a%, Value=2)");
        Listen();

        var result = await Run("variable.set(Name=%x%, Value={\"a\": 1})",
            "goal.call(Name=\"Child\", Parallel=true); variable.set(Name=%task%, Value=%!data%)",
            "task.wait(Task=%task%)", "output.write(Data=%x.a%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).IsEqualTo("1\n");
    }
}
