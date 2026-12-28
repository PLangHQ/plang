using System.IO.Compression;
using File = global::app.type.item.path.file.@this;
using Place = global::app.type.item.path.file.place.@this;

namespace app.module.archive.type.archive.kind.oci.layer;

/// <summary>
/// A container image's layer — a tar, plain or gzip, unpacked over the layers before it. Its whiteouts remove what
/// earlier layers put there: <c>.wh.x</c> removes x, <c>.wh..wh..opq</c> empties its folder of what came before (this
/// layer's own entries come after). A whiteout itself never lands.
/// </summary>
public sealed class @this : tar.@this
{
    private const string Whiteout = ".wh.", Opaque = ".wh..wh..opq";

    public @this(global::app.type.@this owner) : base("oci.layer", owner) { }

    /// <summary>A layer has no suffix of its own: it is named (<c>as oci.layer</c>).</summary>
    public override string? Suffix => null;

    /// <summary>A layer is a tar, gzip-compressed when its first bytes say so.</summary>
    protected override System.IO.Stream Open(System.IO.Stream from)
    {
        var start = new code.peeked(from);
        return start.Start is [0x1f, 0x8b, ..] ? new GZipStream(start, CompressionMode.Decompress) : start;
    }

    protected override async Task<global::app.data.@this> Land(bundle.entry.@this entry, File into, cap.@this cap,
        global::app.actor.context.@this context)
    {
        if (!entry.Leaf.StartsWith(Whiteout, StringComparison.Ordinal)) return await base.Land(entry, into, cap, context);
        var (folder, refused) = await into.Follow(entry.Folder, last: true, context);
        if (folder == null) return refused!;
        if (entry.Leaf == Opaque)
        {
            var stat = await folder.Stat(context);
            if (!stat.Success || stat.Exits) return stat;
            // no folder there holds nothing
            if ((await stat.Value())!.IsFile != false) return context.Ok();
            return await (await folder.Authorize(global::app.type.item.path.verb.read, context)).Use<Place>(place => Emptied(place, context));
        }
        var (removed, unfollowed) = await Under(folder, entry.Leaf[Whiteout.Length..], context);
        if (removed == null) return unfollowed ?? context.Ok();
        var taken = await removed.Delete((global::app.type.item.@bool.@this)true, context);
        // one that names nothing there has nothing to remove
        return taken.Error is { Key: "NotFound" } ? context.Ok() : taken;
    }

    // All the folder at place holds taken away, its links wherever they lead: each is asked as the delete it is.
    private async Task<global::app.data.@this> Emptied(Place place, global::app.actor.context.@this context)
    {
        List<File> held;
        try
        {
            held = place.Tree(context.Filesystem).Select(under => under.Entry)
                .Where(entry => global::app.Utils.PathHelper.GetDirectoryName(entry.Absolute) == place.Absolute
                    && !entry.IsStore(context.Filesystem)).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return context.Error(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
        foreach (var entry in held)
        {
            var gone = await entry.Delete((global::app.type.item.@bool.@this)true, context);
            if (!gone.Success || gone.Exits) return gone;
        }
        return context.Ok();
    }
}
