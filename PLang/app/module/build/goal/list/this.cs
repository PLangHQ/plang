using Goal = app.goal.@this;
using Setups = app.module.build.setup.@this;

namespace app.module.build.goal.list;

/// <summary>
/// The goals a build builds, in the order it builds them: each Setup, whose tables the others' steps are checked on, then the
/// goals its data sources name, then the rest as they were found. Which those in the middle are is known when Setup has its
/// code, so whoever goes through the list asks once the Setups are behind them, and each who asks is told what is known then.
/// </summary>
internal sealed class @this : global::app.type.item.list.structure<Goal>
{
    private readonly Setups _setups;
    // the Setups the goals belong to, a saved one when this build doesn't build it
    private readonly IReadOnlyList<Goal> _setup;

    internal @this(IEnumerable<Goal> goals, IReadOnlyList<Goal> setup, Setups setups, global::app.type.@this type) : base(goals, type)
    {
        _setups = setups;
        _setup = setup;
    }

    public override IEnumerable<global::app.data.@this> Items(actor.context.@this context) => Order(context).Select(goal => Element(goal, context));

    internal override global::app.data.@this? At(int index, actor.context.@this context) => Order(context).ElementAtOrDefault(index) is { } goal ? Element(goal, context) : null;

    private IEnumerable<Goal> Order(actor.context.@this context)
    {
        var rest = new List<Goal>();
        foreach (var goal in Items())
            if (_setups.Is(goal.Path!)) yield return goal;
            else rest.Add(goal);
        foreach (var setup in _setup)
            foreach (var goal in _setups.Named(setup, context.App).ToList())
                if (rest.FindIndex(each => ReferenceEquals(each, goal)) is >= 0 and var at)
                {
                    rest.RemoveAt(at);
                    yield return goal;
                }
        foreach (var goal in rest) yield return goal;
    }
}
