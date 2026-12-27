using File = global::app.type.item.path.file.@this;
using Kind = global::app.module.archive.type.archive.kind.bundle.entry.Kind;

namespace app.module.archive.type.archive.kind.bundle;

/// <summary>
/// A bundle — a folder held in one archive (<c>tar</c>, <c>tar.gz</c>, <c>zip</c>, <c>oci.layer</c>). Each format reads
/// and writes its own entries; what an entry may do to the folder it unpacks into is decided here, once, for every
/// format. Nothing in it lands outside that folder: a name with <c>..</c> stays inside, a link in the folder is followed
/// as the folder's own (an absolute one from the folder, never the host's root), a link unpacked is written as the folder
/// reads it — relative from where it is to where it leads inside (<c>bin/sh → /bin/busybox</c> lands as
/// <c>busybox</c>), so the OS reads it inside for every step after the unpack — a file written over a link replaces
/// the link, a hard link is a copy of a file inside or nothing, nothing is written over the folder itself. Devices and
/// fifos are never made; a setuid or setgid bit is dropped and the owner always keeps read and write. The whole unpack
/// writes at most its cap. Every read and write goes through the folder's gated verbs.
/// </summary>
public abstract class @this : kind.@this
{
    // the mode a packed entry is given: a folder anyone may enter, a file its owner may write
    private const System.IO.UnixFileMode Folder = (System.IO.UnixFileMode)0b111_101_101, File_ = (System.IO.UnixFileMode)0b110_100_100;

    protected @this(string name, global::app.type.@this owner) : base(name, owner) { }

    /// <summary>The entries <paramref name="from"/> holds, in order; each entry's content is read before the next is
    /// asked for.</summary>
    protected abstract IAsyncEnumerable<entry.@this> Entries(System.IO.Stream from, CancellationToken ct);

    /// <summary>Writes <paramref name="entries"/> into <paramref name="into"/>, in this format, at
    /// <paramref name="level"/>.</summary>
    protected abstract Task Write(System.IO.Stream into, IAsyncEnumerable<entry.@this> entries,
        global::app.module.archive.setting.Level level, CancellationToken ct);

    /// <summary>A bundle packs a folder — the value read as a path (<c>/photos</c> names it) — its files, folders and
    /// links, each read through its gate, holding the folder by its name.</summary>
    internal override async Task<(global::app.data.@this result, held.@this? held)> Pack(global::app.data.@this self,
        global::app.type.item.@this value, System.IO.Stream into, global::app.module.archive.setting.Level level,
        global::app.actor.context.@this context)
    {
        var none = new global::app.error.ServiceError($"a {Name} packs a folder, and %{self.Name}% is none", "PackNeedsFolder", 400);
        if (await self.As<global::app.type.item.path.@this>().Value() is not File folder) return (context.Error(none), null);
        var stat = await folder.Stat(context);
        if (!stat.Success || stat.Exits) return (stat, null);
        if ((await stat.Value())!.IsFile != false) return (context.Error(none), null);
        var files = await folder.List("*", true, context);
        if (!files.Success || files.Exits) return (files, null);
        var folders = await folder.List("*", true, context, global::app.type.item.path.Entry.folder);
        if (!folders.Success || folders.Exits) return (folders, null);
        var under = (await folders.Value())!.Items().ToHashSet();
        // the folders the listing didn't go into: a link is packed as the link; one that can't be read stops the pack
        var skipped = (folders.Properties["skipped"] as global::app.type.item.list.@this<global::app.type.item.path.@this>)?.Items().ToHashSet() ?? [];
        var listed = (await files.Value())!.Items();

        // why the walk ended before all was written: what the pack answers
        global::app.data.@this? stopped = null;
        await Write(into, Walk(), level, context.CancellationToken);
        return stopped != null ? (stopped, null)
            : (context.Ok(), new held.@this(context.App.type.list[typeof(held.@this)], "folder", folder.Name.ToString()));

        // What the folder holds, as entries named from it: each folder, a link as what it says, a file with its content.
        // Each link and file is asked of its gate once, as it is reached.
        async IAsyncEnumerable<entry.@this> Walk()
        {
            foreach (var at in under.Concat(listed).OfType<File>())
            {
                // its name from the folder, / between its parts, as a bundle writes it
                var name = global::app.Utils.PathHelper.GetRelativePath(folder.Absolute, at.Absolute).Replace('\\', '/');
                if (IsLink(at, context))
                {
                    var link = await at.Link(context);
                    if (!link.Success || link.Exits) { stopped = link; yield break; }
                    yield return new entry.@this(name, Kind.Link, File_, (await link.Value())!.ToString());
                }
                else if (skipped.Contains(at))
                {
                    stopped = context.Error(new global::app.error.ServiceError($"{at} can't be read, so {folder} isn't packed", "IOError", 500));
                    yield break;
                }
                else if (under.Contains(at))
                    yield return new entry.@this(name, Kind.Folder, Folder);
                else
                {
                    var (content, refused) = await at.Open(context);
                    if (content == null) { stopped = refused; yield break; }
                    await using (content)
                        yield return new entry.@this(name, Kind.File, File_, content: content);
                }
            }
        }
    }

    /// <summary>Unpacks <paramref name="from"/> into the folder <paramref name="into"/>, writing at most
    /// <paramref name="max"/> — gated as a write there. A bundle unpacks into a folder, never into a value. Answers the
    /// folder, or why it couldn't.</summary>
    internal override async Task<global::app.data.@this> Unpack(System.IO.Stream from, held.@this? held, File? into,
        global::app.type.item.size.@this max, global::app.actor.context.@this context)
    {
        if (into == null)
            return context.Error(new global::app.error.ServiceError(
                $"a {Name} unpacks into a folder: say where (unpack … into /folder)", "UnpackNeedsFolder", 400));
        var folder = await into.Mkdir(context);
        if (!folder.Success || folder.Exits) return folder;
        var cap = new cap.@this(max);
        // the links it makes, by name — read again once all is unpacked, as a later entry can change where one leads
        var links = new List<string>();
        try
        {
            await foreach (var entry in Entries(from, context.CancellationToken))
            {
                if (entry.Name.Length == 0) continue;
                var landed = await Land(entry, into, cap, context);
                if (!landed.Success || landed.Exits) return landed;
                if (entry.Kind == Kind.Link) links.Add(entry.Name);
            }
            if (await Leaving(into, links, context) is { } leaving) return leaving;
            return context.Ok<global::app.type.item.path.@this>(into);
        }
        catch (global::app.error.AppException refused)
        {
            return context.Error(refused.Error);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or FormatException or UnauthorizedAccessException)
        {
            return context.Error(new global::app.error.ServiceError($"Could not unpack {Name} into {into.Raw}: {ex.Message}", "UnpackFailed", 500));
        }
    }

    // Each link the unpack made, read the OS's way in the folder's final state: the first that leads outside the folder
    // is removed, and is the unpack's refusal, naming it. A link replaced since (a file, a folder) is none to read.
    private async Task<global::app.data.@this?> Leaving(File into, IEnumerable<string> names, global::app.actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        if (into.Landing(filesystem, last: true) is not { } inside) return null;
        foreach (var name in names.Distinct())
        {
            var (at, _) = await Under(into, name, context);
            if (at == null) continue;
            // what is no link lands where it is, inside; a loop leads nowhere: the OS refuses it too
            if (at.Landing(filesystem, last: true) is not { } lands || lands.IsUnder(inside).Value)
                continue;
            // a delete refused, failed or waiting for its answer is the answer: the link is still there
            var removed = await at.Delete(context);
            if (!removed.Success || removed.Exits) return removed;
            return context.Error(new global::app.error.ServiceError(
                $"the link {name} unpacked into {into.Raw} leads outside it, to {lands.Absolute} — it was removed", "LinkLeaves", 400));
        }
        return null;
    }

    // Whether a link is here: it lands elsewhere than its own entry. Nothing is read, so nothing is asked.
    private bool IsLink(File at, global::app.actor.context.@this context)
        => !Equals(at.Location(context.Filesystem), at.Spot(context.Filesystem));

    /// <summary>One entry, landed where it belongs inside <paramref name="into"/>. A format whose entries mean more
    /// (a layer's whiteouts) answers them first.</summary>
    protected virtual async Task<global::app.data.@this> Land(entry.@this entry, File into, cap.@this cap,
        global::app.actor.context.@this context)
    {
        var (at, refused) = await Under(into, entry.Name, context);
        if (at == null) return refused ?? context.Ok();
        switch (entry.Kind)
        {
            case Kind.Folder:
                // a link there makes room for the folder
                if (IsLink(at, context) && await at.Clear(context) is { } linked) return linked;
                var folder = await at.Mkdir(context);
                return folder.Success && !folder.Exits ? await at.Mode(entry.Mode, context) : folder;
            case Kind.File:
                if (await at.Clear(context) is { } kept) return kept;
                var file = entry.Content == null ? await at.WriteBytes([], overwrite: true, context) : await at.Write(cap.Over(entry.Content, entry.Length), context);
                return file.Success && !file.Exits ? await at.Mode(entry.Mode, context) : file;
            case Kind.Link:
                // written as the folder reads it, so the OS reads it inside for every step after the unpack
                return await into.Link(at, entry.Target ?? "", context);
            case Kind.HardLink:
                // a copy of the file it names inside the folder — a hard link needs link(2); a copy is the same bytes
                var (target, unfollowed) = await into.Follow(entry.Target ?? "", last: true, context);
                if (target == null) return unfollowed!;
                if (await at.Clear(context) is { } stays) return stays;
                var stat = await target.Stat(context);
                if (!stat.Success || stat.Exits) return stat;
                if ((await stat.Value())!.IsFile != true) return context.Ok();
                return await target.CopyTo(at, (global::app.type.item.@bool.@this)true, (global::app.type.item.@bool.@this)false, context);
            default:
                // devices, fifos and the rest: never made by someone unpacking as themselves
                return context.Ok();
        }
    }
}
