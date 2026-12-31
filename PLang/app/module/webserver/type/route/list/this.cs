using app.Attributes;
using Segments = global::app.module.route.type.address.segment.list.@this;

namespace app.module.webserver.type.route.list;

/// <summary>Routes of a web server, the most exact address first: those one run of its <c>on start</c> goal added, or those
/// added once it runs — <c>%server.route%</c>, where a step asks for one by its address, whichever added it. They change
/// while requests are answered: each request sees them as they were before a change or after it, whole.</summary>
[PlangType("webserver.route.list")]
public sealed class @this : global::app.type.item.@this
{
    /// <summary>A web server holds it: no step names it as a type.</summary>
    public static bool Internal => true;

    // the more exact first; those as exact as each other in the order they came
    private static readonly System.Collections.Generic.Comparer<route.@this> Exact
        = System.Collections.Generic.Comparer<route.@this>.Create((one, other) => one.CompareTo(other));

    private readonly webserver.@this _webserver;
    private readonly object _gate = new();
    private volatile route.@this[] _route = [];

    /// <summary>Routes of <paramref name="webserver"/>, none yet.</summary>
    internal @this(webserver.@this webserver) : base(webserver.Types[typeof(@this)]) => _webserver = webserver;

    /// <summary>It is a structure: a route of it is asked for by its address.</summary>
    public override bool IsLeaf => false;

    /// <summary>It is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    public override string ToString() => $"the routes of {_webserver}";

    /// <summary>In brackets, the route at the address as the step that added it wrote it: the GET's, when several methods have
    /// one, and another's by its method before the address (<c>["POST /order"]</c>). An address no route is at is missing,
    /// as any member is.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key, bool isIndex)
        => isIndex && At(key, _webserver.Setup.Route) is { } route ? new global::app.data.@this(key, route, parent: parent)
            : await base.Get(parent, key, isIndex);

    // The route `text` names, among these and those of `other`: at one address and method, this one's.
    private route.@this? At(string text, @this other)
    {
        var space = text.StartsWith('/') ? -1 : text.IndexOf(' ');
        Segments address;
        try { address = new(text[(space + 1)..], Type.Types!); }
        catch (global::app.error.AppException) { return null; }
        var routes = _route.Concat(other._route).Where(each => each.IsAt(address)).ToList();
        return space >= 0 ? routes.FirstOrDefault(each => string.Equals(each.Method.ToString(), text[..space], System.StringComparison.OrdinalIgnoreCase))
            : routes.FirstOrDefault(each => each.Takes("GET")) ?? routes.FirstOrDefault();
    }

    /// <summary>Adds <paramref name="route"/>, in place of the one at its address and method when there is one, here or, when
    /// there is none here, among <paramref name="other"/>: it goes on with the numbers of that one.</summary>
    internal void Add(route.@this route, @this? other = null)
    {
        lock (_gate)
        {
            var place = route.Place;
            var at = System.Array.FindIndex(_route, each => each.Place.Equals(place));
            if ((at >= 0 ? _route[at] : other?._route.FirstOrDefault(each => each.Place.Equals(place))) is { } before) route.Follow(before);
            List<route.@this> routes = [.. _route];
            if (at >= 0) routes.RemoveAt(at);
            // after those as exact as it
            int from = 0, to = routes.Count;
            while (from < to)
                if (routes[(from + to) / 2].CompareTo(route) <= 0) from = (from + to) / 2 + 1;
                else to = (from + to) / 2;
            routes.Insert(from, route);
            _route = [.. routes];
        }
    }

    /// <summary>Takes the routes at <paramref name="address"/> out, every method's; false when there is none.</summary>
    internal bool Remove(Segments address)
    {
        lock (_gate)
        {
            var left = _route.Where(each => !each.IsAt(address)).ToArray();
            if (left.Length == _route.Length) return false;
            _route = left;
            return true;
        }
    }

    /// <summary>They take the place of <paramref name="before"/>: each goes on with the numbers of the one there at its
    /// address and method.</summary>
    internal void Follow(@this before)
    {
        var place = before._route.ToDictionary(each => each.Place);
        foreach (var route in _route)
            if (place.TryGetValue(route.Place, out var one)) route.Follow(one);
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
        return [.. first.Concat(routes.Where(each => !first.Any(one => one.Route.Place.Equals(each.Route.Place)))).OrderBy(each => each.Route, Exact)];
    }
}
