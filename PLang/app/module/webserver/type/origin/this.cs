using app.Attributes;

namespace app.module.webserver.type.origin;

/// <summary>
/// The other websites whose pages a web server lets in (<c>%!webserver.setting.origin%</c>): one by its whole address
/// (<c>https://app.plang.is</c>), or a list of them. None to begin with.
/// </summary>
[PlangType("webserver.origin")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A setting holds it: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly IReadOnlyList<website.@this> _website;

    /// <summary>None, held as <paramref name="type"/>.</summary>
    public @this(global::app.type.@this type) : this([], type) { }

    private @this(IReadOnlyList<website.@this> website, global::app.type.@this type) : base(type) => _website = website;

    /// <summary>It is one text, or a list of them.</summary>
    public override bool IsLeaf => true;

    /// <summary>None is named.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(_website.Count == 0);

    /// <summary>Whether <paramref name="website"/> is among them.</summary>
    internal bool Has(website.@this website) => _website.Contains(website);

    public override string ToString() => string.Join(", ", _website);

    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w)
    {
        if (_website is [var one]) { w.String(one.ToString()); return default; }
        w.BeginArray(_website.Count);
        foreach (var each in _website) w.String(each.ToString());
        w.EndArray();
        return default;
    }

    /// <summary>The websites a text or a list of texts writes. One that is no website is refused.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this origin) return origin;
        var website = raw is global::app.type.item.list.@this list ? list.Items(data.Context).Select(row => (object?)row.Peek()) : [raw];
        try { return new(website.Select(each => new website.@this(each?.ToString() ?? "")).ToList(), data.Context.App.type.list[typeof(@this)]); }
        catch (global::app.error.AppException ex) { data.Fail(ex.Error); return null; }
    }
}
