namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// The never-set rule's tests: a program's steps, written in formal, read as a goal's and run. What comes out is the
/// step's error, what the output channel got, and what the program did (a file, a request).
/// </summary>
public abstract class NeverSetFixture : System.IAsyncDisposable
{
    protected readonly string Dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-never-" + System.Guid.NewGuid().ToString("N")[..10]);
    protected global::app.@this App { get; private set; }
    private CapturedOutput? _output;

    /// <summary>The test's app made a root of its own: what asks its user (a file outside the app) is then asked of
    /// this app, not of the parent every test shares. Before anything is run.</summary>
    protected async Task Rooted()
    {
        await App.DisposeAsync();
        App = global::PLang.Tests.Root.App(Dir).Testing();
    }

    /// <summary>The app made one test's own, as a test run makes it, so the apps inside it on this folder open its
    /// stores. Before anything is run.</summary>
    protected async Task AsOneTest()
    {
        await App.DisposeAsync();
        App = await global::PLang.Tests.Parent.App(Dir).OneTest();
    }

    /// <summary>From here the test runs in another app inside this one, on the same folder: one that has read and held
    /// nothing. The first one stays open (their store is one) until the test ends.</summary>
    protected void Another()
    {
        _first ??= App;
        App = _first.actor.list.User.Sub(Dir);
    }

    private global::app.@this? _first;

    /// <summary><paramref name="work"/> run in a sub app of the test's app, which has ended when this answers. Only a weak
    /// reference to it comes out.</summary>
    protected async Task<System.WeakReference> InAnEndedSubApp(System.Func<Task> work)
    {
        var first = App;
        var sub = first.actor.list.User.Sub(Dir);
        App = sub;
        try { await work(); }
        finally { App = first; }
        await sub.DisposeAsync();
        return new System.WeakReference(sub);
    }

    protected NeverSetFixture()
    {
        System.IO.Directory.CreateDirectory(Dir);
        App = global::PLang.Tests.Parent.App(Dir).Testing();
    }

    protected global::app.actor.context.@this Ctx => App.actor.list.User.Context;

    /// <summary>What the output channel got since the first ask.</summary>
    protected string Output => (_output ??= new CapturedOutput(App)).Text;

    protected void Listen() => _ = Output;

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await App.DisposeAsync();
        if (_first != null) await _first.DisposeAsync();
        if (System.IO.Directory.Exists(Dir)) System.IO.Directory.Delete(Dir, true);
    }

    /// <summary>A goal named <paramref name="name"/> of the formal <paramref name="steps"/> (a step may hold several
    /// actions and their clauses), read as the runtime reads one from a .pr, and held by the app.</summary>
    protected async Task<global::app.goal.@this> Goal(string name, params string[] steps)
    {
        var goal = await Unheld(name, steps);
        App.goal.list.Add(goal);
        return goal;
    }

    /// <summary>As <see cref="Goal"/>, and held by nobody: the app has it once it is read from its file.</summary>
    protected async Task<global::app.goal.@this> Unheld(string name, params string[] steps)
    {
        var made = new List<Make.StepDef>();
        foreach (var formal in steps)
        {
            var step = new global::app.goal.step.@this(App.type.list) { Text = formal };
            var read = await new global::app.goal.step.action.formal.Reader(step, App.module).Read(formal, Ctx);
            if (!read.Success) throw new System.InvalidOperationException($"'{formal}' does not read: {read.Error!.Message}");
            var actions = (global::app.goal.step.action.list.@this)read.Peek();
            made.Add(Make.Step(formal, actions.Items(Ctx).Select(row => (global::app.goal.step.action.@this)row.Peek()).ToArray()));
        }
        return await RealGoalLoad.ViaChannel(App, Make.Goal(Ctx, name, $"/{name}.goal", made.ToArray()));
    }

    protected async Task<global::app.data.@this> Run(params string[] steps)
        => await (await Goal("Start", steps)).Start(Ctx);

    /// <summary>The step stopped on a variable never set, naming it as written.</summary>
    protected static async Task Stops(global::app.data.@this result, string variable)
    {
        await Assert.That(result.Success).IsFalse().Because($"the step should stop on {variable}");
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotFound").Because(result.Error.Message);
        await Assert.That(result.Error.Message).Contains(variable);
    }

    protected async Task<bool> IsSet(string name) => (await Ctx.Variable.Get(name)).IsInitialized;

    protected async Task<string?> Held(string name) => (await (await Ctx.Variable.Get(name)).Value())?.ToString();

    protected static string Why(global::app.data.@this? result)
        => result?.Error is { } error ? $"{error.Key}: {error.Message}" : "";
}
