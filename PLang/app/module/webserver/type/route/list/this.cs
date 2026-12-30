namespace app.module.webserver.type.route.list;

/// <summary>A web server's routes, the most exact address first. They change while requests are answered: each request sees
/// them as they were before a change or after it, whole.</summary>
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
}
