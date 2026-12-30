namespace app.type.item.file;

/// <summary>
/// PLang <c>file</c> value — a REFERENCE: a location plus lazy content and
/// metadata. <c>read X</c> yields one with <b>nothing read</b>; the content
/// materialises (and the holding <c>Data</c> narrows to the content's type) on
/// first examination through the value door. The location/stat surface
/// (<c>!file!path</c>, <c>!file!size</c>) never triggers a content read.
///
/// <para>Substitutability: a file is-a path (the location facet), declared via
/// the static-<c>Type</c> lattice convention — same shape as <c>image</c>.
/// The scheme know-how stays on the composed <c>Path</c>
/// (<c>FilePath</c>/<c>HttpPath</c>); the reference owns content laziness.</para>
/// </summary>
[global::app.Attributes.PlangType("file")]
public sealed class @this : global::app.type.item.content.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "string";
    /// <summary>A file is made from a path.</summary>
    public static bool Takes(global::app.type.@this other) => other.Is("path");

    /// <summary>A file reference at <paramref name="path"/>, born with <paramref name="template"/>.</summary>
    public @this(global::app.type.item.path.@this path, global::app.actor.context.@this context, global::app.type.item.template.kind.@this? template = null)
        : base(typeof(@this), path, context, template) { }

    /// <summary>A file reference at <paramref name="path"/>, its type named among <paramref name="types"/> (a goal's .pr,
    /// worked out where no asker is).</summary>
    internal @this(global::app.type.item.path.@this path, global::app.type.list.@this types)
        : base(typeof(@this), path, types, null) { }

    /// <summary>A file is made from its path, as <paramref name="type"/> says: the reference to what is there,
    /// nothing read, born with the declaration's template; and from what finds it (<c>{path}</c>, as a snapshot keeps
    /// it), unread again. Anything else declines.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data) => raw switch
    {
        @this self => self,
        global::app.type.item.path.@this path => new @this(path, data.Context, (type ?? data.Type).Template),
        global::app.type.item.dict.@this found when found.Get<global::app.type.item.text.@this>("path", data.Context) is { } at
            => new @this(global::app.type.item.path.@this.Resolve(at.ToString(), data.Context), data.Context, (type ?? data.Type).Template),
        _ => null,
    };

    /// <summary>
    /// Navigation is first-touch: a file is a reference to content, so it narrows itself
    /// (read + decode by mime — json→its json host) via the Data door, which caches the decoded value
    /// back onto <paramref name="parent"/> (the file Data BECOMES its content in place, read-once),
    /// then navigates the parsed value. A read/parse failure surfaces the parent's error.
    /// </summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(
        global::app.data.@this parent, string key)
    {
        var materialized = await parent.Value();
        if (!parent.Success) return parent;
        return await materialized.Get(parent, key);
    }

    /// <summary>A file's format is known by its name, and only plang's own carries a signature, a sender or an encryption: a
    /// file of any other isn't read to say it has none.</summary>
    internal override System.Threading.Tasks.ValueTask<global::app.data.@this?> Fact(string key, global::app.data.@this parent)
        => (string.Equals(key, nameof(global::app.data.@this.Signature), System.StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, nameof(global::app.data.@this.Sender), System.StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, nameof(global::app.data.@this.Encryption), System.StringComparison.OrdinalIgnoreCase))
           && Type.kind is not global::app.type.item.wire.kind.plang.@this
            ? default : base.Fact(key, parent);

    /// <summary>Truthiness of a reference is its location's: does it exist.</summary>
    public override System.Threading.Tasks.Task<bool> AsBooleanAsync(global::app.actor.context.@this context)
        => Path.AsBooleanAsync(context);

    /// <summary>A file packs as its location does — its contents and its name.</summary>
    internal override System.Threading.Tasks.Task<(global::app.data.@this result, string held, string? name)> Pack(
        global::app.data.@this self, System.IO.Stream into, global::app.actor.context.@this context)
        => Path.Pack(self, into, context);

    /// <summary>Stat byte-size — the file's `!size` (a <c>size</c>), as its asker may read it; never reads
    /// content.</summary>
    public async System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.size.@this>> Size(global::app.actor.context.@this context)
        => Path is global::app.type.item.path.file.@this fp ? await fp.Size(context)
            : context.Ok(global::app.type.item.size.@this.Create(0, context));
}
