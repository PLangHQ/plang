using PLang.Tests.App.Modules.llm;

namespace PLang.Tests.App.Modules.variable;

/// <summary>Section A of .bot/never-set/architect/plan/test.md: a variable never set stops the step that names it.</summary>
public class NeverSetStepTests : NeverSetFixture
{
    private string Marker => System.IO.Path.Combine(Dir, "ran.txt");

    // A1
    [Test]
    public async Task A1_AProgramWithAnArgumentNeverSet_DoesNotStart()
    {
        await App.GivePrograms();
        var result = await Run($"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo ran > {Marker}\", \"sh\", %branch%])");

        await Stops(result, "%branch%");
        await Assert.That(System.IO.File.Exists(Marker)).IsFalse().Because("the program must not have started");
    }

    // A13-A15: a variable inside a name (an index, a method's target, a method's argument)
    private const string Index = "%items[i]%", Method = "%nme.trim()%", Argument = "%text.replace(\"a\", %b%)%";

    // what is there beside the one never set
    private static string[] Beside(string name) => name switch
    {
        Index => ["variable.set(Name=%items%, Value=[\"pear\"])"],
        Argument => ["variable.set(Name=%text%, Value=\"banana\")"],
        _ => [],
    };

    // the error names the one never set; the whole name's own quoting of it doesn't count
    private static async Task StopsInside(global::app.data.@this result, string name, string missing)
    {
        await Stops(result, missing);
        await Assert.That(result.Error!.Message.Replace(name, "")).Contains(missing).Because(result.Error.Message);
    }

    [Test]
    [Arguments(Index, "%i%")]
    [Arguments(Method, "%nme%")]
    [Arguments(Argument, "%b%")]
    public async Task A13_A15_AnIfOnANameHoldingOneNeverSet_Stops(string name, string missing)
    {
        Listen();

        var result = await Run([.. Beside(name),
            $"condition.if(Left={name}, Operator=\"isempty\") {{ output.write(Data=\"ran\") }}; condition.else() {{ output.write(Data=\"else\") }}"]);

        await StopsInside(result, name, missing);
        await Assert.That(Output).IsEqualTo("").Because("neither the body nor the else ran");
    }

    [Test]
    [Arguments(Index, "%i%")]
    [Arguments(Method, "%nme%")]
    [Arguments(Argument, "%b%")]
    public async Task A13_A15_AProgramArgumentHoldingOneNeverSet_DoesNotStart(string name, string missing)
    {
        await App.GivePrograms();

        var result = await Run([.. Beside(name),
            $"terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"echo ran > {Marker}\", \"sh\", {name}])"]);

        await StopsInside(result, name, missing);
        await Assert.That(System.IO.File.Exists(Marker)).IsFalse().Because("the program must not have started");
    }

    // A16: an action that takes the list by its name reads it
    [Test]
    [Arguments("list.any(ListName=%nope%, Key=\"name\", Operator=\"==\", Value=1)")]
    [Arguments("list.contains(ListName=%nope%, Value=1)")]
    [Arguments("list.count(ListName=%nope%)")]
    [Arguments("list.first(ListName=%nope%)")]
    [Arguments("list.flatten(ListName=%nope%)")]
    [Arguments("list.get(ListName=%nope%, Index=0)")]
    [Arguments("list.indexof(ListName=%nope%, Value=1)")]
    [Arguments("list.join(ListName=%nope%, Separator=\",\")")]
    [Arguments("list.last(ListName=%nope%)")]
    [Arguments("list.remove(ListName=%nope%, Value=1)")]
    [Arguments("list.reverse(ListName=%nope%)")]
    [Arguments("list.set(ListName=%nope%, Index=0, Value=9)")]
    public async Task A16_AListActionOnOneNeverSet_Stops(string step)
    {
        var result = await Run(step);

        await Stops(result, "%nope%");
        await Assert.That(await IsSet("nope")).IsFalse();
    }

    // A17: a list that is a missing field stays as it is
    [Test]
    [Arguments("list.first(ListName=%user.items%)")]
    [Arguments("list.remove(ListName=%user.items%, Value=1)")]
    public async Task A17_AListActionOnAMissingField_AnswersAsForAField(string step)
    {
        var result = await Run("variable.set(Name=%user%, Value={\"name\": \"a\"})", step);

        await Assert.That(result.Error?.Key).IsEqualTo("NotA").Because(Why(result));
        await Assert.That(result.Error!.Message).Contains("'items'");
    }

    // A18
    [Test]
    public async Task A18_GettingOneNeverSet_Stops()
    {
        var result = await Run("variable.get(Name=%nope%)");

        await Stops(result, "%nope%");
    }

    // A19: a text that can't read a name stops, it never prints the error
    [Test]
    public async Task A19_ATextThatCantReadAName_Stops_AndWritesNothing()
    {
        Listen();

        var result = await Run("variable.set(Name=%name%, Value=\"Jon\")", "output.write(Data=\"Hi %name.first%\")");

        await Assert.That(result.Success).IsFalse().Because($"printed '{Output}'");
        await Assert.That(result.Error!.Key).IsEqualTo("CantNavigateText");
        await Assert.That(Output).IsEqualTo("");
    }

    // A20
    [Test]
    public async Task A20_TheStepsOnError_GetsTheTextsFailedRead()
    {
        Listen();

        var result = await Run("variable.set(Name=%name%, Value=\"Jon\")",
            "output.write(Data=\"Hi %name.first%\"); on.error(Recovery=[variable.set(Name=%k%, Value=%!error.key%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet("k")).IsTrue().Because($"the recovery didn't run; printed '{Output}'");
        await Assert.That(await Held("k")).IsEqualTo("CantNavigateText");
        await Assert.That(Output).IsEqualTo("");
    }

    // A21: an error in play is a value, a text writes it
    [Test]
    public async Task A21_TheErrorInPlay_IsWrittenInARecoverysText()
    {
        Listen();

        var result = await Run("output.write(Data=%nme%); on.error(Recovery=[output.write(Data=\"Last: %!error%\")])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).StartsWith("Last: ");
        await Assert.That(Output).Contains("VariableNotFound");
    }

    // what the error says: its status, and that the name is not set
    [Test]
    public async Task Added_TheError_Is404_AndSaysTheNameIsNotSet()
    {
        var result = await Run("output.write(Data=%nme%)");

        await Stops(result, "%nme%");
        await Assert.That(result.Error!.Status.Code.ToInt32()).IsEqualTo(404);
        await Assert.That(result.Error.Message).Contains("not set");
    }

    // J12: the error for an index that holds nothing names it, and never shows what the variable holds
    private const string Held_ = "variable.set(Name=%user%, Value={\"name\": \"a\", \"password\": \"FAKE-SECRET-123\"})";
    private const string Unread = "variable.set(Name=%user%, Value=\"{\\\"name\\\": \\\"a\\\", \\\"password\\\": \\\"FAKE-SECRET-123\\\"}\", Type={name:\"item\", kind:\"json\"})";

    [Test]
    [Arguments(Held_, "output.write(Data=%prices[user.plan]%)")]
    [Arguments(Held_, "variable.set(Name=%prices[user.plan]%, Value=1)")]
    [Arguments(Unread, "output.write(Data=%prices[user.plan]%)")]
    [Arguments(Unread, "variable.set(Name=%prices[user.plan]%, Value=1)")]
    public async Task J12_AnIndexHoldingNothing_TheErrorNamesIt_AndShowsNothingTheVariableHolds(string user, string step)
    {
        Listen();

        var result = await Run("variable.set(Name=%prices%, Value={\"basic\": 5})", user,
            $"{step}; on.error(Recovery=[output.write(Data=%!error%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        // the recovery wrote the error whole, as a program would see it
        await Assert.That(Output).Contains("IndexNotSet").And.Contains("%user.plan%").And.Contains("%user%").And.Contains("dict");
        await Assert.That(Output).DoesNotContain("FAKE-SECRET-123");
        await Assert.That(Output).DoesNotContain("password");
    }

    // A2
    [Test]
    public async Task A2_ARequestWithAHeaderNeverSet_IsNotSent()
    {
        var sent = LlmTestHelper.Mock(App, new MockHttpMessageHandler());

        var result = await Run("http.request(Url=\"http://api.test/x\", Header={\"Authorization\": %auth%}, Unsigned=true)");

        await Stops(result, "%auth%");
        await Assert.That(sent.CallCount).IsEqualTo(0);
    }

    // A3
    [Test]
    public async Task A3_AnLlmQueryWithAModelNeverSet_AsksNothing()
    {
        var sent = LlmTestHelper.SetupMockHttp(App);
        sent.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse(LlmTestHelper.MakeCompletionResponse("ok")));

        var result = await Run("llm.query(Message=[{Role: \"user\", Content: \"hi\"}], Model=%m%)");

        await Stops(result, "%m%");
        await Assert.That(sent.CallCount).IsEqualTo(0);
    }

    // A4: one deep inside a list, a dict in a list, a list in a list
    [Test]
    [Arguments("output.write(Data=[\"a\", %deep%])")]
    [Arguments("output.write(Data=[{\"a\": %deep%}])")]
    [Arguments("output.write(Data=[[1, [%deep%]]])")]
    [Arguments("goal.call(Name=\"Callee\", Parameter=[{list: [1, {\"a\": %deep%}]}])")]
    [Arguments("variable.set(Name=%x%, Value=[[{\"a\": %deep%}]])")]
    [Arguments("http.request(Url=\"http://api.test/x\", Header={\"a\": [1, %deep%]}, Unsigned=true)")]
    public async Task A4_ANameDeepInsideAnOption_StopsTheStep(string step)
    {
        Listen();
        LlmTestHelper.Mock(App, new MockHttpMessageHandler());
        await Goal("Callee", "output.write(Data=\"callee ran\")");

        var result = await Run(step);

        await Stops(result, "%deep%");
        await Assert.That(Output).IsEqualTo("");
    }

    // A5: a text holding a name, in an option that is optional, and in one that is not
    [Test]
    [Arguments("terminal.start(App=\"//bin/sh\", Parameter=[\"-c\", \"cat\"], Input=\"user-%id%\")")]
    [Arguments("assert.equals(Expected=1, Actual=1, Message=\"user-%id%\")")]
    [Arguments("output.write(Data=\"user-%id%\")")]
    [Arguments("variable.set(Name=%x%, Value=\"user-%id%\")")]
    public async Task A5_ATextNamingOneNeverSet_StopsTheStep(string step)
    {
        await App.GivePrograms();
        Listen();

        var result = await Run(step);

        await Stops(result, "%id%");
        await Assert.That(Output).IsEqualTo("");
    }

    // A6
    [Test]
    public async Task A6_APageWithAParameterNeverSet_RendersNothing()
    {
        Listen();

        var result = await Run("ui.render(Template=\"Hi {{ name }}\", Parameter=[{name: %nme%}], IsFile=false); output.write(Data=%!data%)");

        await Stops(result, "%nme%");
        await Assert.That(Output).IsEqualTo("");
    }

    // A7: the sub app's Start writes a file; it must not have run
    [Test]
    [Arguments("Setting={\"channel.setting.format\": %s%}")]
    [Arguments("Setting=%s%")]
    public async Task A7_ASubAppWithASettingNeverSet_DoesNotStart(string setting)
    {
        var sub = System.IO.Path.Combine(Dir, "sub");
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(sub, ".build"));
        var start = await Goal("Start", "file.save(Path=\"/ran.txt\", Value=\"x\")");
        System.IO.File.WriteAllText(System.IO.Path.Combine(sub, ".build", "start.pr"), await Ctx.Pr(start));

        var result = await Run($"app.start(Path=\"/sub\", {setting})");

        await Stops(result, "%s%");
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(sub, "ran.txt"))).IsFalse();
    }

    // A8
    [Test]
    public async Task A8_ASetWithATypeNeverSet_SetsNothing()
    {
        var result = await Run("variable.set(Name=%x%, Value=1, Type=%t%)");

        await Stops(result, "%t%");
        await Assert.That(await IsSet("x")).IsFalse();
    }

    // A9
    [Test]
    [Arguments("output.write(Data=%nme%)")]
    [Arguments("output.write(Data=\"Hi %nme%\")")]
    public async Task A9_WritingOutOneNeverSet_StopsWithNothingOnTheChannel(string step)
    {
        Listen();

        var result = await Run(step);

        await Stops(result, "%nme%");
        await Assert.That(Output).IsEqualTo("");
    }

    // A10: the first in the action's declared order (A before B), whatever order the step writes them in
    [Test]
    public async Task A10_TwoInOneStep_NamesTheFirstDeclared()
    {
        var result = await Run("math.add(B=%b%, A=%a%)");

        await Stops(result, "%a%");
        await Assert.That(result.Error!.Message).DoesNotContain("%b%");
    }

    // A11
    [Test]
    [Arguments("variable.remove(Name=%x%)")]
    [Arguments("variable.clear()")]
    public async Task A11_AfterItIsRemoved_ReadingItStops(string gone)
    {
        Listen();

        var result = await Run("variable.set(Name=%x%, Value=1)", gone,
            "condition.if(Left=%x%, Operator=\"==\", Right=null) { output.write(Data=\"body\") }");

        await Stops(result, "%x%");
        await Assert.That(Output).IsEqualTo("");
    }

    // A12
    [Test]
    public async Task A12_AfterALoop_ItsItemIsGone()
    {
        Listen();

        var result = await Run("loop.foreach(Collection=[1, 2], Item=%item%); variable.set(Name=%seen%, Value=%item%)",
            "condition.if(Left=%item%, Operator=\"==\", Right=null) { output.write(Data=\"body\") }");

        await Stops(result, "%item%");
        await Assert.That(Output).IsEqualTo("");
    }

    // added (mine): a write in a body that runs, naming one never set
    [Test]
    public async Task Added_ABodyThatRuns_StopsOnOneNeverSet()
    {
        Listen();

        var result = await Run("condition.if(Left=true, Operator=\"==\", Right=true) { output.write(Data=%nme%) }");

        await Stops(result, "%nme%");
        await Assert.That(Output).IsEqualTo("");
    }

    // added (mine): a loop over one never set stops; the body never ran
    [Test]
    public async Task Added_ALoopOverOneNeverSet_Stops()
    {
        Listen();

        var result = await Run("loop.foreach(Collection=%nothing%, Item=%item%); output.write(Data=\"ran\")");

        await Stops(result, "%nothing%");
        await Assert.That(Output).IsEqualTo("");
    }

    // added (mine): the step's own on error takes the stop
    [Test]
    public async Task Added_TheStepsOnError_TakesIt()
    {
        var result = await Run("output.write(Data=%nme%); on.error(Recovery=[variable.set(Name=%k%, Value=%!error.key%)])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("k")).IsEqualTo("VariableNotFound");
    }
}
