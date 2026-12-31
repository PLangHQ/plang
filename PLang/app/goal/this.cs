using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using app.Attributes;
using app.@event;
using app.module;
using app.Utils;
namespace app.goal;

/// <summary>
/// Visibility of a goal.
/// </summary>
[global::app.Attributes.PlangType("visibility"), global::app.Attributes.Choice]
public enum Visibility
{
    Private = 0,
    Public = 1
}

/// <summary>
/// Represents a goal (a .goal file or sub-goal) for App. A kind of goal that runs its own way (a pattern of goals) is its
/// own class.
/// </summary>
public partial class @this
{

    // A goal is an item (this.Item.cs): plang carries it as itself, written and read through its
    // [Store]/[Out] props.

    // Read-time scalars are `internal set`, not `init`: the reader constructs the goal SHELL first
    // (so its steps and sub-goals can be born holding it) and fills these as they arrive off the
    // stream. Immutable to everything outside the assembly.
    [Store, Out, LlmBuilder, Debug, Default, Snapshot]
    public string Name { get; internal set; } = "";

    /// <summary>The goal's description: the comment lines written above its name.</summary>
    [Store, Out, LlmBuilder, Debug, Default]
    public string? Comment { get; internal set; }

    /// <summary>A goal, born holding its type and its step, child, tag and property lists from <paramref name="types"/>, the
    /// app's type list (read at birth, never kept).</summary>
    public @this(global::app.type.list.@this types) : this(types, null) { }

    /// <summary>A goal of <paramref name="app"/>, the app whose goal list read it from its own folder — none for a goal read
    /// from the os's folder (mapped into every app, no app's own) or made outside a list.</summary>
    internal @this(global::app.type.list.@this types, global::app.@this? app) : base(types[typeof(@this)])
    {
        _step = new(types[typeof(global::app.goal.step.list.@this)]);
        Child = new(this, types[typeof(child.@this)]);
        Tag = new(types[typeof(global::app.goal.tag.list.@this)]);
        Warning = new(types);
        property = new(types[typeof(global::app.type.item.property.list.@this)]);
        App = app;
    }

    /// <summary>The app this goal is: the one whose list read it from its own folder (its <c>system/</c> copy too), wherever
    /// it runs. None for the os's goals, which belong to no app, and a goal made outside a list.</summary>
    internal global::app.@this? App { get; }

    private global::app.goal.step.list.@this _step;
    [Store, Out, LlmBuilder, Debug, Default]
    public global::app.goal.step.list.@this Step
    {
        // A plain slot. Every step in it was born knowing this goal — the reader constructs the
        // goal shell first and hands it down, so there is nothing to repair on read.
        get => _step;
        internal set => _step = value;
    }

    /// <summary>The step this goal numbered <paramref name="index"/> — its own, or one in a body under them (the goal
    /// numbers its steps in written order, a body's numbered on from the step that holds it); null when none is. Its
    /// <see cref="Step"/> list's indexer is positional, the place in that list.</summary>
    public global::app.goal.step.@this? this[int index] => Numbered(_step, index);

    // The step numbered index in steps, or in a body under one of them.
    private global::app.goal.step.@this? Numbered(global::app.goal.step.list.@this steps, int index)
    {
        foreach (var step in steps.Items())
        {
            if (step.Index == index) return step;
            foreach (var action in step.Code.Items())
                if (Numbered(action.Child, index) is { } child) return child;
        }
        return null;
    }

    /// <summary>The goals written after this one in its file; each knows this goal as its parent.</summary>
    [Store, Out, LlmBuilder, Debug, Default]
    public child.@this Child { get; }

    /// <summary>The goal of <paramref name="name"/> in this goal's file, from here down: this goal, else one of its
    /// children at any depth; null when none is.</summary>
    internal @this? Named(string name)
    {
        if (string.Equals(Name, name, StringComparison.OrdinalIgnoreCase)) return this;
        foreach (var child in Child.Items())
            if (child.Named(name) is { } named) return named;
        return null;
    }

    /// <summary>A file's first goal is public; the goals under it are private to it.</summary>
    [Store, Out, LlmBuilder, Debug, Default]
    public global::app.type.item.choice.@this<Visibility> Visibility
        => Parent == null ? global::app.goal.Visibility.Public : global::app.goal.Visibility.Private;

    /// <summary>The name of the goal's .goal file: where its .pr is found is where it is. A sub-goal is in its
    /// parent's file and names none.</summary>
    [Store, Out]
    public string? File => Parent == null ? Path?.Name.ToString() : null;

    public override string ToString()
    {
        var sb = new StringBuilder(Name);
        foreach (var step in Step.Items())
        {
            // a line ends at LF on every OS, as a .goal's and a stream's do
            sb.Append('\n');
            sb.Append(new string(' ', step.Line.Indent * 4));
            sb.Append("- ");
            sb.Append(step.Text);
        }
        return sb.ToString();
    }

    /// <summary>The goal's .goal file — where its .pr is found. A sub-goal is in its parent's file. In a snapshot it is
    /// part of what finds the goal: the goal list loads it from there.</summary>
    [Debug, LlmBuilder, Snapshot]
    public global::app.type.item.path.@this? Path
    {
        get => Parent?.Path ?? _path;
        internal set => _path = value;
    }
    private global::app.type.item.path.@this? _path;

    /// <summary>The folder holding this goal's source .goal file — what a relative path in it resolves against.
    /// Null for a goal with no Path.</summary>
    public global::app.type.item.path.@this? Folder => Path?.Parent;

    /// <summary>The .pr this goal is built to: its file's own (<c>Pr</c>), so a sub-goal's is its parent's; none without a
    /// file.</summary>
    [Debug]
    public global::app.type.item.path.@this? Pr => Path is global::app.type.item.path.file.@this { Absolute.Length: > 0 } file ? file.Pr : null;

    [Store, Out, Debug]
    public string? Hash
    {
        get
        {
            if (_hash != null) return _hash;
            if (Step.Count == 0) return null;

            // the source as written, comments included: the goal's description and name, then every
            // step with its comment, in the order written: a step indented under a condition is folded
            // into it (its body) and still counts; a condition's inline { } body is written on its
            // parent's line and is not a step of the source
            var sb = new StringBuilder();
            sb.Append(Comment).Append('\n').Append(Name);
            void Append(global::app.goal.step.@this step)
            {
                sb.Append('\n').Append(step.Comment).Append('\n').Append(step.Text);
                foreach (var action in step.Code.Items())
                    foreach (var body in action.Child.Items())
                        if (body.Line.Number != step.Line.Number) Append(body);
            }
            foreach (var step in Step.Items()) Append(step);

            _hash = Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
            return _hash;
        }
        internal set => _hash = value;
    }
    private string? _hash;

    [Store, Out, Debug]
    public string? BuilderVersion { get; internal set; }

    /// <summary>The app's Setup — the goal of <c>/Setup.goal</c> or <c>/setup/Setup.goal</c>: it runs as the app starts, and
    /// no call reaches it. Any other goal in <c>/setup/</c>, and one under it in its file, is as any goal is.</summary>
    [Debug]
    public bool IsSetup => Parent == null && !IsLocation
        && (Where.Equals("Setup.goal", StringComparison.OrdinalIgnoreCase)
            || Under("setup") && Where["setup/".Length..].Equals("Setup.goal", StringComparison.OrdinalIgnoreCase));

    /// <summary>A system goal — under <c>/system/</c>: the app's own copy or the os's, wherever it was loaded from
    /// (an os goal's plang path is <c>/system/…</c>).</summary>
    [Debug]
    public bool IsSystem => Under("system");

    /// <summary>A goal is named by a pattern when its address matches the pattern's glob.</summary>
    internal override bool Is(global::app.goal.pattern.@this pattern) => pattern.Matches(this);

    /// <summary>A test goal — its file is a <c>.test.goal</c>.</summary>
    [Debug]
    public bool IsTest => Where.EndsWith(".test.goal", StringComparison.OrdinalIgnoreCase);

    // Where the goal lives, in its plang form without the leading slash — what the three facts above read, with nothing
    // made (a step's events ask IsSystem each time it starts).
    private ReadOnlySpan<char> Where => (Path?.Raw ?? "").AsSpan().TrimStart("/\\");

    // A path that starts with two separators is a location (//system/x: the machine's folder of that name), never in a
    // folder of the app's.
    private bool IsLocation => Path?.Raw is ['/' or '\\', '/' or '\\', ..];

    // Whether it lives in the app's top folder named so, either separator after it.
    private bool Under(string folder)
        => !IsLocation && Where.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && Where.Length > folder.Length
           && Where[folder.Length] is '/' or '\\';

    /// <summary>The goal's tags — a build-birth fact stamped by <c>test.tag</c>'s Build hook (skip,
    /// user tags). A <c>list&lt;tag&gt;</c> program node; each tag owns its case-insensitive equality.</summary>
    [Store, Out, Debug]
    public global::app.goal.tag.list.@this Tag { get; init; }


    [LlmIgnore]
    [JsonIgnore]
    public @this? Parent { get; internal set; }

    [Debug]
    [LlmBuilder]
    public global::app.warning.list.@this Warning { get; init; }

    /// <summary>The goal's app-absolute address — the name a call anywhere in the app reaches it by:
    /// its .goal path without the extension (<c>/system/builder/EmitBuildEvent</c>); a sub-goal is its
    /// parent's address and its name (<c>/start#show</c>). Null for a goal with no Path.</summary>
    [JsonIgnore]
    public string? Address
    {
        get
        {
            if (Parent is { } parent) return parent.Address is { } above ? $"{above}#{Name}" : null;
            var path = Path?.ToString();
            if (string.IsNullOrEmpty(path)) return null;
            return path.EndsWith(".goal", StringComparison.OrdinalIgnoreCase) ? path[..^5] : path;
        }
    }

    /// <summary>
    /// Merges LLM-derived fields from an existing built goal onto this freshly-parsed goal.
    /// Delegates to Steps.Merge for this goal's steps, then recurses into sub-goals
    /// matched by Name so every sub-goal's steps also get their prior Actions + PriorText
    /// back. Without the recursion, @known / keep:true only fire for the top-level goal
    /// of a multi-goal .goal file.
    /// </summary>
    public void Merge(@this? existing)
    {
        if (existing == null) return;

        Cache = existing;
        // the source's hash — every step as written, in order — read before any step takes back its
        // code: a condition's code carries its body, which the source already lists
        _ = Hash;

        // Exact-text match only — robust to reorder/insert/delete; a text change drops the prior
        // mapping and the LLM rebuilds that step fresh. Sets PriorText so the builder can emit @known.
        // The prior steps are every step as the .pr holds it, a condition's folded body included (the
        // source lists an indented body as steps of its own, as the hash walks them).
        var prior = new List<global::app.goal.step.@this>();
        void Collect(global::app.goal.step.@this step)
        {
            prior.Add(step);
            foreach (var action in step.Code.Items())
                foreach (var body in action.Child.Items())
                    if (body.Line.Number != step.Line.Number) Collect(body);
        }
        foreach (var step in existing.Step.Items()) Collect(step);
        if (prior.Count > 0)
        {
            var consumed = new HashSet<int>();
            foreach (var step in Step.Items())
                for (int i = 0; i < prior.Count; i++)
                {
                    if (consumed.Contains(i)) continue;
                    if (prior[i].Text == step.Text)
                    {
                        step.Merge(prior[i]);
                        step.PriorText = prior[i].Text;
                        consumed.Add(i);
                        break;
                    }
                }
        }

        if (existing.Child.CountRaw == 0) return;
        foreach (var subGoal in Child.Items())
        {
            var priorSub = existing.Child.Items().FirstOrDefault(g =>
                string.Equals(g.Name, subGoal.Name, StringComparison.OrdinalIgnoreCase));
            if (priorSub != null) subGoal.Merge(priorSub);
        }

    }

    /// <summary>The goal as its .pr holds it — the last build of this source (goal.Merge). Null when
    /// the goal has no .pr yet.</summary>
    [JsonIgnore]
    [global::app.LlmBuilder]
    public @this? Cache { get; private set; }

    /// <summary>Whether the goal is cached: its source is the one its <see cref="Cache"/> was built from (every
    /// step as written, in order, and the same sub-goals), every step is cached, and so is every sub-goal. A
    /// cached goal isn't built again — its cache stands. A build asks as the goal's turn comes, and the saved
    /// steps are judged then, against what it has made by now: one whose code no longer holds (an action gone or
    /// renamed, a check it now fails) is opened again — its code cleared — and rebuilt, with a warning saying
    /// why. The step's own judgement decides; sub-goals are judged the same way.</summary>
    [LlmBuilder]
    public async Task<bool> IsCached(actor.context.@this context)
    {
        foreach (var step in Step.Items().Where(s => s.IsCached).ToList())
        {
            if (await step.Validate(context) is not { } invalid) continue;
            step.Code = new global::app.goal.step.action.list.@this(step.Code.Type);
            step.Warning.Add(new global::app.warning.@this(context.App.type.list)
            {
                Key = "Reopened",
                Message = $"step {step.Index}'s saved code no longer holds — rebuilt: {invalid.Message}",
            });
        }
        var isCached = Cache != null && Cache.Hash == Hash && Cache.Child.CountRaw == Child.CountRaw && Step.IsCached;
        // every sub-goal is asked, whatever the answer is by then: each opens its own steps
        foreach (var subGoal in Child.Items()) isCached &= await subGoal.IsCached(context);
        return isCached;
    }

    /// <summary>The first step whose saved code no longer holds against today's catalogue — this goal's, then its
    /// sub-goals' — or null when all hold: whether a built goal is still the one its words would build.</summary>
    internal async Task<global::app.error.@this?> Invalid(actor.context.@this context)
    {
        foreach (var step in Step.Items())
            if (await step.Validate(context) is { } invalid) return invalid;
        foreach (var subGoal in Child.Items())
            if (await subGoal.Invalid(context) is { } invalid) return invalid;
        return null;
    }

    /// <summary>
    /// The goal <paramref name="source"/> (a <c>.goal</c>) is built to, loaded as <paramref name="app"/> itself from
    /// its .pr (<see cref="Pr"/>): the one already held from there, else read through its <c>on.load</c> — what is bound
    /// before a goal loads is the goal type's, handed the .pr (there is no goal yet), and a failure or a Handled
    /// answer is the load's answer with nothing read; the path reads itself into a goal, the app's goals hold it,
    /// and what is bound after it runs across the goal's levels, handed the goal. A setup goal is refused — it runs
    /// only through setup.
    /// </summary>
    // A goal by its location, as item's ILoad door asks it: the app's goals load it.
    public static Task<data.@this> Load(global::app.type.item.path.@this source, global::app.@this app) => app.goal.list.Load(source);

    /// <summary>
    /// Starts this goal through its moments for the running actor: what is bound before it, then its steps, then what is
    /// bound after it. A before that fails or cancels is the result: the steps don't start, every after still runs on it.
    /// Context travels as parameter — goals may be cached/shared.
    /// </summary>
    public Task<data.@this> Start(actor.context.@this context) => Start(context, null);

    /// <summary>Starts this goal with its frame born with <paramref name="parameters"/> — a goal call's: they are this
    /// run's variables, for as long as it runs.</summary>
    public virtual Task<data.@this> Start(actor.context.@this context, IEnumerable<data.@this>? parameters) => Start(context, parameters, null);

    /// <summary>Starts this goal as the app's Setup, when <paramref name="setup"/> is its run: its steps are the ones that
    /// haven't run, and the run lies on the goal's frame, where its steps find it.</summary>
    internal async Task<data.@this> Start(actor.context.@this context, IEnumerable<data.@this>? parameters, global::app.goal.setup.run.@this? setup)
    {
        if (context.CancellationToken.IsCancellationRequested)
            return context.Error(new global::app.error.@this("Operation was cancelled", "Cancelled", 499));

        // A goal holding a step the build could not fix does not start: it answers why, before its frame and before
        // anything bound to its start, so nothing of it ran.
        if (Broken() is { } broken) return context.Error(broken);

        // The goal's own frame spans its whole run — what is bound before and after it, and its steps — so the
        // goal in play is this one throughout. The frame outlives any single step, so things like `debug.tag`
        // can attach metadata to a scope later steps still read (up via Current.Caller). A goal may call
        // itself: the only limit is the depth guard, which trips at this Push.
        global::app.call.@this frame;
        var setting = await context.call.Setting();
        try { frame = context.call.Push(this, setting, parameters); }
        catch (global::app.error.CallStackOverflowException ex)
        {
            return context.Error(context.call.Overflow(ex, this, null));
        }
        await using var _frame = frame;
        if (setup != null) frame.SetItem(setup);

        // its moments, the actor's events loaded first: a load that fails is this start's answer, a wait cancelled too
        global::app.@event.on.@this on;
        try { on = await context.Actor!.@event.On(this, context.CancellationToken); }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        catch (System.OperationCanceledException) { return context.Error(global::app.error.GoalError.Cancelled(context)); }
        // what is bound before it is given what it was called with: a dict, empty when that was nothing
        var answer = on.before.Count == 0 ? null : await on.before.Start(this, context, context.Ok(
            (parameters ?? []).Aggregate(new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)]),
                (properties, parameter) => properties.Set(parameter))));
        // answered in its place, or its steps: either way a return ends as the frame counts it down
        var isAnswered = answer is { Success: false } or { Handled: true };
        var result = frame.Leave(isAnswered ? answer! : setup == null ? await Step.Start(context) : await setup.Start(Step, context));
        if (isAnswered) result.Handled = false;
        return await on.after.Start(this, result, context);
    }

    // Why this goal cannot start: it holds steps the build could not fix. Its own message names the goal's path and
    // the steps' indexes; each broken step's error rides whole as a cause — its text and its reasons are there.
    // Null when every step built. Its broken steps are judged at a start and kept until a step's Error is written
    // (Changed), so every start, in every app, gets the same answer without judging again.
    private global::app.error.@this? Broken()
    {
        var steps = _broken ?? System.Threading.Interlocked.CompareExchange(ref _broken, Step.Items().Where(s => s.Error != null).ToList(), null) ?? _broken;
        if (steps.Count == 0) return null;
        return new global::app.error.@this(
            $"goal '{Path}' has {steps.Count} broken step(s): {string.Join(", ", steps.Select(s => s.Index))}",
            "GoalBroken", 400)
        { Goal = this, list = steps.Select(s => s.Error!).ToList(), FixSuggestion = "fix the words and build again" };
    }
    private List<global::app.goal.step.@this>? _broken;

    /// <summary>A step of this goal had its Error written (the build refused it, or fixed it): its steps are judged
    /// again at the next start.</summary>
    internal void Changed() => System.Threading.Volatile.Write(ref _broken, null);

    /// <summary>
    /// Parses .goal file text into a list of Child.
    /// The first goal holds the Path; the rest are its sub-goals, in its file. First goal is Public, rest are Private.
    ///
    /// Stays <c>static</c>: relocating this onto <c>path</c>
    /// (<c>path.ReadAsGoal</c>) or <c>text</c> (<c>text.AsGoal</c>) would put a
    /// Goal-specific method on a general-purpose value type — too specific for
    /// that general object. A source-text → Goal factory is the sanctioned
    /// exception to the no-static rule.
    /// <para><paramref name="context"/> is the caller's: setup/system/test placement is read from
    /// the path's root-relative form under the caller's root, never from its display text.</para>
    /// </summary>
    public static @this? Parse(string text, global::app.type.item.path.@this? path, global::app.actor.context.@this context)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        text = text.Replace("\t", "    ");

        var lines = text.Split('\n');
        var goals = new List<@this>();
        var goal = (@this?)null;
        // The step being read: it takes its continuation lines, and is added to its goal's steps at each boundary
        // (next step / blank / goal / EOF).
        var step = (Step?)null;
        // the comment lines read since the last step or goal, the comment of whichever comes next
        var comment = new StringBuilder();
        var inBlockComment = false;
        var stepIndex = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            var lineNumber = i + 1;
            var raw = lines[i].TrimEnd('\r');

            // Block comment continuation
            if (inBlockComment)
            {
                var endIdx = raw.IndexOf("*/");
                if (endIdx >= 0)
                {
                    var closePart = raw[..endIdx].Trim();
                    if (closePart.Length > 0)
                    {
                        if (comment.Length > 0) comment.Append('\n');
                        comment.Append(closePart);
                    }
                    inBlockComment = false;
                }
                else
                {
                    if (comment.Length > 0) comment.Append('\n');
                    comment.Append(raw.Trim());
                }
                continue;
            }

            var trimmed = raw.TrimStart();

            // Block comment start
            if (trimmed.StartsWith("/*"))
            {
                var afterOpen = trimmed[2..];
                var closeIdx = afterOpen.IndexOf("*/");
                if (closeIdx >= 0)
                {
                    if (comment.Length > 0) comment.Append('\n');
                    comment.Append(afterOpen[..closeIdx].Trim());
                }
                else
                {
                    inBlockComment = true;
                    if (comment.Length > 0) comment.Append('\n');
                    comment.Append(afterOpen.Trim());
                }
                continue;
            }

            // Blank line — comment boundary
            if (string.IsNullOrWhiteSpace(raw))
            {
                comment.Clear();
                if (step != null) { goal!.Step.Add(step); step = null; }
                continue;
            }

            // Line comment — any line starting with /
            if (trimmed.StartsWith("/"))
            {
                if (comment.Length > 0) comment.Append('\n');
                comment.Append(trimmed[1..].TrimStart());
                continue;
            }

            // Step line
            if (trimmed.StartsWith("- ") || trimmed == "-")
            {
                if (goal == null)
                {
                    goal = new @this(context.App.type.list)
                    {
                        Name = "Start",
                        Path = path
                    };
                    goals.Add(goal);
                    stepIndex = 0;
                }

                // Finalize the previous step before starting this one (continuations are done).
                if (step != null) goal.Step.Add(step);

                // The step's text is canonical: every line trimmed at both ends (its \r gone), continuation lines
                // joined by \n — nothing inside a line changes. Readers compare and print it as is (goal.Merge's
                // `==`, the prompts), never trimming it again.
                step = new Step(context.App.type.list)
                {
                    Goal = goal,   // birth fact — the parser holds the goal, so it hands it over
                    Index = stepIndex,
                    Text = trimmed.Length > 2 ? trimmed[2..].Trim() : "",
                    Line = new global::app.goal.step.line.@this { Number = lineNumber, Indent = (raw.Length - trimmed.Length) / 4 },
                    Comment = comment.Length > 0 ? comment.ToString() : null
                };
                comment.Clear();

                stepIndex++;
                continue;
            }

            // A step goes on over its next line: an indented one as it is, or one escaped by a \ at its start, the
            // backslash dropped
            var indented = raw.Length > 0 && raw[0] == ' ';
            if (step != null && (indented || trimmed.StartsWith("\\")))
            {
                step.Text += "\n" + (indented ? trimmed : trimmed[1..]).TrimEnd();
                continue;
            }

            // Goal header. Finalize the previous goal's last step before starting the new goal.
            if (step != null) { goal?.Step.Add(step); step = null; }

            // what the goal is — setup, system, a test — it answers itself from where it lives; a sub-goal lives in
            // its parent's file, so only the file's first goal holds the path
            goal = new @this(context.App.type.list)
            {
                Name = trimmed,
                Comment = comment.Length > 0 ? comment.ToString() : null,
                Path = goals.Count == 0 ? path : null,
            };
            comment.Clear();
            goals.Add(goal);
            stepIndex = 0;
        }

        // Finalize the last step at EOF.
        if (step != null) goal?.Step.Add(step);

        // Sub-goals nest under the root (public) goal
        if (goals.Count > 1)
        {
            for (int i = 1; i < goals.Count; i++)
                goals[0].Child.Add(goals[i]);
        }

        return goals[0];
    }

}
