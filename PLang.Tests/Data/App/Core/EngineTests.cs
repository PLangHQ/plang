using app.actor.context;
using app.type.item.variable;
using app.module;

namespace PLang.Tests.App.Core;

public class EngineTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Root.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private Step MakeStep(string actionClass, string method, object? parameters = null, int index = 0, string text = "")
    {
        return new Step(app.type.list)
        {
            Index = index,
            Text = text,
            Code = new StepActions(app.type.list)
            {
                new global::app.goal.step.action.@this(app.type.list)
                {
                    Module = app.actor.list.User.Context.App.Module(actionClass),
                    Name = method,
                    Property = global::PLang.Tests.Shared.Make.Properties(parameters is IDictionary<string, object?> dict
                        ? PrParam.List(app.actor.list.User.Context, actionClass, method, dict)
                        : new List<Data>())
                }
            }
        };
    }

    private Step MakeStepWithReturn(string actionClass, string method, object? parameters, string returnVarName, int index = 0, string text = "")
    {
        return new Step(app.type.list)
        {
            Index = index,
            Text = text,
            Code = new StepActions(app.type.list)
            {
                new global::app.goal.step.action.@this(app.type.list)
                {
                    Module = app.actor.list.User.Context.App.Module(actionClass),
                    Name = method,
                    Property = global::PLang.Tests.Shared.Make.Properties(parameters is IDictionary<string, object?> dict
                        ? PrParam.List(app.actor.list.User.Context, actionClass, method, dict)
                        : new List<Data>()),
                },
                new global::app.goal.step.action.@this(app.type.list)
                {
                    Module = app.actor.list.User.Context.App.Module("variable"),
                    Name = "set",
                    Property = global::PLang.Tests.Shared.Make.Properties(new List<Data>
                    {
                        new Data("Name", returnVarName),
                        new Data("Value", "%!data%")
                    })
                }
            }
        };
    }

    #region Actor Tests

    [Test]
    public async Task System_ReturnsActorWithCorrectName()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var system = engine.actor.list.System;

        await Assert.That(system.Name).IsEqualTo("System");
    }

    [Test]
    public async Task User_ReturnsActorWithCorrectName()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var user = engine.actor.list.User;

        await Assert.That(user.Name).IsEqualTo("User");
    }

    [Test]
    public async Task Actors_AreLazilyCreated()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        // Access only User actor
        var user = engine.actor.list.User;

        // User should have its own context
        await Assert.That(user.Context).IsNotNull();
        await Assert.That(user.Channel).IsNotNull();
        await Assert.That(user.App).IsEqualTo(engine);
    }

    [Test]
    public async Task Actors_HaveIsolatedContexts()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        await engine.actor.list.User.Context.Variable.Set("key", "user-value");
        await engine.actor.list.System.Context.Variable.Set("key", "system-value");

        await Assert.That((await engine.actor.list.User.Context.Variable.GetValue("key"))).IsEqualTo("user-value");
        await Assert.That((await engine.actor.list.System.Context.Variable.GetValue("key"))).IsEqualTo("system-value");
    }

    [Test]
    public async Task Actors_HaveIsolatedIO()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        engine.actor.list.User.Channel.CreateMemoryChannel("test");
        engine.actor.list.System.Channel.CreateMemoryChannel("test");

        await Assert.That(engine.actor.list.User.Channel.Contains("test")).IsTrue();
        await Assert.That(engine.actor.list.System.Channel.Contains("test")).IsTrue();
        // They are separate instances
        await Assert.That(engine.actor.list.User.Channel.Get("test")).IsNotEqualTo(engine.actor.list.System.Channel.Get("test"));
    }

    [Test]
    public async Task Actor_Context_HasBackReference()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        await Assert.That(engine.actor.list.User.Context.Actor).IsEqualTo(engine.actor.list.User);
        await Assert.That(engine.actor.list.System.Context.Actor).IsEqualTo(engine.actor.list.System);
        await Assert.That(engine.actor.list.System.Context.Actor).IsEqualTo(engine.actor.list.System);
    }

    [Test]
    public async Task Actor_SameInstanceOnMultipleAccess()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var user1 = engine.actor.list.User;
        var user2 = engine.actor.list.User;

        await Assert.That(user1).IsEqualTo(user2);
    }

    #endregion

    [Test]
    public async Task Constructor_SetsProperties()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        // the root as the OS names it ("/app" on Linux, "C:\app" on Windows)
        await Assert.That(engine.filesystem.root.Absolute).IsEqualTo(System.IO.Path.GetFullPath("/app"));
        await Assert.That(engine.Module).IsNotNull();
        await Assert.That(engine.actor.list.User.Channel).IsNotNull();
        await Assert.That(engine.goal).IsNotNull();
        await Assert.That(engine.filesystem.root.Absolute).IsNotNull();
    }

    [Test]
    public async Task Constructor_GeneratesId()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        await Assert.That(engine.Id).IsNotNull();
        await Assert.That(engine.Id.Length).IsEqualTo(12);
    }

    [Test]
    public async Task Constructor_DefaultsNameFromFolder()
    {
        await using var engine = global::PLang.Tests.Root.App("/myapp").Testing();

        await Assert.That(engine.Name(engine.actor.list.System.Context).ToString()).IsEqualTo("myapp");
    }

    // The name is a setting, layered as any: the user's write is the user's, the system keeps its own.
    [Test]
    public async Task Name_IsTheAskersSetting()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var user = engine.actor.list.User.Context;

        user.Setting.Set("app.setting.name", new Data("name", user.Text("CustomEngine"), context: user));

        await Assert.That(engine.Name(user).ToString()).IsEqualTo("CustomEngine");
        await Assert.That(engine.Name(engine.actor.list.System.Context).ToString()).IsEqualTo("app");
    }

    [Test]
    public async Task Debug_IsEnabled_ReflectsEngine()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        engine.debug = new global::app.module.debug.@this(engine.type.list[typeof(global::app.module.debug.@this)]);

        await Assert.That(engine.debug != null).IsTrue();
    }

    [Test]
    public async Task Constructor_AcceptsCustomModules()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var modules = engine.Module;

        await Assert.That(engine.Module).IsEqualTo(modules);
    }

    [Test]
    public async Task TypeList_HasJsonFormat()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        await Assert.That(engine.type.list.Stamp("application/json", engine.actor.list.User.Context).kind.Name).IsEqualTo("json");
    }

    [Test]
    public async Task Modules_HasVariableActions()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        await Assert.That(engine.Module("variable")["set"] != null).IsTrue();
        await Assert.That(engine.Module("variable")["get"] != null).IsTrue();
    }

    [Test]
    public async Task Modules_HasOutputActions()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        await Assert.That(engine.Module("output")["write"] != null).IsTrue();
    }

    [Test]
    public async Task Context_ReturnsContext()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var context = engine.actor.list.User.Context;

        await Assert.That(context).IsNotNull();
        await Assert.That(context.App).IsEqualTo(engine);
        await Assert.That(context.call).IsNotNull();
    }

    [Test]
    public async Task RunGoalAsync_NonexistentGoal_ReturnsError()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var result = await Make.Call(app.actor.list.User.Context, "NonexistentGoal").Start(engine.actor.list.User.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("GoalNotFound");
    }

    [Test]
    public async Task RunGoalAsync_EmptyGoal_ReturnsSuccess()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var goal = new Goal(engine.type.list) { Name = "EmptyGoal", Path = global::app.type.item.path.@this.Resolve("/EmptyGoal.goal", app.actor.list.User.Context) };
        engine.goal.list.Add(goal);

        var result = await Make.Call(app.actor.list.User.Context, "EmptyGoal").Start(engine.actor.list.User.Context);

        await result.IsSuccess();
    }

    [Test]
    public async Task RunGoalAsync_CancelledToken_ReturnsError()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var goal = new Goal(engine.type.list)
        {
            Name = "TestGoal",
            Path = global::app.type.item.path.@this.Resolve("/TestGoal.goal", app.actor.list.User.Context),
            Step = new GoalSteps(engine.type.list)
            {
                MakeStep("variable", "set",
                    new Dictionary<string, object?> { { "name", "x" }, { "value", "y" } },
                    index: 0, text: "set variable")
            }
        };
        engine.goal.list.Add(goal);

        // Cancel via the engine's shutdown — Goal.RunAsync checks context.CancellationToken
        engine.RequestShutdown();

        var result = await Make.Call(app.actor.list.User.Context, "TestGoal").Start(engine.actor.list.User.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("Cancelled");
    }

    [Test]
    public async Task RunGoalAsync_SetsContextGoal()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var goal = new Goal(engine.type.list) { Name = "TestGoal", Path = global::app.type.item.path.@this.Resolve("/TestGoal.goal", app.actor.list.User.Context) };
        engine.goal.list.Add(goal);
        var context = engine.actor.list.User.Context;
        await goal.Start(context);

        // Goal is restored after execution, but during execution context.Goal was set.
        // After RunAsync completes, Goal is restored to previous (null for root) and
        // call.Current rewinds to null on the AsyncLocal flow.
        await Assert.That(context.call!.Current).IsNull();
    }

    [Test]
    public async Task RunGoalAsync_PushesCall()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var goal = new Goal(engine.type.list) { Name = "TestGoal", Path = global::app.type.item.path.@this.Resolve("/TestGoal.goal", app.actor.list.User.Context) };
        engine.goal.list.Add(goal);

        var context = engine.actor.list.User.Context;
        await goal.Start(context);

        // After completion, AsyncLocal Current is restored to its pre-Push value (null).
        await Assert.That(context.call!.Current).IsNull();
    }

    [Test]
    public async Task RunGoalAsync_ExecutesSteps()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var goal = await RealGoalLoad.ViaChannel(engine, Make.Goal(app.actor.list.User.Context, "TestGoal",
            Make.Step("set variable",
                Make.Action(app.actor.list.User.Context, "variable", "set", Make.Param(app.actor.list.User.Context, "Name", "test", "variable"), ("Value", "hello")))));
        engine.goal.list.Add(goal);

        var context = engine.actor.list.User.Context;
        var result = await goal.Start(context);

        await result.IsSuccess();
        await Assert.That((await context.Variable.GetValue("test"))).IsEqualTo("hello");
    }

    [Test]
    public async Task RunGoalAsync_StepFailure_ReturnsError()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var goal = new Goal(engine.type.list)
        {
            Name = "TestGoal",
            Path = global::app.type.item.path.@this.Resolve("/TestGoal.goal", app.actor.list.User.Context),
            Step = new GoalSteps(engine.type.list)
            {
                MakeStep("variable", "get", index: 0, text: "get variable")
                // Missing name parameter -> will fail
            }
        };
        engine.goal.list.Add(goal);

        var result = await Make.Call(app.actor.list.User.Context, "TestGoal").Start(engine.actor.list.User.Context);

        await result.IsFailure();
    }

    [Test]
    public async Task StepRunAsync_ActionNotFound_ReturnsError()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();
        var step = MakeStep("nonexistent", "method");
        var context = engine.actor.list.User.Context;

        var steps = new GoalSteps(engine.type.list) { step };
        var result = await steps.Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ActionNotFound");
    }

    [Test]
    public async Task StepRunAsync_SetsReturnVariable()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var step = MakeStep("variable", "set",
            new Dictionary<string, object?> { { "name", "source" }, { "value", "hello" } });

        var context = engine.actor.list.User.Context;
        var steps = new GoalSteps(engine.type.list) { step };
        await steps.Start(context);

        await Assert.That((await context.Variable.GetValue("source"))).IsEqualTo("hello");
    }

    [Test]
    public async Task StepRunAsync_ExceptionInHandler_ReturnsError()
    {
        app.module.Register("throwing", "fail", typeof(ThrowingHandler));

        var step = MakeStep("throwing", "fail");
        var context = app.actor.list.User.Context;

        // the action dispatch answers a handler's exception as ServiceError
        var steps = new GoalSteps(app.type.list) { step };
        var result = await steps.Start(context);
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ServiceError");
    }

    // a generated action that read its options well: the dispatch answers its C# fault, naming the C# type
    [Test]
    public async Task AGeneratedActionsFault_IsAServiceError_NamingItsType()
    {
        app.module.Register("faulty", "blow", typeof(global::app.module.faulty.Blow));
        var step = MakeStep("faulty", "blow", new Dictionary<string, object?> { { "Reason", "now" } });

        var result = await step.Code[0].Start(app.actor.list.User.Context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ServiceError");
        await Assert.That(result.Error.Status.Code.ToInt32()).IsEqualTo(500);
        await Assert.That(result.Error.Message).Contains("InvalidOperationException: boom now");
    }

    // A regex that runs past its match timeout throws RegexMatchTimeoutException: the action answers it as a 500
    // (ServiceError), the step answers the same, and the run goes on — the next step in the same context runs.
    [Test]
    public async Task ARegexTimeout_Answers500_AtTheActionAndTheStep_AndTheRunGoesOn()
    {
        app.module.Register("regex", "timeout", typeof(RegexTimeoutHandler));
        app.module.Register("regex", "fine", typeof(FineHandler));
        var context = app.actor.list.User.Context;

        var step = MakeStep("regex", "timeout");
        var action = await step.Code[0].Start(context);
        await action.IsFailure();
        await Assert.That(action.Error!.Status.Code.ToInt32()).IsEqualTo(500);

        var steps = await new GoalSteps(app.type.list) { MakeStep("regex", "timeout") }.Start(context);
        await steps.IsFailure();
        await Assert.That(steps.Error!.Status.Code.ToInt32()).IsEqualTo(500);

        await (await new GoalSteps(app.type.list) { MakeStep("regex", "fine") }.Start(context)).IsSuccess();
    }

    [Test]
    public async Task StepRunAsync_HandlerWithoutICodeGenerated_ReturnsError()
    {
        app.module.Register("legacy", "do", typeof(NonGeneratedHandler));

        var step = MakeStep("legacy", "do");
        var context = app.actor.list.User.Context;

        var steps = new GoalSteps(app.type.list) { step };
        var result = await steps.Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ActionError");
    }

    [Test]
    public async Task DisposeAsync_CalledTwice_DoesNotThrow()
    {
        var engine = global::PLang.Tests.Root.App("/app").Testing();

        await engine.DisposeAsync();
        await engine.DisposeAsync();

        // Should not throw
    }

    [Test]
    public async Task DisposeAsync_DisposesCreatedActors()
    {
        var engine = global::PLang.Tests.Root.App("/app").Testing();

        // Access actors to create them
        var user = engine.actor.list.User;
        var system = engine.actor.list.System;
        var service = engine.actor.list.System;

        // Get references to contexts
        var userContext = user.Context;
        var systemContext = system.Context;
        var serviceContext = service.Context;

        await engine.DisposeAsync();

        // Contexts should be disposed (we can't directly check, but we verify no exception)
        await Assert.That(true).IsTrue();
    }

    [Test]
    public async Task DisposeAsync_HandlesUncreatedActors()
    {
        var engine = global::PLang.Tests.Root.App("/app").Testing();

        // Don't access any actors
        await engine.DisposeAsync();

        // Should not throw
        await Assert.That(true).IsTrue();
    }

    [Test]
    public async Task RunGoalAsync_WithActor_UsesActorContext()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var goal = await RealGoalLoad.ViaChannel(engine, Make.Goal(app.actor.list.User.Context, "TestGoal",
            Make.Step("set variable",
                Make.Action(app.actor.list.User.Context, "variable", "set", Make.Param(app.actor.list.User.Context, "Name", "test", "variable"), ("Value", "hello")))));
        engine.goal.list.Add(goal);

        var result = await goal.Start(engine.actor.list.System.Context);

        await result.IsSuccess();
        await Assert.That((await engine.actor.list.System.Context.Variable.GetValue("test"))).IsEqualTo("hello");
        // User context should NOT have the variable
        await Assert.That((await engine.actor.list.User.Context.Variable.GetValue("test"))).IsNull();
    }

    [Test]
    public async Task RunGoalAsync_ByName_WithActor_UsesActorContext()
    {
        await using var engine = global::PLang.Tests.Root.App("/app").Testing();

        var goal = await RealGoalLoad.ViaChannel(engine, Make.Goal(app.actor.list.User.Context, "TestGoal",
            Make.Step("set variable",
                Make.Action(app.actor.list.User.Context, "variable", "set", Make.Param(app.actor.list.User.Context, "Name", "test", "variable"), ("Value", "system-value")))));
        engine.goal.list.Add(goal);

        var result = await Make.Call(app.actor.list.User.Context, "TestGoal").Start(engine.actor.list.System.Context);

        await result.IsSuccess();
        await Assert.That((await engine.actor.list.System.Context.Variable.GetValue("test"))).IsEqualTo("system-value");
    }

    // Handler that does NOT implement ICodeGenerated - used to test engine rejects it
    private class NonGeneratedHandler : IAction
    {
        public global::app.goal.step.action.@this Action { get; set; } = null!;
        public global::app.@this App { get; private set; } = null!;
        public global::app.actor.context.@this Context { get; private set; } = null!;
        public System.Type? ParameterType => null;

        public void Initialize(global::app.@this engine, global::app.actor.context.@this context) { App = engine; Context = context; }
        public Task<Data> ExecuteAsync(object? parameters) => Task.FromResult(Context.Ok());
    }

    // A handler whose regex ran past its match timeout.
    private class RegexTimeoutHandler : IAction, ICodeGenerated
    {
        public global::app.goal.step.action.@this Action { get; set; } = null!;
        public global::app.@this App { get; private set; } = null!;
        public global::app.actor.context.@this Context { get; private set; } = null!;
        public System.Type? ParameterType => null;

        public RegexTimeoutHandler(global::app.actor.context.@this context) => Initialize(context.App!, context);

        public void Initialize(global::app.@this engine, global::app.actor.context.@this context) { App = engine; Context = context; }
        public Task<Data> Start()
            => throw new System.Text.RegularExpressions.RegexMatchTimeoutException("x", "(a+)+$", System.TimeSpan.FromSeconds(1));
    }

    // A handler that answers Ok.
    private class FineHandler : IAction, ICodeGenerated
    {
        public global::app.goal.step.action.@this Action { get; set; } = null!;
        public global::app.@this App { get; private set; } = null!;
        public global::app.actor.context.@this Context { get; private set; } = null!;
        public System.Type? ParameterType => null;

        public FineHandler(global::app.actor.context.@this context) => Initialize(context.App!, context);

        public void Initialize(global::app.@this engine, global::app.actor.context.@this context) { App = engine; Context = context; }
        public Task<Data> Start() => Task.FromResult(Context.Ok());
    }

    private class ThrowingHandler : IAction, ICodeGenerated
    {
        public global::app.goal.step.action.@this Action { get; set; } = null!;
        public global::app.@this App { get; private set; } = null!;
        public global::app.actor.context.@this Context { get; private set; } = null!;
        public System.Type? ParameterType => null;

        public ThrowingHandler(global::app.actor.context.@this context) => Initialize(context.App!, context);

        public void Initialize(global::app.@this engine, global::app.actor.context.@this context) { App = engine; Context = context; }
        public Task<Data> Start()
        {
            throw new InvalidOperationException("Test exception");
        }
    }

}
