using Actions = global::app.goal.step.action.list.@this;

namespace app.goal.step;

// The step's own line of a build's answer: read into code, and that code judged — what refuses it, what is left for
// the decider to say, what it warns of. The list that reads the answer goes through its steps and gathers.
public sealed partial class @this
{
    /// <summary>This step's line of the answer, read as formal: its code, what it didn't need to write dropped — or why
    /// it doesn't read. A step written in formal is its own line, read as written whatever
    /// <paramref name="line"/> says; any other with none (null) is unanswered.</summary>
    internal async System.Threading.Tasks.Task<(Actions? Code, global::app.error.@this? Refused)> Read(string? line,
        global::app.actor.context.@this context)
    {
        if (IsFormal) line = Text;
        if (line == null) return (null, new global::app.error.@this("has no entry", "StepUnanswered", 400));
        global::app.data.@this formal;
        // a value that refuses itself while it is read (a query that names no part) is this step's refusal
        try { formal = await new global::app.goal.step.action.formal.Reader(this, context.App.module).Read(line, context); }
        catch (global::app.error.AppException refusal) { return (null, Unread(line.Trim(), refusal.Error)); }
        if (!formal.Success)
            return (null, IsFormal
                ? new global::app.error.@this("is written in formal and does not read", "FormalUnread", 400) { list = [formal.Error!] }
                : new global::app.error.@this($"does not parse, in: [{Index}] {line.Trim()}", "StepUnread", 400) { list = [formal.Error!] });
        var code = (Actions)formal.Peek()!;
        foreach (var action in code.Items()) await action.Reduce(context);
        return (code, null);
    }

    /// <summary>The refusal of a step whose <paramref name="text"/> holds a value that refuses itself.</summary>
    internal global::app.error.@this Unread(string text, global::app.error.@this cause)
        => new($"does not read, in: [{Index}] {text}", "StepUnread", 400) { list = [cause] };

    /// <summary>Takes <paramref name="code"/> and judges it: its body, its own verdict, what the step's words hold, its
    /// build, the decider's picks. Every problem it shows is answered at once, with the questions left for the decider
    /// and the warnings it builds with. A value that refuses itself on the way is a refusal beside those before
    /// it, and the step is left open.</summary>
    /// <param name="line">The code as the answer writes it.</param>
    /// <param name="below">The steps indented under this one, each with the actions it runs.</param>
    /// <param name="context">The one the code is checked and built in; it ends with the read.</param>
    internal async System.Threading.Tasks.Task<(List<global::app.error.@this> Refused, List<question.@this> Question,
        List<global::app.warning.@this> Warning)> Judge(Actions code, string? line,
        IReadOnlyList<(int Index, IEnumerable<string> Own)> below,
        global::app.actor.context.@this context)
    {
        if (IsFormal) line = Text;
        var refused = new List<global::app.error.@this>();
        try
        {
            refused.AddRange(Body(code, below));
            Code = code;
            // why another answer was refused says nothing of this one
            Error = null;
            var invalid = await Validate(context);
            if (invalid != null) refused.AddRange(invalid.list);
            // the code holds what the step's words say — checked as the answer writes it, before the handlers' Build
            // may change it; its numbers too
            foreach (var uncovered in await Cover(context)) refused.Add(new global::app.error.@this(uncovered, "NotCovered", 400));
            var question = new List<question.@this>(await Unwritten(line!, context));
            // only code that judged itself sound is built
            if (invalid == null && await code.Build(context) is { } failed) refused.AddRange(failed.list);
            // a step written in formal was asked of no decider: there are no picks to agree with
            if (IsFormal) return (refused, question, []);
            var agreed = await Pick.Agree(code, line!, context);
            foreach (var why in agreed.Refused) refused.Add(new global::app.error.@this(why, "PickDisagrees", 400));
            question.AddRange(agreed.Question);
            return (refused, question, agreed.Warning);
        }
        catch (global::app.error.AppException refusal)
        {
            refused.Add(Unread(Text, refusal.Error));
            Code = new Actions(Code.Type);
            return (refused, [], []);
        }
    }

    // A step with steps indented under it gets its body from that layout (build.fold places it): a body its code writes
    // that holds only what the indented steps do is a copy, dropped; one that holds anything else is invented, refused.
    private List<global::app.error.@this> Body(Actions code, IReadOnlyList<(int Index, IEnumerable<string> Own)> below)
    {
        if (below.Count == 0) return [];
        var refused = new List<global::app.error.@this>();
        var own = below.SelectMany(step => step.Own).ToList();
        foreach (var action in code.Items().Where(a => a.Child.Count > 0))
        {
            var inside = action.Child.Items().SelectMany(step => step.Code.Own).ToList();
            var spare = own.ToList();
            if (inside.All(spare.Remove)) action.Child = new global::app.goal.step.list.@this(action.Child.Type);
            else refused.Add(new global::app.error.@this($"step {Index}'s body is the steps indented under it ({string.Join(", ", below.Select(step => step.Index))}); " +
                               $"the builder places them — write step {Index} without {{ }} and each indented step on its own line", "BodyIndented", 400));
        }
        return refused;
    }
}
