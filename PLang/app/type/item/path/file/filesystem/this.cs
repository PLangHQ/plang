using app.Utils;
using StatInfo = global::app.type.item.path.@this.StatInfo;

namespace app.type.item.path.file.filesystem;

/// <summary>
/// The disk: what a file path's verbs read, write and list, after their gate. The one place a file path meets
/// <c>System.IO</c>. It asks nothing — every caller is a path verb that has already passed its
/// <c>Authorize</c>. A missing file reads as the IO exception the verbs already answer.
/// </summary>
public class @this
{
    // its folders, each where the OS lands for it, read on first ask and kept (an overlay holds its disk's)
    private readonly Lazy<global::app.type.item.path.file.@this> _root, _os, _store;

    // whether its root is the top of a drive: the folder never changes
    private readonly Lazy<bool> _top;

    /// <summary>The disk of the app whose folder is <paramref name="folder"/>: what <c>/</c> is, beside the runtime's os
    /// folder and the app's stores' folder, the <c>.data</c> in <paramref name="parent"/>, where its maker says it keeps
    /// them.</summary>
    public @this(global::app.type.item.path.file.@this folder, global::app.type.item.path.file.@this parent)
    {
        // its own folders are where the OS lands for them, as the OS names them: the form a place is written in is read
        // from these, so they are never written in it
        _root = new(() => Landed(folder));
        _top = new(() => PathHelper.GetDirectoryName(root.Absolute) is null);
        _os = new(() => Landed(new global::app.type.item.path.file.@this(AppContext.BaseDirectory, folder.Type).Combine("os")));
        // the stores' folder is the stores' own kind of path, so what plang's stores open under it stays theirs. It is
        // where it is written, in its landed parent, never where a link there leads: that is another folder, maybe
        // another app's stores
        _store = new(() => new file.store.@this(Landed(parent)).Combine(global::app.store.@this.Folder));
    }

    // where the OS lands for one of its own folders, each link followed; the folder as given when its links loop
    private global::app.type.item.path.file.@this Landed(global::app.type.item.path.file.@this folder)
        => folder.Landing(this, last: true) is { } landing ? Long(landing) : folder;

    /// <summary>Where the OS lands for <paramref name="path"/> — its entry itself when not <paramref name="last"/> (an
    /// unlink, a rename acts on a link, never through it) — written in plang's form (<see cref="Relative"/>); null when
    /// its links loop.</summary>
    internal global::app.type.item.path.file.@this? Land(global::app.type.item.path.file.@this path, bool last)
        => path.Landing(this, last) is { } landing ? Relative(Long(landing)) : null;

    /// <summary><paramref name="path"/> written in plang's form, from this app's root: <c>/x</c> under the root,
    /// <c>/system/x</c> in the runtime's system folder (every app's <c>/system/</c>), <c>/</c> for the root itself, and
    /// <c>//x</c> anywhere else (<c>c:/x</c> on Windows), a folder named system at the top of a drive too — never the OS's
    /// bare string, which plang reads as under the root. "/" is its separator on every OS.</summary>
    internal global::app.type.item.path.file.@this Relative(global::app.type.item.path.file.@this path)
    {
        var absolute = path.Absolute;
        var folder = root.Absolute;
        var under = folder.EndsWith(PathHelper.DirectorySeparatorChar) || folder.EndsWith(PathHelper.AltDirectorySeparatorChar)
            ? folder : folder + PathHelper.DirectorySeparatorChar;
        var system = os.Combine("system").Absolute;
        var comparison = global::app.type.item.path.@this.RootComparison;
        var raw = (absolute + PathHelper.DirectorySeparatorChar).StartsWith(system + PathHelper.DirectorySeparatorChar, comparison)
                ? "/system" + absolute[system.Length..].Replace('\\', '/')
            : absolute.StartsWith(under, comparison) && !IsMachine(absolute) ? "/" + absolute[under.Length..].Replace('\\', '/')
            : string.Equals(absolute, folder, comparison) ? "/"
            : null;
        return raw is null ? path.Full : path.At(absolute, raw);
    }

    /// <summary>A filesystem over <paramref name="under"/>: its folders are the ones under it.</summary>
    protected @this(@this under) => (_root, _top, _os, _store) = (under._root, under._top, under._os, under._store);

    /// <summary>The app's folder — what <c>/</c> is — where the OS lands for it: <c>%!app.filesystem.root%</c>.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.path.file.@this root => _root.Value;

    /// <summary>The runtime's os folder — what <c>/system/</c> falls back to — where the OS lands for it:
    /// <c>%!app.filesystem.os%</c>.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.path.file.@this os => _os.Value;

    /// <summary>The app's folder to look in, <c>/</c>: <c>%!app.filesystem.folder.list%</c> is the folders in it,
    /// <c>%!app.filesystem.folder["/x"]%</c> another folder.</summary>
    [global::app.LlmBuilder]
    public global::app.type.item.path.file.@this folder => new file.folder.@this(Relative(root));

    /// <summary>Whether the app's folder is the top of a drive (<c>/</c>, <c>C:\</c>): that is the machine, where others
    /// may write, so a folder there of a name plang reads by itself (<c>system</c>, <c>shortcut</c>) is none of the
    /// app's.</summary>
    internal bool IsTop => _top.Value;

    /// <summary>Whether <paramref name="location"/>, an absolute one, is in the folder named system at the top of the drive
    /// the app's folder is: the machine's, named by its location, never the app's <c>/system/</c>.</summary>
    internal bool IsMachine(string location)
        => IsTop && root.Combine("system").Holds(location, global::app.type.item.path.@this.RootComparison);

    /// <summary>The folders <c>/system/</c> is, in the order they are asked: the app's own, then the os's; the os's alone
    /// at the top of a drive.</summary>
    internal IReadOnlyList<global::app.type.item.path.file.@this> system
        => IsTop ? [os.Combine("system")] : [root.Combine("system"), os.Combine("system")];

    /// <summary>The app's stores' folder, there yet or not: the <c>.data</c> in the folder its maker says it keeps them
    /// in (a sub app's own, the root's in the user's app data folder), that folder where the OS lands for it. A link at
    /// <c>.data</c> itself is not followed.</summary>
    internal global::app.type.item.path.file.@this store => _store.Value;

    /// <summary><paramref name="path"/> with each part as the OS holds its name: on Windows an 8.3 short part
    /// (<c>DATA~1</c>) is its long name, in its real case, for the part of the path that exists; elsewhere the path
    /// itself.</summary>
    internal global::app.type.item.path.file.@this Long(global::app.type.item.path.file.@this path)
    {
        if (!OperatingSystem.IsWindows()) return path;
        // the deepest part that exists is what the OS can name; what is under it is written as asked
        var at = path.Absolute;
        var rest = new Stack<string>();
        while (!System.IO.Directory.Exists(at) && !System.IO.File.Exists(at))
        {
            if (PathHelper.GetDirectoryName(at) is not { } parent) return path;
            rest.Push(PathHelper.GetFileName(at));
            at = parent;
        }
        var buffer = new char[32768];
        var length = GetLongPathNameW(at, buffer, (uint)buffer.Length);
        if (length == 0 || length > buffer.Length) return path;
        return path.At(PathHelper.Combine([new string(buffer, 0, (int)length), .. rest]));
    }

    // The OS boundary's own call (kernel32): a path's long form, every short part expanded. Windows only.
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern uint GetLongPathNameW(string shortPath, char[] longPath, uint size);

    protected internal virtual bool IsFile(file.@this p) => System.IO.File.Exists(p.Absolute);

    protected internal virtual bool IsFolder(file.@this p) => System.IO.Directory.Exists(p.Absolute);

    protected internal virtual Task<byte[]> Read(file.@this p) => System.IO.File.ReadAllBytesAsync(p.Absolute);

    /// <summary>Writes the file whole, making its folder when there is none — over the one that is there when
    /// <paramref name="overwrite"/>; without it the write itself refuses, so none can come in between.</summary>
    protected internal virtual async Task Write(file.@this p, byte[] content, bool overwrite)
    {
        Parent(p);
        await using var file = new System.IO.FileStream(p.Absolute, overwrite ? System.IO.FileMode.Create : System.IO.FileMode.CreateNew,
            System.IO.FileAccess.Write, System.IO.FileShare.Read);
        await file.WriteAsync(content);
    }

    /// <summary>Writes the file from <paramref name="content"/> as it is read, never held whole, making its folder when
    /// there is none. It is written beside its place and put there when the content has ended: a content that fails leaves
    /// what was there as it was. A link is written where it leads, and a file that was there keeps who may read it. What is
    /// no ordinary file (a device, a pipe) is written to as it is.</summary>
    protected internal virtual async Task Write(file.@this p, System.IO.Stream content, CancellationToken ct = default)
    {
        Parent(p);
        var at = p.Landing(this, last: true)?.Absolute ?? throw new System.IO.IOException($"too many links at '{p.Absolute}'.");
        if (System.IO.Directory.Exists(at)) throw new System.IO.IOException($"'{at}' is a folder.");
        // opened by the name it was given: what the OS shows as its link (/dev/stdout) may lead to no name at all
        if (Machine.Any(folder => p.Absolute.StartsWith(folder, StringComparison.Ordinal) || at.StartsWith(folder, StringComparison.Ordinal)))
        {
            await using var machine = System.IO.File.Create(p.Absolute);
            await content.CopyToAsync(machine, ct);
            return;
        }
        var isThere = System.IO.File.Exists(at);
        System.IO.UnixFileMode? mode = null;
        if (isThere)
        {
            // opened to write, so one that may not be written refuses here, before any content is read
            await using var there = new System.IO.FileStream(at, System.IO.FileMode.Open, System.IO.FileAccess.Write, System.IO.FileShare.ReadWrite);
            if (!there.CanSeek)
            {
                await content.CopyToAsync(there, ct);
                return;
            }
            // who may read, write and run it; never that it runs as its owner
            if (!OperatingSystem.IsWindows()) mode = System.IO.File.GetUnixFileMode(at) & (System.IO.UnixFileMode)0b111_111_111;
        }

        var beside = PathHelper.Combine(PathHelper.GetDirectoryName(at) ?? "", $".{Guid.NewGuid():N}.part");
        try
        {
            // closed to others from its first byte when the file it replaces is
            var options = new System.IO.FileStreamOptions { Mode = System.IO.FileMode.CreateNew, Access = System.IO.FileAccess.Write };
            if (mode != null) options.UnixCreateMode = mode;
            System.IO.FileStream file;
            try { file = new System.IO.FileStream(beside, options); }
            catch (System.UnauthorizedAccessException)
            {
                throw new System.UnauthorizedAccessException(
                    $"The folder '{PathHelper.GetDirectoryName(at)}' can't be written, so '{at}' in it can't be either: it is written beside its place first.");
            }
            await using (file) await content.CopyToAsync(file, ct);
            if (mode is { } kept && !OperatingSystem.IsWindows()) System.IO.File.SetUnixFileMode(beside, kept);
            // a replace on Windows keeps who may read the file that was there
            if (isThere && OperatingSystem.IsWindows()) System.IO.File.Replace(beside, at, null);
            else System.IO.File.Move(beside, at, overwrite: true);
        }
        catch
        {
            System.IO.File.Delete(beside);
            throw;
        }
    }

    // the folders where the OS keeps what looks like a file and is its own: written to, never replaced
    private string[] Machine => OperatingSystem.IsWindows() ? [] : ["/dev/", "/proc/", "/sys/"];

    /// <summary>The file, to be read as it streams.</summary>
    protected internal virtual Task<System.IO.Stream> Open(file.@this p) => Task.FromResult<System.IO.Stream>(System.IO.File.OpenRead(p.Absolute));

    protected internal virtual async Task Append(file.@this p, string text)
    {
        Parent(p);
        await System.IO.File.AppendAllTextAsync(p.Absolute, text);
    }

    /// <summary>Removes the file, or the folder — with what it holds when <paramref name="recursive"/>. A link is
    /// removed itself, never what it leads to.</summary>
    protected internal virtual void Delete(file.@this p, bool recursive)
    {
        // a link to a folder (a junction too) is removed as a folder is, alone: a file's delete refuses it on Windows
        if (Link(p) != null) { if (IsFolder(p)) System.IO.Directory.Delete(p.Absolute, recursive: false); else System.IO.File.Delete(p.Absolute); }
        else if (IsFile(p)) System.IO.File.Delete(p.Absolute);
        else System.IO.Directory.Delete(p.Absolute, recursive);
    }

    /// <summary>What the link at <paramref name="p"/> leads to, as it is written — the link itself read, never followed;
    /// null when <paramref name="p"/> is no link.</summary>
    protected internal virtual string? Link(file.@this p) => new System.IO.FileInfo(p.Absolute).LinkTarget;

    /// <summary>Makes a link at <paramref name="p"/> leading to <paramref name="target"/>, as it is written, making its
    /// folder when there is none. A file that is there gives way to it; a link or a folder doesn't.</summary>
    protected internal virtual void Link(file.@this p, string target)
    {
        Parent(p);
        if (Link(p) == null && IsFile(p)) System.IO.File.Delete(p.Absolute);
        System.IO.File.CreateSymbolicLink(p.Absolute, target);
    }

    /// <summary>Sets who may read, write and run what is at <paramref name="p"/>.</summary>
    protected internal virtual void Mode(file.@this p, System.IO.UnixFileMode mode) => System.IO.File.SetUnixFileMode(p.Absolute, mode);

    /// <summary>Makes the folder, and the folders above it.</summary>
    protected internal virtual void Create(file.@this p) => System.IO.Directory.CreateDirectory(p.Absolute);

    /// <summary>The files in <paramref name="folder"/>, or the folders, as <paramref name="entry"/> says (none: both),
    /// whose name matches <paramref name="pattern"/>; those under its folders too when <paramref name="recursive"/>. A
    /// link is what it leads to. Each holds the folder's type.</summary>
    protected internal virtual IEnumerable<file.@this> List(file.@this folder, string pattern, bool recursive, Entry? entry = null)
    {
        var under = recursive ? System.IO.SearchOption.AllDirectories : System.IO.SearchOption.TopDirectoryOnly;
        var found = entry switch
        {
            Entry.file => System.IO.Directory.EnumerateFiles(folder.Absolute, pattern, under),
            Entry.folder => System.IO.Directory.EnumerateDirectories(folder.Absolute, pattern, under),
            _ => System.IO.Directory.EnumerateFileSystemEntries(folder.Absolute, pattern, under),
        };
        return found.Select(at => new file.@this(at, folder.Type));
    }

    /// <summary>Moves the file — over the one at <paramref name="to"/> when <paramref name="overwrite"/> — or the folder
    /// whole, to where nothing is: what was there is the path's to take away.</summary>
    protected internal virtual Task Move(file.@this from, file.@this to, bool overwrite)
    {
        Parent(to);
        if (IsFile(from)) System.IO.File.Move(from.Absolute, to.Absolute, overwrite);
        else System.IO.Directory.Move(from.Absolute, to.Absolute);
        return Task.CompletedTask;
    }

    /// <summary>Copies the file.</summary>
    protected internal virtual Task Copy(file.@this from, file.@this to, bool overwrite)
    {
        Parent(to);
        System.IO.File.Copy(from.Absolute, to.Absolute, overwrite);
        return Task.CompletedTask;
    }

    /// <summary>A file said to be at <paramref name="p"/> — with <paramref name="content"/>, or empty when what it
    /// holds is not known yet. The disk holds only what is written: nothing changes here. An overlay holds it.</summary>
    protected internal virtual void Add(file.@this p, byte[]? content = null) { }

    /// <summary>A file or folder said to be gone from <paramref name="p"/>. The disk loses only what is deleted:
    /// nothing changes here. An overlay hides it.</summary>
    protected internal virtual void Remove(file.@this p) { }

    /// <summary>What is at the path: a file with its size (in <paramref name="context"/>'s standard), a folder, or
    /// nothing.</summary>
    protected internal virtual StatInfo Stat(file.@this p, actor.context.@this context)
    {
        if (IsFile(p))
        {
            var info = new System.IO.FileInfo(p.Absolute);
            return new StatInfo(Exists: true, IsFile: true, Size: global::app.type.item.size.@this.Create(info.Length, context),
                Modified: info.LastWriteTimeUtc);
        }
        if (IsFolder(p))
            return new StatInfo(Exists: true, IsFile: false, Modified: new System.IO.DirectoryInfo(p.Absolute).LastWriteTimeUtc);
        return new StatInfo(Exists: false);
    }

    // The folder a file lands in, made when there is none.
    private void Parent(file.@this p)
    {
        var folder = PathHelper.GetDirectoryName(p.Absolute);
        if (!string.IsNullOrEmpty(folder)) Create(new file.@this(folder, p.Type));
    }
}
