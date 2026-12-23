using Action = global::app.goal.step.action.@this;

namespace app.goal.step;

public sealed partial class @this
{
    /// <summary>Writes back each answer of this step's code that goes nowhere: an action with an <c>[Input]</c>
    /// property (list.query's List) answers a new value of it and changes nothing, so <c>sort %people% by age</c> with
    /// no destination gets a variable.set of <c>%people%</c> right after it. Answers why not when an input has no name to
    /// write back to: a literal, several variables, or one of plang's own (<c>%!data%</c>).</summary>
    internal async System.Threading.Tasks.Task<global::app.error.@this?> Route(global::app.actor.context.@this context)
    {
        var code = Code.Items().ToList();
        for (var a = 0; a < code.Count; a++)
        {
            var action = code[a];
            // read from the catalog element: a built action's own properties don't say which is the input
            if (action.Module?[action.Name]?.Input is not { } property) continue;
            // the answer is taken: a later action of this step reads %!data%, whole, by member or by index. The next
            // step reads its own actions' answers, never this one's.
            if (code.Skip(a + 1).Any(ReadsData)) continue;
            // the input is exactly one variable, whole, of the program's own
            var input = action[property.Name]?.Value;
            var variable = input is { HasVariable: true } && input.Variable.Count == 1 ? input.Variable[0] : null;
            if (variable is null || variable.Code.Root.Name.StartsWith('!')
                || !string.Equals(variable.Text, input!.ToString()?.Trim(), System.StringComparison.Ordinal))
                return new global::app.error.ValidationError(
                    $"{action.Module.Name}.{action.Name} answers a new value and changes nothing — give it a destination (`…, write to %result%`); a literal or %!system% input has no name to write the answer back to.",
                    "NoWriteBackTarget");
            var set = await new global::app.goal.step.action.formal.Reader(this, context.App.module)
                .Read($"variable.set(Name={variable.Text}, Value=%!data%)", context);
            if (!set.Success) return set.Error;
            // right after the action, not at the step's end: a later output.write would otherwise leave its own answer in
            // %!data% before the set reads it. The set keeps the action's answer, so a clause after it still belongs to
            // the action (keep.Anchor).
            Code.Insert(Code.IndexOf(action) + 1, (global::app.goal.step.action.list.@this)set.Peek()!);
        }
        return null;

        static bool ReadsData(Action action)
            => action.Property.Any(p => p.Value is { } value && value.Variable.Any(
                v => string.Equals(v.Code.Root.Name, "!data", System.StringComparison.OrdinalIgnoreCase)));
    }
}
