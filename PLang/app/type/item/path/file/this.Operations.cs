using System.Text;
using app.type;
using app.error;
using app.Utils;
using app.data;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path.file;

/// <summary>
/// FilePath verb implementations. Every method asks the gate first, then acts on the place it answers, in the caller's
/// filesystem (<c>context.Filesystem</c>) — the disk, or the overlay a build checks its goals over — and never on this
/// path again, which by then may lead elsewhere: this one is only what the answer names. Same-scheme MoveTo/CopyTo
/// override the base's naive default with the filesystem's own Move/Copy. Every verb acts as the caller: its context
/// carries the actor asked for permission and is the context the result Data is born with.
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
        return await Touch(await Authorize(Verb.execute, context), place => Task.FromResult(Load(place)), context);

        data.@this Load(Place place)
        {
            if (context.Filesystem.Stat(place, context).IsFile != true)
                return context.Error(new global::app.error.ServiceError($"Not found: {this}", "NotFound", 404));
            try
            {
                // by its name, as the OS starts a program: what it needs is looked for beside it
                context.Filesystem.Look(place);
                return context.Ok((object)System.Reflection.Assembly.LoadFrom(Absolute));
            }
            catch (System.Exception ex) when (ex is System.IO.FileNotFoundException or System.IO.FileLoadException or System.BadImageFormatException)
            {
                return context.Error(new global::app.error.ServiceError($"Failed to load assembly: {ex.Message}", "AssemblyLoadFailed", 500));
            }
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
        => data.@this<global::app.type.item.binary.@this>.From(await Touch(await Authorize(Verb.read, context), async place =>
            context.Filesystem.Stat(place, context).IsFile != true
                ? context.Error(new global::app.error.ServiceError($"File not found: {Raw}", "NotFound", 404))
                : context.Ok<global::app.type.item.binary.@this>(new global::app.type.item.binary.@this(await context.Filesystem.Read(place), context.App.type.list[typeof(global::app.type.item.binary.@this)])),
            context));

    public override async Task<data.@this<global::app.type.item.@bool.@this>> Exists(actor.context.@this context)
        => data.@this<global::app.type.item.@bool.@this>.From(await Touch(await Authorize(Verb.read, context), place =>
            Task.FromResult<data.@this>(context.Ok<global::app.type.item.@bool.@this>(context.Filesystem.Stat(place, context).Exists)), context));

    /// <summary>
    /// Truthiness of a file path is "does it exist". Routes through the gated
    /// <see cref="Exists"/> — the same shape as <c>HttpPath.AsBooleanAsync</c>:
    /// a denied or errored probe answers false. Keeps the existence check behind
    /// <see cref="@this.Authorize"/> so an out-of-root probe still needs a Read
    /// grant (in the app's own folder none is needed).
    /// </summary>
    public override async Task<bool> AsBooleanAsync(actor.context.@this context)
    {
        var existsResult = await Exists(context);
        return existsResult.Success && await existsResult.ToBooleanAsync();
    }

    /// <summary>
    /// List directory entries matching <paramref name="pattern"/>. Returns a
    /// list of FilePaths (Data&lt;list&lt;path&gt;&gt;). A file lists as itself when its name matches.
    /// A recursive listing goes through a folder once, however many links lead to it: the folders that are there first, then
    /// the links by name, each to a folder not listed yet, its entries under the link's name, once the place it leads to
    /// may be read. It goes on past a folder it can't read, a link whose place was refused and one that leads above a folder
    /// on the way to it: the answer's <c>skipped</c> property (<c>%files!skipped%</c>) names each folder whose files aren't
    /// in it, none when all are. A link that leads nowhere isn't listed. This folder itself, when it can't be read, is an
    /// error, and a question that waits is the answer.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>> List(global::app.type.item.text.@this pattern, global::app.type.item.@bool.@this recursive, actor.context.@this context, Entry entry = Entry.file)
    {
        // a pattern that names a folder (sub/*.txt, ../*) lists that folder, which its own gate judges
        if (PathHelper.GetDirectoryName(pattern.ToString()) is { Length: > 0 } inner)
            return await (inner.Trim(Separators).Length > 0 ? Combine(inner) : this).List(PathHelper.GetFileName(pattern.ToString()), recursive, context, entry);
        return data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>.From(
            await Touch(await Authorize(Verb.read, context), place => List(place, pattern.ToString(), recursive.Value, entry, context), context));
    }

    // The listing of top, the place the gate judged for this folder.
    private async Task<data.@this> List(Place top, string pattern, bool recursive, Entry entry, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        List<data.@this> found = [], skipped = [];
        var stat = filesystem.Stat(top, context);
        if (entry == Entry.file && stat.IsFile == true)
        {
            if (System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, Name.ToString()))
                found.Add(new data.@this("", this, context: context));
            return Answer();
        }
        if (stat.IsFile != false)
            return context.Error(new global::app.error.ServiceError($"Directory not found: {Raw}", "NotFound", 404));

        // folder by folder, so one that can't be read is skipped alone; each folder's entries before those under it. It
        // starts where the OS lands for this folder, so every entry but a link is where it is written.
        // Each folder as it is on the disk, its name from this one, and the folders holding a link it was reached through
        var folders = new Queue<(Place folder, string name, Place[] linked)>([(top, "", [])]);
        // the links to folders wait until every folder that is there is gone through, then go by name: the names a listing
        // gives are the same on every machine
        var links = new PriorityQueue<(@this link, string name, Place[] way), string>(StringComparer.Ordinal);
        // the folders gone through, by where they are: each once, however many links lead to it
        var through = new HashSet<string>(StringComparer.FromComparison(RootComparison));
        // a place is asked about once: one refused stays refused
        List<@this> refused = [];
        while (true)
        {
            if (!folders.TryDequeue(out var at))
            {
                if (!links.TryDequeue(out var next, out _)) return Answer();
                // where it leads now; one that leads nowhere by now is no folder, and what is listed anyway is there
                // under its own name
                if (next.link.Location(filesystem) is not { } lands || through.Contains(lands.Absolute)) continue;
                // one that leads above a folder on the way to it isn't gone into: it would be listed from inside itself
                if (next.way.Any(on => on.IsUnder(lands).Value) || refused.Contains(lands)) { skipped.Add(Named(next.name)); continue; }
                var answer = await next.link.Authorize(Verb.read, lands, context);
                if (answer.Exits) return answer;
                if (!answer.Success) { refused.Add((@this)lands); skipped.Add(Named(next.name)); continue; }
                at = ((Place)answer.Peek(), next.name, next.way);
            }
            var (folder, name, linked) = at;
            if (!through.Add(folder.Absolute)) continue;
            List<@this> entries, under;
            try
            {
                entries = filesystem.List(folder, pattern, recursive: false, entry).ToList();
                under = recursive ? filesystem.List(folder, "*", recursive: false, Entry.folder).ToList() : [];
            }
            catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
            {
                if (ReferenceEquals(folder, top)) throw;
                skipped.Add(Named(name));
                continue;
            }
            found.AddRange(entries.Where(Shows).Select(each => Named(Under(each))));
            foreach (var each in under.Where(Shows))
            {
                if (filesystem.Link(each) != null) links.Enqueue((each, Under(each), [.. linked, folder]), Under(each));
                else if (folder.Under(each, filesystem) is { } inside) folders.Enqueue((inside, Under(each), linked));
            }

            string Under(@this each) => PathHelper.Combine(name, each.Name.ToString());
        }

        // any app's stores' folder, and all under it, is left out (plang's, never a step's), unnamed; so is a link that
        // leads nowhere
        bool Shows(@this at)
            => filesystem.Link(at) is null ? !at.IsStore(filesystem)
                : at.Location(filesystem) is @this lands && !lands.IsStore(filesystem) && (filesystem.IsFile(lands) || filesystem.IsFolder(lands));

        // an entry is this folder combined with its name from it — typed text included; a folder asked for is one, with
        // a list of its own
        data.@this Named(string name)
        {
            var path = (@this)Combine(name);
            return new("", entry == Entry.folder ? new folder.@this(path) : path, context: context);
        }

        data.@this Answer()
        {
            var type = context.App.type.list[typeof(global::app.type.item.list.@this<global::app.type.item.path.@this>)];
            var answer = context.Ok<global::app.type.item.list.@this<global::app.type.item.path.@this>>(
                new global::app.type.item.list.@this<global::app.type.item.path.@this>(found, type));
            answer.Properties["skipped"] = new global::app.type.item.list.@this<global::app.type.item.path.@this>(skipped, type);
            return answer;
        }
    }

    public override async Task<data.@this<global::app.type.item.path.@this.StatInfo>> Stat(actor.context.@this context)
        => data.@this<global::app.type.item.path.@this.StatInfo>.From(await Touch(await Authorize(Verb.read, context), place =>
            Task.FromResult<data.@this>(context.Ok<global::app.type.item.path.@this.StatInfo>(context.Filesystem.Stat(place, context))), context));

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
        => data.@this<global::app.type.item.path.@this>.From(await (await Authorize(Verb.write, context)).Use<Place>(place =>
            Write(place, content, overwrite.Value, context)));

    /// <summary>Writes <paramref name="content"/> at <paramref name="place"/>, which the gate answered for this path: a
    /// writer that asked before it had the content asks once.</summary>
    internal Task<data.@this> Write(Place place, byte[] content, bool overwrite, actor.context.@this context)
        => Touch(context.Ok<global::app.type.item.path.@this>(place), async at =>
        {
            using var _ = await context.Filesystem.@lock.Wait(at, context.CancellationToken);
            await context.Filesystem.Write(at, content, overwrite);
            return context.Ok<global::app.type.item.path.@this>(this);
        }, context);

    /// <summary>Writes the file from <paramref name="content"/> as it is read — never held whole (a download's body) —
    /// gated as a write of this place. The file is there whole, or what was there stays: a content that fails is the
    /// writer's to answer, and its failure goes on as it is.</summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Write(System.IO.Stream content, actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(await (await Authorize(Verb.write, context)).Use<Place>(place =>
            Write(place, content, context)));

    /// <summary>Writes <paramref name="content"/> as it is read at <paramref name="place"/>, which the gate answered for
    /// this path. An IO failure goes on as it is: it may be the content's.</summary>
    internal async Task<data.@this> Write(Place place, System.IO.Stream content, actor.context.@this context)
    {
        try
        {
            await context.Filesystem.Write(place, content, context.CancellationToken);
            return context.Ok<global::app.type.item.path.@this>(this);
        }
        catch (AppException ex) { return context.Error(ex.Error); }
    }

    /// <summary>A file's bytes are its contents — read as they stream, gated as a read, never held whole.</summary>
    public override async Task<data.@this> Pour(System.IO.Stream into, actor.context.@this context)
        => await Touch(await Authorize(Verb.read, context),
            place => Pour(place, context.Filesystem.Stat(place, context), into, context), context);

    // The bytes of the file at the place the gate judged, there as stat says.
    private async Task<data.@this> Pour(Place place, StatInfo stat, System.IO.Stream into, actor.context.@this context)
    {
        if (stat.IsFile != true)
            return context.Error(new global::app.error.ServiceError($"File not found: {Raw}", "NotFound", 404));
        await using var file = await context.Filesystem.Open(place);
        await file.CopyToAsync(into, context.CancellationToken);
        return context.Ok();
    }

    /// <summary>A file packs as its contents, read as they stream (gated as a read), holding <c>file</c> with its name; a
    /// folder has no bytes of its own — a bundle packs it.</summary>
    internal override async Task<(data.@this result, string held, string? name)> Pack(data.@this self, System.IO.Stream into,
        actor.context.@this context)
        => (await Touch(await Authorize(Verb.read, context), async place =>
        {
            var stat = context.Filesystem.Stat(place, context);
            if (stat.IsFile == false)
                return context.Error(new global::app.error.ServiceError(
                    $"{Raw} is a folder, and a folder has no bytes of its own: name a bundle — tar.gz, zip", "PackNeedsBundle", 400));
            return await Pour(place, stat, into, context);
        }, context), "file", Name.ToString());

    /// <summary>The file, to read as it streams — gated as a read; or why it can't be (not allowed, not there). The
    /// caller disposes the stream.</summary>
    internal async Task<(System.IO.Stream? stream, data.@this? refused)> Open(actor.context.@this context)
        => await Open(await Authorize(Verb.read, context), context);

    /// <summary>The file at the place in <paramref name="allowed"/>, what the gate answered for this path or for the folder
    /// it is in, to read as it streams.</summary>
    internal async Task<(System.IO.Stream? stream, data.@this? refused)> Open(data.@this allowed, actor.context.@this context)
    {
        System.IO.Stream? stream = null;
        var answer = await Touch(allowed, async place =>
        {
            if (context.Filesystem.Stat(place, context).IsFile != true)
                return context.Error(new global::app.error.ServiceError($"File not found: {Raw}", "NotFound", 404));
            stream = await context.Filesystem.Open(place);
            return context.Ok();
        }, context);
        return stream != null ? (stream, null) : (null, answer);
    }

    /// <summary>Whether a file is here to run. No permission is asked, so only the terminal asks it: of a name it looks
    /// for on the machine's PATH, and of a program its step was let run.</summary>
    internal bool IsProgram(global::app.type.item.path.file.filesystem.@this filesystem) => filesystem.IsFile(this);

    /// <summary>Makes this a link leading to <paramref name="target"/>, as it is written — what is here is replaced
    /// (<see cref="Clear"/>: a link itself, never what it leads to). Gated as a write.</summary>
    internal async Task<data.@this<global::app.type.item.path.@this>> Link(string target, actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(
            await Touch(await Authorize(Verb.write, Spot(context.Filesystem), context), async place =>
            {
                if (await Clear(place, context) is { } kept) return kept;
                using var _ = await context.Filesystem.@lock.Wait(place, context.CancellationToken);
                context.Filesystem.Link(place, target);
                return context.Ok<global::app.type.item.path.@this>(this);
            }, context));

    /// <summary>Makes room here for what is written next, taking away only what a write can't replace: a link (never what
    /// it leads to) or a folder with all it holds is gone; a file stays, for the write to replace whole or not at all.
    /// Judged as the write that follows, on the entry itself; a folder goes as a delete does, every entry asked of the
    /// gate before any is touched. Null when it is clear; else the answer to hand back whole, a refusal, a failure or a
    /// question that waits, and what is here stays.</summary>
    internal async Task<data.@this?> Clear(actor.context.@this context)
    {
        var answer = await Touch(await Authorize(Verb.write, Spot(context.Filesystem), context), async place =>
            await Clear(place, context) ?? context.Ok(), context);
        return answer.Success && !answer.Exits ? null : answer;
    }

    // The room made at place, the entry itself, once the write that follows may be there.
    private async Task<data.@this?> Clear(Place place, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        if (filesystem.Link(place) == null)
        {
            if (!filesystem.IsFolder(place)) return null;
            var deleted = await place.Delete((global::app.type.item.@bool.@this)true, context);
            return deleted.Success && !deleted.Exits ? null : deleted;
        }
        filesystem.Delete(place, recursive: false);
        return null;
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
        => data.@this<global::app.type.item.path.@this>.From(await Touch(await Authorize(Verb.write, context), place =>
        {
            var permissions = mode | System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite
                       | (context.Filesystem.IsFolder(place) ? System.IO.UnixFileMode.UserExecute : 0);
            if (!OperatingSystem.IsWindows())
                context.Filesystem.Mode(place, permissions & ~(System.IO.UnixFileMode.SetUser | System.IO.UnixFileMode.SetGroup));
            return Task.FromResult<data.@this>(context.Ok<global::app.type.item.path.@this>(this));
        }, context));

    /// <summary>
    /// Where <paramref name="relative"/> lands, taking this folder as the root: each link on the way is followed as the
    /// folder's own (an absolute one from this folder, never the host's root), and <c>..</c> never climbs above it — so
    /// nothing named under this folder is ever outside it. The last part is followed only when <paramref name="last"/>
    /// (a folder entries go into), never when it is what is written. Gated as a write in this folder, which is what it is
    /// asked for: it reads only what links say; or why it can't be (not allowed, a link loop).
    /// </summary>
    internal async Task<(@this? at, data.@this? refused)> Follow(string relative, bool last, actor.context.@this context)
    {
        @this? at = null;
        // what it answers is a path in this folder as written, asked about by whoever acts on it
        var answer = await (await Authorize(Verb.write, context)).Use<Place>(_ =>
        {
            at = Reach(relative, last, context.Filesystem);
            return Task.FromResult(at != null ? context.Ok()
                : context.Error(new global::app.error.ServiceError($"too many links resolving {relative} in {Raw}", "LinkLoop", 400)));
        });
        return at != null ? (at, null) : (null, answer);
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

    /// <summary>The value is written by the file's channel, as a save's is; where it is added is asked first, before the
    /// value is opened. The file's kind says how it is added to (<see cref="global::app.type.kind.@this.Append"/>), and no one
    /// else writes the file from its look at it until it is written.</summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Append(global::app.module.file.Append action, actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(await Touch(await Authorize(Verb.write, context), place =>
            new global::app.channel.type.file.@this(this, context).Use(action.Value, content => action.Text(content, async text =>
            {
                var filesystem = context.Filesystem;
                using var _ = await filesystem.@lock.Wait(place, context.CancellationToken);
                long? from;
                byte[] end;
                try
                {
                    (from, end) = await Kind(context).kind.Append(System.Text.Encoding.UTF8.GetBytes(text),
                        () => filesystem.IsFile(place) ? filesystem.Open(place) : Task.FromResult(System.IO.Stream.Null));
                }
                catch (AppException ex)
                {
                    return context.Error(new global::app.error.@this($"nothing was added to {Raw}", "NotAppended", 400) { list = [ex.Error] });
                }
                await filesystem.Append(place, end, from);
                return context.Ok<global::app.type.item.path.@this>(this);
            })), context));

    public override async Task<data.@this<global::app.type.item.path.@this>> Mkdir(actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(await Touch(await Authorize(Verb.write, context), place =>
        {
            context.Filesystem.Create(place);
            return Task.FromResult<data.@this>(context.Ok<global::app.type.item.path.@this>(this));
        }, context));

    // --- Destructive ---------------------------------------------------------

    /// <summary>
    /// Delete with file-action options. Non-recursive directory deletes refuse
    /// non-empty directories with <c>DirectoryNotEmpty</c>; a missing target is
    /// <c>NotFound</c>. Returns the resulting Path (post-delete) wrapped in Data so the
    /// caller can read <see cref="Exists"/> on it.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Delete(global::app.type.item.@bool.@this recursive, actor.context.@this context)
        // an unlink acts on the entry itself — a link removed, never what it leads to — so it is judged there
        => data.@this<global::app.type.item.path.@this>.From(
            await Touch(await Authorize(Verb.delete, Spot(context.Filesystem), context), async place =>
            {
                var filesystem = context.Filesystem;
                if (filesystem.Link(place) != null || filesystem.IsFile(place))
                {
                    filesystem.Delete(place, recursive: false);
                    return context.Ok<global::app.type.item.path.@this>(this);
                }
                if (!filesystem.IsFolder(place))
                    return context.Error(new global::app.error.ServiceError($"Not found: {Raw}", "NotFound", 404));
                if (!recursive.Value && filesystem.List(place, "*", recursive: false).Any())
                    return context.Error(new global::app.error.ServiceError(
                        $"Directory is not empty: {Raw}. Use recursive=true to delete contents.", "DirectoryNotEmpty", 400));
                // all it holds is deleted with it: each entry asked of the gate before any is, then each removed alone,
                // children first — a folder is a plain remove, so an entry that appeared since the check fails it
                if (recursive.Value)
                {
                    List<Place> entries = [];
                    if (await Entries(place, entries, context) is { } stopped) return stopped;
                    foreach (var entry in Enumerable.Reverse(entries)) filesystem.Delete(entry, recursive: false);
                }
                filesystem.Delete(place, recursive: false);
                return context.Ok<global::app.type.item.path.@this>(this);
            }, context));

    // Every entry the folder at place holds, asked of the gate as the folder was, its place put in entries. Null when all
    // may be; else the answer that stopped it.
    private async Task<data.@this?> Entries(Place place, List<Place> entries, actor.context.@this context)
    {
        foreach (var (entry, _, _) in place.Tree(context.Filesystem).ToList())
        {
            var answer = await entry.Authorize(place, entry, context);
            if (!answer.Success || answer.Exits) return answer;
            entries.Add((Place)answer.Peek());
        }
        return null;
    }

    // --- Same-scheme fast paths for Move/Copy --------------------------------

    /// <summary>
    /// Same-scheme move with action-level options: each end through the gate, then one rename (<see cref="Transfer"/>), or a
    /// copy taken away here when it is another disk.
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
        var intoFolder = !filesystem.IsFolder(this) && filesystem.IsFolder(destination);
        // A copy reads its source; a move reads it too (what it holds is reachable where it lands) and deletes it (the
        // name taken away): a read access alone never removes a file by moving it. Either writes its destination.
        return data.@this<global::app.type.item.path.@this>.From(
            await Touch(await Authorize(Verb.read, isMove ? Spot(filesystem) : Location(filesystem), context), async source =>
            {
                // a move carries what the folder holds in one rename: a folder that holds the stores' folder's place is
                // never moved, whether the stores are there yet or not
                if (isMove && filesystem.store.IsUnder(source).Value)
                    return context.Error(new global::app.error.@this(
                        $"{Raw} holds the app's stores' folder, which is never moved", "StoresNotMoved", 403));
                // asked of the place the read was given, so both answers are for one place
                var taken = isMove ? await source.Authorize(Verb.delete, source, context) : context.Ok<global::app.type.item.path.@this>(source);
                return await taken.Use<Place>(async _ =>
                    await (await destination.Authorize(Verb.write, isMove && !intoFolder ? destination.Spot(filesystem) : destination.Location(filesystem), context))
                        .Use<Place>(async target =>
                        {
                            try { return await Transfer(source, target, destination, intoFolder, isMove, overwrite, subfolder, context); }
                            // either end may be what the OS refused, so both are named as they are written
                            catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
                            {
                                throw new System.IO.IOException($"to {destination.Raw}: {ex.Message}", ex);
                            }
                        }));
            }, context));
    }

    // The transfer from source to target, the places the gate answered: target the folder the file goes into when
    // intoFolder. Each entry it writes is asked of the gate, both ends, before anything is touched — one it refuses refuses
    // the transfer whole — and the places it answers are what is copied.
    private async Task<data.@this> Transfer(Place source, Place target, @this destination, bool intoFolder,
        bool isMove, bool overwrite, bool subfolder, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        var isFolder = filesystem.IsFolder(source);
        // a link to a folder is moved as the link, and what it leads to stays; but what is there is reachable under the
        // new name, so the folder is asked about as a read
        var isLink = filesystem.Link(source) != null;
        if (isFolder && isLink)
        {
            var led = await source.Authorize(Verb.read, source.Location(filesystem), context);
            if (!led.Success || led.Exits) return led;
        }
        var entries = isFolder && !isLink ? source.Tree(filesystem, subfolder || isMove).ToList() : [];
        List<(Place From, Place Into, string? Link)> tree = [];
        foreach (var (entry, link, _) in entries)
        {
            // it is where the walk found it, a link too (an entry of its own, made again, never read through): never
            // where it leads by now
            var from = await entry.Authorize(source, entry, context);
            if (!from.Success || from.Exits) return from;
            var isEntry = isMove || link != null;
            var under = new @this(PathHelper.Combine(target.Absolute, PathHelper.GetRelativePath(source.Absolute, entry.Absolute)), target.Type);
            var into = await under.Authorize(target, isEntry ? under.Spot(filesystem) : under.Location(filesystem), context);
            if (!into.Success || into.Exits) return into;
            tree.Add(((Place)from.Peek(), (Place)into.Peek(), link));
        }
        if (intoFolder)
        {
            var under = new @this(PathHelper.Combine(target.Absolute, Name.ToString()), target.Type);
            var into = await under.Authorize(target, isMove ? under.Spot(filesystem) : under.Location(filesystem), context);
            if (!into.Success || into.Exits) return into;
            target = (Place)into.Peek();
        }

        // a copy opens it, by its name when it is a device; a move takes the entry
        if (!isFolder && !(isMove ? filesystem.IsFile(source) : filesystem.Stat(source, context).IsFile == true))
            return context.Error(new global::app.error.ServiceError($"Not found: {Raw}", "NotFound", 404));

        if (!isMove && isFolder)
        {
            if (await Copy(tree, target, overwrite, context) is { } stopped) return stopped;
        }
        else if (!isMove)
        {
            using var _ = await filesystem.@lock.Wait(target, context.CancellationToken);
            await filesystem.Copy(source, target, overwrite);
        }
        else
        {
            if (isFolder && overwrite && filesystem.IsFolder(target))
            {
                // a folder moved over one that holds it, or that it holds, would go with what is taken away: nothing is
                // touched
                if (source.IsUnder(target).Value || target.IsUnder(source).Value)
                    return context.Error(new global::app.error.ServiceError(
                        $"{Raw} can't be moved over {destination.Raw}: one holds the other", "MoveOverItself", 400));
                // what a move takes away is asked as a delete, every entry, before anything is touched; the move takes it
                // away once it is done. A link is replaced itself, a write
                if (filesystem.Link(target) == null)
                {
                    var asked = await (await target.Authorize(Verb.delete, target.Spot(filesystem), context))
                        .Use<Place>(async place => await Entries(place, [], context) ?? context.Ok());
                    if (!asked.Success || asked.Exits) return asked;
                }
            }
            using var _ = await filesystem.@lock.Wait(target, context.CancellationToken);
            await filesystem.Move(source, target, overwrite);
        }

        // The destination as given — or, when it named a folder, the file under it.
        var at = intoFolder ? destination.Combine(Name.ToString()) : destination;
        return context.Ok<global::app.type.item.path.@this>(new @this(at.Absolute, at.Type) { Raw = at.Raw });
    }

    // A folder copied to target: each entry the gate answered, to its place. A link is made again with its target as
    // written — over a file or a link only with overwrite, and over a folder never, as a copy of a file.
    // Taking away what a link replaces is a write there of its own, asked on the entry. Null when it is copied; else the
    // answer that stopped it.
    private async Task<data.@this?> Copy(List<(Place From, Place Into, string? Link)> tree, Place target, bool overwrite, actor.context.@this context)
    {
        var filesystem = context.Filesystem;
        filesystem.Create(target);
        foreach (var (from, into, link) in tree)
        {
            // a folder that is a link by now is none that was asked about, nor is a link that leads elsewhere
            if (filesystem.Link(from) != link) throw new AppException(from.Moved);
            if (link != null)
            {
                if (filesystem.Link(into) != null || filesystem.IsFile(into))
                {
                    if (!overwrite) throw new System.IO.IOException($"The file '{into}' already exists.");
                    if (await into.Clear(context) is { } kept) return kept;
                }
                using var _ = await filesystem.@lock.Wait(into, context.CancellationToken);
                filesystem.Link(into, link);
            }
            else if (filesystem.IsFile(from))
            {
                using var _ = await filesystem.@lock.Wait(into, context.CancellationToken);
                await filesystem.Copy(from, into, overwrite);
            }
            else filesystem.Create(into);
        }
        return null;
    }
}
