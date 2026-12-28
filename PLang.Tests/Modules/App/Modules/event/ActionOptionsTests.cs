namespace PLang.Tests.App.actions.EventTests;

/// <summary>
/// What an action's before events see of its options. Nothing is worked out for an event before it asks, and then with
/// the step's variables; the action reads its options itself, after its events. An event that only looks changes
/// nothing. The steps are formal, run as a goal's.
/// </summary>
public class ActionOptionsTests : PLang.Tests.App.Modules.sensitive_.SensitiveFixture
{
    private const string Read = "made-up-line-3318";

    public ActionOptionsTests() => System.IO.File.WriteAllText(At("a.txt"), Read);

    private string At(string name) => System.IO.Path.Combine(Dir, name);

    private static string Before(string action, string goal)
        => $"on.event(Event=%!app.module.{action}.on.start%, When=before, Action=goal.call(Name=\"{goal}\"))";

    // by index: `app.module.list` is the list of modules, not the module named list
    private const string Split = "[\"list\"][\"split\"]";

    private static string BeforeSplit(string goal)
        => $"on.event(Event=%!app.module{Split}.on.start%, When=before, Action=goal.call(Name=\"{goal}\"))";

    private async Task Succeeds(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    // ── nothing is worked out for an event before it asks ──

    // a value whose member `next` is new at each read, and counts its reads
    private sealed class counted(global::app.type.@this type) : global::app.type.item.@this(type)
    {
        public int Asked { get; private set; }

        public override System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
            => key.Equals("next", StringComparison.OrdinalIgnoreCase)
                ? new(new global::app.data.@this(key, $"read-{++Asked}", context: parent.Context))
                : base.Get(parent, key);
    }

    private async Task<counted> Counted()
    {
        var probe = new counted(App.type.list["item"]);
        await Ctx.Variable.Set("probe", probe);
        return probe;
    }

    private const string Save = "file.save(Path=\"/counted.txt\", Value=\"at %probe.next%\")";

    // no event, one that reads nothing, one that reads another option: the action's read is the only one.
    // The last is the control: an event that reads the value reads it itself, and the action again
    [Test]
    [Arguments(null, 1)]
    [Arguments("\"checked\"", 1)]
    [Arguments("%!data.path%", 1)]
    [Arguments("%!data.value%", 2)]
    public async Task AnOption_IsReadForTheEventOnlyWhenItAsks(string? shown, int reads)
    {
        var probe = await Counted();
        Listen();
        if (shown != null)
        {
            await Goal("Check", $"output.write(Data={shown})");
            await Succeeds(Before("file.save", "Check"));
        }

        await Succeeds(Save);

        await Assert.That(probe.Asked).IsEqualTo(reads);
        await Assert.That(System.IO.File.ReadAllText(At("counted.txt"))).IsEqualTo($"at read-{reads}");
    }

    [Test]
    public async Task AnOption_IsNotReadForAnEventInCode()
    {
        var probe = await Counted();
        var ran = 0;
        var user = App.actor.list.User;
        await user.@event.Add(new global::app.@event.code.@this(App.Module("file")["save"]!, "start",
            global::app.@event.When.before, (_, _, context) => { ran++; return Task.FromResult(context.Ok()); },
            user, global::app.@event.code.@this.Always));

        await Succeeds(Save);

        await Assert.That(ran).IsEqualTo(1);
        await Assert.That(probe.Asked).IsEqualTo(1);
    }

    [Test]
    public async Task AnOption_IsReadWithTheStepsVariables_NeverTheEventsCalls()
    {
        await Goal("Check", "variable.set(Name=%seen%, Value=%!data.value%)", "output.write(Data=\"own %text%;\")");
        Listen();

        await Succeeds("variable.set(Name=%text%, Value=\"the step's\")",
            "on.event(Event=%!app.module.file.save.on.start%, When=before, Action=goal.call(Name=\"Check\", Parameter=[{text: \"mine\"}]))",
            "file.save(Path=\"/own.txt\", Value=%text%)");

        await Assert.That(Output).Contains("own mine;");
        await Assert.That(await Held("seen")).IsEqualTo("the step's");
        await Assert.That(System.IO.File.ReadAllText(At("own.txt"))).IsEqualTo("the step's");
    }

    [Test]
    [Arguments("%text%", "as-saved")]
    [Arguments("\"at %text%\"", "at as-saved")]
    public async Task WhatAGoalKeptOfData_StaysAsItWas(string value, string saved)
    {
        await Goal("Check", "variable.set(Name=%file%, Value=%!data%)");

        await Succeeds("variable.set(Name=%text%, Value=\"as-saved\")", Before("file.save", "Check"),
            $"file.save(Path=\"/kept.txt\", Value={value})", "variable.set(Name=%text%, Value=\"changed-after\")",
            "variable.set(Name=%kept%, Value=%file.value%)");

        await Assert.That(System.IO.File.ReadAllText(At("kept.txt"))).IsEqualTo(saved);
        await Assert.That(await Held("kept")).IsEqualTo(saved);
    }

    // ── an event that isn't waited for ──

    // %gate.wait% doesn't answer until something reads %gate.open%; reading %gate.done% says the event's goal is through
    private sealed class gate(global::app.type.@this type) : global::app.type.item.@this(type)
    {
        private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Done => _done.Task.WaitAsync(TimeSpan.FromSeconds(10));

        public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
        {
            if (key == "wait") await _open.Task.WaitAsync(TimeSpan.FromSeconds(10));
            else if (key == "open") _open.TrySetResult();
            else if (key == "done") _done.TrySetResult();
            else return await base.Get(parent, key);
            return new global::app.data.@this(key, "", context: parent.Context);
        }
    }

    private async Task<gate> Gate()
    {
        var made = new gate(App.type.list["item"]);
        await Ctx.Variable.Set("gate", made);
        return made;
    }

    private static string BesideThe(string action)
        => $"on.event(Event=%!app.module.{action}.on.start%, When=before, Action=goal.call(Name=\"Check\", Parallel=true))";

    [Test]
    public async Task AnEventThatIsNotWaitedFor_ReadsWhatWasSaved()
    {
        var made = await Gate();
        // one step: the wait, then the read, with what came in still there
        await Goal("Check", "output.write(Data=\"%gate.wait%saw %!data.value%;\")", "output.write(Data=\"%gate.done%\")");
        Listen();

        await Succeeds("variable.set(Name=%text%, Value=\"one\")", BesideThe("file.save"),
            "file.save(Path=\"/beside.txt\", Value=%text%)", "variable.set(Name=%text%, Value=\"two\")",
            "variable.set(Name=%opened%, Value=%gate.open%)");
        await made.Done;

        await Assert.That(System.IO.File.ReadAllText(At("beside.txt"))).IsEqualTo("one");
        await Assert.That(await Held("text")).IsEqualTo("two");
        await Assert.That(Output).Contains("saw one;");
    }

    // the set doesn't read the file, and nothing does for an event that doesn't ask: what it holds is what the disk holds
    // when it is first read
    [Test]
    public async Task AnEventThatIsNotWaitedFor_AndReadsNothing_LeavesAFileUnread()
    {
        var made = await Gate();
        await Goal("Check", "output.write(Data=\"checked;\")", "output.write(Data=\"%gate.done%\")");
        Listen();

        await Succeeds("file.read(Path=\"a.txt\")", "variable.set(Name=%doc%, Value=%!data%)", BesideThe("variable.set"),
            "variable.set(Name=%copy%, Value=%doc%)");
        await made.Done;
        System.IO.File.WriteAllText(At("a.txt"), "written-after");

        await Assert.That(await Held("copy")).IsEqualTo("written-after");
        await Assert.That(Output).Contains("checked;");
    }

    // ── a retry ──

    [Test]
    public async Task ARetry_WorksTheOptionsOutAgain_AndItsEventSeesTheNewOne()
    {
        await Goal("Check", "output.write(Data=\"saw %!data.path%;\")");
        await Goal("Fix", "variable.set(Name=%name%, Value=\"a.txt\")");
        Listen();

        await Succeeds("variable.set(Name=%name%, Value=\"missing.txt\")", Before("file.read", "Check"),
            "file.read(Path=%name%); on.error(Recovery=[goal.call(Name=\"Fix\")], RetryCount=1, Order=\"GoalFirst\")",
            "variable.set(Name=%content%, Value=%!data%)");

        await Assert.That(await Held("content")).IsEqualTo(Read);
        await Assert.That(Output).Contains("missing.txt;").And.Contains("a.txt;");
        await Assert.That(Output.IndexOf("missing.txt;", StringComparison.Ordinal))
            .IsLessThan(Output.IndexOf("a.txt;", StringComparison.Ordinal));
    }

    // ── an event that only looks changes nothing: each with no event, and with one ──

    // binds Check before the action when looked; Check writes what it is told to of %!data%
    private async Task<string> Looks(bool looked, string action, string shown = "%!data%")
    {
        Listen();
        if (!looked) return "output.write(Data=\"\")";
        // the look first: a step's answer replaces what came in
        await Goal("Check", $"output.write(Data={shown})", "output.write(Data=\"looked;\")");
        return Before(action, "Check");
    }

    private async Task Ran(bool looked)
        => await Assert.That(Output.Contains("looked;")).IsEqualTo(looked).Because(Output);

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASetOfATextWithVariables_IsTheSame(bool looked)
    {
        var bind = await Looks(looked, "variable.set");

        await Succeeds("variable.set(Name=%a%, Value=\"one\")", bind,
            "variable.set(Name=%text%, Value=\"%a% and %a%\")", "variable.set(Name=%a%, Value=\"two\")");

        await Assert.That(await Held("text")).IsEqualTo("one and one");
        await Ran(looked);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ACallsParameters_AreTheSame(bool looked)
    {
        await Goal("Sub", "output.write(Data=\"got %name% %age%;\")");
        var bind = await Looks(looked, "goal.call");

        await Succeeds("variable.set(Name=%who%, Value=\"Ann\")", bind,
            "goal.call(Name=\"Sub\", Parameter=[{name: %who%}, {age: 5}])");

        await Assert.That(Output).Contains("got Ann 5;");
        await Ran(looked);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ACondition_IsTheSame(bool looked)
    {
        var bind = await Looks(looked, "condition.if");

        await Succeeds("variable.set(Name=%a%, Value=3)", bind,
            "condition.if(Left=%a%, Operator=\">\", Right=2) { output.write(Data=\"then;\") }; condition.else() { output.write(Data=\"else;\") }");

        await Assert.That(Output).Contains("then;").And.DoesNotContain("else;");
        await Ran(looked);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ALoop_IsTheSame(bool looked)
    {
        var bind = await Looks(looked, "loop.foreach");

        await Succeeds("variable.set(Name=%rows%, Value=[\"a\", \"b\", \"c\"])", bind,
            "loop.foreach(Collection=%rows%, Item=%row%); output.write(Data=\"row %row%;\")");

        await Assert.That(Output).Contains("row a;").And.Contains("row b;").And.Contains("row c;");
        await Ran(looked);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnOptionLeftOut_IsTheSame(bool looked)
    {
        var bind = await Looks(looked, "list.split");
        if (looked) bind = BeforeSplit("Check");

        // no Separator written: a comma, and the empty piece is kept
        await Succeeds(bind, "list.split(Value=\"x,,y\")", "variable.set(Name=%pieces%, Value=%!data%)",
            "variable.set(Name=%count%, Value=%pieces.count%)");

        await Assert.That(await Held("count")).IsEqualTo("3");
        await Ran(looked);
    }

    // the look reads another option: reading the one that names it is the error itself
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnOptionNamingAVariableNeverSet_IsTheSameError(bool looked)
    {
        var bind = await Looks(looked, "file.save", "%!data.path%");

        var result = await Run(bind, "file.save(Path=\"/never.txt\", Value=%nme%)");

        await Stops(result, "%nme%");
        await Assert.That(System.IO.File.Exists(At("never.txt"))).IsFalse();
        await Ran(looked);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASecret_GoesToTheActionWithItsCharacters(bool looked)
    {
        await Secret("pw");
        var bind = await Looks(looked, "file.save");

        await Succeeds(bind, "file.save(Path=\"/secret.txt\", Value=%pw%)");

        await Assert.That(System.IO.File.ReadAllText(At("secret.txt"))).IsEqualTo(Password);
        await Assert.That(Output).DoesNotContain(Password);
        if (looked) await Assert.That(Output).Contains("****");
        await Ran(looked);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASignedValue_KeepsItsSignature(bool looked)
    {
        App.Code.Register(new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        App.Code.SetDefault<global::app.module.identity.code.IIdentity>("test-identity");
        var bind = await Looks(looked, "variable.set");

        await Succeeds("variable.set(Name=%order%, Value=\"an order\")",
            "signing.sign(Data=%order%); variable.set(Name=%signed%, Value=%!data%)", bind,
            "variable.set(Name=%copy%, Value=%signed%)");

        var signed = (await Ctx.Variable.Get("signed")).Signature?.Nonce.ToString();
        await Assert.That(signed).IsNotNull();
        await Assert.That((await Ctx.Variable.Get("copy")).Signature?.Nonce.ToString()).IsEqualTo(signed);
        await Ran(looked);
    }

    // the set doesn't read the file, so what it holds afterwards is what the disk holds when it is first read
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFileNotYetRead_StaysUnread(bool looked)
    {
        var bind = await Looks(looked, "variable.set", "%!data.name%");

        await Succeeds("file.read(Path=\"a.txt\")", "variable.set(Name=%doc%, Value=%!data%)", bind,
            "variable.set(Name=%copy%, Value=%doc%)");
        System.IO.File.WriteAllText(At("a.txt"), "written-after");

        await Assert.That(await Held("copy")).IsEqualTo("written-after");
        await Ran(looked);
    }

    // ── a file the event opened ──

    // with no look at the value the action opens the changed file: the control
    [Test]
    [Arguments(false, "changed-first")]
    [Arguments(true, "opened-first")]
    public async Task AFileTheEventOpened_IsUsedAsTheEventReadIt(bool opened, string used)
    {
        System.IO.File.WriteAllText(At("a.txt"), "opened-first|second");
        await Goal("Check", opened ? "output.write(Data=%!data.value%)" : "output.write(Data=\"not-opened\")",
            "file.save(Path=\"/a.txt\", Value=\"changed-first|second\")");
        Listen();

        await Succeeds("file.read(Path=\"a.txt\")", "variable.set(Name=%doc%, Value=%!data%)", BeforeSplit("Check"),
            "list.split(Value=%doc%, Separator=\"|\")", "variable.set(Name=%pieces%, Value=%!data%)",
            "output.write(Data=\"<%pieces[0]%>\")");

        await Assert.That(Output).Contains($"<{used}>");
    }

    // ── what a goal is called with ──

    [Test]
    public async Task AGoalGetsTheValueItsBeforeEventSaw()
    {
        await Goal("CreateUser", "output.write(Data=\"got %id%;\")");
        await Goal("Check", "output.write(Data=\"saw %!data.id%;\")");
        Listen();

        await Succeeds("on.event(Event=%!app.goal[\"CreateUser\"].on.start%, When=before, Action=goal.call(Name=\"Check\"))",
            "goal.call(Name=\"CreateUser\", Parameter=[{id: %GUID%}])");

        var saw = System.Text.RegularExpressions.Regex.Match(Output, "saw ([0-9a-f-]{36});").Groups[1].Value;
        await Assert.That(saw).IsNotEmpty().Because(Output);
        await Assert.That(Output).Contains($"got {saw};");
    }
}
