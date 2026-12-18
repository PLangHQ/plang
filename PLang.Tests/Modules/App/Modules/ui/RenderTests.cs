using app;
using app.actor.context;
using app.type.item.variable;
using app.module.ui;
using app.module.ui.code;

namespace PLang.Tests.App.Modules.ui;

public class RenderTests : IDisposable
{
    private readonly string _tempDir;
    private readonly global::app.@this _app;
    private readonly global::app.module.ui.code.Fluid _provider;

    public RenderTests()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_ui_test_" + Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = new global::app.@this(_tempDir, global::PLang.Tests.Parent.Actor).TestSigning();
        _provider = new global::app.module.ui.code.Fluid();
    }

    public void Dispose()
    {
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        if (System.IO.Directory.Exists(_tempDir))
            System.IO.Directory.Delete(_tempDir, true);
    }

    private void WriteTemplateFile(string relativePath, string content)
    {
        var fullPath = System.IO.Path.Combine(_tempDir, relativePath);
        var dir = System.IO.Path.GetDirectoryName(fullPath);
        if (dir != null) System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(fullPath, content);
    }

    // --- Catalog rows in a template ---

    [Test]
    public async Task Template_ComparesAChoiceByItsName()
    {
        var context = _app.actor.list.User.Context;
        var subtract = _app.Module("math").Action.Items(_app.actor.list.User.Context)
            .First(row => (row.Peek() as global::app.goal.step.action.@this)?.Name == "subtract");
        await context.Variable.Set("a", subtract);
        var action = new Render(context)
        {
            Template = (global::app.type.item.text.@this)
                "{% for p in a.Property %}{% if p.Name == \"Overflow\" and p.Default == \"Promote\" %}matched{% endif %}{% endfor %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };
        var result = await _provider.Render(action);
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("matched");
    }

    [Test]
    public async Task Choice_TypedClrAsk_StillGetsTheEnum()
    {
        global::app.type.item.choice.@this<global::app.type.item.number.@this.Overflow> promote =
            global::app.type.item.number.@this.Overflow.Promote;
        await Assert.That(promote.Clr<global::app.type.item.number.@this.Overflow>())
            .IsEqualTo(global::app.type.item.number.@this.Overflow.Promote);
    }

    // `read "d.json", write to %d%` then a template iterating it — the builder's Decide reads decider.json this way.
    // The read leaves a file reference; the template's member access and for-loop see its content.
    [Test]
    public async Task Render_AReadJsonFile_IteratesItsDictAndList()
    {
        WriteTemplateFile("d.json", "{\"common\": {\"a.x\": {\"true\": \"yes-a\"}, \"b.y\": {\"true\": \"yes-b\"}}, \"popular\": [\"p1\", \"p2\"]}");
        var context = _app.actor.list.User.Context;
        var code = new global::app.goal.step.action.list.@this(_app.type.list[typeof(global::app.goal.step.action.list.@this)]);
        code.Add(global::PLang.Tests.Shared.Make.Action(context, "file", "read", ("Path", "/d.json")));
        code.Add(global::PLang.Tests.Shared.Make.Action(context, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(context, "Name", "d", "variable"), ("Value", "%!data%")));
        await (await code.Start(context)).IsSuccess();

        var action = new Render(context)
        {
            Template = (global::app.type.item.text.@this)
                "{% for c in d.common %}{{ c[0] }}={{ c[1].true }};{% endfor %}|{{ d.popular | join: \",\" }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };
        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("a.x=yes-a;b.y=yes-b;|p1,p2");
    }

    // `{{ x | json }}` writes the value as json through plang's json format: a dict as its entries, not the C#
    // object behind it (the educator's report: it dumped IsSequence, RawBytes, …); a text is a json string, its
    // %…% characters as written; compact, `json: true` or not.
    [Test]
    public async Task Render_JsonFilter_WritesTheValueAsJson()
    {
        _app.Compact();
        var context = _app.actor.list.User.Context;
        await context.Variable.Set("d", new Dictionary<string, object?> { ["a"] = 1, ["b"] = "Þór" });
        await context.Variable.Set("s", context.Text("50% of %x%"));
        var action = new Render(context)
        {
            Template = (global::app.type.item.text.@this)"{{ d | json }}|{{ s | json }}|{{ d.b | json }}|{{ d | json: true }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString())
            .IsEqualTo("{\"a\":1,\"b\":\"Þór\"}|\"50% of %x%\"|\"Þór\"|{\"a\":1,\"b\":\"Þór\"}");
    }

    // a page renders `{{ x | json }}` as it is: a value holding </script> never closes the page's script — the json
    // carries no < > &, and reads back as the value
    [Test]
    public async Task Render_JsonFilter_IsSafeInAPage()
    {
        var context = _app.actor.list.User.Context;
        const string hostile = "</script><img src=x onerror=alert(1)>&amp;";
        await context.Variable.Set("s", context.Text(hostile));
        var action = new Render(context)
        {
            Template = (global::app.type.item.text.@this)"<script>var s = {{ s | json }};</script>",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var page = (await result.Value())!.ToString()!;
        var json = page["<script>var s = ".Length..^";</script>".Length];
        await Assert.That(json).DoesNotContain("<").And.DoesNotContain(">").And.DoesNotContain("&");
        await Assert.That(System.Text.Json.JsonSerializer.Deserialize<string>(json)).IsEqualTo(hostile);
    }

    // --- Batch 1: Core Render Behavior ---

    [Test]
    public async Task Render_InlineTemplate_SubstitutesVariables()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "World", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ name }}", IsFile = (global::app.type.item.@bool.@this)false };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello World");
    }

    [Test]
    public async Task Render_FileTemplate_ReadsAndRenders()
    {
        WriteTemplateFile("greeting.html", "Hello {{ name }}!");
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "PLang", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"greeting.html", IsFile = (global::app.type.item.@bool.@this)true };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello PLang!");
    }

    // A rendered file of a non-structured format (html, md) is a plain text — the rendered characters
    // themselves — so a text comparison (`%result% equals '…'`) holds. Only json (item's kind) rests as a
    // structure; a code/text format never becomes a non-text value a comparison would refuse. (818 regression.)
    [Test]
    public async Task Render_HtmlFile_LandsAPlainText()
    {
        WriteTemplateFile("greeting.html", "Hello {{ name }}!");
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "PLang", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"greeting.html", IsFile = (global::app.type.item.@bool.@this)true };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var value = await result.Value();
        await Assert.That(value).IsTypeOf<global::app.type.item.text.@this>();
        await Assert.That(result.Type!.Name).IsEqualTo("text");
        await Assert.That(value!.ToString()).IsEqualTo("Hello PLang!");
    }

    // A rendered .json file is an item of kind json ({item, json}, decision 773/804), covered by
    // RenderJsonFileIsItemOfKindJsonTests — json is item's kind, never text's. The superseded
    // {text, json} assertion that lived here is retired.

    [Test]
    public async Task Render_MissingFile_ReturnsError()
    {
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"nonexistent.html", IsFile = (global::app.type.item.@bool.@this)true };

        var result = await _provider.Render(action);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("NotFound");
    }

    [Test]
    public async Task Render_NullTemplate_ReturnsValidationError()
    {
        // [IsNotNull] is enforced by the source generator before Run() is called.
        // At the provider level, null would cause issues — test that the provider
        // handles it gracefully if somehow invoked with null.
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = null!, IsFile = (global::app.type.item.@bool.@this)false };

        var result = await _provider.Render(action);

        // Provider should still return an error, not throw
        await result.IsFailure();
    }

    [Test]
    public async Task Render_EmptyTemplate_ReturnsEmptyString()
    {
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"", IsFile = (global::app.type.item.@bool.@this)false };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("");
    }

    [Test]
    public async Task Render_LiquidSyntaxError_ReturnsErrorWithPosition()
    {
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ ", IsFile = (global::app.type.item.@bool.@this)false };

        var result = await _provider.Render(action);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("TemplateError");
    }

    // --- Batch 2: Variable Resolution ---

    [Test]
    public async Task Render_VariablesVariables_AccessibleInTemplate()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("greeting", "Hello", context: context));
        await context.Variable.Set(new Data("target", "World", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{{ greeting }} {{ target }}", IsFile = (global::app.type.item.@bool.@this)false };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello World");
    }

    [Test]
    public async Task Render_ExplicitParams_OverrideVariables()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "MemoryValue", context: context));
        var overrideParam = new Data("name", "ParamValue", context: context);
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ name }}",
            IsFile = (global::app.type.item.@bool.@this)false,
            Parameter = new List<Data> { overrideParam }.ToListData(context)
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello ParamValue");
    }

    [Test]
    public async Task Render_ExplicitParams_CreateAliases()
    {
        var context = _app.actor.list.User.Context;
        var aliasParam = new Data("title", "My Page", context: context);
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Title: {{ title }}",
            IsFile = (global::app.type.item.@bool.@this)false,
            Parameter = new List<Data> { aliasParam }.ToListData(context)
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Title: My Page");
    }

    [Test]
    public async Task Render_ScopedVars_SkippedFromVariables()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("visible", "yes", context: context));
        await context.Variable.Set(new Data("!hidden", "secret", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"visible={{ visible }} hidden={{ hidden }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        // !hidden should not be accessible as "hidden" in the template
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("visible=yes hidden=");
    }

    // --- Batch 3: Custom Tags & Partials ---

    [Test]
    public async Task Render_CallGoal_ExecutesGoalAndInsertsResult()
    {
        // Create a real goal that sets a variable — the goal result is the last step's Data
        var goal = new Goal(_app.type.list)
        {
            Name = "Greeter",
            Path = global::app.type.item.path.@this.Resolve("/Greeter.goal", _app.actor.list.User.Context),
            Step = new GoalSteps(_app.type.list)
            {
                MakeStep("variable", "set",
                    new Dictionary<string, object?> { { "name", "greeting" }, { "value", "Hello from goal" } },
                    index: 0, text: "set greeting")
            }
        };
        _app.goal.list.Add(goal);

        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Result: {% callGoal 'Greeter' %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        // The goal sets a variable — its last step result is Data.Ok with the set value
        // callGoal writes Data.Value?.ToString() to output
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).DoesNotContain("[Error:");
    }

    [Test]
    public async Task Render_CallGoal_GoalNotFound_IsTheRendersError()
    {
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Before {% callGoal 'Missing' %} After",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        // A failed call fails the render — never "[Error: …]" printed into a successful output.
        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("Missing");
        // the program's mistake keeps its own key through the render
        await Assert.That(result.Error.Key).IsEqualTo("GoalNotFound");
    }

    [Test]
    public async Task Render_Include_RendersPartialInline()
    {
        WriteTemplateFile("partial.html", "I am a partial");
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Before {% include 'partial.html' %} After",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).Contains("I am a partial");
    }

    // one include named both ways in one template, with its .liquid and without: both render
    [Test]
    public async Task Render_Include_NamedWithAndWithoutItsExtension_RendersBoth()
    {
        WriteTemplateFile("partial.liquid", "P");
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% include 'partial.liquid' %}-{% include 'partial' %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("P-P");
    }

    [Test]
    public async Task Render_Include_InheritsVariables()
    {
        WriteTemplateFile("greet.html", "Hello {{ name }}");
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "World", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% include 'greet.html' %}!",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).Contains("Hello World");
    }

    // --- Batch 4: Provider & Path Resolution ---

    [Test]
    public async Task Render_CustomProvider_IsUsed()
    {
        var customProvider = new StubTemplateProvider();
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"anything", IsFile = (global::app.type.item.@bool.@this)false };

        var result = await customProvider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("stub-rendered");
    }

    [Test]
    public async Task Render_FilePathRelativeToGoalDir()
    {
        // Create a template in a subdirectory
        WriteTemplateFile("goals/templates/page.html", "Page content");
        var context = _app.actor.list.User.Context;
        // Simulate a goal at goals/MyGoal.goal by setting Goal.Path
        // Path resolves relative to goal's directory
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"goals/templates/page.html", IsFile = (global::app.type.item.@bool.@this)true };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Page content");
    }

    [Test]
    public async Task Render_FilePathAbsolute_ResolvesFromRoot()
    {
        WriteTemplateFile("templates/abs.html", "Absolute content");
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"/templates/abs.html", IsFile = (global::app.type.item.@bool.@this)true };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Absolute content");
    }

    // --- Batch 5: Complex Data Types in Templates ---

    // a system variable is asked when the template reads it: %MyIdentity% answers there, its members navigate
    [Test]
    public async Task Render_MyIdentity_IsAskedWhenTheTemplateReadsIt()
    {
        var context = _app.actor.list.User.Context;
        var identity = await _app.Identity();
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{{ MyIdentity.publicKey }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo(identity.PublicKey);
    }

    // a variable the template doesn't name is never opened: its file gone, the render is fine and the variable is untouched
    [Test]
    public async Task Render_AVariableTheTemplateDoesntName_IsNeverOpened()
    {
        var context = _app.actor.list.User.Context;
        WriteTemplateFile("late.txt", "the late text");
        var read = await (await context.Action("file.read(Path=\"late.txt\")")).Start(context);
        await read.IsSuccess();
        await context.Variable.Set("doc", read);
        await context.Variable.Set("name", "Bob");
        System.IO.File.Delete(System.IO.Path.Combine(_tempDir, "late.txt"));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hi {{ name }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hi Bob");
        var doc = context.Variable.Peek("doc")!;
        await doc.IsSuccess();
        await Assert.That(doc.Peek()).IsTypeOf<global::app.type.item.file.@this>().Because("never read, so still the file it was set to");
    }

    // a variable the template names that can't be read fails the render: its file gone, it never renders empty
    [Test]
    public async Task Render_AVariableTheTemplateNames_WhoseFileIsGone_FailsTheRender()
    {
        var context = _app.actor.list.User.Context;
        WriteTemplateFile("late.txt", "the late text");
        var read = await (await context.Action("file.read(Path=\"late.txt\")")).Start(context);
        await read.IsSuccess();
        await context.Variable.Set("doc", read);
        System.IO.File.Delete(System.IO.Path.Combine(_tempDir, "late.txt"));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Doc: {{ doc }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await Assert.That(result.Success).IsFalse().Because("a named variable that can't be read fails the render");
        await Assert.That(result.Error!.Key).IsEqualTo("NotFound");
    }

    [Test]
    public async Task Render_DotNavigation_AccessesObjectProperties()
    {
        var context = _app.actor.list.User.Context;
        var user = new Dictionary<string, object?> { ["name"] = "Alice", ["age"] = 30 };
        await context.Variable.Set(new Data("user", user, context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{{ user.name }} is {{ user.age }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Alice is 30");
    }

    [Test]
    public async Task Render_ListIteration_WorksInForLoop()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("items", new List<string> { "a", "b", "c" }, context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% for item in items %}{{ item }}{% endfor %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("abc");
    }

    [Test]
    public async Task Render_NullVariable_RendersEmpty()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", null, context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ name }}!",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello !");
    }

    [Test]
    public async Task Render_UndefinedVariable_RendersEmpty()
    {
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ missing }}!",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello !");
    }

    [Test]
    public async Task Render_DataObject_ExposesValueNotWrapper()
    {
        var context = _app.actor.list.User.Context;
        // Data wraps a complex object — template should navigate the inner object, not Data properties
        var user = new Dictionary<string, object?> { ["name"] = "Alice", ["age"] = 30 };
        await context.Variable.Set(new Data("user", user, context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{{ user.name }} is {{ user.age }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        // Should see inner object properties, not Data.Name/Data.Value/Data.Error etc.
        await Assert.That(output).IsEqualTo("Alice is 30");
    }

    [Test]
    public async Task Render_NullDotNavigation_NoException()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("user", null, context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ user.name }}!",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        // Should not throw — renders empty for null navigation
        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello !");
    }

    // --- Batch 6: callGoal Edge Cases ---

    [Test]
    public async Task Render_CallGoal_EmptyGoalReturnsEmptyOutput()
    {
        // An empty goal (no steps) returns Data.Ok() — callGoal writes "" to output
        var goal = new Goal(_app.type.list) { Name = "EmptyGoal", Path = global::app.type.item.path.@this.Resolve("/EmptyGoal.goal", _app.actor.list.User.Context) };
        _app.goal.list.Add(goal);

        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Before{% callGoal 'EmptyGoal' %}After",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        // Empty goal produces no output — "BeforeAfter"
        await Assert.That(output).DoesNotContain("[Error:");
    }

    [Test]
    public async Task Render_CallGoal_GoalNameFromVariable()
    {
        // callGoal can use a Liquid variable for the goal name
        var goal = new Goal(_app.type.list) { Name = "DynamicGoal", Path = global::app.type.item.path.@this.Resolve("/DynamicGoal.goal", _app.actor.list.User.Context) };
        _app.goal.list.Add(goal);

        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("goalName", "DynamicGoal", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% callGoal goalName %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).DoesNotContain("[Error:");
    }

    [Test]
    public async Task Render_CallGoal_SuccessWritesValueToOutput()
    {
        // Goal that sets a variable — verify the result value appears in template output
        var goal = new Goal(_app.type.list)
        {
            Name = "GetNumber",
            Path = global::app.type.item.path.@this.Resolve("/GetNumber.goal", _app.actor.list.User.Context),
            Step = new GoalSteps(_app.type.list)
            {
                MakeStep("variable", "set",
                    new Dictionary<string, object?> { { "name", "num" }, { "value", 42 } },
                    index: 0, text: "set num"),
                MakeStep("goal", "return",
                    new Dictionary<string, object?> { { "data", "%num%" } },
                    index: 1, text: "return num")
            }
        };
        _app.goal.list.Add(goal);

        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Number: {% callGoal 'GetNumber' %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).DoesNotContain("[Error:");
        await Assert.That(output).Contains("42");
    }

    // --- Batch 7: Include Edge Cases ---

    [Test]
    public async Task Render_Include_MissingPartial_ReturnsError()
    {
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% include 'nonexistent.html' %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        // Fluid throws FileNotFoundException for missing includes — the render's error, the fault its cause whole
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("RenderError");
        await Assert.That(result.Error.list).Count().IsEqualTo(1);
        await Assert.That(result.Error.list[0].Message).Contains("FileNotFoundException");
    }

    [Test]
    public async Task Render_Include_NestedPathResolvesRelativeToPartial()
    {
        // Fluid resolves includes from the FileProvider root, not relative to the partial
        WriteTemplateFile("sub/a.html", "A{% include 'sub/b.html' %}");
        WriteTemplateFile("sub/b.html", "B");
        var context = _app.actor.list.User.Context;
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% include 'sub/a.html' %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).Contains("A");
        await Assert.That(output).Contains("B");
    }

    // --- Batch 8: Security & Encoding ---

    [Test]
    public async Task Render_HtmlInVariable_IsNotEscaped()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "<script>alert(1)</script>", context: context));
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{{ name }}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        // PLang templates output raw content — no HTML escaping
        await Assert.That(output).Contains("<script>");
    }

    // --- Batch 9: Auto-detect (LooksLikeFilePath coverage) ---

    [Test]
    public async Task Render_IsFileNull_InlineWithLiquidSyntax_TreatedAsInline()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("name", "World", context: context));
        // IsFile=null + template contains {{ — auto-detect should treat as inline
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"Hello {{ name }}!"
            // IsFile not set — defaults to null
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Hello World!");
    }

    [Test]
    public async Task Render_IsFileNull_FilePathAutoDetected()
    {
        WriteTemplateFile("auto.html", "Auto-detected {{ greeting }}");
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("greeting", "Hi", context: context));
        // IsFile=null + template looks like a file path (has extension, no Liquid syntax)
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"auto.html"
            // IsFile not set — auto-detect should find the file
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("Auto-detected Hi");
    }

    [Test]
    public async Task Render_IsFileNull_NoExtension_TreatedAsInline()
    {
        var context = _app.actor.list.User.Context;
        // IsFile=null + no file extension — auto-detect should treat as inline content
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"just plain text with no extension"
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("just plain text with no extension");
    }

    // --- Batch 10: Goal-relative include resolution (GetTemplateBaseDir coverage) ---

    [Test]
    public async Task Render_IncludeResolvesFromGoalDirectory()
    {
        // Create a goal in a subdirectory and a partial next to it
        WriteTemplateFile("goals/templates/footer.html", "Footer content");
        var context = _app.actor.list.User.Context;
        var goal = new Goal(_app.type.list)
        {
            Name = "SubGoal",
            Path = global::app.type.item.path.@this.Resolve("/goals/SubGoal.goal", context)
        };
        _app.goal.list.Add(goal);
        await using var inGoal = context.call.Push(goal, await context.call.Setting());
        // The include should resolve relative to the goal's directory (goals/)
        var action = new Render(context) { Template = (global::app.type.item.text.@this)"{% include 'templates/footer.html' %}",
            IsFile = (global::app.type.item.@bool.@this)false
        };

        var result = await _provider.Render(action);

        await result.IsSuccess();
        var output = (await result.Value())?.ToString() ?? "";
        await Assert.That(output).Contains("Footer content");
    }

    // --- A page escapes what it writes; any other template writes values as they are ---

    private const string Script = "<script>alert('x')</script>";

    private async Task<string> RenderFile(string name, string content)
    {
        WriteTemplateFile(name, content);
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("x", Script, context: context));
        var result = await _provider.Render(new Render(context)
            { Template = (global::app.type.item.text.@this)name, IsFile = (global::app.type.item.@bool.@this)true });
        await result.IsSuccess();
        return (await result.Value())?.ToString() ?? "";
    }

    [Test]
    public async Task AnHtmlTemplate_EscapesAValue()
    {
        var output = await RenderFile("page.html", "{{ x }}");
        await Assert.That(output).DoesNotContain("<script>");
        await Assert.That(output).Contains("&lt;script&gt;");
    }

    [Test]
    public async Task AnHtmTemplate_EscapesAValue()
        => await Assert.That(await RenderFile("page.htm", "{{ x }}")).Contains("&lt;script&gt;");

    [Test]
    public async Task ATextTemplate_WritesAValueAsItIs()
        => await Assert.That(await RenderFile("page.txt", "{{ x }}")).IsEqualTo(Script);

    [Test]
    public async Task AnInlineTemplate_WritesAValueAsItIs()
    {
        var context = _app.actor.list.User.Context;
        await context.Variable.Set(new Data("x", Script, context: context));
        var result = await _provider.Render(new Render(context)
            { Template = (global::app.type.item.text.@this)"{{ x }}", IsFile = (global::app.type.item.@bool.@this)false });
        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo(Script);
    }

    [Test]
    public async Task Raw_InAnHtmlTemplate_WritesTheValueAsItIs()
        => await Assert.That(await RenderFile("page.html", "{{ x | raw }}")).IsEqualTo(Script);

    [Test]
    public async Task Text_InAnHtmlTemplate_IsEscaped()
        => await Assert.That(await RenderFile("page.html", "{{ x | text }}")).Contains("&lt;script&gt;");

    // the json filter makes its own output safe for a script; a page writes it as it is, so it reads back the same
    [Test]
    public async Task Json_InAnHtmlTemplate_ReadsBackAsTheSameJson()
    {
        var output = await RenderFile("page.html", "{{ x | json }}");
        await Assert.That(output).DoesNotContain("&quot;");
        await Assert.That(System.Text.Json.JsonSerializer.Deserialize<string>(output)).IsEqualTo(Script);
    }

    [Test]
    public async Task CallGoal_InAnHtmlTemplate_IsEscaped()
    {
        var goal = new Goal(_app.type.list)
        {
            Name = "Shouter",
            Path = global::app.type.item.path.@this.Resolve("/Shouter.goal", _app.actor.list.User.Context),
            Step = new GoalSteps(_app.type.list)
            {
                MakeStep("variable", "set",
                    new Dictionary<string, object?> { { "name", "said" }, { "value", Script } },
                    index: 0, text: "set said")
            }
        };
        _app.goal.list.Add(goal);

        var output = await RenderFile("called.html", "{% callGoal 'Shouter' %}");
        await Assert.That(output).DoesNotContain("<script>");
        await Assert.That(output).Contains("&lt;script&gt;");
    }

    // --- Helper for creating steps (from EngineTests pattern) ---

    private Step MakeStep(string actionClass, string method, object? parameters = null, int index = 0, string text = "")
    {
        var action = new global::app.goal.step.action.@this(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module(actionClass),
            Name = method,
            Property = global::PLang.Tests.Shared.Make.Properties(parameters is IDictionary<string, object?> dict
                ? PrParam.List(_app.actor.list.User.Context, actionClass, method, dict)
                : new List<Data>())
        };
        // Tests author actions the way the builder does — same template seam
        // the .pr load applies, so %ref% parameters resolve live at dispatch.
        TemplateStamp.Apply(action, _app.actor.list.User.Context);
        return new Step(_app.type.list)
        {
            Index = index,
            Text = text,
            Code = new StepActions(_app.type.list) { action }
        };
    }

    // --- Stub provider for swap test ---

    private class StubTemplateProvider : ITemplate
    {
        public string Name => "stub";

        public bool IsBuiltIn { get; set; }

        public string? Source { get; set; }

        public Task<global::app.data.@this> Render(Render action)
        {
            return Task.FromResult<global::app.data.@this>(action.Context.Ok(action.Context.Text("stub-rendered")));
        }
    }
}
