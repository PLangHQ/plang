namespace PLang.Tests.App.actions.EventTests;

/// <summary>
/// An event's goal has a <c>%!data%</c> of its own: first what came in — before an action all its properties, before a
/// variable is set or a channel written the value on its way in, before a step the step — then each of its own answers.
/// The program's is left as it was. The steps are formal, run as a goal's.
/// </summary>
public class EventDataTests : PLang.Tests.App.Modules.sensitive_.SensitiveFixture
{
    private const string Read = "made-up-line-7731";

    public EventDataTests() => System.IO.File.WriteAllText(At("a.txt"), Read);

    private string At(string name) => System.IO.Path.Combine(Dir, name);

    private static string Before(string action, string goal)
        => $"on.event(Event=%!app.module.{action}.on.start%, When=before, Action=goal.call(Name=\"{goal}\"))";

    private async Task Succeeds(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // ── what came in ──

    [Test]
    public async Task ASaveOfData_SavesWhatWasRead_AndTheEventSeesItAsTheValue()
    {
        // written alone: a file inside a text is written as its path
        await Goal("Check", "output.write(Data=%!data.value%)");
        Listen();

        await Succeeds(Before("file.save", "Check"), "file.read(Path=\"a.txt\")", "file.save(Path=\"/b.txt\", Value=%!data%)");

        await Assert.That(Output).Contains(Read);
        await Assert.That(System.IO.File.ReadAllText(At("b.txt"))).IsEqualTo(Read);
    }

    [Test]
    public async Task APropertyTheStepLeftOut_HasItsDefault()
    {
        await Goal("Check", "output.write(Data=\"<%!data.recursive%>\")");
        Listen();

        await Succeeds(Before("file.delete", "Check"), "file.delete(Path=\"/a.txt\")");

        await Assert.That(Output).Contains("<false>");
    }

    // the set names %x%: what %x% holds, or that it holds nothing yet, is no part of the name
    [Test]
    [Arguments("variable.set(Name=%x%, Value=\"new\")")]
    [Arguments("variable.set(Name=%x%, Value=\"old\")", "variable.set(Name=%x%, Value=\"new\")")]
    [Arguments("variable.set(Name=%x%, Value=\"two words: /\")", "variable.set(Name=%x%, Value=\"new\")")]
    public async Task APropertyThatNamesAVariable_IsItsName(params string[] sets)
    {
        await Goal("Check", "output.write(Data=\"<%!data.name%>\")");
        Listen();

        await Succeeds([Before("variable.set", "Check"), .. sets, "output.write(Data=%x%)"]);

        await Assert.That(Output.Split("<%x%>").Length - 1).IsEqualTo(sets.Length).Because(Output);
        await Assert.That(Output.TrimEnd()).EndsWith("new");
    }

    [Test]
    public async Task APropertyLeftOutThatHasNoDefault_IsEmpty()
    {
        await Goal("Check", "output.write(Data=\"%!data.path%<%!data.template%>\")");
        Listen();

        await Succeeds(Before("file.read", "Check"), "file.read(Path=\"/a.txt\")");

        await Assert.That(Output).Contains("a.txt<>");
    }

    [Test]
    [Arguments("%!data%")]
    [Arguments("%!data.value%")]
    public async Task ASecretInAProperty_IsShownAsStars(string shown)
    {
        await Secret("pw");
        await Goal("Check", $"output.write(Data={shown})");
        Listen();

        await Succeeds(Before("file.save", "Check"), "file.save(Path=\"/secret.txt\", Value=%pw%)");

        await Assert.That(Output).Contains("****").And.DoesNotContain(Password);
        await Assert.That(System.IO.File.ReadAllText(At("secret.txt"))).IsEqualTo(Password);
    }

    [Test]
    public async Task APropertyNamingAVariableNeverSet_StopsWhereItIsRead_TheOthersRead()
    {
        await Goal("Check", "variable.set(Name=%in%, Value=%!data%)", "output.write(Data=\"%in.path%;\")",
            "output.write(Data=%in.value%)");
        Listen();

        var result = await Run(Before("file.save", "Check"), "file.save(Path=\"/out.txt\", Value=%nme%)");

        await Assert.That(Output).Contains("out.txt;");
        await Stops(result, "%nme%");
    }

    // an option the event's goal doesn't read isn't worked out for it: the goal runs, and C# breaking on the option is
    // the action's own failure, taken by its on error
    [Test]
    public async Task ACSharpFaultInAnOptionTheEventDoesNotRead_IsTheActionsOwn()
    {
        await Goal("Check", "output.write(Data=\"checked;\")");
        Listen();
        await Ctx.Variable.Set("bad", new Faulty(App.type.list["item"]));

        await Succeeds(Before("file.save", "Check"),
            "file.save(Path=\"/out.txt\", Value=%bad.part%); on.error(Recovery=[output.write(Data=%!error.message%)])");

        await Assert.That(Output).Contains("checked;").And.Contains("made-up fault");
        await Assert.That(Ctx.call.Audit.Any(error => error.Message.Contains("made-up fault"))).IsTrue();
    }

    // ── a before event that stops the action: its recovery says why ──

    private const string Recovered = "on.error(Recovery=[output.write(Data=\"recovered: %!error.key%, %!error.message%;\")])";

    [Test]
    public async Task ABeforeEventThatThrows_TheActionsRecoveryReadsItsError()
    {
        await Goal("OnlyMyServers", "error.throw(Message=\"not allowed\", Key=\"NotMine\")");
        Listen();

        // the event stops it before anything is sent
        await Succeeds(Before("http.request", "OnlyMyServers"),
            $"http.request(Url=\"http://api.test/x\", Unsigned=true); {Recovered}");

        await Assert.That(Output).Contains("recovered: NotMine, not allowed;");
    }

    [Test]
    public async Task ACSharpFaultInAnOptionTheEventReads_TheActionsRecoveryReadsIt()
    {
        await Goal("Check", "variable.set(Name=%seen%, Value=%!data.value%)");
        Listen();
        await Ctx.Variable.Set("bad", new Faulty(App.type.list["item"]));

        await Succeeds(Before("file.save", "Check"), $"file.save(Path=\"/out.txt\", Value=%bad.part%); {Recovered}");

        await Assert.That(Output).Contains("recovered: ServiceError, ").And.Contains("made-up fault");
        await Assert.That(System.IO.File.Exists(At("out.txt"))).IsFalse();
    }

    // ── a failing event before a step, or after an action: the goal's error, not the step's ──

    private const string Own = "on.error(Recovery=[output.write(Data=\"own;\")])";

    // calls Inner, and takes what it fails with
    private Task<global::app.data.@this> CallInner()
        => Run("goal.call(Name=\"Inner\"); on.error(Recovery=[output.write(Data=\"caller: %!error.key%, %!error.message%;\")])");

    [Test]
    public async Task AFailingEventBeforeAStep_IsTakenByTheCallersOnError_NotTheSteps()
    {
        await Goal("Inner", $"output.write(Data=\"inner ran;\"); {Own}", "output.write(Data=\"next;\")");
        // fails before Inner's first step only, so the caller's steps run
        await Goal("Check",
            "condition.if(Left=%!data.text%, Operator=\"contains\", Right=\"inner ran\") { error.throw(Message=\"not this step\", Key=\"NotThisStep\") }");
        Listen();
        await Succeeds("on.event(Event=%!app.type.step.on.start%, When=before, Action=goal.call(Name=\"Check\"))");

        var result = await CallInner();

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("caller: NotThisStep, not this step;");
        await Assert.That(Output).DoesNotContain("own;").And.DoesNotContain("inner ran;").And.DoesNotContain("next;");
    }

    [Test]
    public async Task AFailingEventAfterAnAction_IsTakenByTheCallersOnError_NotTheSteps()
    {
        await Goal("Inner", $"file.save(Path=\"/inner.txt\", Value=\"ran\"); {Own}", "output.write(Data=\"next;\")");
        await Goal("Check", "error.throw(Message=\"not that save\", Key=\"NotThatSave\")");
        Listen();
        await Succeeds("on.event(Event=%!app.module.file.save.on.start%, When=after, Action=goal.call(Name=\"Check\"))");

        var result = await CallInner();

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(System.IO.File.Exists(At("inner.txt"))).IsTrue();
        await Assert.That(Output).Contains("caller: NotThatSave, not that save;");
        await Assert.That(Output).DoesNotContain("own;").And.DoesNotContain("next;");
    }

    // ── a result that fails only as it is handed on: the recovery reads why ──

    [Test]
    public async Task AResultThatFailsAsItIsHandedOn_TheActionsRecoveryReadsIt()
    {
        // goal.return hands its text on unopened, so the value in it refuses after the action itself is done
        await Goal("Inner", $"goal.return(Data=\"a %bad%\"); {Recovered}");
        Listen();
        await Ctx.Variable.Set("bad", new Refusing(App.type.list["item"]));

        await Run("goal.call(Name=\"Inner\")");

        await Assert.That(Output).Contains("recovered: Refused, made-up refusal;");
    }

    // refuses to be written
    private sealed class Refusing(global::app.type.@this type) : global::app.type.item.@this(type)
    {
        protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
            => throw new global::app.error.AppException(new global::app.error.@this("made-up refusal", "Refused", 400));
    }

    // breaks as a member of it is read
    private sealed class Faulty(global::app.type.@this type) : global::app.type.item.@this(type)
    {
        public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
            => throw new InvalidOperationException("made-up fault");
    }

    [Test]
    public async Task APropertyThatIsAFile_IsNotOpenedByAnEventThatDoesNotReadIt()
    {
        await Goal("Check", "output.write(Data=\"checked;\")");
        Listen();
        await Succeeds("file.read(Path=\"a.txt\")", "variable.set(Name=%doc%, Value=%!data%)",
            Before("variable.set", "Check"));
        // gone before anybody has read it: whoever opens it now fails
        System.IO.File.Delete(At("a.txt"));

        var result = await (await Goal("Copy", "variable.set(Name=%copy%, Value=%doc%)")).Start(Ctx);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("checked;");
    }

    // the event is shown the path as it was; the action reads its own after the event, so the variable Check sets reaches it
    [Test]
    public async Task AVariableTheEventsGoalSets_ReachesTheAction()
    {
        await Goal("Check", "output.write(Data=\"%!data.path%;\")", "variable.set(Name=%where%, Value=\"/second.txt\")");
        Listen();

        await Succeeds("variable.set(Name=%where%, Value=\"/first.txt\")", Before("file.save", "Check"),
            "file.save(Path=%where%, Value=\"a\")");

        await Assert.That(Output).Contains("first.txt;");
        await Assert.That(System.IO.File.Exists(At("second.txt"))).IsTrue();
        await Assert.That(System.IO.File.Exists(At("first.txt"))).IsFalse();
    }

    // ── an event inside an event ──

    [Test]
    public async Task AnEventInAnEventsGoal_EachHasItsOwn_AndTheOutersIsItsOwnAgain()
    {
        // the outer goal's first step reads what came in, and itself meets an event whose goal answers other things
        await Goal("Outer", "variable.set(Name=%seen%, Value=%!data.value%)");
        await Goal("Inner", "output.write(Data=%!data.value%)", "output.write(Data=\"noise;\")");
        Listen();

        await Succeeds(Before("file.save", "Outer"), Before("variable.set", "Inner"),
            "file.read(Path=\"a.txt\")", "file.save(Path=\"/out.txt\", Value=%!data%)");

        await Assert.That(Output).Contains(Read).And.Contains("noise;");
        await Assert.That(await Held("seen")).IsEqualTo(Read);
        await Assert.That(System.IO.File.ReadAllText(At("out.txt"))).IsEqualTo(Read);
    }

    [Test]
    public async Task ParallelRunsWithAnEventEach_ReadTheirOwn()
    {
        await Goal("Check", "variable.set(Name=%mine%, Value=\"%!data.value%\")", "timer.sleep(Duration=\"50ms\")",
            "output.write(Data=\"%mine%;\")");
        var each = await Goal("Each", "file.save(Path=\"/%n%.txt\", Value=\"value-%n%\")");
        Listen();
        await Succeeds(Before("file.save", "Check"));

        var numbers = Enumerable.Range(10, 12).ToList();
        var results = await Task.WhenAll(numbers.Select(number => Task.Run(async () =>
        {
            using var context = Ctx.Child(Ctx.Actor, default);
            await context.Variable.Set("n", number);
            return await each.Start(context);
        })));

        foreach (var result in results)
            await Assert.That(result.Success).IsTrue().Because(Why(result));
        foreach (var number in numbers)
            await Assert.That(Output.Split($"value-{number};").Length - 1).IsEqualTo(1).Because(Output);
    }

    // ── saved and gone on ──

    // the save answers before anything can read %!data% after it, so what came in is kept first and read by that name
    [Test]
    public async Task ARunSavedInAnEventsGoal_ReadsTheSameDataWhenItGoesOn()
    {
        await AsOneTest();
        App.Code.Register(new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        App.Code.SetDefault<global::app.module.identity.code.IIdentity>("test-identity");
        await Goal("Check", "variable.set(Name=%in%, Value=%!data%)", "snapshot.save(); variable.set(Name=%snap%, Value=%!data%)",
            "file.save(Path=\"/there.txt\", Value=\"there: %in.path%\")");

        await Succeeds(Before("file.delete", "Check"), "file.delete(Path=\"/a.txt\")");
        System.IO.File.Delete(At("there.txt"));
        // the run that goes on deletes it too
        System.IO.File.WriteAllText(At("a.txt"), Read);

        // from a goal of its own: the saved run is found in Start, which stays as it was
        var result = await (await Goal("Again", "snapshot.resume(Snapshot=%snap%)")).Start(Ctx);
        await Assert.That(result.Success).IsTrue().Because(Why(result));

        await Assert.That(System.IO.File.ReadAllText(At("there.txt"))).StartsWith("there: ").And.EndsWith("a.txt");
    }

    // ── before a set, a channel's write, a step ──

    [Test]
    public async Task BeforeAVariableIsSet_DataIsTheValueOnItsWayIn()
    {
        await Goal("Check", "output.write(Data=\"got:%!data%;\")");
        Listen();

        await Succeeds("on.event(Event=%!app.variable[\"x\"].on.set%, When=\"before\", Action=goal.call(Name=\"Check\"))",
            "file.read(Path=\"a.txt\")", "variable.set(Name=%x%, Value=\"on its way\")");

        await Assert.That(Output).Contains("got:on its way;");
    }

    [Test]
    public async Task BeforeAChannelIsWritten_DataIsTheValueOnItsWayIn()
    {
        var channels = Ctx.Actor.Channel;
        channels.Register(global::app.channel.type.stream.@this.Memory(channels, "log"));
        await Goal("Check", "output.write(Data=\"got:%!data%;\")");
        Listen();

        await Succeeds("on.event(Event=%!channel.log.on.write%, When=\"before\", Action=goal.call(Name=\"Check\"))",
            "file.read(Path=\"a.txt\")", "output.write(Data=\"on its way\", Channel=\"log\")");

        await Assert.That(Output).Contains("got:on its way;");
    }

    [Test]
    public async Task BeforeAStep_DataIsTheStep()
    {
        await Goal("Check", "output.write(Data=\"step: %!data.text%;\")");
        Listen();

        await Succeeds("on.event(Event=%!app.type.step.on.start%, When=before, Action=goal.call(Name=\"Check\"))",
            "output.write(Data=\"marked\")");

        await Assert.That(Output).Contains("step: output.write(Data=\"marked\");");
    }

    // ── what the event's call is given ──

    // one value where the named arguments go is refused, showing what the step wrote and never what the variable holds
    [Test]
    public async Task AParameterWithNoName_IsRefused_AsItWasWritten()
    {
        await Goal("Check", "output.write(Data=\"ran\")");

        var result = await Run("variable.set(Name=%x%, Value=\"made-up-value\")",
            "on.event(Event=%!app.module.file.read.on.start%, When=before, Action=goal.call(Name=\"Check\", Parameter=%x%))",
            "file.read(Path=\"a.txt\")");

        await Assert.That(result.Error!.Key).IsEqualTo("ParameterUnnamed").Because(Why(result));
        await Assert.That(result.Error!.Message).Contains("=>: %x%}]: %x% alone").And.DoesNotContain("made-up-value");
    }
}
