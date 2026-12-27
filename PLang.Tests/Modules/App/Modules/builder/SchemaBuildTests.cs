using System.Text.RegularExpressions;

namespace PLang.Tests.App.Modules.builder;

/// <summary>schema test.md stage 8: the build says no only when it is sure. Each case is one goal, its steps written as
/// their own code, so the decider and writer (answered here) add nothing: what stops is the build's own check.</summary>
public class SchemaBuildTests : RefusedAnswerBuildTests
{
    private const string Form = "variable.set(Name=%form%, Value=%request%, Type=\"createUser.schema.json\")";
    private const string Short = "variable.set(Name=%form%, Value=%request%, Type={name: \"dict\", schema: {name: \"text\", email: \"text\"}})";
    private const string Misspelt = "output.write(Data=%form.phnoe%)";

    private void File(string name, string content) => System.IO.File.WriteAllText(System.IO.Path.Combine(_root, name), content);

    private void Files()
    {
        File("createUser.schema.json", """
            { "type": "object", "properties": { "name": { "type": "string" }, "email": { "type": "string" },
              "address": { "type": "object", "properties": { "street": { "type": "string" } } },
              "items": { "type": "array", "items": { "type": "string" } } } }
            """);
        File("order.schema.json", """{ "type": "object", "properties": { "id": { "type": "integer" } } }""");
    }

    /// <summary>The goal of <paramref name="steps"/> built, each step's text its code.</summary>
    private Task<global::app.data.@this> Goal(params string[] steps) => Goals(("Start", steps));

    private Task<global::app.data.@this> Goals(params (string name, string[] steps)[] goals)
    {
        Files();
        _texts = [.. goals.SelectMany(goal => goal.steps).Select(step => step.Trim())];
        var certain = new List<string>();
        var answers = new List<string>();
        foreach (var (_, steps) in goals)
        {
            for (var at = 0; at < steps.Length; at++)
                foreach (Match action in Regex.Matches(steps[at], @"\b([a-z]+\.[a-zA-Z]+)\("))
                {
                    certain.Add($"s{at}_{action.Groups[1].Value}");
                    certain.Add($"s{at}_@main.{action.Groups[1].Value}");
                }
            answers.Add(string.Join("\n", steps.Select((step, at) => $"[{at}] {step.Trim()}")));
        }
        _certain = [.. certain];
        _answer = [.. answers];
        // a step that starts with spaces is indented under the one above it
        static string Line(string step) => step.StartsWith(' ') ? "    - " + step.Trim() : "- " + step;
        return Build(string.Join("\n\n", goals.Select(goal => goal.name + "\n" + string.Join("\n", goal.steps.Select(Line)))) + "\n");
    }

    private string Why(global::app.data.@this built) => built.Error?.Message + " " + Steps()?.ToJsonString();

    private async Task Builds(Task<global::app.data.@this> building)
    {
        var built = await building;
        await Assert.That(built.Success).IsTrue().Because(Why(built));
    }

    // the text of each step built
    private string[] _texts = [];

    /// <summary>The build refuses, and its error, with the errors it holds, says each of <paramref name="words"/> itself:
    /// an error quotes a step's text, which has the words whatever stopped the build, so the quotes are taken out.</summary>
    private async Task Stops(Task<global::app.data.@this> building, params string[] words)
    {
        var built = await building;
        await Assert.That(built.Success).IsFalse().Because("the build should stop: " + Steps()?.ToJsonString());
        var said = _texts.Aggregate(string.Join("\n", Causes(built.Error!).Select(error => error.Message)),
            (message, text) => message.Replace(text, ""));
        foreach (var word in words)
            await Assert.That(said).Contains(word);
    }

    // ── 1 ──

    [Test]
    [Arguments(Form, "createUser")]
    [Arguments(Short, "name")]
    public async Task S801_AMisspeltFieldOfASchema_StopsTheBuild_NamingWhatItHas(string set, string schema)
        => await Stops(Goal(set, Misspelt), "phnoe", schema, "email");

    [Test]
    public async Task S801_AndOfAListsRow()
        => await Stops(Goal("variable.set(Name=%orders%, Value=%request%, Type={name: \"list\", kind: \"order.schema.json\"})",
            "output.write(Data=%orders[0].phnoe%)"), "phnoe", "order", "id");

    // ── 2: wherever it stands ──

    [Test]
    [Arguments("condition.if(Left=true) { output.write(Data=%form.phnoe%) }")]
    [Arguments("file.read(Path=%form.phnoe%)")]
    [Arguments("output.write(Data=\"call %form.phnoe% today\")")]
    [Arguments("goal.call(Name=\"Show\", Parameter=[{phone: %form.phnoe%}])")]
    [Arguments("variable.set(Name=%x%, Value=%form.phnoe%)")]
    [Arguments("variable.set(Name=%form.phnoe%, Value=1)")]
    public async Task S802_ItStopsWhereverItStands(string step)
        => await Stops(Goals(("Start", [Form, step]), ("Show", ["output.write(Data=\"shown\")"])), "phnoe", "email");

    // ── 3 ──

    [Test]
    public async Task S803_AMisspeltFieldFurtherIn_Stops()
        // `street`, what the address has, is in no step's text
        => await Stops(Goal(Form, "output.write(Data=%form.address.stret%)"), "stret", "street");

    [Test]
    [Arguments("output.write(Data=%form.count%)")]
    [Arguments("output.write(Data=%form.items.count%)")]
    public async Task S803_AValuesOwnMember_Builds(string step) => await Builds(Goal(Form, step));

    // ── 4 ──

    [Test]
    public async Task S804_ARowOfAForeach_IsOfItsSchema()
        => await Stops(Goal("variable.set(Name=%orders%, Value=%request%, Type={name: \"list\", kind: \"order.schema.json\"})",
            "loop.foreach(Collection=%orders%, Item=%order%); output.write(Data=%order.phnoe%)"), "phnoe", "order");

    // ── 5 ──

    [Test]
    public async Task S805_AnLlmStepsAnswer_IsOfItsSchema()
    {
        File("review.schema.json", """{ "type": "object", "properties": { "score": { "type": "integer" } } }""");

        await Stops(Goal("llm.query(Message=[{Role: \"user\", Content: \"review\"}], Schema=\"review.schema.json\"); variable.set(Name=%review%, Value=%!data%)",
            "output.write(Data=%review.scroe%)"), "scroe", "review");
    }

    // ── 6: where the build can't be sure, it builds ──

    [Test]
    public async Task S806_WithNoSchema_Builds()
        => await Builds(Goal("variable.set(Name=%form%, Value=%request%)", Misspelt));

    [Test]
    public async Task S806_AGoalHandedTheVariable_Builds()
        => await Builds(Goals(("Start", [Form, "goal.call(Name=\"Show\")"]), ("Show", [Misspelt])));

    [Test]
    public async Task S806_AfterACall_Builds()
        => await Builds(Goals(("Start", [Form, "goal.call(Name=\"Change\")", Misspelt]),
            ("Change", ["variable.set(Name=%form%, Value=%other%)"])));

    [Test]
    public async Task S806_InAnOnErrorGoal_Builds()
        => await Builds(Goals(("Start", [Form, "output.write(Data=\"a\"); on.error(Recovery=[goal.call(Name=\"Noted\")])"]),
            ("Noted", [Misspelt])));

    [Test]
    public async Task S806_InAnEventsGoal_Builds()
        => await Builds(Goals(("Start", [Form, "on.event(Event=%!app.type.step.on.start%, When=\"before\", Action=goal.call(Name=\"Seen\"))"]),
            ("Seen", [Misspelt])));

    // ── 7 ──

    [Test]
    public async Task S807_SetAgain_TheLastIsAsked()
        => await Builds(Goal(Form, "variable.set(Name=%form%, Value={phnoe: \"1\"})", Misspelt));

    [Test]
    public async Task S807_SetAgainToTheSchema_TheSchemaIsAsked()
        => await Stops(Goal("variable.set(Name=%form%, Value={phnoe: \"1\"})", Form, Misspelt), "phnoe", "email");

    [Test]
    public async Task S807_SetInOneSideOfAnIf_Builds()
        => await Builds(Goal($"condition.if(Left=%x%) {{ {Form} }}; condition.else() {{ variable.set(Name=%form%, Value=%request%) }}", Misspelt));

    // ── 8, 9 ──

    [Test]
    [Arguments("""{ "anyOf": [ { "type": "object", "properties": { "phnoe": { "type": "string" } } }, { "type": "object", "properties": { "a": { "type": "string" } } } ] }""")]
    [Arguments("""{ "type": "object", "properties": { "a": { "type": "string" } }, "if": { "required": ["a"] }, "then": { "properties": { "phnoe": { "type": "string" } } } }""")]
    [Arguments("""{ "type": "object", "properties": { "a": { "type": "string" } }, "additionalProperties": true }""")]
    public async Task S808_AFieldOnlyOnePartHas_OrOneOnlyTheDataSays_Builds(string schema)
    {
        File("other.schema.json", schema);

        await Builds(Goal("variable.set(Name=%form%, Value=%request%, Type=\"other.schema.json\")", Misspelt));
    }

    [Test]
    public async Task S809_ADictOfNumber_TakesAnyName()
        => await Builds(Goal("variable.set(Name=%form%, Value=%request%, Type={name: \"dict\", kind: \"number\"})", Misspelt));

    // ── 10 ──

    private void Staff()
    {
        File("person.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" } } }""");
        File("employee.schema.json", """{ "type": "object", "allOf": [ { "$ref": "person.schema.json" } ], "properties": { "salary": { "type": "integer" } } }""");
    }

    private const string Employee = "variable.set(Name=%form%, Value=%request%, Type=\"employee.schema.json\")";

    [Test]
    public async Task S810_AFieldOfTheFileBuiltOn_Builds()
    {
        Staff();

        await Builds(Goal(Employee, "output.write(Data=%form.name%)"));
    }

    [Test]
    public async Task S810_OneNeitherHas_Stops()
    {
        Staff();

        await Stops(Goal(Employee, Misspelt), "phnoe", "salary", "name");
    }

    // ── stage 8, 12 (115): a schema's file a step names that can't be used stops the build ──

    [Test]
    [Arguments(null, "gone.schema.json")]
    [Arguments("this is not json", "gone.schema.json")]
    [Arguments("""{"type":"object","properties":{"street":{"type":"string","minLenght":1}}}""", "minLenght")]
    [Arguments("""{"type":"object","properties":{"a":{"$ref":"nowhere.schema.json"}}}""", "nowhere.schema.json")]
    public async Task S812_ASchemaFileThatCantBeUsed_StopsTheBuild(string? content, string wrong)
    {
        if (content != null) File("gone.schema.json", content);
        const string set = "variable.set(Name=%form%, Value=%request%, Type=\"gone.schema.json\")";

        var building = Goal(set);
        await Stops(building, "gone.schema.json", wrong);

        // the step is named, and the file's problem is worded as the run words it
        var said = string.Join("\n", Causes((await building).Error!).Select(error => error.Message));
        await Assert.That(said).Contains($"step 0 (\"{set}\")");
        await Assert.That(said).Contains(await AtTheRun("gone.schema.json"));
    }

    // what reading the file says when a step that names it runs
    private async Task<string> AtTheRun(string file)
    {
        try { await _app.type.list.schema.Load(file, _app.actor.list.User.Context); }
        catch (global::app.error.AppException ex) { return ex.Error.Message; }
        return "the run reads " + file;
    }

    // ── stage 8, 13 (115) ──

    [Test] // the build can't know which file a variable names
    public async Task S813_AFileNamedByAVariable_Builds()
        => await Builds(Goal("variable.set(Name=%file%, Value=\"gone.schema.json\")",
            "variable.set(Name=%form%, Value=%request%, Type=%file%)"));

    [Test]
    public async Task S813_AStepInAGoalNothingCalls_StopsTheBuild()
        => await Stops(Goals(("Start", ["output.write(Data=\"a\")"]),
            ("Unused", ["variable.set(Name=%form%, Value=%request%, Type=\"gone.schema.json\")"])), "gone.schema.json");

    // ── 16, 17: what the walk remembers of a variable ends at a step that may change it (189) ──

    private const string Five = "variable.set(Name=%x%, Value=5)";
    // an option that takes a text, never a number
    private const string TakesText = "list.split(Value=\"a,b\", Separator=\",\", Empty=%x%)";
    private static readonly string[] ToText = ["variable.set(Name=%x%, Value=\"drop\")"];

    // what stands between the set and the step that reads: the steps, and whether `Load` is called
    private static (string[] steps, bool calls) Between(string way, string set) => way switch
    {
        "a call" => (["goal.call(Name=\"Load\")"], true),
        "a call on error" => (["output.write(Data=\"a\"); on.error(Recovery=[goal.call(Name=\"Load\")])"], true),
        "a foreach" => (["loop.foreach(Collection=%rows%, Item=%row%); goal.call(Name=\"Load\")"], true),
        "an if on the line" => ([$"condition.if(Left=%c%) {{ {set} }}"], false),
        "an indented if" => (["condition.if(Left=%c%)", "    " + set], false),
        _ => (["variable.set(Name=%x%, Value=%other%)"], false),
    };

    [Test]
    [Arguments("a call")]
    [Arguments("a call on error")]
    [Arguments("a foreach")]
    [Arguments("an if on the line")]
    [Arguments("an indented if")]
    [Arguments("a set from another variable")]
    public async Task S816_AfterWhatMayChangeAVariable_ItsOldTypeStopsNothing(string way)
    {
        var (steps, calls) = Between(way, ToText[0]);
        List<(string, string[])> goals = [("Start", [Five, .. steps, TakesText])];
        if (calls) goals.Add(("Load", ToText));

        await Builds(Goals([.. goals]));
    }

    [Test] // the same three, where the change is from one schema to another and a field the new one has is read
    [Arguments("an if on the line")]
    [Arguments("an indented if")]
    [Arguments("a set from another variable")]
    public async Task S816_AfterWhatMayChangeAVariable_TheNewSchemasFieldBuilds(string way)
    {
        const string order = "variable.set(Name=%form%, Value=%request%, Type=\"order.schema.json\")";
        const string other = "variable.set(Name=%other%, Value=%request%, Type=\"order.schema.json\")";
        var (steps, _) = Between(way, order);
        if (way == "a set from another variable") steps = [other, "variable.set(Name=%form%, Value=%other%)"];

        await Builds(Goal([Form, .. steps, "output.write(Data=%form.id%)"]));
    }

    // the walk can't take an `if`'s body as run: what was there before it may still be
    [Test]
    [Arguments("an if on the line")]
    [Arguments("an indented if")]
    public async Task S816_AnIfsBodyThatMayNotHaveRun_LeavesNothingSure_OfAType(string way)
    {
        var (steps, _) = Between(way, Five);

        await Builds(Goal(["variable.set(Name=%x%, Value=\"keep\")", .. steps, TakesText]));
    }

    [Test] // a field only the schema before it has, only the body's has not, and one neither has
    [Arguments("an if on the line", "email")]
    [Arguments("an indented if", "email")]
    [Arguments("an if on the line", "phnoe")]
    [Arguments("an indented if", "phnoe")]
    public async Task S816_AnIfsBodyThatMayNotHaveRun_LeavesNothingSure_OfAField(string way, string field)
    {
        var (steps, _) = Between(way, "variable.set(Name=%form%, Value=%request%, Type=\"order.schema.json\")");

        await Builds(Goal([Form, .. steps, $"output.write(Data=%form.{field}%)"]));
    }

    [Test]
    public async Task S817_WithNothingInBetween_TheTypeStillStops()
        => await Stops(Goal(Five, "output.write(Data=\"a\")", TakesText), "Empty", "%x%");

    [Test]
    public async Task S817_AndTheSchemasFieldStillStops()
        => await Stops(Goal(Form, "output.write(Data=\"a\")", "output.write(Data=%form.id%)"), "id", "email");

    // ── 18: a step whose words are the same, under a set that changed (189) ──

    [Test]
    public async Task S818_AStepOfTheSameWords_IsAskedAgainOfTheNewSchema()
    {
        const string read = "output.write(Data=%form.email%)";
        await Builds(Goal(Form, read));

        var built = Goal("variable.set(Name=%form%, Value=%request%, Type=\"order.schema.json\")", read);

        await Stops(built, "email", "order", "id");
        // the build's own error names no step; one of its causes does
        await Assert.That(string.Join("\n", Causes((await built).Error!).Select(error => error.Message)))
            .Contains($"step 1 (\"{read}\")");
    }

    // ── 20: a text whose characters the build can't know (192): what they are shows when it runs ──

    [Test]
    [Arguments("file.read(Path=\"count.txt\"); variable.set(Name=%n%, Value=%!data%)", "list.range(From=1, To=%n%)")]
    [Arguments("file.read(Path=\"count.txt\"); variable.set(Name=%n%, Value=%!data%)", "list.split(Value=\"a,b\", Separator=\",\", Empty=%n%)")]
    [Arguments("llm.query(Message=[{Role: \"user\", Content: \"how many\"}]); variable.set(Name=%n%, Value=%!data%)", "list.range(From=1, To=%n%)")]
    [Arguments("http.request(Url=\"https://example.com/count\"); variable.set(Name=%n%, Value=%!data%)", "list.range(From=1, To=%n%)")]
    public async Task S820_ATextTheBuildCantKnow_Builds(string read, string use)
    {
        File("count.txt", use.StartsWith("list.range") ? "5" : "drop");

        await Builds(Goal(read, use));
    }

    // ── 21: `set default` may do nothing (192) ──

    private const string Default = "variable.set(Name=%x%, Value=5, Default=true)";

    [Test]
    public async Task S821_AfterSetDefault_AVariableHandedIn_Builds()
        => await Builds(Goal(Default, TakesText));

    [Test]
    public async Task S821_AfterSetDefault_AVariableThatWasAText_Builds()
        => await Builds(Goal("variable.set(Name=%x%, Value=\"keep\")", Default, TakesText));

    [Test]
    public async Task S821_AfterSetDefault_AListStillStops()
        => await Stops(Goal("variable.set(Name=%x%, Value=[1, 2])", Default, TakesText), "Empty", "%x%");

    // ── 19: which fields the error lists (189) ──

    [Test]
    [Arguments(3, 3, null)]
    [Arguments(60, 20, "40 more")]
    public async Task S819_TheBuildsErrorListsTheFields(int fields, int listed, string? rest)
    {
        File("wide.schema.json", Wide(fields));

        var built = await Goal("variable.set(Name=%form%, Value=%request%, Type=\"wide.schema.json\")", Misspelt);

        await Assert.That(built.Success).IsFalse().Because("the build should stop: " + Steps()?.ToJsonString());
        await Lists(string.Join("\n", Causes(built.Error!).Select(error => error.Message).Distinct()), listed, rest);
    }

    internal static string Wide(int fields)
        => "{\"type\":\"object\",\"properties\":{"
            + string.Join(",", Enumerable.Range(1, fields).Select(n => $"\"field{n:00}\":{{\"type\":\"string\"}}")) + "}}";

    internal static async Task Lists(string said, int listed, string? rest)
    {
        await Assert.That(Regex.Matches(said, @"\bfield\d\d\b").Select(match => match.Value).Distinct().Count())
            .IsEqualTo(listed).Because(said);
        if (rest != null) await Assert.That(said).Contains(rest);
        else await Assert.That(said).DoesNotContain(" more");
    }

    // ── 29: a field an `anyOf` option says more of (212): the build isn't sure, the name no option has included ──

    [Test]
    [MethodDataSource(typeof(global::PLang.Tests.App.Modules.schema.SchemaOptionShapes), nameof(global::PLang.Tests.App.Modules.schema.SchemaOptionShapes.Names))]
    public async Task S829_AFieldAnOptionSaysMoreOf_Builds(string name)
    {
        var shape = global::PLang.Tests.App.Modules.schema.SchemaOptionShapes.All[name];
        File("base.schema.json", global::PLang.Tests.App.Modules.schema.SchemaOptionShapes.Base);
        File("option.schema.json", shape.File);

        string[] beside = shape.Beside is { } path ? [$"output.write(Data={path})"] : [];
        await Builds(Goal(["variable.set(Name=%form%, Value=%request%, Type=\"option.schema.json\")",
            $"output.write(Data={shape.Added})", $"variable.set(Name={shape.Added}, Value=\"5500\")",
            $"output.write(Data={shape.Nothing})", .. beside]));
    }

    [Test] // a loop's item is a row, of which an option may say more
    public async Task S829_ALoopsItem_AnOptionSaysMoreOf_Builds()
    {
        File("option.schema.json", global::PLang.Tests.App.Modules.schema.SchemaOptionShapes.Rows);

        await Builds(Goal("variable.set(Name=%form%, Value=%request%, Type=\"option.schema.json\")",
            "loop.foreach(Collection=%form%); output.write(Data=%item.extra%)"));
    }

    [Test] // a named field isn't of the type the others are, however it is reached
    public async Task S829_ANamedFieldInBrackets_BesideAdditionalProperties_Builds()
    {
        File("option.schema.json", """
            {"type":"object","properties":{"a":{"type":"object","properties":{"b":{"type":"string"}}}},
             "additionalProperties":{"type":"object","properties":{"c":{"type":"string"}}}}
            """);

        await Builds(Goal("variable.set(Name=%form%, Value=%request%, Type=\"option.schema.json\")", "output.write(Data=%form[\"a\"].b%)"));
    }

    [Test] // a rule of the list itself says nothing of a row
    [Arguments("output.write(Data=%form[0].phnoe%)")]
    [Arguments("loop.foreach(Collection=%form%); output.write(Data=%item.phnoe%)")]
    public async Task S829_ARowNoPartSaysMoreOf_StillStops(string step)
    {
        File("option.schema.json", """{"type":"array","minItems":1,"items":{"type":"object","properties":{"name":{"type":"string"}}}}""");

        await Stops(Goal("variable.set(Name=%form%, Value=%request%, Type=\"option.schema.json\")", step), "phnoe");
    }

    [Test] // the controls: an option that says nothing of the field, or of the name, makes the build no less sure
    [Arguments("%form.pay.stret%", "stret")]
    [Arguments("%form.phnoe%", "phnoe")]
    public async Task S829_WhatNoOptionSaysAnythingOf_StillStops(string path, string word)
    {
        File("option.schema.json", """
            {"type":"object","properties":{"pay":{"type":"object","properties":{"kind":{"type":"string"}}}},
             "anyOf":[{"properties":{"note":{"type":"string"}}},{"properties":{"other":{"type":"string"}}}]}
            """);

        await Stops(Goal("variable.set(Name=%form%, Value=%request%, Type=\"option.schema.json\")",
            $"output.write(Data={path})"), word);
    }

    // ── 31: a field handed on is still of its schema (216) ──

    // `order` with rows and an address; with `options`, an `anyOf` option says more of each, with a name only it has
    private void Handed(bool options)
        => File("handed.schema.json", """
            {"type":"object","properties":{"items":{"type":"array","items":{"type":"object","properties":{"name":{"type":"string"}}}},
             "address":{"type":"object","properties":{"street":{"type":"string"}}}}
            """ + (options ? """
            ,"anyOf":[{"properties":{"items":{"items":{"properties":{"extra":{"type":"string"}}}},
             "address":{"properties":{"zip":{"type":"string"}}}}}]
            """ : "") + "}");

    private const string Order = "variable.set(Name=%order%, Value=%request%, Type=\"handed.schema.json\")";
    private static string Loop(string name) => $"loop.foreach(Collection=%order.items%); output.write(Data=%item.{name}%)";
    private const string Address = "variable.set(Name=%address%, Value=%order.address%)";

    [Test]
    public async Task S831_ARowOfAFieldHandedToALoop_IsOfItsSchema()
    {
        Handed(options: false);

        await Stops(Goal(Order, Loop("nme")), "nme", "name");
    }

    [Test]
    public async Task S831_AFieldSetToAVariable_IsOfItsSchema()
    {
        Handed(options: false);

        await Stops(Goal(Order, Address, "output.write(Data=%address.stret%)"), "stret", "street");
    }

    [Test]
    [Arguments(false, "name", "street")]
    [Arguments(true, "name", "street")]
    [Arguments(true, "extra", "zip")]
    public async Task S831_AFieldHandedOn_TheRightNamesBuild(bool options, string row, string address)
    {
        Handed(options);

        await Builds(Goal(Order, Loop(row), Address, $"output.write(Data=%address.{address}%)"));
    }

    // ── 32: a name in brackets (216) ──

    private void Bracketed(string rest)
        => File("bracket.schema.json", """
            {"type":"object","properties":{"a":{"type":"object","properties":{"b":{"type":"string"}}},
             "items":{"type":"array","items":{"type":"object","properties":{"name":{"type":"string"}}}}}
            """ + rest + "}");

    private const string Named = "variable.set(Name=%form%, Value=%request%, Type=\"bracket.schema.json\")";
    private const string Others = ",\"additionalProperties\":{\"type\":\"object\",\"properties\":{\"c\":{\"type\":\"string\"}}}";

    [Test]
    [Arguments("", "%form[\"a\"].phnoe%", "phnoe")]
    [Arguments(Others, "%form[\"a\"].phnoe%", "phnoe")]
    [Arguments(",\"additionalProperties\":false", "%form[\"nope\"]%", "nope")]
    [Arguments("", "%form.items[\"0\"].phnoe%", "phnoe")]   // the run reads "0" as the first row, and stops the name
    public async Task S832_AWrongNameInBrackets_Stops(string rest, string path, string word)
    {
        Bracketed(rest);

        await Stops(Goal(Named, $"output.write(Data={path})"), word);
    }

    [Test]
    [Arguments("", "%form[\"a\"].b%")]
    [Arguments(Others, "%form[\"a\"].b%")]
    [Arguments("", "%form[%key%].phnoe%")]                  // the key isn't known
    [Arguments("", "%form.items[\"0\"].name%")]
    public async Task S832_ARightOrUnknownNameInBrackets_Builds(string rest, string path)
    {
        Bracketed(rest);

        await Builds(Goal(Named, $"output.write(Data={path})"));
    }

    // ── 40: what the build knows of a field (230) ──

    // `card` is named only by the `if`; `next` is of another file, which is read with the one that names it (233)
    private void Knows()
    {
        File("knows.schema.json", """
            {"type":"object","properties":{"kind":{"type":"string"},
              "rows":{"type":"array","items":{"type":"object","properties":{"name":{"type":"string"},
                "address":{"type":"object","properties":{"city":{"type":"string"}}}}}}},
             "if":{"properties":{"card":{}},"required":["card"]},"then":{"required":["kind"]}}
            """);
        // `gift` is named by an option alone, which is the one shape only the parts' names answer
        File("option.schema.json", """
            {"type":"object","properties":{"kind":{"type":"string"}},"anyOf":[{"properties":{"gift":{}}},{}]}
            """);
        File("node.schema.json", """
            {"type":"object","properties":{"next":{"$ref":"next.schema.json"}}}
            """);
        File("next.schema.json", """
            {"type":"object","properties":{"next":{"$ref":"next.schema.json"},"s":{"type":"string"}}}
            """);
    }

    private static string Of(string name, string file) => $"variable.set(Name=%{name}%, Value=%request%, Type=\"{file}\")";

    [Test] // (a)
    [Arguments("knows.schema.json", "%form.card%")]
    [Arguments("option.schema.json", "%form.gift%")]
    public async Task S840_AFieldOnlyAPartNames_Builds(string file, string path)
    {
        Knows();

        await Builds(Goal(Of("form", file), $"output.write(Data={path})"));
    }

    [Test] // (b)
    public async Task S840_AWrongNameInsideBrackets_Stops()
    {
        Knows();

        await Stops(Goal(Of("form", "knows.schema.json"), "variable.set(Name=%orders%, Value=[\"a\"])",
            "output.write(Data=%orders[%form.phnoe%]%)"), "phnoe", "form");
    }

    [Test] // (c): a file that a schema names is read with it, so its fields are known however far in (233)
    public async Task S840_AFieldOfAFileNamedByTheSchema_Builds()
    {
        Knows();

        await Builds(Goal(Of("node", "node.schema.json"), "output.write(Data=%node.next.next.s%)"));
    }

    [Test]
    [Arguments("%node.next.next.other%")]
    [Arguments("%node.next.next.other.under%")]
    public async Task S840_AWrongNameInAFileNamedByTheSchema_Stops(string path)
    {
        Knows();

        await Stops(Goal(Of("node", "node.schema.json"), $"output.write(Data={path})"), "other");
    }

    [Test] // (d): a name the list has none of says nothing of what stands under it
    [Arguments("%form.rows.first%")]
    [Arguments("%form.rows[\"0\"]%")]
    [Arguments("%form.rows.zzz.other%")]
    public async Task S840_AListAskedByAName_Builds(string path)
    {
        Knows();

        await Builds(Goal(Of("form", "knows.schema.json"), $"output.write(Data={path})"));
    }

    [Test] // (e): a number is a row, as a number or as its text
    [Arguments("%form.rows[0].nme%")]
    [Arguments("%form.rows[\"0\"].nme%")]
    [Arguments("%form.rows.0.nme%")]
    public async Task S840_AWrongFieldOfARowByNumber_Stops(string path)
    {
        Knows();

        await Stops(Goal(Of("form", "knows.schema.json"), $"output.write(Data={path})"), "nme", "name");
    }

    [Test] // (f) (234): on a list a name is a name, in brackets as in dots: the first row's field, or the list's own
    [Arguments("%form.rows[\"address\"].city%")]
    [Arguments("%form.rows.address.city%")]
    [Arguments("%form.rows[\"count\"]%")]
    public async Task S840_ANameOnAList_Builds(string path)
    {
        Knows();

        await Builds(Goal(Of("form", "knows.schema.json"), $"output.write(Data={path})"));
    }

    // ── 33: an empty text in the build's store isn't the real one (217) ──

    [Test]
    [Arguments("variable.set(Name=%x%, Value=%y%, Type={name: \"list\", kind: \"text\"})",
        "loop.foreach(Collection=%x%); list.range(From=1, To=%item%)")]
    [Arguments("variable.set(Name=%digits%, Value=[\"1\", \"2\"])",
        "list.join(ListName=%digits%, Separator=\"\"); variable.set(Name=%n%, Value=%!data%)", "list.range(From=1, To=%n%)")]
    [Arguments("terminal.start(App=\"nproc\"); variable.set(Name=%n%, Value=%!data%)", "list.range(From=1, To=%n%)")]
    public async Task S833_ATextTheBuildHasOnlyEmpty_Builds(params string[] steps)
        => await Builds(Goal(steps));

    [Test]
    public async Task S833_AListHandedToANumber_StillStops()
        => await Stops(Goal("variable.set(Name=%x%, Value=[1, 2])", "list.range(From=1, To=%x%)"), "To", "%x%");

    // ── 11: a goal that hasn't changed isn't built again, whatever its schema's file says now (3) ──

    [Test]
    public async Task S811_AnUnchangedGoal_IsNotBuiltAgain_WhenTheFileChanges()
    {
        await Builds(Goal(Form, "output.write(Data=%form.email%)"));
        var written = _written;

        File("createUser.schema.json", """{ "type": "object", "properties": { "name": { "type": "string" } } }""");
        await Builds(Build($"Start\n- {Form}\n- output.write(Data=%form.email%)\n"));

        await Assert.That(_written).IsEqualTo(written);
    }
}
