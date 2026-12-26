namespace PLang.Tests.App.Modules.schema;

/// <summary>test.md stage 4: a field that isn't there stops the step, in data with no schema too.</summary>
public class SchemaMissingTests : SchemaFixture
{
    private Task User(string value = "{name: \"Jon\"}") => Succeeds($"variable.set(Name=%user%, Value={value})");

    private static string If(string left, string op, string right)
        => $"condition.if(Left={left}, Operator=\"{op}\", Right={right}) {{ variable.set(Name=%ran%, Value=true) }}";

    private async Task<bool> Ran() => await IsSet("ran");

    // ── 1: and the ways out ──

    [Test]
    public async Task S401_IsEmpty_OnAFieldNotThere_Stops_WithTheWaysOut()
    {
        await User();

        await Stops([If("%user.phone%", "isempty", "null")], "phone", "exists", "default", "schema");
        await Assert.That(await Ran()).IsFalse();
    }

    // ── 2 ──

    [Test]
    [Arguments("==", "\"x\"")]
    [Arguments("is", "\"text\"")]
    [Arguments("contains", "\"x\"")]
    public async Task S402_AnyQuestionOfAFieldNotThere_Stops(string op, string right)
    {
        await User();

        await Stops([If("%user.phone%", op, right)], "phone");
    }

    // ── 3 ──

    [Test]
    public async Task S403_AKeyNotThere_Stops_AndNamesIt()
    {
        await Succeeds("variable.set(Name=%price%, Value={apple: 1})", "variable.set(Name=%product%, Value=\"kiwi\")");

        await Stops(["output.write(Data=%price[product]%)"], "price[product]");
    }

    [Test]
    public async Task S403_ARowPastTheEnd_Stops()
    {
        await Succeeds("variable.set(Name=%items%, Value=[1, 2])");

        await Stops(["output.write(Data=%items[5]%)"], "items", "5");
    }

    // ── 4: an option ──

    [Test]
    public async Task S404_AnOptionNotThere_Stops_AndNothingIsStarted()
    {
        await User();
        await App.GivePrograms();

        await Stops([$"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo ran > {At("marker")}\", \"sh\", %user.branch%])"],
            "branch");

        await Assert.That(System.IO.File.Exists(At("marker"))).IsFalse();
    }

    [Test] // 4: an option by itself, a path
    public async Task S404_APathNotThere_Stops()
    {
        await User();

        await Stops(["file.read(Path=%user.file%)"], "user.file");
    }

    [Test] // 4: an option by itself, a modifier's
    public async Task S404_ATimeoutNotThere_Stops_AndTheActionDoesNotRun()
    {
        await User();

        await Stops(["variable.set(Name=%ran%, Value=true); on.timeout(After=%user.wait%)"], "user.wait");

        await Assert.That(await Ran()).IsFalse();
    }

    // ── 5: a call's parameter ──

    [Test]
    public async Task S405_AParameterNotThere_StopsInTheCaller()
    {
        await User();
        await Goal("Show", "variable.set(Name=%ran%, Value=true)");

        await Stops(["goal.call(Name=\"Show\", Parameter=[{phone: %user.phone%}])"], "phone");

        await Assert.That(await Ran()).IsFalse();
    }

    // ── 6 ──

    [Test]
    public async Task S406_AForeachOverAFieldNotThere_Stops()
    {
        await User();

        await Stops(["loop.foreach(Collection=%user.orders%, Item=%order%); variable.set(Name=%ran%, Value=true)"], "orders");
    }

    // ── 7: the ways out ──

    [Test]
    public async Task S407_Exists_IsFalse_AndDefaultEmpty_ThenReadsEmpty()
    {
        await User();

        await Succeeds("variable.exists(Name=%user.phone%); variable.set(Name=%there%, Value=%!data%)",
            "variable.set(Name=%user.phone%, Value=null, Default=true)");

        await Assert.That(await Text("there")).IsEqualTo("false");
        await ReadsEmpty("user.phone");
        await Succeeds(If("%user.phone%", "isempty", "null"));
        await Assert.That(await Ran()).IsTrue();
    }

    // ── 8: there, and null ──

    private const string Nulls = "{name: \"Jon\", phone: null}";

    [Test]
    public async Task S408_ANullField_IsEmpty_ToAnIf()
    {
        await User(Nulls);

        await Succeeds(If("%user.phone%", "isempty", "null"), "variable.set(Name=%x%, Value=true)");
        await Assert.That(await Ran()).IsTrue();
    }

    [Test]
    [Arguments("==", "\"x\"")]
    [Arguments("contains", "\"x\"")]
    public async Task S408_ANullField_IsNotWhatIsAsked_AndGoesOn(string op, string right)
    {
        await User(Nulls);

        await Succeeds(If("%user.phone%", op, right));
        await Assert.That(await Ran()).IsFalse();
    }

    [Test]
    public async Task S408_ANullField_AsAParameter_AndAList_GoesOn()
    {
        await User(Nulls);
        await Goal("Show", "variable.set(Name=%text%, Value=\"<%phone%>\")");

        await Succeeds("goal.call(Name=\"Show\", Parameter=[{phone: %user.phone%}])",
            "loop.foreach(Collection=%user.phone%, Item=%order%); variable.set(Name=%ran%, Value=true)");

        await Assert.That(await Ran()).IsFalse();
    }

    // ── 9: a filter names no variable ──

    [Test]
    public async Task S409_AFilterOnRows_SomeWithoutTheField_IsAsToday()
    {
        await Succeeds("variable.set(Name=%rows%, Value=[{name: \"a\", phone: \"1\"}, {name: \"b\"}])",
            "list.query(List=%rows%, Query={where: {field: \"phone\", op: \"isempty\"}}); variable.set(Name=%found%, Value=%!data%)");

        await Assert.That(await Text("found.count")).IsEqualTo("1");
        await Assert.That(await Text("found[0].name")).IsEqualTo("b");
    }

    // ── 10: a page ──

    [Test]
    public async Task S410_APage_PrintsNothingForAFieldNotThere()
    {
        await User();

        await Succeeds("ui.render(Template=\"<{{ user.phone }}>\", IsFile=false); variable.set(Name=%page%, Value=%!data%)");

        await Assert.That(await Text("page")).IsEqualTo("<>");
    }

    // ── 11 ──

    [Test]
    public async Task S411_AMethodOnTheWay_IsCalledOnce_WhenTheFieldAfterItIsMissing()
    {
        var item = new CountingItem(App.type.list["item"]);
        await Ctx.Variable.Set("probe", item);

        await Stops(["output.write(Data=%probe.next().phone%)"], "phone");

        await Assert.That(item.Calls).IsEqualTo(1);
    }

    [Test] // 11a (102): asked by a condition
    public async Task S411a_IsEmpty_OfAFieldAfterAMethod_Stops_AndTheMethodIsCalledOnce()
    {
        var item = new CountingItem(App.type.list["item"]);
        await Ctx.Variable.Set("probe", item);

        var result = await Run(If("%probe.first().phone%", "isempty", "null"));

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotFound").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains("phone");
        await Assert.That(item.Calls).IsEqualTo(1);
        await Assert.That(await Ran()).IsFalse();
    }

    // ── 15 (104): an option that can't be read stops the step before the action does anything ──

    [Test, RunOn(TUnit.Core.Enums.OS.Linux)]
    [Arguments("terminal.start(App=\"//usr/bin/touch\", Parameter=[\"MARKER\"], Clean=%user.nope%)")]
    [Arguments("terminal.start(App=\"//usr/bin/touch\", Parameter=[\"MARKER\"], WorkingDirectory=%user.nope%)")]
    [Arguments("terminal.open(App=\"//usr/bin/touch\", Parameter=[\"MARKER\"], Clean=%user.nope%)")]
    [Arguments("terminal.open(App=\"//usr/bin/touch\", Parameter=[\"MARKER\"], WorkingDirectory=%user.nope%)")]
    public async Task S415_AProgramsOptionThatCantBeRead_Stops_AndNothingIsStarted(string step)
    {
        await User();
        await App.GivePrograms();
        var marker = At("ran.txt");

        await Stops([step.Replace("MARKER", marker)], "%user.nope%");

        // one that did start gets a moment to make its file
        await Task.Delay(500);
        await Assert.That(System.IO.File.Exists(marker)).IsFalse().Because("the program must not be started");
    }

    [Test]
    public async Task S415_ASetsDefaultThatCantBeRead_Stops_AndNothingIsWritten()
    {
        await User();
        await Succeeds("variable.set(Name=%x%, Value=5)");

        await Stops(["variable.set(Name=%x%, Value=1, Default=%user.nope%)"], "%user.nope%");

        await Assert.That(await Text("x")).IsEqualTo("5");
    }

    [Test]
    public async Task S415_AnAsksSensitiveThatCantBeRead_Stops_AndNothingIsAsked()
    {
        await User();
        Listen();

        await Stops(["output.ask(Question=\"your code?\", Sensitive=%user.nope%)"], "%user.nope%");

        await Assert.That(Output).IsEqualTo("");
    }

    [Test]
    public async Task S415_ACallsParameterThatCantBeRead_Stops_AndNothingIsCalled()
    {
        await User();
        await Goal("Foo", "output.write(Data=\"foo ran\")");
        Listen();

        await Stops(["goal.call(Name=\"Foo\", Parameter=%user.nope%)"], "%user.nope%");

        await Assert.That(Output).IsEqualTo("");
    }

    // ── 12: the parent holds nothing (23) ──

    [Test]
    [Arguments("null")]
    [Arguments("{}")]
    public async Task S412_IsEmpty_OnAFieldOfAnEmptyParent_Stops_SayingItIsEmpty(string user)
    {
        await User(user);

        // the whole words: the ways out name "empty" in every such error
        await Stops([If("%user.phone%", "isempty", "null")], "%user% is empty");
    }

    [Test]
    [Arguments("null")]
    [Arguments("{}")]
    public async Task S412_WritingOut_AFieldOfAnEmptyParent_Stops_SayingItIsEmpty(string user)
    {
        await User(user);

        await Stops(["output.write(Data=%user.phone%)"], "%user% is empty");
    }

    // ── 13: a write asks for nothing ──

    [Test]
    public async Task S413_AWriteToAFieldNotThere_IsWritten()
    {
        await User();

        await Succeeds("list.add(ListName=%user.tags%, Value=\"x\")", "variable.set(Name=%user.phone%, Value=\"x\")");

        await Assert.That(await Text("user.tags[0]")).IsEqualTo("x");
        await Assert.That(await Text("user.phone")).IsEqualTo("x");
    }
}
