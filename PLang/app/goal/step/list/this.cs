using app.data;
using System.Collections.Generic;
using System.Linq;

namespace app.goal.step.list;

/// <summary>
/// The step NODE — a goal's steps (<c>goal.Step</c>) or a control-flow action's branch body
/// (<c>action.Child</c>), a plang list value (<c>list&lt;step&gt;</c>) so a reader returns it directly. Its indexer is
/// positional, a step's place in this list; a step's own <c>Index</c> is its goal's numbering, which the goal answers
/// (<c>goal[index]</c>).
/// PROGRAM STRUCTURE: born context-free (the graph is shared across concurrent runs), it stores no
/// context — <see cref="Start"/> takes the ASK's. Owns its sequence-run (Rule 5 — the collection owns its
/// iteration). Twin of <see cref="app.goal.step.action.list.@this"/>.
/// </summary>
public sealed class @this : global::app.type.item.list.bare.@this<Step>
{
    // Two ways to be born: EMPTY (callers Add each step in — the reader, the parser, the fold), or
    // ADOPT a list value's rows (the value→slot materialization when a reader produced a generic list).
    public @this(global::app.type.@this type) : base(new List<object?>(), type) { }
    public @this(global::app.type.item.list.@this source, global::app.type.@this type) : base(source, type) { }

    // A view over steps another list holds: they are read through it, never taken into it.
    private @this(List<object?> steps, global::app.type.@this type) : base(steps, type) { }

    /// <summary>A step taken into this list is held by it, and says so (<see cref="global::app.goal.step.@this.List"/>):
    /// wherever it is added from (the reader, the parse, the build's fold), a step knows the list it goes on in.</summary>
    protected override void Admit(object? slot)
    {
        if ((slot is data.@this row ? row.Peek() : slot) is Step step) step.List = this;
    }

    protected override void Admit(global::app.type.item.list.@this other)
    {
        foreach (var slot in other.Slots()) Admit(slot);
    }

    /// <summary>Starts the steps in sequence. A return / exit propagates up (ShouldExit folds Returned).
    /// No indent skip-state — a fired control-flow action starts its own Child, so nesting is structural.
    /// Context is the ASK's, handed to each step's own Start. The node iterates ITSELF (the typed
    /// positional face).</summary>
    public async System.Threading.Tasks.Task<data.@this> Start(actor.context.@this context)
    {
        data.@this result = context.Ok();
        for (int i = 0; i < CountRaw; i++)
        {
            if (context.CancellationToken.IsCancellationRequested)
                return context.Error(new global::app.error.@this("Operation was cancelled", "Cancelled", 499));
            result = await this[i].Start(context);
            if (result.ShouldExit()) break;
        }
        return result;
    }

    /// <summary>What follows <paramref name="step"/>, one of these, run in sequence from the one after it, as
    /// <see cref="Start"/> runs them (a step knows the list that holds it: <see cref="global::app.goal.step.@this.List"/>).
    /// What <paramref name="step"/> answered, <paramref name="result"/>, is the answer when nothing follows it, as a
    /// list's last step's answer is the list's.</summary>
    internal async System.Threading.Tasks.Task<data.@this> Rest(Step step, actor.context.@this context, data.@this result)
    {
        var position = -1;
        for (int i = 0; i < CountRaw && position < 0; i++)
            if (ReferenceEquals(this[i], step)) position = i;
        if (position < 0) return result;
        for (int i = position + 1; i < CountRaw; i++)
        {
            if (context.CancellationToken.IsCancellationRequested)
                return context.Error(new global::app.error.@this("Operation was cancelled", "Cancelled", 499));
            result = await this[i].Start(context);
            if (result.ShouldExit()) break;
        }
        return result;
    }

    /// <summary>Every step is cached — built before, word for word, its code standing (none reopened).
    /// A step list that is cached has nothing to ask.</summary>
    public bool IsCached => Items().All(s => s.IsCached);

    /// <summary>No step needs an answer — each is cached or written in formal: nothing to ask the
    /// decider or the LLM.</summary>
    public bool IsAnswered => Items().All(s => s.IsAnswered);

    /// <summary>The step list answers what it knows of itself (<c>%goal.Step.IsCached%</c>,
    /// <c>%goal.Step.IsAnswered%</c>); any other key is a list's read.</summary>
    public override async System.Threading.Tasks.ValueTask<data.@this> Get(data.@this parent, string key)
        => string.Equals(key, nameof(IsCached), System.StringComparison.OrdinalIgnoreCase) ? new data.@this(key, IsCached, parent: parent)
            : string.Equals(key, nameof(IsAnswered), System.StringComparison.OrdinalIgnoreCase) ? new data.@this(key, IsAnswered, parent: parent)
            : await base.Get(parent, key);

    /// <summary>The steps indented under the step at <paramref name="index"/> — the consecutive steps
    /// after it written deeper than it: its body as the author laid it out (the parser records each
    /// step's indent). Empty when nothing is indented under it. A view: the steps stay this list's.</summary>
    public @this Body(int index)
    {
        var steps = new List<object?>();
        if (index >= 0 && index < CountRaw)
        {
            var indent = this[index].Line.Indent;
            for (int j = index + 1; j < CountRaw && this[j].Line.Indent > indent; j++) steps.Add(this[j]);
        }
        return new @this(steps, Type);
    }

    // A step's line in the answer: `[i]` at the start of a line.
    private static readonly System.Text.RegularExpressions.Regex Head =
        new(@"^\[(\d+)\][ \t]*", System.Text.RegularExpressions.RegexOptions.Multiline);

    /// <summary>
    /// Reads the stage-3 answer — one line per step in formal, <c>[i] module.action(…); …</c> — into the
    /// steps still open (a step without code). Each open step's line is read and checked: it reads
    /// (formal), it drops what it didn't need to write, a body it wrote over the steps indented under it
    /// is a copy (dropped) or invented (refused), its chain is whole, its actions and properties judge
    /// themselves, it agrees with the decider's picks, and it holds what its words say. A step that
    /// passes takes its code (the warnings it builds with, a query's answer written back to its variable
    /// (<c>step.Code.Route</c>), its unset defaults frozen); a step already holding code keeps it —
    /// a retry answers only the refused steps.
    /// <para>The answer is the questions left for the decider (<see cref="question.@this"/>): a number the words
    /// don't write as digits (<c>step.Unwritten</c>), an action the picks and the code disagree on
    /// (<c>step.Pick.Agree</c>). Their steps stay open, and nothing is refused before they are answered; none left is
    /// an empty list. Read again with the decider's <paramref name="confirmed"/> answers, each question refuses its
    /// step or lets the code stand, and none is left. An error means refused: it holds each refused step's
    /// problems, every one at once, and the steps under Detail["steps"].</para>
    /// </summary>
    public async System.Threading.Tasks.Task<data.@this<global::app.type.item.list.@this>> Read(string answer, actor.context.@this context,
        global::app.type.item.dict.@this? confirmed = null)
    {
        var whole = new List<string>();
        var heads = Head.Matches(answer);
        // an empty answer is whole: a step it leaves unanswered has no entry (one written in formal needs none)
        if (answer.Trim().Length > 0 && (heads.Count == 0 || answer[..heads[0].Index].Trim().Length > 0))
            whole.Add($"each step's line starts with its index: [0] action; action — the answer starts: {answer.Trim()[..System.Math.Min(120, answer.Trim().Length)]}");
        var lines = new Dictionary<int, string>();
        for (int n = 0; n < heads.Count; n++)
        {
            var i = int.Parse(heads[n].Groups[1].Value);
            var end = n + 1 < heads.Count ? heads[n + 1].Index : answer.Length;
            var line = answer[(heads[n].Index + heads[n].Length)..end].TrimEnd();
            if (i >= CountRaw) whole.Add($"entry {i} is extra: the goal has {CountRaw} steps");
            else if (!lines.TryAdd(i, line)) whole.Add($"step [{i}] is answered twice");
        }

        // each step's causes, whole: an error that refused it keeps its own key; a reason this read gives keys its check
        var refused = new SortedDictionary<int, List<global::app.error.@this>>();
        void Refuse(int i, global::app.error.@this cause) { if (!refused.TryGetValue(i, out var p)) refused[i] = p = new(); p.Add(cause); }
        // how a cause reads in the retry: under its step, with the reasons it holds
        string Said(int i, global::app.error.@this cause) => $"step {i} (\"{this[i].Text}\") — {cause.Message}"
            + (cause.list is { Count: > 0 } inner ? $": {string.Join("; ", inner.Select(c => c.FixSuggestion ?? c.Message))}" : "");
        // what is left for the decider to say, step by step
        var questions = new List<question.@this>();

        // Each open step's line, read.
        var read = new Dictionary<int, global::app.goal.step.action.list.@this>();
        for (int i = 0; i < CountRaw; i++)
        {
            var step = this[i];
            if (step.Code.Count > 0)
            {
                if (lines.ContainsKey(i))
                    await (context.App.debug?.Write($"build.match: step {i} already has its code; its line in the answer is set aside", context) ?? System.Threading.Tasks.Task.CompletedTask);
                continue;
            }
            var (code, unread) = await step.Read(lines.GetValueOrDefault(i), context);
            if (code == null) Refuse(i, unread!);
            else read[i] = code;
        }

        // Each read step, checked — every problem it shows, at once — in the goal's order, walked over
        // one scratch store: a step reads the variables the steps before it left.
        using var scratch = Scratch(context);
        // The steps are checked over the build's files, in a context born with them: a file a step saves is there
        // for a step after it that reads it — in this goal or a later one — and nothing reaches the disk. Its
        // variables are its own: the checks read none of the builder's (its goals, its answers), and the settings
        // come through the parent.
        using var check = new actor.context.@this(context.App, context.Actor, parent: context,
            filesystem: context.App.build?.Files(context) ?? throw new System.InvalidOperationException("A goal's steps are read in a build: the app has no build."));
        // The steps are checked inside their goal's frame, as they will run: what a step names relative to its
        // goal (a file 'note.txt') is found where the goal is, not where the builder's own goal is. Each context
        // has its own calls, so the frame is pushed in each the checks run in.
        if (CountRaw > 0) await Steps(this[0].Goal);

        // The steps checked inside their goal's frame, in each context the checks run in — pushed here, where the
        // checks run, so each frame is current for them and ends with them.
        async System.Threading.Tasks.Task Steps(global::app.goal.@this goal)
        {
            await using (context.call.Push(goal, await context.call.Setting()))
            await using (check.call.Push(goal, await check.call.Setting()))
            await using (scratch.call.Push(goal, await scratch.call.Setting()))
                await Walk(scratch, async i =>
                {
                    var step = this[i];
                    // a value that refuses itself on the way is this step's refusal; the check goes on to the others
                    try
                    {
                        if (read.TryGetValue(i, out var code)) await Check(i, step, code);
                        else await Kept(i, step);
                    }
                    catch (global::app.error.AppException refusal) { Refuse(i, step.Unread(step.Text, refusal.Error)); }
                    if (refused.ContainsKey(i)) step.Code = new global::app.goal.step.action.list.@this(step.Code.Type);   // open again
                });
        }

        // One step that keeps its code: a step above it may leave its variables of other types than when it was built, or
        // put it on another data source. One with no code yet has said why.
        async System.Threading.Tasks.Task Kept(int i, global::app.goal.step.@this step)
        {
            var declined = await step.Scope(scratch);
            if (step.Code.Count == 0) return;
            if (await step.Validate(check) is { } invalid) invalid.list.ForEach(cause => Refuse(i, cause));
            declined.ForEach(cause => Refuse(i, cause));
            // the step after it is answered now, or still open: what this one calculates may be used by nothing any more
            if (i + 1 < CountRaw && (read.ContainsKey(i + 1) || this[i + 1].Code.Count == 0)) Unused(i, step.Code);
        }

        // Refuses each calculation in step i's code whose answer nothing uses. A goal's last step answers its caller. A
        // next step with no code uses nothing yet, so the two are asked again together, and the writer is told it isn't
        // known: once that one is answered, the writer may not be asked about this one any more.
        void Unused(int i, global::app.goal.step.action.list.@this code)
        {
            var next = i + 1 < CountRaw ? read.GetValueOrDefault(i + 1) ?? this[i + 1].Code : null;
            // what nothing uses whatever the next step is
            var unused = code.Unused(used: true).ToList();
            foreach (var action in code.Unused(used: next == null || next.Uses()))
            {
                this[i].Pick.Keep();
                var answer = $"what {action.Module.Name}.{action.Name} answers";
                Refuse(i, new global::app.error.@this(
                    (next is { CountRaw: 0 } && !unused.Any(known => ReferenceEquals(known, action))
                        ? $"step {i + 1}, right after it, has no code yet: answer both. Leave step {i} as it is if step {i + 1} uses {answer} (%!data%). If it doesn't"
                        : $"{answer} is used by nothing")
                    + ": a step that changes a variable, or says where the answer goes, "
                    + "keeps it with a variable.set(Name=…, Value=%!data%) right after it. Never set a variable the step only reads", "AnswerUnused", 400));
            }
        }

        // One read step checked: it judges its code, its questions are gathered or answered, and it leaves its
        // variables to the steps after it — each problem refused under its index; one with nothing open takes its code.
        async System.Threading.Tasks.Task Check(int i, global::app.goal.step.@this step, global::app.goal.step.action.list.@this code)
        {
            // the steps below haven't taken their code yet: what they run is what was read
            var below = Body(i).Items().Select(b => (b.Index, (read.TryGetValue(b.Index, out var r) ? r : b.Code).Own)).ToList();
            var (causes, open, warnings) = await step.Judge(code, lines.GetValueOrDefault(i), below, check);
            foreach (var cause in causes) Refuse(i, cause);
            // left open: a value of its code refused itself, so there is no code to walk
            if (step.Code.Count == 0) return;
            // each question is the decider's to answer, or is answered
            if (confirmed == null) questions.AddRange(open);
            else
                foreach (var question in open)
                    if (await question.Refused(confirmed, check) is { } denied) Refuse(i, denied);
            foreach (var declined in await step.Scope(scratch)) Refuse(i, declined);
            Unused(i, code);
            if (refused.ContainsKey(i)) return;
            if (confirmed == null && open.Count > 0)
            {
                step.Code = new global::app.goal.step.action.list.@this(step.Code.Type);   // open until they are answered
                return;
            }
            // the step takes its code: with its warnings, what it changes written back (after it is judged: its words
            // don't ask for that variable.set), and its defaults frozen
            foreach (var warning in warnings) step.Warning.Add(warning);
            await code.Route(step, context);
            foreach (var action in code.Items()) action.Freeze(context);
        }

        // each step now says why it is refused, or that it is not: a step that stays refused after the retry is
        // written into the .pr broken, with its reasons, and its goal does not start. A step that built (or kept its
        // code from an earlier read) holds none.
        // It names the step; the reasons are its causes, each said once. A step left open by its questions says what is
        // not confirmed: should nobody answer them, that is why it has no code.
        var unconfirmed = questions.ToLookup(question => question.Step, question => question.Error);
        for (int i = 0; i < CountRaw; i++)
            this[i].Error = refused.TryGetValue(i, out var why)
                ? new global::app.error.@this($"step {i} (\"{this[i].Text}\") is broken", "StepBroken", 400)
                    { list = why }
                : unconfirmed.Contains(i)
                    ? new global::app.error.@this($"step {i} (\"{this[i].Text}\") has an answer that was not confirmed", "StepUnconfirmed", 400)
                        { list = unconfirmed[i].ToList() }
                    : null;

        // the questions come first, whatever else is wrong: one answered well is no problem, so the read with the
        // answers refuses only what is really wrong, and its other steps keep their answer
        if (questions.Count > 0 || (whole.Count == 0 && refused.Count == 0))
            return context.Ok(new global::app.type.item.list.@this(new List<object?>(questions), context.App.type.list[typeof(global::app.type.item.list.@this)]));
        var problems = whole.Concat(refused.SelectMany(p => p.Value.Select(cause => Said(p.Key, cause)))).ToList();
        // an else with no if before it is the programmer's to fix, so it keeps its own key
        var key = refused.Values.SelectMany(causes => causes).Any(cause => cause.Key == "ElseWithoutIf") ? "ElseWithoutIf" : "StepsRefused";
        return context.Error<global::app.type.item.list.@this>(new global::app.error.@this(string.Join("; ", problems), key, 400)
        {
            // the goal whose steps these are: a build that ends on it names the goal by its path
            Goal = CountRaw > 0 ? this[0].Goal : null,
            Detail = new global::app.type.item.dict.@this(context.App.type.list[typeof(global::app.type.item.dict.@this)])
                .Set("steps", string.Join(", ", refused.Keys)),
        });
    }

    /// <summary>The build's walk over the steps, in order, before the LLM answers: each step's code
    /// — or the code its certain picks know — walked over one scratch store, so each step is left the
    /// variables it reads with their known types (<c>step.Typed</c>). Nothing runs.</summary>
    public async System.Threading.Tasks.Task Scope(actor.context.@this context)
    {
        using var scratch = Scratch(context);
        await Walk(scratch, async i => await this[i].Scope(scratch));
    }

    // The walk over `scratch`, `step` handed each step's index in order. The steps indented under one may not run, so what
    // that step and those set isn't known to the first step after them.
    private async System.Threading.Tasks.Task Walk(actor.context.@this scratch, System.Func<int, System.Threading.Tasks.Task> step)
    {
        var open = new Stack<(int Indent, body.@this Body)>();
        for (int i = 0; i < CountRaw; i++)
        {
            var indent = this[i].Line.Indent;
            while (open.TryPeek(out var last) && indent <= last.Indent) await open.Pop().Body.Leave();
            if (i + 1 < CountRaw && this[i + 1].Line.Indent > indent) open.Push((indent, new body.@this(scratch)));
            await step(i);
        }
    }

    // The walk's own store: a System-actor context with no parent — a fresh variable store nothing
    // watches and nothing inherits into, so what the walk binds never reaches the builder's variables.
    private actor.context.@this Scratch(actor.context.@this context) => new(context.App, context.App.actor.list.System);
}
