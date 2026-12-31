namespace app.module.webserver.type.name.list;

/// <summary>
/// The names a setting of a web server is given, each a text (<c>%!webserver.setting.proxy%</c>,
/// <c>%!webserver.setting.origin%</c>): one text, or a list of them, and written back the same way. What a name is of is
/// each kind's to read.
/// </summary>
public abstract class @this : global::app.type.item.@this
{
    /// <summary>The settings' kinds are what a step gives: none names this as a type.</summary>
    public static bool Internal => true;

    /// <summary>Those <paramref name="raw"/> names, a text or a list of texts, held as <paramref name="type"/>; none when it is
    /// null.</summary>
    private protected @this(object? raw, global::app.actor.context.@this? context, global::app.type.@this type) : base(type)
        => Given = raw == null ? []
            : [.. (raw is global::app.type.item.list.@this list ? list.Items(context!).Select(row => (object?)row.Peek()) : [raw]).Select(each => each?.ToString()?.Trim() ?? "")];

    /// <summary>The texts, as they were given.</summary>
    private protected IReadOnlyList<string> Given { get; }

    /// <summary>The texts, as they are written back.</summary>
    private protected virtual IReadOnlyList<string> Written => Given;

    /// <summary>It is one text, or a list of them.</summary>
    public override bool IsLeaf => true;

    /// <summary>None is named.</summary>
    public override System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context) => new(Given.Count == 0);

    public override string ToString() => string.Join(", ", Written);

    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w)
    {
        if (Written is [var one]) { w.String(one); return default; }
        w.BeginArray(Written.Count);
        foreach (var each in Written) w.String(each);
        w.EndArray();
        return default;
    }
}
