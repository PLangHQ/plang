using File = global::app.type.item.path.file.@this;

namespace app.type.item.path.file.folder;

/// <summary>
/// A folder as the app's filesystem shows it: <c>%!app.filesystem.folder%</c> is the app's own, <c>folder["/x"]</c>
/// another, <c>folder.list</c> the folders in one, each a folder too. A path to a step in every way: its listing is the
/// path's own, asked for folders, so the gate, the stores left out and a question that waits come with it.
/// </summary>
internal sealed class @this : File
{
    /// <summary>The folder at <paramref name="path"/>, written as it is.</summary>
    internal @this(File path) : base(path.Absolute, path.Type)
    {
        Raw = path.Raw;
    }

    /// <summary>The folders in this one.</summary>
    [LlmBuilder]
    public Task<data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>> list(actor.context.@this context)
        => List("*", false, context, Entry.folder);

    /// <summary>In brackets, the folder at that path; a name is a member, as any path's.</summary>
    public override async ValueTask<data.@this> Get(data.@this parent, string key, bool isIndex)
    {
        if (!isIndex) return await Get(parent, key);
        var context = parent.Context;
        return global::app.type.item.path.@this.Resolve(key, context) is File path
            ? new data.@this(key, new @this(path), context: context)
            : context.NotFound(key);
    }
}
