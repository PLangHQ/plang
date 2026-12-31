using app.Attributes;

namespace app.module.webserver.type.request.pattern;

/// <summary>
/// The requests to a web server whose path a pattern covers — <c>%!webserver.request%</c> each of them,
/// <c>%!webserver.request["/order/**"]%</c> those to <c>/order</c> and all under it: never the ones being answered now, so
/// an event bound on it runs for each that comes. It asks the request's one path, settled, whatever case it is written in.
/// </summary>
[PlangType("webserver.request.pattern")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A web server holds it: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly webserver.@this _webserver;
    private readonly string _text;
    private readonly global::app.module.route.type.address.segment.list.@this _segment;

    /// <summary>Every request to <paramref name="webserver"/>, held as <paramref name="type"/>, none of their addresses
    /// named.</summary>
    internal @this(webserver.@this webserver, global::app.type.@this type) : this(webserver, "/**", type) => IsNamed = false;

    /// <summary>The requests to <paramref name="webserver"/> whose path <paramref name="text"/> covers, held as
    /// <paramref name="type"/>: it is written as a route's address is. A text no path can be is refused, thrown: it would
    /// guard nothing.</summary>
    private @this(webserver.@this webserver, string text, global::app.type.@this type) : base(type)
    {
        _webserver = webserver;
        IsNamed = true;
        // a request's path is settled, so one that goes back with .. says no address there is
        if (!text.StartsWith('/') || (text + "/").Contains("/../") || text.Contains('\\'))
            throw new global::app.error.AppException(new global::app.error.@this(
                $"'{text}' covers no address: a pattern begins with / and has no .. in it, as /order/**", "PatternRefused", 400));
        var types = webserver.App.type.list;
        _text = new path.@this(text, types[typeof(path.@this)]).Text;
        try { _segment = new(_text, types); }
        catch (global::app.error.AppException ex)
        {
            throw new global::app.error.AppException(new global::app.error.@this(
                $"'{text}' covers no address: {ex.Error.Message}", "PatternRefused", 400) { list = [ex.Error] });
        }
    }

    /// <summary>Whether a step named the addresses it covers (<c>before request to /video/**</c>), and didn't mean each
    /// request there is.</summary>
    internal bool IsNamed { get; }

    /// <summary>A pattern is one text.</summary>
    public override bool IsLeaf => true;

    public override string ToString() => _text;

    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.String(_text); return default; }

    /// <summary>It stands for each request it covers.</summary>
    internal override bool IsMany => true;

    /// <summary>Whether <paramref name="item"/> is a request to its server that it covers: <c>/order/**</c> covers
    /// <c>/order</c> itself too.</summary>
    internal override bool Has(global::app.type.item.@this item)
        => item is request.@this request && ReferenceEquals(request.Webserver, _webserver)
           && request.Path is { } path && _segment.Covers(path);

    /// <summary>In brackets, the requests a pattern names; else a member.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key, bool isIndex)
        => isIndex ? new global::app.data.@this(key, new @this(_webserver, key, Type), parent: parent) : await Get(parent, key);

    /// <summary>A pattern passes through; none is made from another value.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this pattern) return pattern;
        data.Fail(new global::app.error.@this($"%{data.Name}% is no pattern of a web server's requests", "CreateItemDeclined", 400));
        return null;
    }

    public override bool Equals(object? obj)
        => obj is @this other && ReferenceEquals(_webserver, other._webserver) && IsNamed == other.IsNamed && string.Equals(_text, other._text, System.StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => System.StringComparer.OrdinalIgnoreCase.GetHashCode(_text);
}
