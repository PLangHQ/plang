using Action = app.goal.step.action.@this;

namespace app.goal.step.action.list;

public sealed partial class @this
{
    /// <summary>Writes back each answer of this chain that would leave its input as it was: an action with an
    /// <c>[Input]</c> property (list.query's List) answers a new value of it and changes nothing, so
    /// <c>sort %people% by age</c> with no destination gets a variable.set of <c>%people%</c> right after it — in the
    /// step's own chain, in a condition's body and in a recovery. An input that is no single variable that can be written
    /// (a literal, several variables, <c>%!data%</c>, <c>%people.first()%</c>) is left alone: the answer is in
    /// <c>%!data%</c>, for the step after to read.</summary>
    /// <param name="step">The step this chain is in.</param>
    /// <param name="taken">What runs after this chain reads its last answer: a recovery's is its action's, so the action
    /// after it may; a body's is the chain's that holds it. Nothing reads a step's own.</param>
    internal async System.Threading.Tasks.Task Route(global::app.goal.step.@this step, actor.context.@this context, bool taken = false)
    {
        var chain = Items().ToList();
        for (var a = 0; a < chain.Count; a++)
        {
            var action = chain[a];
            // the next action that runs takes the answer when it reads %!data%, whole, by member or by index; after it,
            // %!data% is its own. A clause runs in its action's turn and leaves %!data% as it is.
            var next = chain.Skip(a + 1).FirstOrDefault(after => after is not clause.@this);
            var read = next == null ? taken : ReadsData(next);
            // a body taken ends this chain, so its answer is this chain's
            foreach (var body in action.Child.Items()) await body.Code.Route(body, context, taken);
            foreach (var property in action.Property)
                if (property.Value is @this recovery) await recovery.Route(step, context, read);

            // the input is read from the catalog element: a built action's own properties don't say which it is
            if (read || action.Module?[action.Name]?.Input is not { } slot) continue;
            // it is exactly one variable, whole, not %!data% itself, and its path calls no method: what a call answers
            // can't be written to
            if (action[slot.Name]?.Value is not { HasVariable: true } input || input.Variable.Count != 1) continue;
            var variable = input.Variable[0];
            if (IsData(variable) || !variable.Code.IsLookup
                || !string.Equals(variable.Text, input.ToString()?.Trim(), System.StringComparison.Ordinal)) continue;
            var set = await new global::app.goal.step.action.formal.Reader(step, context.App.module)
                .Read($"variable.set(Name={variable.Text}, Value=%!data%)", context);
            if (!set.Success) throw new System.InvalidOperationException($"The write-back of {variable.Text} doesn't read: {set.Error!.Message}");
            // right after the action, not at the chain's end: a later output.write would otherwise leave its own answer in
            // %!data% before the set reads it. The set keeps the action's answer, so a clause after it still belongs to
            // the action (keep.Anchor).
            Insert(IndexOf(action) + 1, (@this)set.Peek()!);
        }

        bool ReadsData(Action action) => Data(action).Any();
    }

    /// <summary>Each <c>%!data%</c> read by the first action of a block in this chain (a condition's body, a recovery,
    /// what a loop runs for each item): nothing in the block has answered yet, so it holds what came before the block.
    /// What belongs to the action before it is not a block's first: a keep after a loop keeps the loop's answer.</summary>
    /// <param name="block">Whether this chain is itself a block.</param>
    internal IEnumerable<global::app.type.item.variable.@this> Unanswered(bool block = false)
    {
        Action? before = null;
        foreach (var action in Items())
        {
            var first = before == null ? block : before is { IsGate: true, IsCondition: false };
            if (first && !action.Belongs(before))
                foreach (var variable in Data(action)) yield return variable;
            // a body's later steps come after its first one's answer
            var body = 0;
            foreach (var step in action.Child.Items())
                foreach (var variable in step.Code.Unanswered(block: body++ == 0)) yield return variable;
            foreach (var property in action.Property)
                if (property.Value is @this recovery)
                    foreach (var variable in recovery.Unanswered(block: true)) yield return variable;
            before = action.Anchor(before);
        }
    }

    /// <summary>Each calculation in this chain whose answer nothing uses: it changes nothing, so it does nothing. Its
    /// answer is used by the next action that runs, when that reads <c>%!data%</c> or calls a goal (which may read it),
    /// and by an <c>on.error</c> of its own, which is after its failure.</summary>
    /// <param name="used">Whether what runs after this chain uses its last answer (<see cref="Uses"/>).</param>
    internal IEnumerable<Action> Unused(bool used, actor.context.@this context)
    {
        var chain = Items().ToList();
        for (var at = 0; at < chain.Count; at++)
        {
            var action = chain[at];
            var after = chain.Skip(at + 1).ToList();
            var next = after.FirstOrDefault(a => a is not clause.@this);
            // a branch is followed by what comes after the whole if, never by its else
            var taken = next == null || action.IsCondition ? used : Uses(next);

            var body = action.Child.Items().ToList();
            for (var step = 0; step < body.Count; step++)
                foreach (var unused in body[step].Code.Unused(step + 1 < body.Count ? body[step + 1].Code.Uses() : taken, context))
                    yield return unused;
            // a recovery's answer is its action's
            foreach (var property in action.Property)
                if (property.Value is @this recovery)
                    foreach (var unused in recovery.Unused(taken, context)) yield return unused;

            if (!taken && action.Module?[action.Name]?.IsCalculation == true
                && !after.TakeWhile(a => a is clause.@this).Any(clause => Recovers(clause, action))) yield return action;
        }

        // whether a clause answers its action's failure
        bool Recovers(Action clause, Action action)
            => clause.Module.Create(clause.Name, context) is global::app.module.IClause handler
               && handler.Event(clause, action, "error", global::app.@event.When.before) != null;
    }

    /// <summary>Whether this chain uses the answer of what ran before it: its first action reads <c>%!data%</c>, or calls a
    /// goal, which may.</summary>
    internal bool Uses() => Items().FirstOrDefault() is { } first && Uses(first);

    private bool Uses(Action action) => action.IsCaller || Data(action).Any();

    // what an action reads of %!data%: whole, by member or by index
    private IEnumerable<global::app.type.item.variable.@this> Data(Action action)
        => action.Property.SelectMany(property => property.Value?.Variable ?? []).Where(IsData);

    private bool IsData(global::app.type.item.variable.@this variable)
        => string.Equals(variable.Code.Root.Name, "!data", System.StringComparison.OrdinalIgnoreCase);
}
