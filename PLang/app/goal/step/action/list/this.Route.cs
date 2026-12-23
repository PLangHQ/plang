using Action = app.goal.step.action.@this;

namespace app.goal.step.action.list;

public sealed partial class @this
{
    /// <summary>Writes back each answer of this chain that would leave its input as it was: an action with an
    /// <c>[Input]</c> property (list.query's List) answers a new value of it and changes nothing, so
    /// <c>sort %people% by age</c> with no destination gets a variable.set of <c>%people%</c> right after it — in the
    /// step's own chain, in a condition's body and in a recovery. An input that is no single variable of the program's own
    /// (a literal, several variables, <c>%!data%</c>) is left alone: the answer is in <c>%!data%</c>, for the step after
    /// to read.</summary>
    /// <param name="step">The step this chain is in.</param>
    /// <param name="taken">An action after the one that holds this chain reads <c>%!data%</c>: the answer has a place to go.</param>
    internal async System.Threading.Tasks.Task Route(global::app.goal.step.@this step, actor.context.@this context, bool taken = false)
    {
        var chain = Items().ToList();
        for (var a = 0; a < chain.Count; a++)
        {
            var action = chain[a];
            // a later action takes the answer: it reads %!data%, whole, by member or by index
            var read = taken || chain.Skip(a + 1).Any(ReadsData);
            foreach (var body in action.Child.Items()) await body.Code.Route(body, context, read);
            foreach (var property in action.Property)
                if (property.Value is @this recovery) await recovery.Route(step, context, read);

            // the input is read from the catalog element: a built action's own properties don't say which it is
            if (read || action.Module?[action.Name]?.Input is not { } slot) continue;
            // it is exactly one variable, whole, of the program's own
            if (action[slot.Name]?.Value is not { HasVariable: true } input || input.Variable.Count != 1) continue;
            var variable = input.Variable[0];
            if (variable.Code.Root.Name.StartsWith('!')
                || !string.Equals(variable.Text, input.ToString()?.Trim(), System.StringComparison.Ordinal)) continue;
            var set = await new global::app.goal.step.action.formal.Reader(step, context.App.module)
                .Read($"variable.set(Name={variable.Text}, Value=%!data%)", context);
            if (!set.Success) throw new System.InvalidOperationException($"The write-back of {variable.Text} doesn't read: {set.Error!.Message}");
            // right after the action, not at the chain's end: a later output.write would otherwise leave its own answer in
            // %!data% before the set reads it. The set keeps the action's answer, so a clause after it still belongs to
            // the action (keep.Anchor).
            Insert(IndexOf(action) + 1, (@this)set.Peek()!);
        }

        static bool ReadsData(Action action)
            => action.Property.Any(p => p.Value is { } value && value.Variable.Any(
                v => string.Equals(v.Code.Root.Name, "!data", System.StringComparison.OrdinalIgnoreCase)));
    }
}
