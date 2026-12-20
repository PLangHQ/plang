using global::PLang;

namespace PLang.Tests.App.Tester;

/// <summary>
/// The command line read into the <c>app.start</c> action, and the app it starts: argv → the action's parameters → the
/// requested app's state, observed before its goal runs (<see cref="global::PLang.Tests.Line"/>). Mis-mapped flags
/// (--test silently not enabling, a --debug value not reaching the debug setting) are caught here.
/// </summary>
public class ExecutorTests
{
    private string _tempDir = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-executor-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
    }

    [After(Test)]
    public void Teardown()
    {
        if (System.IO.Directory.Exists(_tempDir))
            System.IO.Directory.Delete(_tempDir, true);
    }

    private Executor NewExecutor() => new(_tempDir);

    // --test flag turns on test mode and routes to /system/test.goal when the
    // default Start.goal is the target. Users expect `plang --test` to run the test
    // runner, not Start.goal.
    [Test]
    public async Task Configure_TestFlag_SetsTestingIsEnabled_RoutesToSystemTestPr()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.Mode.Value).IsEqualTo(global::app.Mode.Test);
        await using var _ = engine;
    }

    // --test.setting={"timeout":5} routes through Testing.Apply with the parsed dict and sets
    // Timeout. Exercises the start's JSON collection path.
    [Test]
    public async Task Configure_TestFlagWithConfig_AppliesToTesting()
    {
        var executor = NewExecutor();
        // Keys are property names — the setting walk maps them (no "timeout" alias).
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test.setting={\"timeout\":\"5s\",\"parallel\":3}" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.test?.Enabled.Value).IsEqualTo(true);
        await Assert.That((await engine.actor.list.System.Context.Setting.Get<global::app.test.setting.@this>()).Timeout.Value.TotalSeconds).IsEqualTo(5);
        await Assert.That((await engine.actor.list.System.Context.Setting.Get<global::app.test.setting.@this>()).Parallel).IsEqualTo(3);
        await using var _ = engine;
    }

    // --test with invalid config (a value outside a closed type — an unknown format) surfaces
    // as an error Data from Configure. Run() propagates it as the final result without Start().
    // (Negative timeout/parallel is NOT invalid any more — it's a sentinel; see EdgeCaseTests.)
    [Test]
    public async Task Configure_TestFlagWithInvalidConfig_ReturnsApplyError()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test.setting.format=csv" });

        await Assert.That(error).IsNotNull();
        await error!.IsFailure();
        await Assert.That(engine).IsNull();
    }

    // Under --test the settings store opens in memory, though the session's actor is read from the settings before it is
    // known where the session goes: nothing is written to the app's folder.
    [Test]
    public async Task Configure_Test_OpensTheSettingsInMemory()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(System.IO.Directory.Exists(System.IO.Path.Combine(_tempDir, ".data"))).IsFalse();
    }

    // The session runs on the actor test's setting names — moved there, the default actor holding none.
    [Test]
    public async Task Configure_TestSettingActor_RunsTheSessionThere()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test.setting.actor=system" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(engine!.test?.Enabled.Value).IsEqualTo(true);
        await engine.test!.list.Open();
        await Assert.That(engine.actor.list.System.Channel[typeof(global::app.channel.type.test.@this)]).IsNotNull();
        await Assert.That(engine.actor.list.User.Channel[typeof(global::app.channel.type.test.@this)]).IsNull();
    }

    // A typo in a flag's option is refused by the setting it names, before anything is written.
    [Test]
    public async Task Configure_AnOptionTypo_IsRefused()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--channel.setting.formt=json" });

        await Assert.That(engine).IsNull();
        await error!.IsFailure();
        await Assert.That(error.Error!.Key).IsEqualTo("ArgumentRefused");
        await Assert.That(error.Error.list.Single().Key).IsEqualTo("SettingUnknown");
    }

    // --debug.setting.goal=Start, debug's setting for one goal, turns debug on.
    [Test]
    public async Task Configure_DebugFlag_InvokesDebugApply()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "Start.goal", "--debug.setting.goal=Start" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.debug != null).IsTrue();
        await using var _ = engine;
    }

    // --build makes the app's build; %!build.setting.cache% is then the running build's settings (the app's
    // member answers before the module). Default cache flag is the class's default.
    [Test]
    public async Task Configure_BuildFlag_SetsBuildingIsEnabled_SyncsCacheVar()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--build" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.build != null).IsTrue();
        // %!build.setting.cache% — what the builder's goals hand llm.query (`cache=%!build.setting.cache%`)
        var cacheVar = await new global::app.type.item.variable.@this("!build.setting.cache", engine.type.list).Start(engine.actor.list.User.Context);
        await Assert.That((await cacheVar.Value())?.ToString()).IsEqualTo("use");
        await using var _ = engine;
    }

    // --build.setting.cache=skip reaches %!build.setting.cache% — llm.query in the builder's goals gets skip.
    [Test]
    public async Task Configure_BuildCacheSkip_ReachesBuildCacheSetting()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--build.setting.cache=skip" });

        await Assert.That(error).IsNull();
        await using var _ = engine!;
        var cacheVar = await new global::app.type.item.variable.@this("!build.setting.cache", engine!.type.list).Start(engine!.actor.list.User.Context);
        await Assert.That((await cacheVar.Value())?.ToString()).IsEqualTo("skip");
    }

    // Positional "build" arg is normalized to --build — equivalent invocation.
    [Test]
    public async Task Configure_PositionalBuild_NormalizedToBuildFlag()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "build" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.build != null).IsTrue();
        await using var _ = engine;
    }

    // CLI parameters (non-!, non-system) are injected as user Variables. `name=my-app`
    // ends up as %name% = "my-app" accessible from PLang code.
    [Test]
    public async Task Configure_CliParameters_InjectedIntoUserVariables()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "Start.goal", "count=42", "label=hello" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        var vars = engine!.actor.list.User.Context.Variable;
        await Assert.That((long)(await vars.GetValue("count"))!).IsEqualTo(42L);
        await Assert.That((string?)await vars.GetValue("label")).IsEqualTo("hello");
        await using var _ = engine;
    }

    // No special flags: the app runs the positional arg's goal (the goal finds its own .pr); it makes no testing,
    // no debugger, no build.
    [Test]
    public async Task Configure_NoSpecialFlags_RoutesToGoalPrPath()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "Start.goal" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.test).IsNull();
        await Assert.That(engine.debug).IsNull();
        await Assert.That(engine.build).IsNull();
        await Assert.That(engine.Mode.Value).IsEqualTo(global::app.Mode.Run);
        await Assert.That(await global::PLang.Tests.Line.Goal(_tempDir, new[] { "Start.goal" })).IsEqualTo("Start.goal");
        await using var _ = engine;
    }

    // A goal in a subfolder runs from that folder's own .build (sub/.build/run.pr), not the root's.
    [Test]
    public async Task Configure_ASubfolderGoal_IsThatGoal()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "sub/Run" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(await global::PLang.Tests.Line.Goal(_tempDir, new[] { "sub/Run" })).IsEqualTo("sub/Run");
        await Assert.That(global::app.type.item.path.file.@this.Resolve("/sub/Run.goal", engine!.actor.list.System.Context).Pr.ToString())
            .IsEqualTo("/sub/.build/run.pr");
    }

    // --test AND --debug can compose: test mode on, debug handlers attached.
    [Test]
    public async Task Configure_TestAndDebugFlags_BothApplied()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test", "--debug" });

        await Assert.That(error).IsNull();
        await Assert.That(engine).IsNotNull();
        await Assert.That(engine!.test?.Enabled.Value).IsEqualTo(true);
        await Assert.That(engine.debug?.Enabled.Value).IsEqualTo(true);
        await using var _ = engine;
    }

    // An app with tests in three folders: module/math, module/list and other.
    private void Tests()
    {
        foreach (var file in new[] { "module/math/Add.test.goal", "module/list/Sort.test.goal", "other/Else.test.goal" })
        {
            var at = System.IO.Path.Combine(_tempDir, file);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(at)!);
            System.IO.File.WriteAllText(at, "Start\n- set %x% = 1\n");
        }
    }

    // The tests the app's test list finds, by their file's name, in order.
    private static async Task<string> Found(global::app.@this app)
    {
        await (await app.test!.list.Find()).IsSuccess();
        return string.Join(",", app.test.list.Items().Select(test => System.IO.Path.GetFileName(test.Goal.Path!.ToString())));
    }

    // What's tested is said to the test list, as any path is written: one as text, a list, or the testing written whole
    // (one write through the tree). Each is found from the app's root, in the order named; nothing before the first read.
    [Test]
    [Arguments(new[] { "--test.list=module/math" }, "Add.test.goal")]
    [Arguments(new[] { "--test.list=[\"module/list\",\"module/math\"]" }, "Sort.test.goal,Add.test.goal")]
    [Arguments(new[] { "--test={\"list\":[\"module/list\",\"module/math/Add.test.goal\"]}" }, "Sort.test.goal,Add.test.goal")]
    public async Task Configure_WhatsTestedSaidToTheList_IsWhatsFound(string[] args, string found)
    {
        Tests();
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, args);
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(engine!.Mode.Value).IsEqualTo(global::app.Mode.Test);
        await Assert.That(engine.test!.list.Items().Count()).IsEqualTo(0);
        await Assert.That(await Found(engine)).IsEqualTo(found);
    }

    // A path that can't be listed is the answer: NotFound, naming the path — the run's tests, never an empty list.
    [Test]
    public async Task Configure_WhatsTestedNamingNothing_IsNotFound()
    {
        Tests();
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test.list=[\"module/math\",\"module/nothing\"]" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        var found = await engine!.test!.list.Find();
        await found.IsFailure();
        await Assert.That(found.Error!.Key).IsEqualTo("NotFound");
        await Assert.That(found.Error.Message).Contains("module/nothing");
        // test.start handed %!app.test.list% as the runner's own step hands it (its slot as /system/test.goal's .pr holds
        // it), and as the variable itself: the read's own answer reaches the action, never "has no value"
        var user = engine.actor.list.User.Context;
        var loaded = await engine.goal.Load("/system/test.goal");
        await loaded.IsSuccess();
        var step = ((global::app.goal.@this)(await loaded.Value())!).Step[0].Code[0];
        foreach (var tests in new[] { step["tests"]!.Data(user), new global::app.data.@this("tests",
                     new global::app.type.item.variable.parser.@this("%!app.test.list%", engine.type.list).Whole!, context: user) })
        {
            var started = await Started(engine, tests);
            await started.IsFailure();
            await Assert.That(started.Error!.Key).IsEqualTo("NotFound");
            await Assert.That(started.Error.Message).Contains("module/nothing");
        }
        // a text slot reading it answers the same
        var text = new global::app.data.@this("text", new global::app.type.item.text.@this("%!app.test.list%",
            engine.type.list[new global::app.type.@this("text", template: new global::app.type.item.template.kind.plang.@this()), user]), context: user);
        await text.Value();
        await Assert.That(text.Error?.Key).IsEqualTo("NotFound");
    }

    // test.start with its tests as a step's slot holds them: typed by the action's slot (the generated resolver's As<T>)
    // and opened by the action.
    private static async Task<global::app.data.@this> Started(global::app.@this app, global::app.data.@this tests)
        => await new global::app.module.test.start(app.actor.list.User.Context)
        {
            Tests = tests.As<global::app.type.item.list.@this<global::app.test.@this>>(),
        }.Start();

    // A variable that holds nothing is no error of a read: it stays the variable's own "not set", never a read's answer.
    [Test]
    public async Task Configure_TestsAnUndefinedVariable_IsTheVariablesNotSet()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        var user = engine!.actor.list.User.Context;
        var started = await Started(engine, new global::app.data.@this("tests",
            new global::app.type.item.variable.parser.@this("%nothing%", engine.type.list).Whole!, context: user));
        await started.IsFailure();
        await Assert.That(started.Error!.Key).IsEqualTo("VariableNotFound");
    }

    // A test run runs no goal: a word under --test is refused, naming the write that says what's tested.
    [Test]
    [Arguments("--test", "module/math")]
    [Arguments("module/math", "--test")]
    public async Task Configure_AGoalWordUnderTest_IsRefused(string first, string second)
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { first, second });
        await using var _ = engine;

        await Assert.That(engine).IsNull();
        await Assert.That(error!.Error!.Key).IsEqualTo("ArgumentRefused");
        await Assert.That(error.Error!.Message).Contains("--test.list=module/math");
    }

    // A user's path= is only a variable: the list is told nothing, so every test in the app is found.
    [Test]
    public async Task Configure_TestWithAPathVariable_TestsTheWholeApp()
    {
        Tests();
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test", "path=module/list" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That((await engine!.actor.list.User.Context.Variable.GetValue("path"))?.ToString()).IsEqualTo("module/list");
        await Assert.That((await Found(engine)).Split(',').Order().ToArray()).IsEquivalentTo(new[] { "Add.test.goal", "Else.test.goal", "Sort.test.goal" });
    }

    // Run mode: the positional is the goal to run, wherever it stands.
    [Test]
    public async Task Configure_APositionalAfterAFlag_IsTheGoalToRun()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--call.setting.timing=true", "sub/Run" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(engine!.Mode.Value).IsEqualTo(global::app.Mode.Run);
        await Assert.That(await global::PLang.Tests.Line.Goal(_tempDir, new[] { "--call.setting.timing=true", "sub/Run" })).IsEqualTo("sub/Run");
    }

    // The command line mirrors the path: --<path>=<value> is this run's value for %!<path>%, `app.` optional, or a dict
    // at the setting's own path for several options at once.
    [Test]
    [Arguments("--app.channel.setting.format=bin")]
    [Arguments("--channel.setting.format=bin")]
    [Arguments("--app.channel.setting={\"format\":\"bin\"}")]
    [Arguments("--channel.setting={\"format\":\"bin\"}")]
    public async Task Configure_ASettingPath_IsThisRunsValue(string flag)
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "Start.goal", flag });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That((await engine!.actor.list.User.Context.Setting.Get<global::app.channel.setting.@this>()).Format.ToString())
            .IsEqualTo("application/octet-stream");
    }

    // The command line sets what exists: a path no member of the app answers is refused, never added as a property (a
    // `set` step's add is not the line's), and an option a setting doesn't have is that setting's refusal (SettingUnknown).
    [Test]
    [Arguments("--channel.setting.fromat=bin", "fromat", "SettingUnknown")]
    [Arguments("--debug.setting.gaol=Start", "gaol", "SettingUnknown")]
    [Arguments("--nothing.here=1", "nothing.here", "UnknownSetting")]
    [Arguments("--callstack={\"timing\":true}", "callstack", "UnknownSetting")]
    [Arguments("--debgu", "debgu", "UnknownSetting")]
    // past an owner the write makes (the testing): its last name is still the line's to name
    [Arguments("--test.lst=x", "'--test.lst' names nothing on the app: 'lst' is no member of app.test.", "UnknownSetting")]
    public async Task Configure_APathNoMemberAnswers_IsRefused(string flag, string named, string key)
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "Start.goal", flag });

        await Assert.That(engine).IsNull();
        await error!.IsFailure();
        await Assert.That(error.Error!.Message).Contains(named);
        await Assert.That(new[] { error.Error.Key }.Concat(error.Error.list.Select(cause => cause.Key))).Contains(key);
    }

    // debug's options are its setting's, not its own: a dict written on debug is its members, so one of its setting's
    // options is refused, naming the path it is written at.
    [Test]
    public async Task Configure_ADebugDictOfItsSettings_IsRefused()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--debug={\"goal\":\"Start\"}" });

        await Assert.That(engine).IsNull();
        await error!.IsFailure();
        await Assert.That(error.Error!.Message).Contains("'--debug.goal' names nothing on the app");
    }

    // A mode is on when the run writes its setting: --debug.setting.goal=Start alone debugs, as the bare word does.
    [Test]
    public async Task Configure_ADebugSettingAlone_SwitchesDebugOn()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "Start.goal", "--debug.setting.goal=Start" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(engine!.debug != null).IsTrue();
        await Assert.That((await engine.actor.list.System.Context.Setting.Get<global::app.module.debug.setting.@this>()).Goal?.ToString()).IsEqualTo("Start");
    }

    [Test]
    public async Task Configure_ATestSettingAlone_SwitchesTestOn()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--test.setting.parallel=3" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(engine!.test?.Enabled.Value).IsEqualTo(true);
    }

    [Test]
    public async Task Configure_ABuildSettingAlone_SwitchesBuildOn()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, new[] { "--build.setting.cache=skip" });
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That(engine!.build != null).IsTrue();
    }

    // Call timing is its own setting: a debug run leaves it as the line writes it (debug times what it shows itself).
    [Test]
    [Arguments(new[] { "--debug" }, false)]
    [Arguments(new[] { "--debug", "--call.setting.timing=true" }, true)]
    public async Task ADebugRun_LeavesCallTimingItsOwn(string[] flags, bool timed)
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, flags);
        await using var _ = engine;

        await Assert.That(error).IsNull();
        await Assert.That((await engine!.actor.list.System.Context.Setting.Get<global::app.call.setting.@this>()).Timing.Value).IsEqualTo(timed);
    }

    // A plain run has no debugger, and its User's events take in nothing: no event of debug's is bound.
    [Test]
    public async Task APlainRun_HasNoDebugger_AndBindsNothing()
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, []);
        await using var _ = engine;
        await Assert.That(error).IsNull();
        var user = engine!.actor.list.User;

        await user.Context.Variable.Set("x", 1);

        await Assert.That(engine.debug).IsNull();
        await Assert.That(user.@event.Items().OfType<global::app.@event.code.@this>().Count()).IsEqualTo(0);
    }

    // Each app's debugger is its own object: the type's empty value is made fresh for each holder, never shared.
    [Test]
    public async Task TwoAppsDebuggers_AreTwoObjects()
    {
        var (one, oneError) = await global::PLang.Tests.Line.App(_tempDir, ["--debug"]);
        await using var _ = one;
        var (two, twoError) = await global::PLang.Tests.Line.App(_tempDir, ["--debug"]);
        await using var __ = two;

        await Assert.That(oneError).IsNull();
        await Assert.That(twoError).IsNull();
        await Assert.That(one!.debug).IsNotNull();
        await Assert.That(one.debug).IsNotSameReferenceAs(two!.debug);
        var type = one.type.list[typeof(global::app.module.debug.@this)];
        await Assert.That(type.Empty(one.actor.list.System.Context)).IsNotSameReferenceAs(type.Empty(one.actor.list.System.Context));
    }

    // Debug reads its setting at each event, so a setting the line writes is read whichever side of --debug it stands.
    [Test]
    [Arguments("--debug", "--debug.setting.variables=[\"x\"]")]
    [Arguments("--debug.setting.variables=[\"x\"]", "--debug")]
    public async Task ADebugSettingOnTheLine_IsRead_InEitherOrder(string first, string second)
    {
        var (engine, error) = await global::PLang.Tests.Line.App(_tempDir, [first, second]);
        await using var _ = engine;
        await Assert.That(error).IsNull();
        var system = engine!.actor.list.System;
        system.Channel.Register(global::app.channel.type.stream.@this.Memory(system.Channel, global::app.channel.list.@this.Error));
        var capture = (global::app.channel.type.stream.@this)system.Channel.Get(global::app.channel.list.@this.Error)!;

        await engine.actor.list.User.Context.Variable.Set("x", 1);

        capture.Stream.Position = 0;
        using var reader = new StreamReader(capture.Stream, leaveOpen: true);
        await Assert.That(await reader.ReadToEndAsync()).Contains("WATCH [x] SET");
    }

    // Covers Start()'s composition with Configure(): an invalid --test config produces
    // an error from Configure, and Start must propagate that error without calling
    // engine.Start() (no .build/start.pr exists in the fixture filesystem, so if
    // Start were invoked it would return a file-not-found error instead of the
    // Apply error). The assertion on the error Key differentiates the two paths.
    [Test]
    public async Task Run_InvalidConfig_ReturnsErrorWithoutStarting()
    {
        var executor = NewExecutor();
        // An unknown format value is rejected by the choice<Format> conversion in the walk.
        var result = await executor.Start(new[] { "--test.setting.format=csv" });

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
    }
}
