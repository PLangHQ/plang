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

    // ── 16 (105): `exists` is false for what isn't there, a schema's and a text's too ──

    private const string Key = "made-up-key-4411";

    // %form% of a schema, %name% a text, %k% a key no field has
    private async Task Form()
    {
        File("form.schema.json", """
            { "type": "object", "properties": { "name": { "type": "string" },
              "who": { "type": "object", "properties": { "first": { "type": "string" } } } } }
            """);
        await Made("{name: \"Jon\", who: {first: \"J\"}}", "form.schema.json");
        await Succeeds($"variable.set(Name=%k%, Value=\"{Key}\")", "variable.set(Name=%name%, Value=\"Jon\")",
            "variable.set(Name=%blank%, Value=\"\")");
    }

    private static string Exists(string path) => $"variable.exists(Name={path}); variable.set(Name=%there%, Value=%!data%)";

    [Test]
    [Arguments("%form.phnoe%")]
    [Arguments("%form[%k%]%")]
    [Arguments("%form[%blank%]%")] // "" is a name like any other in json, and no field has it
    [Arguments("%form.who.nope%")]
    [Arguments("%name.nope%")]
    [Arguments("%name[0]%")]
    [Arguments("%!data.nope%")]
    public async Task S416_Exists_IsFalse_ForWhatIsntThere(string path)
    {
        await Form();

        await Succeeds(Exists(path));

        await Assert.That(await Text("there")).IsEqualTo("false");
    }

    // ── 17 (105): a read that fails for another reason is neither yes nor no ──

    [Test]
    [Arguments("%broken.a%", "MaterializeFailed")]
    [Arguments("%form[%empty%]%", "IndexNotSet")] // an index that holds nothing
    [Arguments("%name.nomethod()%", null)]
    public async Task S417_Exists_OfAReadThatFails_Stops(string path, string? key)
    {
        await Form();
        await Ctx.Variable.Set("broken", new global::app.data.@this("broken", "{\"a\": 1,",
            new global::app.type.@this("item", "json"), context: Ctx));
        await Succeeds("variable.set(Name=%empty%, Value=null)");

        var result = await Run(Exists(path));

        await Assert.That(result.Success).IsFalse().Because("the failure is the step's answer");
        if (key != null) await Assert.That(result.Error!.Key).IsEqualTo(key).Because(result.Error.Message);
        await Assert.That(await IsSet("there")).IsFalse();
    }

    // ── 18 (105, 111): the error says the step's own words, never a key read from data, and only ways out that work ──

    private async Task<global::app.error.@this> StopsAt(string step, string path)
    {
        var result = await Run(step);

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains(path);
        await Assert.That(result.Error.ToString()).DoesNotContain(Key).And.DoesNotContain("set default");
        return result.Error;
    }

    [Test]
    [Arguments("output.write(Data=%form[%k%]%)", "%form[%k%]%")]
    [Arguments("condition.if(Left=%form[%k%]%, Operator=\"isempty\", Right=null) { variable.set(Name=%ran%, Value=true) }", "%form[%k%]%")]
    [Arguments("output.write(Data=\"Hi %form[%k%]%\")", "%form[%k%]%")]
    [Arguments("output.write(Data=%form.phnoe%)", "%form.phnoe%")]
    public async Task S418_ARead_OffersAskingFirst_AndTheSchemasFile(string step, string path)
    {
        await Form();

        var error = await StopsAt(step, path);

        await Assert.That(error.Message).Contains("exists").And.Contains("form.schema.json");
    }

    [Test] // a write of a field the schema lacks: only the file can give it
    [Arguments("variable.set(Name=%form[%k%]%, Value=1)", "%form[%k%]%")]
    [Arguments("variable.set(Name=%form.phnoe%, Value=1)", "%form.phnoe%")]
    public async Task S418_AWrite_OffersTheSchemasFile(string step, string path)
    {
        await Form();

        var error = await StopsAt(step, path);

        await Assert.That(error.Message).Contains("form.schema.json");
    }

    [Test] // there is no file to add it to
    public async Task S418_WithTheFieldsSaidInTheStep_TheStepThatSetsItIsTheWayOut()
    {
        await Succeeds("variable.set(Name=%form%, Value={name: \"Jon\"}, Type={name: \"dict\", schema: {name: \"text\"}})");

        var error = await StopsAt("output.write(Data=%form.phnoe%)", "%form.phnoe%");

        await Assert.That(error.Message).Contains("exists").And.Contains("what %form% is set as");
    }

    // ── 19 (105): the three messages name the field ──

    [Test]
    public async Task S419_AMethodAfterAMissingField_NamesTheFieldAndWhatLacksIt()
    {
        await Succeeds("variable.set(Name=%d%, Value={a: 1})");

        await Stops(["output.write(Data=%d.nope.replace(\"a\", \"b\")%)"], "nope", "%d%");
    }

    [Test]
    public async Task S419_Get_OfAMissingField_StopsInItsOwnStep()
    {
        await Succeeds("variable.set(Name=%d%, Value={a: 1})");

        await Stops(["variable.get(Name=%d.nope%)", "variable.set(Name=%ran%, Value=true)"], "d.nope");

        await Assert.That(await Ran()).IsFalse();
    }

    [Test]
    public async Task S419_ASetDefault_NamesTheWholePath()
    {
        await Form();

        await Stops(["variable.set(Name=%form.who.nope%, Value=1, Default=true)"], "form.who.nope");
    }

    // ── 20 (105): a missing field handed to a goal channel, and to a window's argument ──

    [Test]
    public async Task S420_AGoalChannel_HandedAFieldNotThere_Stops_AndItsGoalDoesntRun()
    {
        await User();
        await Goal("LogIt", "output.write(Data=\"logged\")");
        await Succeeds("channel.set(Name=\"logger\", Goal=goal.call(Name=\"LogIt\"))");
        Listen();

        await Stops(["output.write(Data=%user.phone%, Channel=\"logger\")"], "%user.phone%");

        await Assert.That(Output).IsEqualTo("");
    }

    [Test] // the window is never shown: a step that reached for its page would wait and say there is none
    public async Task S420_AWindowsArgument_NotThere_Stops_BeforeThePage()
    {
        await User();
        await Ctx.Variable.Set("window", new global::app.module.window.type.window.@this());

        await Stops(["window.call(Name=\"Show\", Parameter=[{phone: %user.phone%}], Window=%window%)"], "%user.phone%");
    }

    // ── 25 (114): a way out is offered only where it works ──

    // %form% with rows and a text `k`, said by a schema or by none
    private async Task Held(bool hasSchema)
    {
        const string value = "{rows: [{a: \"x\"}], k: \"text\"}";
        if (!hasSchema) { await Succeeds($"variable.set(Name=%form%, Value={value})"); return; }
        File("held.schema.json", """
            { "type": "object", "properties": { "k": { "type": "string" },
              "rows": { "type": "array", "items": { "type": "object", "properties": { "a": { "type": "string" } } } } } }
            """);
        await Made(value, "held.schema.json");
    }

    [Test]
    [Arguments("%form.rows.nope%", true)]
    [Arguments("%form.rows[5].a%", true)]
    [Arguments("%form.k.nope%", true)]
    [Arguments("%form.rows.nope%", false)]
    [Arguments("%form.rows[5].a%", false)]
    [Arguments("%form.k.nope%", false)]
    public async Task S425_WhatCantTakeTheName_IsOfferedAskingFirstAlone(string path, bool hasSchema)
    {
        await Held(hasSchema);

        var result = await Run($"output.write(Data={path})");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        var said = result.Error!.Message;
        await Assert.That(said).Contains("exists");
        await Assert.That(said).DoesNotContain("set default").And.DoesNotContain("in a schema")
            .And.DoesNotContain("schema.json").And.DoesNotContain("Add it to");
    }

    // an empty list goes with the lists
    [Test]
    public async Task S425_AnEmptyList_IsOfferedAskingFirstAlone()
    {
        await Succeeds("variable.set(Name=%d%, Value=[])");

        var result = await Run("output.write(Data=%d.nope%)");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains("exists")
            .And.DoesNotContain("set default").And.DoesNotContain("in a schema");
    }

    // a dict, and one with nothing in it: each can take the name
    [Test]
    [Arguments("{a: 1}")]
    [Arguments("{}")]
    public async Task S425_WhatCanTakeTheName_IsOfferedAllThree(string value)
    {
        await Succeeds($"variable.set(Name=%d%, Value={value})");

        await Stops(["output.write(Data=%d.nope%)"], "exists", "set default", "in a schema");
    }

    [Test] // null can be given a value to start from, but is no object of fields a schema could say
    public async Task S425_Null_IsOfferedAskingFirstAndSetDefault()
    {
        await Succeeds("variable.set(Name=%d%, Value=null)");

        var result = await Run("output.write(Data=%d.nope%)");

        await Assert.That(result.Success).IsFalse().Because("the step should stop");
        await Assert.That(result.Error!.Message).Contains("exists").And.Contains("set default")
            .And.DoesNotContain("in a schema");
    }

    [Test]
    [Arguments("{a: 1}")]
    [Arguments("{}")]
    [Arguments("null")]
    [Arguments("[]")]
    public async Task S425_FollowingAskFirst_Works(string value)
    {
        await Succeeds($"variable.set(Name=%d%, Value={value})",
            "variable.exists(Name=%d.nope%); variable.set(Name=%there%, Value=%!data%)");

        await Assert.That(await Text("there")).IsEqualTo("false");
    }

    [Test]
    [Arguments("{a: 1}")]
    [Arguments("{}")]
    [Arguments("null")]
    public async Task S425_FollowingSetDefault_Works(string value)
    {
        await Succeeds($"variable.set(Name=%d%, Value={value})", "variable.set(Name=%d.nope%, Value=null, Default=true)");

        await ReadsEmpty("d.nope");
    }

    [Test]
    [Arguments("{a: 1}")]
    [Arguments("{}")]
    public async Task S425_FollowingSayItInASchema_Works(string value)
    {
        await Succeeds($"variable.set(Name=%d%, Value={value})",
            "variable.set(Name=%d%, Value=%d%, Type={name: \"dict\", schema: {a: \"number\", nope: \"text\"}})");

        await ReadsEmpty("d.nope");
    }

    // ── 26 (114): the schema's file is named by its path in the app ──

    [Test]
    [Arguments("output.write(Data=%form.address.nope%)")]
    [Arguments("variable.set(Name=%form.address.nope%, Value=1)")]
    public async Task S426_OfTwoFilesWithOneName_TheErrorSaysWhich(string step)
    {
        File("sub/addr.schema.json", """{ "type": "object", "properties": { "street": { "type": "string" } } }""");
        File("addr.schema.json", """{ "type": "object", "properties": { "zip": { "type": "string" } } }""");
        File("form.schema.json", """{ "type": "object", "properties": { "address": { "$ref": "sub/addr.schema.json" } } }""");
        await Made("{address: {street: \"a\"}}", "form.schema.json");

        await Stops([step], "sub/addr.schema.json");
    }

    // ── 29 (115): a field a `then` or an `else` names is empty when it isn't there, whichever side applied ──

    private async Task Sided(string country)
    {
        File("sided.schema.json", """
            { "type": "object",
              "properties": { "country": { "type": "string" },
                "rows": { "type": "array", "items": { "type": "object", "properties": { "kind": { "type": "string" } },
                  "if": { "properties": { "kind": { "const": "a" } }, "required": ["kind"] },
                  "then": { "properties": { "x": { "type": "string" } } } } } },
              "if": { "properties": { "country": { "const": "US" } }, "required": ["country"] },
              "then": { "properties": { "state": { "type": "string" },
                "address": { "type": "object", "properties": { "zip": { "type": "string" } } } } },
              "else": { "properties": { "region": { "type": "string" } } },
              "anyOf": [ { "required": ["card"], "properties": { "card": { "type": "string" } } }, {} ] }
            """);
        await Made($"{{country: \"{country}\", rows: [{{kind: \"b\"}}]}}", "sided.schema.json");
    }

    public static IEnumerable<(string country, string path)> OfTheOtherSide() =>
    [
        ("IS", "form.state"), ("IS", "form.address.zip"), ("IS", "form.rows[0].x"), ("US", "form.region"),
    ];

    [Test]
    [MethodDataSource(nameof(OfTheOtherSide))]
    public async Task S429_AFieldOfTheSideNotApplied_ReadsEmptyInEveryKindOfStep(string country, string path)
    {
        await Sided(country);
        await Goal("Show", "output.write(Data=%v%)");

        await ReadsEmpty(path);
        await Succeeds($"output.write(Data=%{path}%)",
            $"goal.call(Name=\"Show\", Parameter=[{{v: %{path}%}}])",
            "variable.set(Name=%ran%, Value=0)",
            $"loop.foreach(Collection=%{path}%, Item=%item%); variable.set(Name=%ran%, Value=1)",
            "variable.set(Name=%empty%, Value=false)",
            $"condition.if(Left=%{path}%, Operator=\"isempty\", Right=null) {{ variable.set(Name=%empty%, Value=true) }}");

        await Assert.That(await Text("ran")).IsEqualTo("0");
        await Assert.That(await Text("empty")).IsEqualTo("true");
    }

    [Test]
    [MethodDataSource(nameof(OfTheOtherSide))]
    public async Task S429_ItDoesntExist_AndSetDefaultFillsIt(string country, string path)
    {
        await Sided(country);

        await Succeeds($"variable.exists(Name=%{path}%); variable.set(Name=%there%, Value=%!data%)",
            $"variable.set(Name=%{path}%, Value=\"d\", Default=true)");

        await Assert.That(await Text("there")).IsEqualTo("false");
        await Assert.That(await Text(path)).IsEqualTo("d");
    }

    [Test] // an `anyOf`'s option that wasn't taken, and a name nothing has
    [Arguments("form.card")]
    [Arguments("form.nope")]
    public async Task S429_ANameOnlyAnUntakenOptionHas_OrNoneHas_Stops(string path)
    {
        await Sided("IS");

        await Stops([$"output.write(Data=%{path}%)"], path[5..]);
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
