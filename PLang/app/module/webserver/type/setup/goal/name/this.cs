using Goal = global::app.goal.@this;

namespace app.module.webserver.type.setup.goal.name;

/// <summary>A goal a step calls by a name no goal answered to: it is another when one does, or when why not is
/// another.</summary>
internal sealed class @this : goal.@this
{
    private readonly string _name;
    private readonly Goal _caller;
    private readonly global::app.goal.list.@this _goals;

    /// <summary>The goal <paramref name="name"/>, called in <paramref name="caller"/>, that <paramref name="goals"/> has not:
    /// <paramref name="unread"/> says why.</summary>
    internal @this(string name, Goal caller, global::app.goal.list.@this goals, global::app.error.@this unread)
        => (_name, _caller, _goals, Unread) = (name, caller, goals, unread);

    internal override async System.Threading.Tasks.Task<bool> IsChanged()
    {
        var unread = (await _goals.Find(_name, _caller)).Error;
        var isChanged = unread?.Message != Unread?.Message;
        Unread = unread;
        return isChanged;
    }

    public override bool Equals(object? obj)
        => obj is @this other && _name == other._name && Equals(_caller.Path, other._caller.Path);

    public override int GetHashCode() => _name.GetHashCode();
}
