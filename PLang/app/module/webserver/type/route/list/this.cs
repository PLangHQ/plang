namespace app.module.webserver.type.route.list;

/// <summary>Routes of a web server, the most exact address first: those one run of its <c>on start</c> goal added, or those
/// added once it runs. They change while requests are answered: each request sees them as they were before a change or after
/// it, whole.</summary>
internal sealed class @this
{
    private readonly object _gate = new();
    private volatile route.@this[] _route = [];

    /// <summary>Adds <paramref name="route"/>, in place of the one at its address and method when there is one.</summary>
    internal void Add(route.@this route)
    {
        lock (_gate)
            _route = _route.Where(each => !each.IsSame(route)).Append(route)
                .Order(System.Collections.Generic.Comparer<route.@this>.Create((one, other) => one.CompareTo(other))).ToArray();
    }

    /// <summary>Takes the routes at <paramref name="address"/> out, every method's; false when there is none.</summary>
    internal bool Remove(global::app.module.route.type.address.segment.list.@this address)
    {
        lock (_gate)
        {
            var left = _route.Where(each => !each.IsAt(address)).ToArray();
            if (left.Length == _route.Length) return false;
            _route = left;
            return true;
        }
    }

    /// <summary>The routes whose address covers <paramref name="path"/>, the most exact first, each with what the path gives
    /// its values, born in <paramref name="context"/>.</summary>
    internal IReadOnlyList<(route.@this Route, IReadOnlyList<global::app.data.@this> Given)> At(path.@this path, global::app.actor.context.@this context)
        => _route.Select(each => (Route: each, Given: each.Given(path, context)))
            .Where(each => each.Given != null).Select(each => (each.Route, each.Given!)).ToList();

    /// <summary>As <see cref="At(path.@this, global::app.actor.context.@this)"/>, with those of <paramref name="other"/>: at
    /// one address and method, this one's answers.</summary>
    internal IReadOnlyList<(route.@this Route, IReadOnlyList<global::app.data.@this> Given)> At(path.@this path, @this other,
        global::app.actor.context.@this context)
    {
        var routes = other.At(path, context);
        if (_route.Length == 0) return routes;
        var first = At(path, context);
        return [.. first.Concat(routes.Where(each => !first.Any(one => one.Route.IsSame(each.Route))))
            .OrderBy(each => each.Route, System.Collections.Generic.Comparer<route.@this>.Create((one, another) => one.CompareTo(another)))];
    }
}
