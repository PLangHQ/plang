using app.Attributes;

namespace app.module.webserver.type.origin;

/// <summary>
/// The other websites whose pages a web server lets in (<c>%!webserver.setting.origin%</c>): one by its whole address
/// (<c>https://app.plang.is</c>), or a list of them. None to begin with.
/// </summary>
[PlangType("webserver.origin")]
public sealed class @this : name.list.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A setting holds it: no step names it as a type.</summary>
    public static new bool Internal => true;

    private readonly IReadOnlyList<website.@this> _website;

    /// <summary>None, held as <paramref name="type"/>.</summary>
    public @this(global::app.type.@this type) : this(null, null, type) { }

    // One that is no website is refused, thrown.
    private @this(object? raw, global::app.actor.context.@this? context, global::app.type.@this type) : base(raw, context, type)
        => _website = [.. Given.Select(each => new website.@this(each))];

    private protected override IReadOnlyList<string> Written => [.. _website.Select(each => each.ToString())];

    /// <summary>Whether <paramref name="website"/> is among them.</summary>
    internal bool Has(website.@this website) => _website.Contains(website);

    /// <summary>The websites a text or a list of texts writes. One that is no website is refused.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this origin) return origin;
        try { return new(raw ?? "", data.Context, data.Context.App.type.list[typeof(@this)]); }
        catch (global::app.error.AppException ex) { data.Fail(ex.Error); return null; }
    }
}
