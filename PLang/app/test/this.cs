using System.Diagnostics;
using app.Attributes;
using app.error;

namespace app.test;

/// <summary>
/// One test — a <c>*.test.goal</c> file across its whole lifecycle. Born at
/// discovery (test.discover) carrying identity + discovery status; it runs itself
/// (<see cref="Start"/>) and holds its outcome (Status, Stdout, Timings, Error,
/// Duration). There is no separate execution record — the test IS its own run. Fields are plang values marked <c>[Out]</c>, so the test
/// rides the wire directly (the report serializes it — no hand-mapped shape).
/// </summary>
[global::app.Attributes.PlangType("test")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>,
    global::app.type.item.IMatch<@this>, global::app.type.item.ICurrent<@this>, global::app.type.item.ILoad<@this>,
    global::app.type.item.IList<@this, list.@this>
{
    private Stopwatch? _stopwatch;

    /// <summary>A key names this test by its goal's address — every test goal is named Start, so the
    /// address is what tells them apart.</summary>
    public async System.Threading.Tasks.ValueTask<@this?> Match(string key)
        => await Goal.Match(key) != null ? this : null;

    /// <summary>The test the asker's actor is running — the one its open session holds; null outside a test.</summary>
    public static @this? Current(global::app.actor.context.@this context)
        => (context.Actor?.Channel[typeof(global::app.channel.type.test.@this)] as global::app.channel.type.test.@this)?.Test;

    /// <summary>The run's tests.</summary>
    public static list.@this List(global::app.@this app) => new(app);

    /// <summary>A test, born holding its type and its tag and timing lists from <paramref name="types"/>, the app's
    /// type list (read at birth, never kept).</summary>
    public @this(global::app.type.list.@this types) : base(types[typeof(@this)])
    {
        Tags = new global::app.type.item.list.@this<global::app.type.item.tag.@this>(
            types[typeof(global::app.type.item.list.@this<global::app.type.item.tag.@this>)]);
        _timings = new global::app.type.item.list.@this<global::app.test.timing.@this>(
            types[typeof(global::app.type.item.list.@this<global::app.test.timing.@this>)]);
    }

    /// <summary>
    /// The test <paramref name="goal"/> is, as a run will take it. It reaches its goal and every goal its calls
    /// reach, as they are now (<see cref="Reach"/>); its tags are the goal's own (<c>goal.Tag</c>, stamped at
    /// build) and the capabilities every action it reaches requires. A goal tagged <c>skip</c> is Skipped; a test
    /// test's setting leaves out is Skipped with the setting's reason; otherwise Ready.
    /// </summary>
    public static async System.Threading.Tasks.Task<@this> From(global::app.goal.@this goal, global::app.actor.context.@this context)
    {
        var reach = new List<global::app.goal.@this> { goal };
        reach.AddRange(await goal.Callee(context));
        var test = new @this(context.App.type.list) { Goal = goal, Reach = reach };

        var tag = context.App.type.list[typeof(global::app.type.item.tag.@this)];
        var tags = new List<global::app.type.item.@this>(goal.Tag.Items());
        foreach (var reached in reach)
            foreach (var step in reached.Step.Items())
                foreach (var action in step.Code.Items())
                    foreach (var required in action.Requirement)
                        if (global::app.type.item.tag.@this.Create(required, tag) is { } capability) tags.Add(capability);
        test.Tags = new global::app.type.item.list.@this<global::app.type.item.tag.@this>(tags, test.Tags.Type);

        if (goal.Tag.Has(new global::app.type.item.tag.@this("skip", tag)))
        {
            test.Status = Status.Skipped;
            test.StatusReason = "tagged 'skip'";
        }
        else if ((await context.Setting.Get<setting.@this>()).Exclusion(test, context) is { } reason)
        {
            test.Status = Status.Skipped;
            test.StatusReason = reason;
        }
        return test;
    }

    /// <summary>The goals this test reaches — its own first, then every goal its calls reach, as they were when
    /// it was made. Empty for a test that couldn't be read.</summary>
    internal IReadOnlyList<global::app.goal.@this> Reach { get; init; } = [];

    // --- Discovery (populated by test.discover) ---

    /// <summary>The discovered goal. Always populated — built from the .pr
    /// when available, otherwise parsed from the .goal source itself. A report names it
    /// (<see cref="Name"/>, <see cref="Path"/>, <see cref="Hash"/>): the program lives in its .pr, and
    /// writing it out would render its %variables% in the runner's context.</summary>
    public required global::app.goal.@this Goal { get; init; }

    /// <summary>The test's goal, by name — the report's reference to it.</summary>
    [Out, LlmBuilder] public string Name => Goal.Name;

    /// <summary>The test's goal file.</summary>
    [Out] public global::app.type.item.path.@this? Path => Goal.Path;

    /// <summary>The hash of the goal text its .pr was built from — correlates a result with a build.</summary>
    [Out] public string? Hash => Goal.Hash;

    /// <summary>Lifecycle status: Ready/Stale/Skipped after discovery,
    /// Pass/Fail/Timeout after execution. A closed set — stays a C# enum, rides
    /// the wire as its name (like <c>Goal.Visibility</c>).</summary>
    [Out, LlmBuilder] public Status Status { get; internal set; } = Status.Ready;

    /// <summary>Human-readable reason for a non-Ready discovery status (e.g., "no .pr", "rebuild needed").</summary>
    [Out, LlmBuilder] public global::app.type.item.text.@this? StatusReason { get; internal set; }

    /// <summary>The test's tags: the goal's own (test.tag) ∪ the capabilities its reached
    /// actions require. Set by <see cref="app.test.list.@this.Create"/>.</summary>
    [Out, LlmBuilder] public global::app.type.item.list.@this<global::app.type.item.tag.@this> Tags { get; private set; }

    // --- Execution (empty until the test runs) ---

    /// <summary>Wall-clock from <see cref="Begin"/> to <see cref="Complete(Status, global::app.error.@this?)"/>. Zero until the test runs.</summary>
    [Out] public global::app.type.item.duration.@this Duration { get; private set; } = System.TimeSpan.Zero;

    /// <summary>Error captured on fail/error. Carries AssertionError.Variables on assertion failures.</summary>
    [Out, LlmBuilder] public global::app.error.@this? Error { get; private set; }

    /// <summary>Text produced via the output channel during execution. Rendered on failure
    /// when verbose is off. Named Stdout (not Output) — Output is the wire-write method.</summary>
    [Out] public global::app.type.item.text.@this? Stdout { get; internal set; }

    /// <summary>Per-step wall-clock for the entry goal's top-level steps, in source order.</summary>
    [Out] public global::app.type.item.list.@this<global::app.test.timing.@this> Timings => _timings;

    // The step times so far; a step's time joins them as a new list, from the list then held.
    private global::app.type.item.list.@this<global::app.test.timing.@this> _timings;

    /// <summary>
    /// Runs this test's goal in <paramref name="app"/>, its own App (testing it), under the timeout test's
    /// setting says (≤ 0: none): the timeout rides the App's cancellation, so every action reading its
    /// context's token (timer.sleep, http.request, …) honours it. Its App's coverage records what fires;
    /// the test records the time each of its goal's own steps takes (a sub-goal's steps roll up into the
    /// step that called it) and what it wrote. Its outcome is its status — a crash inside its App is a
    /// Fail, never the caller's.
    /// </summary>
    public async System.Threading.Tasks.Task Start(global::app.@this app, global::app.actor.context.@this context)
    {
        var user = app.actor.list.User.Context;
        Begin();
        // bound inside the run's try: an app whose events fail to load fails this test, and what was bound comes off
        global::app.@event.@this[] watching = [];

        var setting = await context.Setting.Get<global::app.test.setting.@this>();
        // its llm questions answered from the file beside it, unless the run asks live: registered on its own app, whose
        // code registry is its alone
        if (setting.Llm.Value == global::app.module.llm.type.answer.saved)
        {
            var saved = new global::app.module.llm.code.Saved(Goal.Path!, app.Code.Get<global::app.module.llm.code.IAnswer>().Provider!);
            app.Code.Register<global::app.module.llm.code.IAnswer>(saved);
            app.Code.SetDefault<global::app.module.llm.code.IAnswer>(saved.Name);
        }

        System.TimeSpan timeout = setting.Timeout;
        using var cts = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
        cts.CancelAfter(timeout <= System.TimeSpan.Zero ? System.Threading.Timeout.InfiniteTimeSpan : timeout);
        user.PushCancellation(cts);
        var timedOut = () => cts.IsCancellationRequested && !context.CancellationToken.IsCancellationRequested;
        try
        {
            watching = [await app.test!.list.Report.Coverage.Watch(user)];
            watching = [.. watching, .. await Time(user)];
            var loaded = await app.goal.Load(Goal.Path!.ToString());
            var result = loaded.Success
                ? await ((await loaded.Value()) as global::app.goal.@this)!.Start(user)
                : loaded;
            if (timedOut()) Complete(Status.Timeout);
            else Complete(result);
            // a passing run's answers kept: the file holds what it asked, no more
            if (Status == Status.Pass && await app.Code.Get<global::app.module.llm.code.IAnswer>().Provider!.Keep(user) is { Success: false } kept)
                Complete(Status.Fail, kept.Error);
        }
        catch (System.OperationCanceledException) when (timedOut())
        {
            Complete(Status.Timeout);
        }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            Complete(Status.Fail, global::app.error.@this.FromException(ex));
        }
        finally
        {
            user.PopCancellation();
            Stdout = app.test?.list.Session?.Text;
            foreach (var @event in watching) @event.Remove();
        }
    }

    // Times each of this test's goal's own steps into Timings. A test always reports its step times, so its App's
    // call stacks time their frames; the step type's after event runs inside the step's frame, whose Duration
    // is then the step's whole time. Answers the event.
    private async System.Threading.Tasks.Task<global::app.@event.@this[]> Time(global::app.actor.context.@this context)
    {
        var system = context.App.actor.list.System;
        system.Setting.Set(system.Setting.Address(typeof(global::app.call.setting.@this), "timing"), true);

        var entry = Goal.Path;
        bool Tested(global::app.goal.step.@this step) => entry is { } path ? path.Equals(step.Goal.Path) : step.Goal.Path is null;
        var actor = context.Actor!;
        return
        [
            await actor.@event.Add(new global::app.@event.code.@this(context.App.type.list["step"], "start", global::app.@event.When.after, (item, _, ctx) =>
            {
                if (item is global::app.goal.step.@this step && Tested(step) && ctx.call.Current?.Duration is { } elapsed)
                    System.Collections.Immutable.ImmutableInterlocked.Update(ref _timings, timings =>
                        (global::app.type.item.list.@this<global::app.test.timing.@this>)timings.Add(
                            new global::app.test.timing.@this { Step = step, Elapsed = elapsed }));
                return System.Threading.Tasks.Task.FromResult(ctx.Ok());
            }, actor, global::app.@event.code.@this.Always)),
        ];
    }

    /// <summary>
    /// Writes why this test failed into <paramref name="sb"/>, as the console shows it — an assertion's expected and
    /// actual and the variables it captured, else the error's message — then what the test wrote, its ANSI escapes
    /// stripped so a test can't forge the runner's own output. Writes nothing unless it failed with an error.
    /// </summary>
    public async System.Threading.Tasks.Task Explain(System.Text.StringBuilder sb, global::app.actor.context.@this context)
    {
        if (Status != Status.Fail || Error == null) return;
        sb.AppendLine("    FAIL: " + Goal.Path);
        if (Error is AssertionError assert)
        {
            // as the assertion showed them in the test's own context — never filled again in this, the runner's
            sb.AppendLine($"      Expected: {assert.Expected}");
            sb.AppendLine($"      Actual:   {assert.Actual}");
            if (assert.Variables is { CountRaw: > 0 } variables)
            {
                sb.AppendLine("      Variables:");
                foreach (var variable in variables.Entries(context))
                {
                    var shown = await global::app.type.item.@this.Create(variable.HasValue ? variable.Peek() : null, context).Debug(context);
                    sb.AppendLine($"        %{variable.Name}% = {shown}");
                }
            }
        }
        else
            sb.AppendLine($"      Error: {Error.Message}");
        var output = Stdout?.Clr<string>();
        if (!string.IsNullOrEmpty(output))
        {
            sb.AppendLine("      Output:");
            foreach (var line in Ansi.Replace(output, "").Split('\n'))
                sb.AppendLine("        " + line);
        }
    }

    private static readonly System.Text.RegularExpressions.Regex Ansi =
        new(@"\x1B\[[0-?]*[ -/]*[@-~]", System.Text.RegularExpressions.RegexOptions.Compiled);

    // --- Execution transitions ---

    /// <summary>Begins timing — the test's run begins.</summary>
    public void Begin() => _stopwatch = Stopwatch.StartNew();

    /// <summary>Transitions to the given terminal status and records elapsed duration.</summary>
    public void Complete(Status status, global::app.error.@this? error = null)
    {
        if (_stopwatch is { IsRunning: true }) _stopwatch.Stop();
        Duration = _stopwatch?.Elapsed ?? System.TimeSpan.Zero;
        Status = status;
        Error = error;
    }

    /// <summary>
    /// Completes based on a Data result: success → Pass; failure → Fail carrying the error.
    /// Skipped/Stale/Timeout have dedicated <see cref="Complete(Status, global::app.error.@this?)"/> calls.
    /// </summary>
    public void Complete(data.@this result)
    {
        if (result.Success) Complete(Status.Pass);
        else Complete(Status.Fail, result.Error);
    }
}
