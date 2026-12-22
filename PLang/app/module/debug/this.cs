using System.Text;
using System.Text.RegularExpressions;
using app.actor.context;
using app.@event;

namespace app.module.debug;

/// <summary>
/// The app's debugger — <c>%!app.debug%</c>: null on a plain run, which binds nothing; made by the first write on it
/// (<c>--debug</c>, or any of its settings written) and then on. It holds no context: the User actor's events take it
/// in at their ask (<see cref="Events"/>), and each of its handlers reads debug's setting through the context of the
/// event it runs for, so a setting written after it is made is the one shown. A debugger made for another holder is a
/// new one.
/// </summary>
public sealed class @this : global::app.type.item.@this, global::app.type.item.setting.ISetting<setting.@this>
{
    /// <summary>Born holding its type, empty: nothing marked, nothing timed.</summary>
    public @this(global::app.type.@this type) : base(type) { }

    /// <summary>A new debugger: what one marks and times is its own app's alone.</summary>
    public override global::app.type.item.@this Copy() => new @this(Type);

    /// <summary>Whether the app debugs: made means wanted, so on until a write turns it off
    /// (<c>--debug.enabled=false</c>).</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.@bool.@this Enabled { get; set; } = true;

    // What debug shows, as the asker's settings have it now: a lookup in their cache, built again only after a write.
    private System.Threading.Tasks.ValueTask<setting.@this> Setting(actor.context.@this context)
        => context.Setting.Get<setting.@this>();

    /// <summary>
    /// C# diagnostic entrypoint. Writes <paramref name="message"/> to the "debug" channel of the asker's app.
    /// Reached via <c>App.debug?.Write(...)</c>: the nullable <c>?.</c> is the gate, a run with no debugger drops
    /// the write. The channel is redirectable (stderr by default; a program can register "debug" to a file).
    /// </summary>
    public Task Write(object? message, actor.context.@this context)
    {
        // a debugger turned off shows nothing
        if (!Enabled.Value) return Task.CompletedTask;
        var system = context.App.actor.list.System;
        var ch = system.Channel.Get(app.channel.list.@this.Debug) ?? system.Channel.Get(app.channel.list.@this.Error);
        if (ch == null) return Task.CompletedTask;
        var data = message is app.data.@this d ? d : system.Context.Ok(message);
        return ch.WriteAsync(data);
    }

    /// <summary>
    /// The events <paramref name="user"/>'s events take in for this debugger, bound wide and once: a goal's, a step's
    /// and an action's start, and a variable's set and remove, on their types. Each reads debug's setting at its event:
    /// the goal and step it attaches at, the level, the variables watched. A goal named by its address is one of plang's
    /// own, which a general event never runs in, so it is bound on its own items here, as the setting names it now: an
    /// address written later binds at the next take-in, not before.
    /// </summary>
    internal async Task<List<global::app.@event.@this>> Events(global::app.actor.@this user)
    {
        var types = user.App.type.list;
        var events = new List<global::app.@event.@this>();
        Bind(events, user, types["goal"], [types["step"]], [types["action"]]);
        events.Add(Watch(user, "set", (variable, result, context) => Set(variable, result, context)));
        events.Add(Watch(user, "remove", (variable, _, context) => Remove(variable, context)));

        if ((await Setting(user.Context)).Address is { } address
            && await (await user.App.goal.list.Find(address)).Value() is global::app.goal.@this named)
            Bind(events, user, named, named.Step.Items(), named.Step.Items().SelectMany(step => step.Code.Items()));
        return events;
    }

    // Debug's events on what starts, each on its owner: a goal's, a step's, an action's start, on their types (every
    // goal, step and action) or on one goal's own (itself, its steps, their actions). The marks are bound before the
    // watchers, so a frame is marked before it is shown.
    private void Bind(List<global::app.@event.@this> events, global::app.actor.@this user, global::app.type.item.@this goal,
        IEnumerable<global::app.type.item.@this> steps, IEnumerable<global::app.type.item.@this> actions)
    {
        // a start of an item of T on `owner`, handed to `handler`: when debugged, only where debug follows
        void On<T>(global::app.type.item.@this owner, When when, Func<T, actor.context.@this, Task<data.@this>> handler, bool debugged)
            where T : global::app.type.item.@this
            => events.Add(new global::app.@event.code.@this(owner, "start", when,
                (item, _, context) => handler((T)item, context), user,
                (item, context) => item is T && (!debugged || Debugged(context))));

        On<global::app.goal.@this>(goal, When.before, Attach, debugged: false);
        foreach (var step in steps)
        {
            On<global::app.goal.step.@this>(step, When.before, Attach, debugged: false);
            On<global::app.goal.step.@this>(step, When.before, Before, debugged: true);
            On<global::app.goal.step.@this>(step, When.after, After, debugged: true);
        }
        On<global::app.goal.@this>(goal, When.after, After, debugged: true);
        foreach (var action in actions)
        {
            On<global::app.goal.step.action.@this>(action, When.before, Before, debugged: true);
            On<global::app.goal.step.action.@this>(action, When.after, After, debugged: true);
        }
    }

    // A watch on every variable's `moment`: handed to `handler` when the variable is one debug's setting watches.
    private global::app.@event.code.@this Watch(global::app.actor.@this user, string moment,
        Func<global::app.type.item.variable.@this, data.@this, actor.context.@this, Task<data.@this>> handler)
        => new(user.App.variable.type, moment, When.after, async (item, result, context) =>
            item is global::app.type.item.variable.@this variable && await Watches(variable, context)
                ? await handler(variable, result, context) : result, user, global::app.@event.code.@this.Always);

    // Whether debug's setting watches `variable`: one of its names reads as it.
    private async System.Threading.Tasks.ValueTask<bool> Watches(global::app.type.item.variable.@this variable, actor.context.@this context)
    {
        foreach (var name in (await Setting(context)).Variables.Items(context))
            if (new global::app.type.item.variable.parser.@this(name.Peek()?.ToString() ?? "", context.App.type.list).Whole is { } watched
                && watched.Equals(variable))
                return true;
        return false;
    }

    // The frames debug attached at — a named goal's own (or its step named), and each goal one of them calls — held
    // by frame: a frame that ends leaves on its own.
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<global::app.call.@this, @this> _marked = new();

    // When each step debug shows began, by its frame: its time is shown when it ends.
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<global::app.call.@this, System.Runtime.CompilerServices.StrongBox<long>> _began = new();

    // A goal starting, in its own frame: marked when it is the goal named (and no step is), or when its caller's run
    // is marked — it is called from inside what debug follows.
    private async Task<data.@this> Attach(global::app.goal.@this goal, actor.context.@this context)
    {
        if (context.call.Current is not { } frame) return context.Ok();
        var setting = await Setting(context);
        if (setting.Step == null && setting.Matches(goal) || frame.Caller?.Within.Any(caller => _marked.TryGetValue(caller, out _)) == true)
            _marked.AddOrUpdate(frame, this);
        return context.Ok();
    }

    // A step starting, in its own frame: marked when it is the step named of the goal named.
    private async Task<data.@this> Attach(global::app.goal.step.@this step, actor.context.@this context)
    {
        var setting = await Setting(context);
        if (setting.Step?.ToInt32() is { } index && step.Index == index && setting.Matches(step.Goal) && context.call.Current is { } frame)
            _marked.AddOrUpdate(frame, this);
        return context.Ok();
    }

    // Whether what runs now is debugged: its goal's run holds a mark.
    private bool Debugged(actor.context.@this context)
        => context.call.Current?.Within.Any(frame => _marked.TryGetValue(frame, out _)) == true;

    /// <summary>A watched variable set: where it happened and the type it now holds. Answers a plain success — the watch
    /// never fails a program.</summary>
    internal async Task<data.@this> Set(global::app.type.item.variable.@this variable, data.@this? stored, actor.context.@this context)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== WATCH [{variable.Name}] SET ===");
        sb.AppendLine($"  {Where(context)}");
        if (stored != null) sb.AppendLine($"  Type: {stored.Type.Name}");
        await Write(sb.ToString(), context);
        return context.Ok();
    }

    /// <summary>A watched variable removed: where it happened.</summary>
    internal async Task<data.@this> Remove(global::app.type.item.variable.@this variable, actor.context.@this context)
    {
        await Write($"=== WATCH [{variable.Name}] DELETED ==={Environment.NewLine}  {Where(context)}{Environment.NewLine}", context);
        return context.Ok();
    }

    // Where a watched change happened: the step running (its label and text, cut to 60), else the goal, else no goal.
    private string Where(actor.context.@this context)
        => context.call.Step is { } step ? $"Step: {step.Label} {(step.Text.Length > 60 ? step.Text[..60] : step.Text)}"
            : context.call.Goal is { } goal ? $"Goal: {goal.Name}"
            : "outside any goal";

    // A step about to run, as debug shows it: its text, its actions as written, the calls it sits in, its variables.
    // Its time starts here.
    private async Task<data.@this> Before(global::app.goal.step.@this step, actor.context.@this context)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"=== DEBUG [BEFORE]: Step {step.Label} ===");
        sb.AppendLine($"  Text: {step.Text}");

        foreach (var action in step.Code.Items())   // sync display reads the stored actions, never resolves
        {
            sb.AppendLine($"  Action: {action.Module}.{action.Name}");
            foreach (var p in action.Property)
            {
                // The value as held, never resolved: a BEFORE-step display must not run value doors —
                // resolving renders templates / hops refs (side-effecting, and NREs on a
                // not-yet-ready value), which would perturb the very execution we're observing.
                sb.AppendLine($"    {p.Name} = {await Text(p.Value, context)}");
            }

        }

        var callStack = context.call;
        if (callStack?.Current != null)
        {
            sb.AppendLine("  Call Stack:");
            foreach (var call in callStack.Current.list)
                sb.AppendLine($"    at {call}");
        }

        await Variables(sb, step, context);
        sb.AppendLine("========================================");

        await Show(sb, context);
        if (context.call.Current is { } frame) _began.AddOrUpdate(frame, new(System.Diagnostics.Stopwatch.GetTimestamp()));
        return context.Ok();
    }

    // A step that ran, as debug shows it: how long it took since its BEFORE was shown, its variables.
    private async Task<data.@this> After(global::app.goal.step.@this step, actor.context.@this context)
    {
        var sb = new StringBuilder();

        // the after-binding runs inside the step's frame, the one its BEFORE timed
        var took = context.call.Current is { } frame && _began.TryGetValue(frame, out var began)
            ? $" ({System.Diagnostics.Stopwatch.GetElapsedTime(began.Value).TotalMilliseconds:0.###} ms)" : "";
        sb.AppendLine($"=== DEBUG [AFTER]: Step {step.Label}{took} ===");

        await Variables(sb, step, context);
        sb.AppendLine("========================================");

        await Show(sb, context);
        return context.Ok();
    }

    /// <summary>An LLM request about to go out, as debug's llm setting shows it (each part its own block): its system
    /// messages, its user messages, its schema. Asked by the provider, with the asker's context.</summary>
    internal async Task Request(List<LlmMessage> messages, string? schema, actor.context.@this context)
    {
        if (!Enabled.Value || (await Setting(context)).Llm is not { } llm) return;
        if (llm.System)
            await Show("LLM SYSTEM", messages.Where(m => string.Equals(m.Role, "system", StringComparison.OrdinalIgnoreCase))
                .Select(m => m.Content ?? "(null)"), context);
        if (llm.User)
            await Show("LLM USER", messages.Where(m => string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase))
                .Select(m => m.Content ?? "(null)"), context);
        if (llm.Schema == true && !string.IsNullOrEmpty(schema))
            await Show("LLM SCHEMA", [schema], context);
    }

    /// <summary>An LLM response come back, shown when debug's llm setting asks for it. Asked by the provider, with the
    /// asker's context.</summary>
    internal async Task Response(string? response, actor.context.@this context)
    {
        if (Enabled.Value && (await Setting(context)).Llm is { } llm && llm.Response == true)
            await Show("LLM RESPONSE", [response ?? "(null)"], context);
    }

    // A labeled LLM trace block ("LLM SYSTEM", "LLM RESPONSE"), through the same filter and cut as the rest of debug's
    // output.
    private Task Show(string title, IEnumerable<string> chunks, actor.context.@this context)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== {title} ===");
        foreach (var chunk in chunks)
            sb.AppendLine(chunk);
        sb.AppendLine($"=== END {title} ===");
        return Show(sb, context);
    }

    // A block, as debug shows it: the lines its grep keeps, each cut to the length its setting allows, written. A grep
    // that isn't a regex keeps every line, and says so first.
    private async Task Show(StringBuilder sb, actor.context.@this context)
    {
        var maxLen = (await Setting(context)).Length.Max.ToInt32();
        var grep = await Grep(context);
        var output = sb.ToString();

        // Grep first on full content
        if (grep.Success && grep.Clr<Regex>() is { } regex)
        {
            var filtered = new StringBuilder();
            foreach (var line in output.Split('\n'))
            {
                if (regex.IsMatch(line))
                    filtered.AppendLine(line);
            }
            output = filtered.ToString();
        }
        if (grep.Error is { } refused) output = refused.Message + Environment.NewLine + output;

        // Then truncate lines for display
        if (maxLen > 0)
        {
            var truncated = new StringBuilder();
            foreach (var line in output.Split('\n'))
            {
                truncated.AppendLine(line.Length > maxLen
                    ? $"{line[..maxLen]}... ({line.Length} chars)"
                    : line);
            }
            output = truncated.ToString();
        }

        await Write(output, context);
    }

    // A grep compiled from its text: the regex, or why the text is none.
    private sealed record Compiled(string Text, Regex? Regex, global::app.error.@this? Refused);

    // The grep last compiled, replaced whole: compiled again only when the setting names another text.
    private Compiled? _grep;

    /// <summary>The grep debug's setting names: the regex it compiles to, nothing when it names none, or the refusal
    /// (InvalidPattern) when its text isn't a regex — never a quiet literal match. A start answers that refusal before
    /// its run.</summary>
    internal async System.Threading.Tasks.ValueTask<data.@this> Grep(actor.context.@this context)
    {
        if ((await Setting(context)).Grep?.ToString() is not { Length: > 0 } text) return context.Ok();
        var compiled = System.Threading.Volatile.Read(ref _grep);
        if (compiled?.Text != text)
        {
            try { compiled = new(text, new Regex(text, RegexOptions.IgnoreCase), null); }
            catch (ArgumentException ex)
            {
                compiled = new(text, null, new global::app.error.@this($"--debug grep '{text}' is not a valid regex: {ex.Message}", "InvalidPattern", 400)
                    { Exception = ex });
            }
            System.Threading.Volatile.Write(ref _grep, compiled);
        }
        return compiled.Refused is { } refused ? context.Error(refused) : new data.@this("grep", compiled.Regex, context: context);
    }

    // A goal that ran, as debug shows it.
    private async Task<data.@this> After(global::app.goal.@this goal, actor.context.@this context)
    {
        await Write($"--- DEBUG: Goal '{goal.Name}' completed ---{Environment.NewLine}", context);
        return context.Ok();
    }

    // An action about to run, as debug shows it at its level `action`: where it is, its step's variables. One composed
    // in C# holds no step.
    private async Task<data.@this> Before(global::app.goal.step.action.@this action, actor.context.@this context)
    {
        if (action.Step is not { } step || (await Setting(context)).Level.Value != Level.Action) return context.Ok();

        var sb = new StringBuilder();
        sb.AppendLine($"  --- ACTION [BEFORE] in Step {step.Label} ---");

        await Variables(sb, step, context);

        await Show(sb, context);
        return context.Ok();
    }

    // An action that ran, as debug shows it at its level `action`: where it is, its step's variables.
    private async Task<data.@this> After(global::app.goal.step.action.@this action, actor.context.@this context)
    {
        if (action.Step is not { } step || (await Setting(context)).Level.Value != Level.Action) return context.Ok();

        var sb = new StringBuilder();
        sb.AppendLine($"  --- ACTION [AFTER] in Step {step.Label} ---");

        await Variables(sb, step, context);

        await Show(sb, context);
        return context.Ok();
    }

    // The step's variables, as debug shows them, written into sb.
    private async Task Variables(StringBuilder sb, global::app.goal.step.@this step, actor.context.@this context)
    {
        // the variables the step's values hold, each shown by the name it lives under, then each watched one whole — a
        // path (%!build.setting.cache%) reaches what it names, which its root alone never shows
        var shown = new List<global::app.type.item.variable.@this>();
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var action in step.Code.Items())
            foreach (var p in action.Property)
                if (p.Value is { } value)
                    foreach (var v in value.Variable)
                        if (named.Add(v.Code.Root.Name)) shown.Add(new global::app.type.item.variable.@this(v.Code.Root.Name, context.App!.type.list));
        foreach (var name in (await Setting(context)).Variables.Items(context))
            if (new global::app.type.item.variable.parser.@this(name.Peek()?.ToString() ?? "", context.App.type.list).Whole is { } variable
                && named.Add(variable.Name))
                shown.Add(variable);

        if (shown.Count == 0) return;

        // each read as the step reads it: an engine path (%!app%) or a shortcut (%!error%, through its goal) is no
        // variable in memory, and reads all the same
        sb.AppendLine($"  Variables ({shown.Count}):");
        foreach (var variable in shown)
        {
            var data = await variable.Start(context);
            if (data is not { IsInitialized: true, Success: true })
            {
                sb.AppendLine($"    %{variable.Name}% = (undefined)");
                continue;
            }

            sb.AppendLine($"    %{variable.Name}% = {await Text(data.Peek(), context)} ({data.Type.Name})");

            if (data.HasProperties)
            {
                sb.AppendLine($"      Properties ({data.Properties.Count}):");
                foreach (var prop in data.Properties)
                {
                    sb.AppendLine($"        {prop.Key} = {await Text(prop.Value, context)}");
                }
            }
        }
    }

    // Debug output can land in logs, terminals, CI artefacts — anywhere — so a value is shown through the one
    // diagnostic door: a structure written in full in the Debug view, a [Sensitive] member masked. Truncation
    // happens at Show via maxLength. A value that cannot be shown shows why — a debug view answers, never ends the
    // program it watches.
    private async System.Threading.Tasks.ValueTask<string> Text(object? value, actor.context.@this context)
    {
        try { return await global::app.type.item.@this.Create(value, context).Debug(context); }
        catch (global::app.error.AppException ex) { return $"(cannot be shown: {ex.Error.Message})"; }
    }

}
