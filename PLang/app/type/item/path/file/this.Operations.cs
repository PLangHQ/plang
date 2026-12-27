using System.Text;
using app.type;
using app.error;
using app.Utils;
using app.data;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path.file;

/// <summary>
/// FilePath verb implementations. Every method passes through <see cref="@this.Authorize"/> (defined on the
/// base) first, then reaches the caller's filesystem (<c>context.Filesystem</c>) — the disk, or the overlay a
/// build checks its goals over. Same-scheme MoveTo/CopyTo override the base's naive default with the
/// filesystem's own Move/Copy and the bundled-consent prompt for fresh out-of-root pairs. Every verb acts as the
/// caller: its context carries the actor asked for permission and is the context the result Data is born with.
/// </summary>
public partial class @this
{
    /// <summary>
    /// Loads a .NET assembly from this path. Gated by
    /// <see cref="@this.Authorize"/> on <c>Verb { Execute }</c> — Read grants
    /// do NOT cover Execute (Unix r/w/x model). The actor sees a separate
    /// "execute" prompt distinct from "read", so granting read access to a
    /// folder doesn't accidentally permit code loading from it.
    /// </summary>
    public override async Task<data.@this> LoadAssemblyAsync(actor.context.@this context)
    {
        if (await Authorize(Verb.execute, context) is { } early)
            return early;
        if (!context.Filesystem.IsFile(this))
            return context.Error(new global::app.error.ServiceError($"Not found: {this}", "NotFound", 404));
        try
        {
            var asm = System.Reflection.Assembly.LoadFrom(Absolute);
            return context.Ok((object)asm);
        }
        catch (System.Exception ex) when (ex is System.IO.FileNotFoundException or System.IO.FileLoadException or System.BadImageFormatException)
        {
            return context.Error(new global::app.error.ServiceError($"Failed to load assembly: {ex.Message}", "AssemblyLoadFailed", 500));
        }
    }

    // --- Reads ---------------------------------------------------------------

    /// <summary>A file lands as a <c>file</c> reference, a folder as a <c>directory</c>; nothing there is
    /// NotFound (404) now, at the read, not at first touch. The stat tells which.</summary>
    public override async Task<data.@this> Read(actor.context.@this context, global::app.type.item.template.kind.@this? template = null)
    {
        // A failure, or an ask the gate suspends on (it exits the goal), is the read's answer as it is.
        var stat = await Stat(context);
        if (!stat.Success || stat.Exits) return stat;
        var info = await stat.Value();
        if (info is not { Exists: true })
            return context.Error(new ServiceError($"Not found: {this}", "NotFound", 404));
        // The reference is born through its type, so a program's `after file create` sees it.
        if (info.IsFile == false)
            return await context.App.type.list["directory"].Create(this, context, "directory");
        // born with its template: the file type makes the reference from this path, as it declares
        var file = await context.App.type.list["file"].Kinded(null, template)
            .Create(this, context, Name.ToString());
        // the reference just made, unopened, handed to its format: one whose content carries its own proof refuses it
        // here, at the read; any other lets it stand unread
        if (!file.Success || file.Peek() is not global::app.type.item.content.@this content) return file;
        if (await content.Type.kind.Check(content, context) is { } refused) return context.Error(refused);
        return file;
    }

    /// <summary>The <c>file</c> reference's type; a location with no known format expects nothing.</summary>
    public override Task<data.@this> Expect(actor.context.@this context)
        => Task.FromResult(Known(context) ? context.Ok(Reference("file", context)) : context.Ok());

    /// <summary>Why a file of a known format isn't there at build: missing, or the stat's own error when the
    /// build may not stat it — for a warning, never a failure: the read at run asks again under its own grant.
    /// Null when it is there, or its format is unknown.</summary>
    public override async Task<global::app.error.@this?> Absence(actor.context.@this context)
    {
        if (!Known(context)) return null;
        var exists = await Exists(context);
        if (!exists.Success) return exists.Error;
        return await exists.ToBooleanAsync() ? null
            : new global::app.error.@this($"'{this}' does not exist on disk", "NotFound", 404);
    }

    public override void Add(actor.context.@this context, global::app.type.item.path.@this? source = null)
        => context.Filesystem.Add(source is @this from ? Into(from, context.Filesystem) : this);

    public override void Remove(actor.context.@this context) => context.Filesystem.Remove(this);

    // Where a file sent here lands: under this location when it is a folder, else here.
    private @this Into(@this source, global::app.type.item.path.file.filesystem.@this filesystem)
        => filesystem.IsFolder(this) ? new @this(PathHelper.Combine(Absolute, source.Name.ToString()), Type) : this;

    // A location whose extension names a format — its kind carries extensions ({binary, xyz} for an unknown one carries none).
    private bool Known(actor.context.@this context) => Kind(context).kind.Extension.Count > 0;

    internal override async Task<data.@this<global::app.type.item.binary.@this>> Bytes(actor.context.@this context)
    {
        if (await Authorize(Verb.read, context) is { } early) return data.@this<global::app.type.item.binary.@this>.From(early);
        if (!context.Filesystem.IsFile(this))
            return context.Error<global::app.type.item.binary.@this>(new global::app.error.ServiceError($"File not found: {Raw}", "NotFound", 404));
        try
        {
            return context.Ok<global::app.type.item.binary.@this>(new global::app.type.item.binary.@this(await context.Filesystem.Read(this), context.App.type.list[typeof(global::app.type.item.binary.@this)]));
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.binary.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    public override async Task<data.@this<global::app.type.item.@bool.@this>> Exists(actor.context.@this context)
    {
        if (await Authorize(Verb.read, context) is { } early) return data.@this<global::app.type.item.@bool.@this>.From(early);
        return context.Ok<global::app.type.item.@bool.@this>(context.Filesystem.IsFile(this) || context.Filesystem.IsFolder(this));
    }

    /// <summary>
    /// Truthiness of a file path is "does it exist". Routes through the gated
    /// <see cref="Exists"/> — the same shape as <c>HttpPath.AsBooleanAsync</c>:
    /// a denied or errored probe answers false. Keeps the existence check behind
    /// <see cref="@this.Authorize"/> so an out-of-root probe still needs a Read
    /// grant (in-root is free via IsInRoot).
    /// </summary>
    public override async Task<bool> AsBooleanAsync(actor.context.@this context)
    {
        var existsResult = await Exists(context);
        return existsResult.Success && await existsResult.ToBooleanAsync();
    }

    /// <summary>
    /// List directory entries matching <paramref name="pattern"/>. Returns a
    /// list of FilePaths (Data&lt;list&lt;path&gt;&gt;). A file lists as itself when its name matches.
    /// A recursive listing goes through a link to a folder as through any folder, its entries under the link's name, once
    /// the place it leads to may be read. It goes on past a folder it can't read, a link whose place was refused and one
    /// that leads back to a folder it is in: the answer's <c>skipped</c> property (<c>%files!skipped%</c>) names each
    /// folder it didn't go into, none when it went into them all. This folder itself, when it can't be read, is an error,
    /// and a question that waits is the answer.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>> List(global::app.type.item.text.@this pattern, global::app.type.item.@bool.@this recursive, actor.context.@this context, Entry entry = Entry.file)
    {
        // a pattern that names a folder (sub/*.txt, ../*) lists that folder, which its own gate judges
        if (PathHelper.GetDirectoryName(pattern.ToString()) is { Length: > 0 } inner)
            return await (inner.Trim(Separators).Length > 0 ? Combine(inner) : this).List(PathHelper.GetFileName(pattern.ToString()), recursive, context, entry);
        if (await Authorize(Verb.read, context) is { } early) return data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>.From(early);
        var filesystem = context.Filesystem;
        List<data.@this> found = [], skipped = [];
        if (entry == Entry.file && filesystem.IsFile(this))
        {
            if (System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern.ToString(), Name.ToString()))
                found.Add(new data.@this("", this, context: context));
            return Answer();
        }
        if (!filesystem.IsFolder(this))
            return context.Error<global::app.type.item.list.@this<global::app.type.item.path.@this>>(new global::app.error.ServiceError($"Directory not found: {Raw}", "NotFound", 404));

        // folder by folder, so one that can't be read is skipped alone; each folder's entries before those under it. It
        // starts where the OS lands for this folder, so every entry but a link is where it is written
        if (Location(filesystem) is not @this top) return context.Error<global::app.type.item.list.@this<global::app.type.item.path.@this>>(Loop);
        // each folder as it is on the disk, its name from this one, and the folders holding a link it was reached through
        var folders = new Queue<(@this folder, string name, @this[] linked)>([(top, "", [])]);
        // a place is asked about once: what is under one that was opened is listed with it, and one refused stays refused
        List<@this> opened = [top], refused = [];
        while (folders.TryDequeue(out var at))
        {
            var (folder, name, linked) = at;
            List<@this> entries, under;
            try
            {
                entries = filesystem.List(folder, pattern.ToString(), recursive: false, entry).ToList();
                under = recursive.Value ? filesystem.List(folder, "*", recursive: false, Entry.folder).ToList() : [];
            }
            catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
            {
                if (ReferenceEquals(folder, top))
                    return context.Error<global::app.type.item.list.@this<global::app.type.item.path.@this>>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
                skipped.Add(Named(name));
                continue;
            }
            found.AddRange(entries.Where(Shows).Select(each => Named(Under(each))));
            foreach (var each in under.Where(Shows))
            {
                if (filesystem.Link(each) is null) { folders.Enqueue((each, Under(each), linked)); continue; }
                // a link is gone into as any folder: where it leads is asked for, and one that leads to a folder on the way
                // to it, or to one that holds it, would never end
                var place = (@this)each.Location(filesystem)!;
                @this[] way = [.. linked, folder];
                if (way.Any(on => on.IsUnder(place).Value)) { skipped.Add(Named(Under(each))); continue; }
                if (refused.Contains(place)) { skipped.Add(Named(Under(each))); continue; }
                if (!opened.Any(on => place.IsUnder(on).Value))
                {
                    var answer = await each.Authorize(Verb.read, context);
                    if (answer is { Exits: true }) return data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>.From(answer);
                    if (answer != null) { refused.Add(place); skipped.Add(Named(Under(each))); continue; }
                    opened.Add(place);
                }
                folders.Enqueue((place, Under(each), way));
            }

            string Under(@this each) => PathHelper.Combine(name, each.Name.ToString());
        }
        return Answer();

        // any app's stores' folder, and all under it, is left out (plang's, never a step's), unnamed; so is a link that
        // leads nowhere
        bool Shows(@this at) => (filesystem.Link(at) is null ? at : at.Location(filesystem)) is { } place && !place.IsStore(filesystem);

        // an entry is this folder combined with its name from it — typed text included; a folder asked for is one, with
        // a list of its own
        data.@this Named(string name)
        {
            var path = (@this)Combine(name);
            return new("", entry == Entry.folder ? new folder.@this(path) : path, context: context);
        }

        data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>> Answer()
        {
            var type = context.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.path.@this>)];
            var answer = context.Ok<global::app.type.item.list.@this<global::app.type.item.path.@this>>(
                new global::app.type.item.list.@this<global::app.type.item.path.@this>(found, type));
            answer.Properties["skipped"] = new global::app.type.item.list.@this<global::app.type.item.path.@this>(skipped, type);
            return answer;
        }
    }

    public override async Task<data.@this<global::app.type.item.path.@this.StatInfo>> Stat(actor.context.@this context)
    {
        if (await Authorize(Verb.read, context) is { } early) return data.@this<global::app.type.item.path.@this.StatInfo>.From(early);
        return context.Ok<global::app.type.item.path.@this.StatInfo>(context.Filesystem.Stat(this, context));
    }

    // --- Writes --------------------------------------------------------------

    public override Task<data.@this<global::app.type.item.path.@this>> WriteText(string content, actor.context.@this context)
        => WriteBytes(Encoding.UTF8.GetBytes(content), overwrite: true, context);

    /// <summary>
    /// The write door, the file reference's value door mirrored: the file's extension is a format, and the format
    /// writes the value (<c>.pr</c> → goal's, <c>.json</c> → json). A caller says where, never how. Returns
    /// the resulting Path wrapped in Data so the .pr's typed slot round-trips.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Save(data.@this? value, actor.context.@this context)
    {
        // The file is the channel the value is written to — it opens the value, its extension's format writes it.
        var answer = await new global::app.channel.type.file.@this(this, context)
            .Write(value ?? new data.@this("", context: context));
        return answer.Success && !answer.Exits
            ? context.Ok<global::app.type.item.path.@this>(this)
            : data.@this<global::app.type.item.path.@this>.From(answer);
    }

    public override async Task<data.@this<global::app.type.item.path.@this>> WriteBytes(byte[] content, global::app.type.item.@bool.@this overwrite, actor.context.@this context)
    {
        if (await Authorize(Verb.write, context) is { } early) return data.@this<global::app.type.item.path.@this>.From(early);
        try
        {
            await context.Filesystem.Write(this, content, overwrite.Value);
            return context.Ok<global::app.type.item.path.@this>(this);
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    /// <summary>Writes the file from <paramref name="content"/> as it is read — never held whole (a download's body) —
    /// gated as a write of this place. The file is there whole, or what was there stays: a content that fails is the
    /// writer's to answer, and its failure goes on as it is.</summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Write(System.IO.Stream content, actor.context.@this context)
    {
        if (await Authorize(Verb.write, context) is { } early) return data.@this<global::app.type.item.path.@this>.From(early);
        await context.Filesystem.Write(this, content, context.CancellationToken);
        return context.Ok<global::app.type.item.path.@this>(this);
    }

    /// <summary>A file's bytes are its contents — read as they stream, gated as a read, never held whole.</summary>
    public override async Task<data.@this> Pour(System.IO.Stream into, actor.context.@this context)
    {
        if (await Authorize(Verb.read, context) is { } early) return early;
        if (!context.Filesystem.IsFile(this))
            return context.Error(new global::app.error.ServiceError($"File not found: {Raw}", "NotFound", 404));
        try
        {
            await using var file = await context.Filesystem.Open(this);
            await file.CopyToAsync(into, context.CancellationToken);
            return context.Ok();
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    /// <summary>A file packs as its contents, read as they stream (gated as a read), holding <c>file</c> with its name; a
    /// folder has no bytes of its own — a bundle packs it.</summary>
    internal override async Task<(data.@this result, string held, string? name)> Pack(data.@this self, System.IO.Stream into,
        actor.context.@this context)
    {
        if (context.Filesystem.IsFolder(this))
            return (context.Error(new global::app.error.ServiceError(
                $"{Raw} is a folder, and a folder has no bytes of its own: name a bundle — tar.gz, zip", "PackNeedsBundle", 400)), "file", null);
        return (await Pour(into, context), "file", Name.ToString());
    }

    /// <summary>The file, to read as it streams — gated as a read; or why it can't be (not allowed, not there). The
    /// caller disposes the stream.</summary>
    internal async Task<(System.IO.Stream? stream, data.@this? refused)> Open(actor.context.@this context)
    {
        if (await Authorize(Verb.read, context) is { } early) return (null, early);
        if (!context.Filesystem.IsFile(this))
            return (null, context.Error(new global::app.error.ServiceError($"File not found: {Raw}", "NotFound", 404)));
        return (await context.Filesystem.Open(this), null);
    }

    /// <summary>What the link here says, as it is written; empty when this is no link. Judged as a read of the entry
    /// itself, never of what it leads to.</summary>
    internal async Task<data.@this<global::app.type.item.text.@this>> Link(actor.context.@this context)
        => await Authorize(Verb.read, Spot(context.Filesystem), context) is { } early
            ? data.@this<global::app.type.item.text.@this>.From(early)
            : context.Ok<global::app.type.item.text.@this>(context.Filesystem.Link(this) ?? "");

    /// <summary>Whether a file is here to run. No permission is asked, so only the terminal asks it: of a name it looks
    /// for on the machine's PATH, and of a program its step was let run.</summary>
    internal bool IsProgram(global::app.type.item.path.file.filesystem.@this filesystem) => filesystem.IsFile(this);

    /// <summary>Makes this a link leading to <paramref name="target"/>, as it is written — what is here is replaced
    /// (<see cref="Clear"/>: a link itself, never what it leads to). Gated as a write.</summary>
    internal async Task<data.@this<global::app.type.item.path.@this>> Link(string target, actor.context.@this context)
    {
        if (await Clear(context) is { } kept) return data.@this<global::app.type.item.path.@this>.From(kept);
        context.Filesystem.Link(this, target);
        return context.Ok<global::app.type.item.path.@this>(this);
    }

    /// <summary>Makes room here for what is written next, taking away only what a write can't replace: a link (never what
    /// it leads to) or a folder with all it holds is gone; a file stays, for the write to replace whole or not at all.
    /// Judged as the write that follows, on the entry itself; a folder goes as a delete does, every entry asked of the
    /// gate before any is touched. Null when it is clear; else the answer to hand back whole, a refusal, a failure or a
    /// question that waits, and what is here stays.</summary>
    internal async Task<data.@this?> Clear(actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        if (await Authorize(Verb.write, Spot(filesystem), context) is { } unwritten) return unwritten;
        if (filesystem.Link(this) == null)
        {
            if (!filesystem.IsFolder(this)) return null;
            var deleted = await Delete((global::app.type.item.@bool.@this)true, context);
            return deleted.Success && !deleted.Exits ? null : deleted;
        }
        try
        {
            filesystem.Delete(this, recursive: false);
            return null;
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    /// <summary>Makes <paramref name="at"/>, inside this folder, a link leading where <paramref name="target"/> leads as
    /// this folder reads it (<see cref="Follow"/>: an absolute target from this folder, <c>..</c> never above it, each
    /// link on the way followed), written relative to the link's own folder: the OS, reading it from there, lands at the
    /// same place, inside (<c>bin/sh → /bin/busybox</c> is written <c>busybox</c>). Or why it can't be (not allowed, a
    /// link loop).</summary>
    internal async Task<data.@this<global::app.type.item.path.@this>> Link(@this at, string target, actor.context.@this context)
    {
        var folder = PathHelper.GetDirectoryName(at.Absolute) ?? Absolute;
        var from = PathHelper.GetRelativePath(Absolute, folder);
        // a relative target leads from the link's own folder; an absolute one from this folder
        var (spot, refused) = await Follow(target.StartsWith('/') || from == "." ? target : from + "/" + target, last: true, context);
        if (spot == null) return data.@this<global::app.type.item.path.@this>.From(refused!);
        return await at.Link(PathHelper.GetRelativePath(folder, spot.Absolute), context);
    }

    /// <summary>Sets who may read, write and run what is here, as someone running as themselves may: a setuid or setgid
    /// bit is dropped, and the owner always keeps read and write (and search on a folder), so it can be changed again.
    /// Gated as a write; nothing on a system with no such modes.</summary>
    internal async Task<data.@this<global::app.type.item.path.@this>> Mode(System.IO.UnixFileMode mode, actor.context.@this context)
    {
        if (await Authorize(Verb.write, context) is { } early) return data.@this<global::app.type.item.path.@this>.From(early);
        if (OperatingSystem.IsWindows()) return context.Ok<global::app.type.item.path.@this>(this);
        var permissions = mode | System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite
                   | (context.Filesystem.IsFolder(this) ? System.IO.UnixFileMode.UserExecute : 0);
        try
        {
            context.Filesystem.Mode(this, permissions & ~(System.IO.UnixFileMode.SetUser | System.IO.UnixFileMode.SetGroup));
            return context.Ok<global::app.type.item.path.@this>(this);
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    /// <summary>
    /// Where <paramref name="relative"/> lands, taking this folder as the root: each link on the way is followed as the
    /// folder's own (an absolute one from this folder, never the host's root), and <c>..</c> never climbs above it — so
    /// nothing named under this folder is ever outside it. The last part is followed only when <paramref name="last"/>
    /// (a folder entries go into), never when it is what is written. Gated as a write in this folder, which is what it is
    /// asked for: it reads only what links say; or why it can't be (not allowed, a link loop).
    /// </summary>
    internal async Task<(@this? at, data.@this? refused)> Follow(string relative, bool last, actor.context.@this context)
    {
        if (await Authorize(Verb.write, context) is { } early) return (null, early);
        return Reach(relative, last, context.Filesystem) is { } at ? (at, null)
            : (null, context.Error(new global::app.error.ServiceError($"too many links resolving {relative} in {Raw}", "LinkLoop", 400)));
    }

    /// <summary>Where the OS lands for this path, read in <paramref name="filesystem"/>: from the host's root, each link on the
    /// way followed as the OS follows it (an absolute target from the host's root, a relative one from the link's own
    /// folder), this path's own last part too when <paramref name="last"/> (an open), never when the entry itself is what
    /// is acted on (an unlink, a rename); null on a loop. Not gated: it reads only what links say.</summary>
    internal @this? Landing(global::app.type.item.path.file.filesystem.@this filesystem, bool last)
    {
        var root = PathHelper.GetPathRoot(Absolute);
        return string.IsNullOrEmpty(root) ? this : At(root).Reach(Absolute[root.Length..], last, filesystem);
    }

    // what parts a path is written in: / everywhere, \ too on Windows (a legal name character elsewhere)
    private char[] Separators => OperatingSystem.IsWindows() ? ['/', '\\'] : ['/'];

    // relative from this folder as its root, each link on the way followed (the last part only when last), .. never
    // above this folder; null past 40 links. An absolute link starts again from this folder — but a walk from a drive's
    // root (the OS's reading) starts again from the link's own drive.
    private @this? Reach(string relative, bool last, global::app.type.item.path.file.filesystem.@this filesystem)
    {
        var separator = PathHelper.DirectorySeparatorChar;
        var host = string.Equals(PathHelper.GetPathRoot(Absolute), Absolute, RootComparison);
        var root = Absolute.TrimEnd(Separators);
        var parts = new Stack<string>(relative.Split(Separators, StringSplitOptions.RemoveEmptyEntries).Reverse());
        var at = new List<string>();
        var hops = 0;
        while (parts.Count > 0)
        {
            var part = parts.Pop();
            if (part == ".") continue;
            if (part == "..") { if (at.Count > 0) at.RemoveAt(at.Count - 1); continue; }
            var here = At(root + separator + string.Join(separator, at.Append(part)));
            if ((parts.Count > 0 || last) && filesystem.Link(here) is { } link)
            {
                if (++hops > 40) return null;
                var linkRoot = PathHelper.GetPathRoot(link);
                // the link's parts go first; an absolute link starts again from this folder, or its own drive
                foreach (var linked in link[linkRoot.Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries).Reverse()) parts.Push(linked);
                if (linkRoot.Length > 0)
                {
                    at.Clear();
                    if (host && linkRoot.TrimEnd(Separators).Length > 0) root = linkRoot.TrimEnd(Separators);
                }
                continue;
            }
            at.Add(part);
        }
        return at.Count == 0 && root == Absolute.TrimEnd(Separators) ? this : At(root + separator + string.Join(separator, at));
    }

    public override async Task<data.@this<global::app.type.item.path.@this>> Append(string content, actor.context.@this context)
    {
        if (await Authorize(Verb.write, context) is { } early) return data.@this<global::app.type.item.path.@this>.From(early);
        await context.Filesystem.Append(this, content);
        return context.Ok<global::app.type.item.path.@this>(this);
    }

    public override async Task<data.@this<global::app.type.item.path.@this>> Mkdir(actor.context.@this context)
    {
        if (await Authorize(Verb.write, context) is { } early) return data.@this<global::app.type.item.path.@this>.From(early);
        try
        {
            context.Filesystem.Create(this);
            return context.Ok<global::app.type.item.path.@this>(this);
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    // --- Destructive ---------------------------------------------------------

    /// <summary>
    /// Delete with file-action options. Non-recursive directory deletes refuse
    /// non-empty directories with <c>DirectoryNotEmpty</c>; a missing target is
    /// <c>NotFound</c>. Returns the resulting Path (post-delete) wrapped in Data so the
    /// caller can read <see cref="Exists"/> on it.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Delete(global::app.type.item.@bool.@this recursive, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        // an unlink acts on the entry itself — a link removed, never what it leads to — so it is judged there
        if (await Authorize(Verb.delete, Spot(filesystem), context) is { } early) return data.@this<global::app.type.item.path.@this>.From(early);
        try
        {
            if (filesystem.Link(this) != null || filesystem.IsFile(this))
                filesystem.Delete(this, recursive: false);
            else if (filesystem.IsFolder(this))
            {
                if (!recursive.Value && filesystem.List(this, "*", recursive: false).Any())
                    return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(
                        $"Directory is not empty: {Raw}. Use recursive=true to delete contents.", "DirectoryNotEmpty", 400));
                // all it holds is deleted with it: each entry asked of the gate before any is, then each removed alone,
                // children first — a folder is a plain remove, so an entry that appeared since the check fails it
                if (recursive.Value)
                {
                    var tree = Tree(null, subfolder: true, filesystem).ToList();
                    if (await Refusal(tree, Verb.delete, Verb.delete, Spot(filesystem), null, entry => entry.Spot(filesystem), context) is { } refused)
                        return data.@this<global::app.type.item.path.@this>.From(refused);
                    foreach (var (entry, _) in Enumerable.Reverse(tree)) filesystem.Delete(entry, recursive: false);
                }
                filesystem.Delete(this, recursive: false);
            }
            else
                return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError($"Not found: {Raw}", "NotFound", 404));

            return context.Ok<global::app.type.item.path.@this>(this);
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }

    // --- Same-scheme fast paths for Move/Copy --------------------------------

    /// <summary>
    /// Same-scheme move with action-level options: each end through the gate, then one rename (<see cref="Transfer"/>).
    /// Cross-scheme moves fall through to the base default (Bytes → WriteBytes → Delete).
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> MoveTo(global::app.type.item.path.@this destination, global::app.type.item.@bool.@this overwrite, actor.context.@this context)
    {
        if (destination is not @this fileDest) return await base.MoveTo(destination, overwrite, context);
        return await Transfer(fileDest, isMove: true, overwrite.Value, subfolder: true, context);
    }

    /// <summary>
    /// Same-scheme copy with action-level options. See <see cref="MoveTo"/>.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> CopyTo(global::app.type.item.path.@this destination, global::app.type.item.@bool.@this overwrite, global::app.type.item.@bool.@this subfolder, actor.context.@this context)
    {
        if (destination is not @this fileDest) return await base.CopyTo(destination, overwrite, subfolder, context);
        return await Transfer(fileDest, isMove: false, overwrite.Value, subfolder.Value, context);
    }

    /// <summary>
    /// A same-scheme transfer: each end through the gate, then every entry it writes, before anything is touched.
    /// <paramref name="overwrite"/> and <paramref name="subfolder"/> are the action's options (file.copy / file.move).
    /// </summary>
    private async Task<data.@this<global::app.type.item.path.@this>> Transfer(@this destination, bool isMove, bool overwrite, bool subfolder, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        // Where the OS acts at each end, named once and worked out once for the whole transfer. A copy opens both: the
        // source read where it lands, what it writes written through a link. A move renames: it takes the source's entry
        // away and puts it at the destination's entry — a link there replaced, never written through — or, for a file
        // sent into a folder that is there, under where that folder lands.
        Func<@this, global::app.type.item.path.@this?> place = isMove ? end => end.Spot(filesystem) : end => end.Location(filesystem);
        var intoFolder = !filesystem.IsFolder(this) && filesystem.IsFolder(destination);
        if (place(this) is not { } source) return context.Error<global::app.type.item.path.@this>(Loop);
        if ((intoFolder ? destination.Location(filesystem) : place(destination)) is not { } target)
            return context.Error<global::app.type.item.path.@this>(destination.Loop);

        // a move carries what the folder holds in one rename: a folder that holds the stores' folder's place is never
        // moved, whether the stores are there yet or not
        if (isMove && filesystem.store.IsUnder(source).Value)
            return context.Error<global::app.type.item.path.@this>(new global::app.error.@this(
                $"{Raw} holds the app's stores' folder, which is never moved", "StoresNotMoved", 403));

        // A copy reads its source; a move reads it too (what it holds is reachable where it lands) and deletes it (the
        // name taken away): a read access alone never removes a file by moving it. Either writes its destination.
        if (await Authorize(Verb.read, source, context) is { } unread)
            return data.@this<global::app.type.item.path.@this>.From(unread);
        if (isMove && await Authorize(Verb.delete, source, context) is { } undeleted)
            return data.@this<global::app.type.item.path.@this>.From(undeleted);
        if (await Authorize(Verb.write, target, context) is { } unwritten)
            return data.@this<global::app.type.item.path.@this>.From(unwritten);

        // The entries the transfer writes, walked once: a folder's, or a file alone where it lands (under the destination
        // when that names a folder). Each asked of the gate, both ends, before anything is touched — an entry it refuses
        // refuses the transfer whole; one under the top's place is covered by the top's answer. The transfer takes this
        // walk.
        List<(@this Entry, @this? Into)> tree;
        try
        {
            tree = filesystem.IsFolder(this) ? Tree(destination, subfolder || isMove, filesystem).ToList()
                : [(this, destination.Into(this, filesystem))];
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
        if (await Refusal(tree, Verb.read, Verb.write, source, target, place, context) is { } refused)
            return data.@this<global::app.type.item.path.@this>.From(refused);

        // a folder moved over one that holds it, or that it holds, would go with what is taken away: nothing is touched
        if (isMove && overwrite && filesystem.IsFolder(this) && filesystem.IsFolder(destination)
            && (source.IsUnder(target).Value || target.IsUnder(source).Value))
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(
                $"{Raw} can't be moved over {destination.Raw}: one holds the other", "MoveOverItself", 400));

        return await PerformTransfer(destination, isMove, overwrite, tree, context);
    }

    // The entries a verb over this folder touches, each beside where it lands under to (null: nowhere — a delete): its
    // files, and its folders with all under them when subfolder; a folder before what it holds. Through the caller's
    // filesystem (the disk, or the build's overlay).
    private IEnumerable<(@this Entry, @this? Into)> Tree(@this? to, bool subfolder, global::app.type.item.path.file.filesystem.@this filesystem)
    {
        foreach (var entry in filesystem.List(this, "*", recursive: false).ToList())
        {
            var into = to == null ? null : new @this(PathHelper.Combine(to.Absolute, entry.Name.ToString()), to.Type);
            // a link is an entry of its own: never descended, never read through
            if (filesystem.Link(entry) != null || filesystem.IsFile(entry)) yield return (entry, into);
            else if (subfolder)
            {
                yield return (entry, into);
                foreach (var under in entry.Tree(into, subfolder, filesystem)) yield return under;
            }
        }
    }

    // The gate's answer for the first entry it doesn't open (a refusal, or a question that waits): each entry for verb, its into for toward, both at the place the door acts on
    // (place: where an open lands, or the entry an unlink or a rename acts on; a link entry is never opened — it is made
    // again or taken away as the link — so it is judged where it is). An entry under the top's place (from, or target
    // for where it lands) is the top's answer's; one a link leads out of it, or one in the stores' folder, is no part of
    // what the top's answer covers, and goes through the gate itself. Null when none is refused.
    private async Task<data.@this?> Refusal(IEnumerable<(@this Entry, @this? Into)> tree, Verb verb, Verb toward,
        global::app.type.item.path.@this? from, global::app.type.item.path.@this? target,
        Func<@this, global::app.type.item.path.@this?> place, actor.context.@this context)
    {
        foreach (var (entry, into) in tree)
        {
            if ((context.Filesystem.Link(entry) != null ? entry.Spot(context.Filesystem) : place(entry)) is not { } at)
                return context.Error(entry.Loop);
            if (!Covered(at, from) && await Authorize(verb, at, context) is { } refused) return refused;
            if (into == null) continue;
            if (place(into) is not { } lands) return context.Error(into.Loop);
            if (!Covered(lands, target) && await Authorize(toward, lands, context) is { } landed) return landed;
        }
        return null;

        // under the top's place, and in no app's stores
        bool Covered(global::app.type.item.path.@this at, global::app.type.item.path.@this? top)
            => top != null && at.IsUnder(top).Value && !at.IsStore(context.Filesystem);
    }

    /// <summary>
    /// Performs the same-scheme transfer post-authorization. Handles both
    /// files and directories with action-handler options (overwrite, recursive
    /// subfolders) — absorbs <c>file/code/Default.cs::Default.Copy/Move</c>.
    /// Returns the new Path (post-transfer) wrapped in Data.
    /// </summary>
    private async Task<data.@this<global::app.type.item.path.@this>> PerformTransfer(@this destination, bool isMove, bool overwrite,
        List<(@this Entry, @this? Into)> tree, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        // A folder copied whole: the entries its walk holds (its files, and its folders' when subfolder), each where it
        // lands — the entries the gate checked. A link is made again with its target as written, never read through.
        // Null when it is copied; else the answer that stopped it.
        async Task<data.@this?> Copy()
        {
            filesystem.Create(destination);
            foreach (var (entry, into) in tree)
                if (filesystem.Link(entry) is { } target)
                {
                    if (await Relink(into!, target) is { } kept) return kept;
                }
                else if (filesystem.IsFile(entry)) await filesystem.Copy(entry, into!, overwrite);
                else filesystem.Create(into!);
            return null;
        }
        // a link over a file or a link only with overwrite, and over a folder never, as a copy of a file
        async Task<data.@this?> Relink(@this at, string target)
        {
            if (filesystem.Link(at) != null || filesystem.IsFile(at))
            {
                if (!overwrite) throw new System.IO.IOException($"The file '{at}' already exists.");
                if (await at.Clear(context) is { } kept) return kept;
            }
            filesystem.Link(at, target);
            return null;
        }
        try
        {
            if (!filesystem.IsFile(this) && !filesystem.IsFolder(this))
                return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError($"Not found: {Raw}", "NotFound", 404));

            // Directory transfer ------------------------------------------------
            if (filesystem.IsFolder(this))
            {
                // what a move takes away is asked as a delete, every entry, before anything is touched
                var kept = !isMove ? await Copy()
                    : overwrite && filesystem.IsFolder(destination) ? await destination.Clear(context) : null;
                if (kept != null) return data.@this<global::app.type.item.path.@this>.From(kept);
                if (isMove) await filesystem.Move(this, destination, overwrite);
                return context.Ok<global::app.type.item.path.@this>(new @this(destination.Absolute, destination.Type) { Raw = destination.Raw });
            }

            // File transfer: the one entry the gate checked, where it lands ------
            var target = tree[0].Into!;
            if (isMove) await filesystem.Move(this, target, overwrite);
            else await filesystem.Copy(this, target, overwrite);

            // The destination as given — or, when it named a folder, the file under it.
            var destTyped = ReferenceEquals(target, destination) ? destination.Raw : destination.Combine(Name.ToString()).Raw;
            return context.Ok<global::app.type.item.path.@this>(new @this(target.Absolute, target.Type) { Raw = destTyped });
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            return context.Error<global::app.type.item.path.@this>(new global::app.error.ServiceError(ex.Message, "IOError", 500));
        }
    }
}
