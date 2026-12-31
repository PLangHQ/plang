namespace app.type.item.directory;

/// <summary>
/// PLang <c>directory</c> value — a location plus its lazy listing. TERMINAL:
/// its content type is known up-front (<c>list&lt;path&gt;</c>), so it never
/// narrows. It is written as its location, never as what is in it. The listing holds
/// the children's LOCATIONS, not content-bearing files — <c>read</c> a child to get
/// content.
/// </summary>
[global::app.Attributes.PlangType("directory")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    public static string Shape => "string";
    /// <summary>A directory is made from a path.</summary>
    public static bool Takes(global::app.type.@this other) => other.Is("path");

    /// <summary>The is-a lattice — a directory is-a path.</summary>
    public static new System.Collections.Generic.IReadOnlyList<System.Type> Type { get; }
        = new[] { typeof(@this), typeof(global::app.type.item.path.@this) };

    /// <summary>The location facet.</summary>
    [global::app.LlmBuilder, global::app.Out, global::app.Store, global::app.Snapshot]
    public global::app.type.item.path.@this Path { get; }

    private global::app.type.item.list.@this<global::app.type.item.path.@this>? _list;

    /// <summary>The directory at <paramref name="path"/>, born holding <paramref name="type"/> — the app's directory.</summary>
    public @this(global::app.type.item.path.@this path, global::app.type.@this type) : base(type)
    {
        Path = path ?? throw new System.ArgumentNullException(nameof(path));
        // Born from a path — its type in this value's history, so `is path` answers from the chain.
        history.Add(path);
    }

    /// <summary>A directory is made from its path, or from the text it writes, read as a path is; born holding the app's
    /// type. Anything else declines.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data) => raw switch
    {
        @this self => self,
        global::app.type.item.path.@this path => new @this(path, data.Context!.App.type.list[typeof(@this)]),
        global::app.type.item.text.@this text when global::app.type.item.path.@this.Create(text, null, data) is { } path
            => new @this(path, data.Context!.App.type.list[typeof(@this)]),
        // what finds it, as a snapshot keeps it: unlisted again
        global::app.type.item.dict.@this found when found.Get<global::app.type.item.text.@this>("path", data.Context) is { } at
            => new @this(global::app.type.item.path.@this.Resolve(at.ToString(), data.Context), data.Context.App.type.list[typeof(@this)]),
        _ => null,
    };

    /// <summary>
    /// The children's locations as a native <c>list</c> of <c>path</c> values,
    /// listed through the path's auth gate (as the caller) on first access and cached;
    /// a directory that can't be listed answers why (the path verb's own error).
    /// </summary>
    public async System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>> List(actor.context.@this context)
    {
        if (_list != null) return context.Ok<global::app.type.item.list.@this<global::app.type.item.path.@this>>(_list);
        var listed = await Path.List(context);
        if (listed.Success) _list = (await listed.Value())!;
        return listed;
    }

    /// <summary>The item membership hook — routes to the listing rule below. The needle is read through its value door;
    /// one that holds nothing is no name.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(global::app.data.@this needle)
        => await needle.Value() is { IsNull: false } value && await Contains(await value.Letters(needle.Context), needle.Context);

    /// <summary>Membership is over the LISTING's locations (a directory "contains"
    /// a name when some child's location carries it) — never over content.</summary>
    public async System.Threading.Tasks.Task<bool> Contains(string needle, actor.context.@this context)
    {
        if (string.IsNullOrEmpty(needle)) return false;
        // membership answers a bool, so a directory that can't be listed says why as a thrown program error
        var listed = await List(context);
        if (!listed.Success) throw new global::app.error.AppException(listed.Error!);
        foreach (var slot in (await listed.Value())!.Slots())
            if ((slot is global::app.data.@this d ? d.Peek() : slot)?.ToString()?.Contains(needle, System.StringComparison.OrdinalIgnoreCase) == true)
                return true;
        return false;
    }

    /// <summary>Truthiness — does the directory exist, as its asker may see.</summary>
    public override System.Threading.Tasks.Task<bool> AsBooleanAsync(global::app.actor.context.@this context)
        => Path.AsBooleanAsync(context);

    /// <summary>Whether the folder is there, never listed to know.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Exists(
        global::app.actor.context.@this context)
        => Path.Exists(context);

    /// <summary>A directory with nothing in it is empty. One that can't be listed says why, as a thrown program
    /// error.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> IsEmpty(global::app.actor.context.@this context)
    {
        var listed = await List(context);
        if (!listed.Success) throw new global::app.error.AppException(listed.Error!);
        return (await listed.Value())!.CountRaw == 0;
    }

    public override string ToString() => Path.ToString();

    /// <summary>A directory writes its path, in every view, listed or not: never what is in it, so nothing is asked of
    /// the disk.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
        => Path.Output(writer);
}
