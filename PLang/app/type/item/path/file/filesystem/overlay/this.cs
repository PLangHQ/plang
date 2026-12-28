using app.Utils;
using Place = global::app.type.item.path.file.place.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;

namespace app.type.item.path.file.filesystem.overlay;

/// <summary>
/// A filesystem over another: what is written, made or deleted through it stays in memory, and what it never
/// touched is read from the one under it. A build checks its goals over one — a file a step saves is there for
/// the step that reads it, and nothing reaches the disk. <see cref="Add"/> puts a file there from C#, a mock.
/// It grants nothing: every caller is a path verb that has already passed its gate.
/// </summary>
public sealed class @this : filesystem.@this
{
    private readonly filesystem.@this _under;
    private readonly object _lock = new();
    // files written or added here, by absolute path
    private readonly Dictionary<string, byte[]> _files;
    // folders made here
    private readonly HashSet<string> _folders;
    // what was deleted here: what the one under holds there is hidden; what is put here after shows
    private readonly HashSet<string> _gone;
    // links made here, each with its target as written
    private readonly Dictionary<string, string> _links;

    /// <summary>An overlay over <paramref name="under"/>: its folders are its disk's.</summary>
    public @this(filesystem.@this under) : base(under)
    {
        _under = under;
        var comparer = StringComparer.FromComparison(global::app.type.item.path.@this.RootComparison);
        _files = new(comparer);
        _folders = new(comparer);
        _gone = new(comparer);
        _links = new(comparer);
    }

    /// <summary>A link made here answers its target; a file or folder made here, or what was deleted here, is none;
    /// else what the one under holds.</summary>
    protected internal override string? Link(file.@this p)
    {
        lock (_lock)
        {
            if (_links.TryGetValue(p.Absolute, out var target)) return target;
            if (_files.ContainsKey(p.Absolute) || _folders.Contains(p.Absolute) || Gone(p.Absolute)) return null;
        }
        return _under.Link(p);
    }

    /// <summary>A link is made here, in memory, over whatever was at <paramref name="p"/>: the disk is untouched.</summary>
    protected internal override void Link(Place p, string target)
    {
        lock (_lock)
        {
            _files.Remove(p.Absolute);
            _links[p.Absolute] = target;
        }
    }

    /// <summary>Puts a file at <paramref name="p"/> — with <paramref name="content"/>, or empty when what it
    /// holds is not known (a file a step will write at run).</summary>
    protected internal override void Add(file.@this p, byte[]? content = null)
    {
        lock (_lock) _files[p.Absolute] = content ?? [];
    }

    /// <summary>Hides what is at <paramref name="p"/>, and all under it, as a delete here does.</summary>
    protected internal override void Remove(file.@this p)
    {
        lock (_lock)
        {
            _files.Keys.Where(k => Within(k, p.Absolute)).ToList().ForEach(k => _files.Remove(k));
            _folders.RemoveWhere(k => Within(k, p.Absolute));
            _links.Keys.Where(k => Within(k, p.Absolute)).ToList().ForEach(k => _links.Remove(k));
            _gone.Add(p.Absolute);
        }
    }

    protected internal override bool IsFile(file.@this p)
    {
        lock (_lock)
        {
            if (_files.ContainsKey(p.Absolute)) return true;
            if (Gone(p.Absolute)) return false;
        }
        return _under.IsFile(p);
    }

    protected internal override bool IsFolder(file.@this p)
    {
        lock (_lock)
        {
            if (Holds(p.Absolute)) return true;
            if (Gone(p.Absolute)) return false;
        }
        return _under.IsFolder(p);
    }

    protected internal override Task<byte[]> Read(Place p)
    {
        lock (_lock)
        {
            if (_files.TryGetValue(p.Absolute, out var content)) return Task.FromResult(content);
            if (Gone(p.Absolute)) throw new System.IO.FileNotFoundException($"Not found: {p}", p.Absolute);
        }
        return _under.Read(p);
    }

    protected internal override Task Write(Place p, byte[] content, bool overwrite)
    {
        if (!overwrite && IsFile(p)) throw new System.IO.IOException($"The file '{p}' already exists.");
        lock (_lock) _files[p.Absolute] = content;
        return Task.CompletedTask;
    }

    /// <summary>A build's file is held in memory: the stream is read whole into it.</summary>
    protected internal override async Task Write(Place p, System.IO.Stream content, CancellationToken ct = default)
    {
        using var stream = new System.IO.MemoryStream();
        await content.CopyToAsync(stream, ct);
        using var _ = await @lock.Wait(p, ct);
        await Write(p, stream.ToArray(), overwrite: true);
    }

    protected internal override Task<System.IO.Stream> Open(Place p)
    {
        lock (_lock)
        {
            if (_files.TryGetValue(p.Absolute, out var content)) return Task.FromResult<System.IO.Stream>(new System.IO.MemoryStream(content, writable: false));
            if (Gone(p.Absolute)) throw new System.IO.FileNotFoundException($"Not found: {p}", p.Absolute);
        }
        return _under.Open(p);
    }

    // the file's bytes, for a write here, which holds a lock already: Read would wait for one
    private async Task<byte[]> Content(Place p)
    {
        await using var file = await Open(p);
        using var content = new System.IO.MemoryStream();
        await file.CopyToAsync(content);
        return content.ToArray();
    }

    protected internal override async Task Append(Place p, byte[] end, long? from = null)
    {
        byte[] existing = IsFile(p) ? await Content(p) : [];
        lock (_lock) _files[p.Absolute] = [.. existing.AsSpan(0, (int)(from ?? existing.Length)), .. end];
    }

    protected internal override void Delete(Place p, bool recursive) => Remove(p);

    protected internal override void Create(Place p)
    {
        lock (_lock) _folders.Add(p.Absolute);
    }

    protected internal override IEnumerable<file.@this> List(Place folder, string pattern, bool recursive, Entry? entry = null)
    {
        var entries = new HashSet<string>(StringComparer.FromComparison(global::app.type.item.path.@this.RootComparison));
        var prefix = folder.Absolute.TrimEnd(PathHelper.DirectorySeparatorChar) + PathHelper.DirectorySeparatorChar;
        lock (_lock)
        {
            // what was put here below the folder, and the folders it lies in
            foreach (var put in Own().Where(put => Under(put, folder.Absolute)))
            {
                var segments = put[prefix.Length..].Split(PathHelper.DirectorySeparatorChar);
                for (int depth = 1; depth <= (recursive ? segments.Length : 1); depth++)
                    entries.Add(prefix + string.Join(PathHelper.DirectorySeparatorChar, segments[..depth]));
            }
            entries.RemoveWhere(put => !System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, PathHelper.GetFileName(put)));
        }
        // what was put here is what it is here, whatever the one under holds in its place
        var found = entries.Select(put => new file.@this(put, folder.Type)).Where(Is).ToList();
        bool hidden;
        lock (_lock) hidden = Gone(folder.Absolute);
        if (!hidden && _under.IsFolder(folder))
            foreach (var at in _under.List(folder, pattern, recursive, entry))
                lock (_lock) if (!Gone(at.Absolute) && entries.Add(at.Absolute)) found.Add(at);
        return found;

        // a link is what it leads to, as this filesystem reads it; one that leads nowhere is no folder
        bool Is(file.@this put) => entry == null || (put.Location(this) is file.@this at && IsFolder(at)) == (entry == Entry.folder);
    }

    protected internal override async Task Move(Place from, Place to, bool overwrite)
    {
        if (IsFolder(from))
        {
            // in place of the folder there
            if (overwrite && IsFolder(to)) Remove(to);
            Create(to);
            foreach (var entry in List(from, "*", recursive: true).Where(IsFile).ToList())
            {
                // what neither folder's yes covers (an app's stores) goes nowhere with it
                if (from.Under(entry, this) is not { } source
                    || to.Under(new file.@this(to.Absolute + entry.Absolute[from.Absolute.Length..], to.Type), this) is not { } target)
                    throw new System.IO.IOException($"'{entry}' can't be moved with the folder it is in.");
                await Copy(source, target, overwrite);
            }
        }
        else await Copy(from, to, overwrite);
        Delete(from, recursive: true);
    }

    protected internal override async Task Copy(Place from, Place to, bool overwrite)
    {
        if (!overwrite && IsFile(to)) throw new System.IO.IOException($"The file '{to}' already exists.");
        var content = await Content(from);
        lock (_lock) _files[to.Absolute] = content;
    }

    protected internal override StatInfo Stat(Place p, actor.context.@this context)
    {
        lock (_lock)
        {
            if (_files.TryGetValue(p.Absolute, out var content))
                return new StatInfo(Exists: true, IsFile: true, Size: global::app.type.item.size.@this.Create(content.Length, context),
                    Modified: DateTime.UtcNow);
            if (Holds(p.Absolute)) return new StatInfo(Exists: true, IsFile: false, Modified: DateTime.UtcNow);
            if (Gone(p.Absolute)) return new StatInfo(Exists: false);
        }
        return _under.Stat(p, context);
    }

    // what was put here: files, folders and links
    private IEnumerable<string> Own() => _files.Keys.Concat(_folders).Concat(_links.Keys);

    // a folder made here, or one what was put here lies in
    private bool Holds(string folder) => _folders.Contains(folder) || Own().Any(entry => Under(entry, folder));

    private bool Gone(string absolute) => _gone.Any(gone => Within(absolute, gone));

    // the path itself, or anything under it
    private bool Within(string entry, string folder)
        => string.Equals(entry, folder, global::app.type.item.path.@this.RootComparison) || Under(entry, folder);

    private bool Under(string entry, string folder)
        => entry.StartsWith(folder.TrimEnd(PathHelper.DirectorySeparatorChar) + PathHelper.DirectorySeparatorChar,
            global::app.type.item.path.@this.RootComparison);
}
