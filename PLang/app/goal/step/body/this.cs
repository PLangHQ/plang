using Data = app.data.@this;

namespace app.goal.step.body;

/// <summary>
/// What may not run, or runs any number of times, at the build's walk (<c>goal.step.list.Scope</c>): a condition's side,
/// a loop's turn, the steps indented under a step. In it, what it sets is known; after it (<see cref="Leave"/>), a
/// variable it changed holds what it was given there or what it held before, so it isn't known.
/// </summary>
internal sealed class @this
{
    private readonly actor.context.@this _scratch;
    private readonly Dictionary<string, Data> _before;

    /// <summary>A body the walk over <paramref name="scratch"/> goes into now.</summary>
    internal @this(actor.context.@this scratch)
    {
        _scratch = scratch;
        _before = Known();
    }

    /// <summary>The walk leaves it: each variable set in it is forgotten, and what its last action answered.</summary>
    internal async Task Leave()
    {
        foreach (var (name, data) in Known())
            if (!_before.TryGetValue(name, out var before) || !ReferenceEquals(before, data))
                await _scratch.Variable.Remove(name);
        await _scratch.Variable.Remove("!data");
    }

    // The program's variables the walk knows now, each with what it holds.
    private Dictionary<string, Data> Known()
    {
        var known = new Dictionary<string, Data>(StringComparer.OrdinalIgnoreCase);
        foreach (var variable in _scratch.Variable.list.Items())
            if (_scratch.Variable.Peek(variable.Code.Root.Name) is { } data) known[variable.Code.Root.Name] = data;
        return known;
    }
}
