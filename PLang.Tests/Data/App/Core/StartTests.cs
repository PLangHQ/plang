namespace PLang.Tests.App.Core;

/// <summary>The command line read into the <c>app.start</c> action: the goal it names, the paths it writes on the app and
/// its variables, each one of the action's parameters — the same action a step writes.</summary>
public class StartTests
{
    private static global::app.actor.context.@this Context => global::PLang.Tests.Line.Context;

    // The folder a line's app starts in: the test's own. A line's app is a run, so its settings are a file in the
    // folder's .data — no other test's app reaches it.
    private string _folder = null!;

    [Before(Test)]
    public void Folder()
    {
        _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-start-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(_folder);
    }

    [After(Test)]
    public void Gone()
    {
        if (System.IO.Directory.Exists(_folder)) System.IO.Directory.Delete(_folder, true);
    }

    // Why a line's app was refused: its error, and the cause it holds (a settings read that failed names its own).
    private static string Why(global::app.data.@this? refused)
        => refused?.Error is not { } error ? ""
            : $"{error.Key}: {error.Message}" + (error.list.Count > 0 ? $" — cause {error.list[0].Key}: {error.list[0].Message}" : "");

    private static global::app.module.start Line(params string[] args)
        => new(Context.App.filesystem.root, new global::app.module.line.@this(args), Context);

    private static async Task<string?> Goal(global::app.module.start start)
        => start.Goal is null ? null : (await start.Goal.Value())?.ToString();

    private static async Task<global::app.type.item.dict.@this> Dict(global::app.data.@this<global::app.type.item.dict.@this>? data)
        => (await data!.Value())!;

    private static async Task<object?> Raw(global::app.data.@this<global::app.type.item.dict.@this>? data, string name)
        => (await Dict(data)).Clr(name, typeof(object));

    // the line reads words, nothing more: --debug is a path it writes, like any other; `build` first is --build
    [Test]
    public async Task TheLine_KnowsNoMode_EachFlagIsAPath()
    {
        var line = new global::app.module.line.@this(["build", "--debug", "--debug.setting.goal=Start", "x=1"]);

        await Assert.That(line.Goal).IsNull();
        await Assert.That(line.Setting(Context).KeyNames.Order()).IsEquivalentTo(new[] { "build", "debug", "debug.setting.goal" });
        await Assert.That(line.Variable(Context).KeyNames).IsEquivalentTo(new[] { "x" });
    }

    [Test]
    public async Task NoArgs_HasNoGoal()
    {
        var start = Line();

        await Assert.That(await Goal(start)).IsNull();
        await Assert.That((await Dict(start.Variable)).KeyNames.Count()).IsEqualTo(0);
        await Assert.That((await Dict(start.Setting)).KeyNames.Count()).IsEqualTo(0);
    }

    [Test]
    public async Task ACustomGoalName_IsTheGoalAsWritten()
        => await Assert.That(await Goal(Line("TestGoal"))).IsEqualTo("TestGoal");

    // the goal is the first argument that is no property, wherever it stands
    [Test]
    public async Task AGoalAfterAFlag_IsTheGoal()
    {
        var start = Line("--test", "module/math");

        await Assert.That(await Goal(start)).IsEqualTo("module/math");
        await Assert.That((await Dict(start.Setting)).Has("test")).IsTrue();
        await Assert.That((await Dict(start.Variable)).Has("module/math")).IsFalse();
    }

    [Test]
    public async Task AGoalNameWithExtension_KeepsExtension()
        => await Assert.That(await Goal(Line("TestGoal.goal"))).IsEqualTo("TestGoal.goal");

    [Test]
    public async Task AValue_IsAVariable_ReadAsJson()
    {
        var start = Line("TestGoal", "name=Ingi", "isActive=true", "count=42", "greeting=\"Hello World\"");

        await Assert.That(await Goal(start)).IsEqualTo("TestGoal");
        await Assert.That(await Raw(start.Variable, "name")).IsEqualTo("Ingi");
        await Assert.That(await Raw(start.Variable, "isActive")).IsEqualTo(true);
        await Assert.That(await Raw(start.Variable, "count")).IsEqualTo(42L);
        await Assert.That(await Raw(start.Variable, "greeting")).IsEqualTo("Hello World");
    }

    // a value on the line holding %y% is literal text, never a variable: bare, quoted, in a list, in a dict
    [Test]
    public async Task AValueWritingAVariable_StaysLiteralText()
    {
        var variable = await Dict(Line("Start.goal", "a=%y%", "b=\"%y%\"", "c=[\"%y%\"]", "d={\"k\":\"%y%\"}").Variable);

        foreach (var name in new[] { "a", "b", "c", "d" })
        {
            var value = await variable.Get(name, Context)!.Value() as global::app.type.item.@this;
            await Assert.That(value).IsNotNull().Because(name);
            await Assert.That(value!.HasVariable).IsFalse().Because(name);
        }
        var inList = await ((global::app.type.item.list.@this)(await variable.Get("c", Context)!.Value())!).At(0, Context)!.Value() as global::app.type.item.@this;
        var inDict = await ((global::app.type.item.dict.@this)(await variable.Get("d", Context)!.Value())!).Get("k", Context)!.Value() as global::app.type.item.@this;
        await Assert.That(inList!.HasVariable).IsFalse();
        await Assert.That(inDict!.HasVariable).IsFalse();
        await Assert.That(await Raw(Line("a=%y%").Variable, "a")).IsEqualTo("%y%");
    }

    // a flag is a setting's path; a value of the same name is a variable
    [Test]
    public async Task AFlag_IsASetting_AValueOfTheSameNameAVariable()
    {
        var start = Line("--verbose", "verbose=no");

        await Assert.That(await Raw(start.Setting, "verbose")).IsEqualTo(true);
        await Assert.That(await Raw(start.Variable, "verbose")).IsEqualTo("no");
    }

    [Test]
    public async Task ADottedKey_IsOneName()
        => await Assert.That(await Raw(Line("llm.service=openai").Variable, "llm.service")).IsEqualTo("openai");

    // a bool written on a member that is an object is whether it is on: --debug is --debug.enabled=true, the debugger
    // made by that write
    [Test]
    public async Task ABareFlag_OnAnObject_IsItsEnabled()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["--debug", "--call.setting.timing=false"]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That(app!.debug).IsNotNull();
        await Assert.That(app.debug!.Enabled.Value).IsTrue();
    }

    // a write on a member that holds nothing makes it, and made is on: --debug.setting.goal=Start debugs Start
    [Test]
    public async Task ASettingOfDebug_MakesTheDebugger_On()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["--debug.setting.goal=Start"]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That(app!.debug?.Enabled.Value).IsTrue();
        await Assert.That((await app.actor.list.System.Context.Setting.Get<global::app.module.debug.setting.@this>()).Goal?.ToString()).IsEqualTo("Start");
    }

    // enabled is written like any member: --debug.enabled=false makes the debugger and leaves it off
    [Test]
    public async Task DebugEnabledFalse_LeavesItOff()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["--debug.setting.goal=Start", "--debug.enabled=false"]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That(app!.debug?.Enabled.Value).IsFalse();
    }

    // a plain run makes none of them
    [Test]
    public async Task APlainRun_MakesNoDebuggerBuildOrTesting()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["Start"]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That(app!.debug).IsNull();
        await Assert.That(app.build).IsNull();
        await Assert.That(app.test).IsNull();
        await Assert.That(app.Mode.Value).IsEqualTo(global::app.Mode.Run);
    }

    // --test, and a test setting alone, each make the app's testing and turn it on
    [Test]
    [Arguments("--test")]
    [Arguments("--test.setting.format=junit")]
    public async Task ATestWrite_TurnsTestingOn(string flag)
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, [flag]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That(app!.test?.Enabled.Value).IsTrue();
        await Assert.That(app.Mode.Value).IsEqualTo(global::app.Mode.Test);
    }

    // the run a line says is known from its words, before any app is made (the root is born in it), and it is the run
    // the app it starts is in
    [Test]
    [Arguments(new[] { "--test" }, "Test")]
    [Arguments(new[] { "--test.setting.format=junit" }, "Test")]
    [Arguments(new[] { "--app.test" }, "Test")]
    [Arguments(new[] { "--test=false" }, "Run")]
    [Arguments(new[] { "--debug" }, "Run")]
    [Arguments(new[] { "test=1" }, "Run")]
    [Arguments(new[] { "build" }, "Build")]
    [Arguments(new[] { "--build" }, "Build")]
    [Arguments(new[] { "--test", "--build" }, "Build")]
    [Arguments(new[] { "--test=\"false\"" }, "Run")]
    [Arguments(new[] { "--test='false'" }, "Run")]
    [Arguments(new[] { "--test=\"true\"" }, "Test")]
    [Arguments(new[] { "--test=null" }, "Run")]
    [Arguments(new[] { "--build=null" }, "Run")]
    [Arguments(new[] { "--test.setting.parallel=1" }, "Test")]
    [Arguments(new[] { "--test.enabled=false" }, "Run")]
    [Arguments(new[] { "--test.enabled=null" }, "Run")]
    [Arguments(new[] { "--test.enabled=5" }, "Run")]
    [Arguments(new[] { "--test.enabled=abc" }, "Run")]
    [Arguments(new[] { "--test", "--test.enabled=false" }, "Run")]
    [Arguments(new[] { "--test.enabled=false", "--test.setting.format=junit" }, "Run")]
    [Arguments(new[] { "--test={}" }, "Run")]
    [Arguments(new[] { "--test={\"enabled\":false}" }, "Run")]
    [Arguments(new[] { "--test={\"enabled\":\"false\"}" }, "Run")]
    [Arguments(new[] { "--test={\"list\":[\"a\"]}" }, "Test")]
    [Arguments(new[] { "--test={\"setting\":{\"parallel\":1}}" }, "Test")]
    [Arguments(new[] { "--app.build.enabled=\"true\"" }, "Build")]
    [Arguments(new[] { "--test=null", "--build=true" }, "Build")]
    public async Task ALine_SaysItsRun_AsTheAppItStartsIsIn(string[] words, string expected)
    {
        var line = new global::app.module.line.@this(words);
        await Assert.That(line.Mode.ToString()).IsEqualTo(expected);
        var (app, refused) = await global::PLang.Tests.Line.App(_folder, words);
        await using var _app = app;
        await Assert.That(app).IsNotNull().Because(Why(refused));
        await Assert.That(app!.Mode.Value.ToString()).IsEqualTo(expected);
    }

    // a value a mode word can't be made from is refused by the line, as the app's write refuses it: one rule, both sides
    [Test]
    [Arguments("--test=5")]
    [Arguments("--test=abc")]
    [Arguments("--test=[1]")]
    [Arguments("--test=FALSE")]
    [Arguments("--test=")]
    [Arguments("--test=0")]
    [Arguments("--build=abc")]
    public async Task AValueAModeWordCantBeMadeFrom_IsRefused_ByTheLineAsByTheApp(string word)
    {
        var refused = Assert.Throws<global::app.error.AppException>(() => new global::app.module.line.@this([word]));
        await Assert.That(refused.Error.Key).IsEqualTo("ArgumentRefused");

        // the app's side: the same value, typed as the line types it, written at the node through the door start writes by
        await using var app = global::PLang.Tests.Parent.App("/app");
        var system = app.actor.list.System.Context;
        var name = word[2..word.IndexOf('=')];
        var value = new global::app.module.line.@this([$"x={word[(word.IndexOf('=') + 1)..]}"]).Variable(system).Get("x", system)!;
        var variable = new global::app.type.item.variable.parser.@this($"%!app.{name}%", app.type.list).Whole!;
        var written = await variable.Set(value, system);
        await Assert.That(written.Success).IsFalse();
    }

    // an object value runs on over the words until a json reader finds it whole: a brace inside a string is the string's
    [Test]
    public async Task AnObjectValue_SplitOverWords_IsWholeWhereJsonSaysSo()
    {
        var line = new global::app.module.line.@this(["x={\"a\":", "\"}", "{\",", "\"b\":", "1}", "Start"]);
        await Assert.That(line.Goal).IsEqualTo("Start");
        var x = line.Variable(Context).Get("x", Context)!.Peek() as global::app.type.item.dict.@this;
        await Assert.That(x).IsNotNull();
        await Assert.That(x!.KeyNames).IsEquivalentTo(new[] { "a", "b" });
    }

    // a setting written whole is all or none: one option it doesn't have refuses the write, and none is written
    [Test]
    public async Task ASettingWrittenWhole_WithOneBadOption_WritesNone()
    {
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var context = app.actor.list.System.Context;
        var given = new global::app.type.item.dict.@this(app.type.list[typeof(global::app.type.item.dict.@this)]);
        given = given.Set("format", "junit");
        given = given.Set("bad", 1L);

        var set = await new global::app.type.item.variable.parser.@this("%!app.test.setting%", app.type.list).Whole!.Set(given, context);

        await set.IsFailure();
        await Assert.That(set.Error!.Key).IsEqualTo("SettingUnknown");
        await Assert.That((await context.Setting.Get<global::app.test.setting.@this>()).Format.ToString()).IsNotEqualTo("junit");
    }

    // a setting written whole takes each option through the setting's own write: the call stack's, the channel's (the
    // asker's actor's), a module's through the registry
    [Test]
    [Arguments("--call.setting={\"timing\":true}")]
    [Arguments("--channel.setting={\"format\":\"json\"}")]
    [Arguments("--module.llm.setting={\"cache\":\"skip\"}")]
    [Arguments("--module.llm.setting.cache=skip")]
    public async Task EverySettingAddress_IsAPathTheLineWrites(string flag)
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, [flag]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
    }

    // a module's setting is read where the registry has it, the one row: --module.llm.setting.cache=skip is what llm reads
    [Test]
    public async Task AModulesSetting_IsReadThroughTheRegistry()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["--module.llm.setting.cache=skip"]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That((await app!.actor.list.System.Context.Setting.Get<global::app.module.llm.setting.@this>()).Cache.Value)
            .IsEqualTo(global::app.module.cache.type.cache.skip);
    }

    // a path the line can't write lets the app go, its refusal the answer
    [Test]
    public async Task ARefusedPath_LetsTheAppGo()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["--module.math.setting.equal.digits=3", "--nothing.here=1"]);

        await Assert.That(app).IsNull();
        await Assert.That(error).IsNotNull();
    }

    // `plang Start name=x` and a step's `start app '/app', goal=Start, name="x"` are one action: the variable is the app's
    [Test]
    public async Task TheLineAndAStep_AreOneAction()
    {
        var context = Context;
        var variable = new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]).Set("name", "x");
        var step = new global::app.module.start(context)
        {
            Path = context.Ok<global::app.type.item.path.@this>(global::app.type.item.path.@this.Resolve(_folder, context)),
            Goal = context.Ok(new global::app.type.item.text.@this("Start", context.App.type.list[typeof(global::app.type.item.text.@this)])),
            Variable = context.Ok(variable),
        };

        var made = await step.App();
        var refused = made.Success ? null : made;
        await using var byStep = made.Success ? (global::app.@this)(await made.Value())! : null;
        var (byLine, error) = await global::PLang.Tests.Line.App(_folder, ["Start", "name=x"]);
        await using var __ = byLine;

        await Assert.That(refused).IsNull().Because(Why(refused));
        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That((string?)await byStep!.actor.list.User.Context.Variable.GetValue("name")).IsEqualTo("x");
        await Assert.That((string?)await byLine!.actor.list.User.Context.Variable.GetValue("name")).IsEqualTo("x");
    }

    // an app lives in a folder on the disk: a url is refused by the app's birth, the one door that says why
    [Test]
    public async Task APathNotOnTheDisk_IsRefused_NotAFolder()
    {
        var context = Context;
        var start = new global::app.module.start(context)
        {
            Path = context.Ok<global::app.type.item.path.@this>(global::app.type.item.path.@this.Resolve("https://example.com/app", context)),
        };

        var made = await start.App();

        await Assert.That(made.Success).IsFalse();
        await Assert.That(made.Error!.Key).IsEqualTo("NotAFolder");
    }

    // the app it starts is a sub app of the actor that runs it: its lists are layers over that actor's app's, its
    // channels over that actor's
    [Test]
    public async Task TheAppItStarts_IsASubAppOfTheActorThatRunsIt()
    {
        var (app, error) = await global::PLang.Tests.Line.App(_folder, ["Start"]);
        await using var _ = app;

        await Assert.That(error).IsNull().Because(Why(error));
        await Assert.That(app!.Depth).IsEqualTo(Context.App.Depth + 1);
        await Assert.That(app.module.Named("app")!["start"]).IsNotNull().Because("app.start is the app module's action");
    }
}
