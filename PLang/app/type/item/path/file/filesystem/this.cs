using app.Utils;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;
using StatInfo = global::app.type.item.path.@this.StatInfo;

namespace app.type.item.path.file.filesystem;

/// <summary>
/// The disk: what a file path's verbs read, write and list, after their gate. The one place a file path meets
/// <c>System.IO</c>. It asks no permission: what it touches is a <see cref="Place"/>, which only the gate makes, and it
/// looks that it still is that place as it touches it (<see cref="Look"/>; what is opened, once it is). A missing file
/// reads as the IO exception the verbs already answer.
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

    /// <summary>Stops when <paramref name="p"/> is no longer where the gate judged it: a link put on the way there since
    /// would lead the OS elsewhere. Asked right before something else opens it by its name (a program, a library, the
    /// database, Chromium). <paramref name="last"/>: what is there is opened, so it is no link itself; without it the entry
    /// itself is acted on, and may be one. Looked at on Linux only: on Windows and macOS a link moved after the gate's
    /// answer is not seen.</summary>
    protected internal void Look(Place p, bool last = true)
    {
        if (!OperatingSystem.IsLinux()) return;
        var named = Named(p);
        // the OS's own answer when it is the place itself; a place that isn't there yet, or is acted on by its name, is
        // walked
        if (ReferenceEquals(named, p)
            && (last ? p.Absolute : PathHelper.GetDirectoryName(p.Absolute)) is { } absolute && Real(absolute) == absolute) return;
        if (Land(named, last)?.Absolute != p.Absolute) throw new global::app.error.AppException(p.Moved);
    }

    /// <summary>Stops when what <paramref name="handle"/> holds open isn't at <paramref name="p"/>: for what is opened by
    /// the OS's own call.</summary>
    protected internal void Look(Place p, nint handle)
    {
        if (!IsAt(handle, p.Absolute)) throw new global::app.error.AppException(p.Moved);
    }

    // where the OS lands for a path that is there, each link followed; null when it isn't there
    private string? Real(string absolute)
    {
        Span<byte> real = stackalloc byte[4096];   // PATH_MAX, the most the call writes
        return realpath(absolute, ref System.Runtime.InteropServices.MemoryMarshal.GetReference(real)) == IntPtr.Zero ? null
            : System.Text.Encoding.UTF8.GetString(real[..real.IndexOf((byte)0)]);
    }

    // The OS boundary's own call (libc): a path with each link in it followed. Linux only.
    [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)]
    private static extern IntPtr realpath([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string path, ref byte resolved);

    // the path the OS is handed for p: p itself, so no link is followed — but a program goes by the name it was asked by (it
    // may read it), and so does what the OS keeps in its own folders (what /dev/stdout leads to may be no name at all)
    private global::app.type.item.path.file.@this Named(Place p) => p.Verb == Verb.execute || IsDevice(p) ? p.Written : p;

    // in the folders where the OS keeps what looks like a file and is its own: written to, never replaced. What is in
    // /dev/shm is an ordinary file, held in memory
    private bool IsDevice(Place p)
        => !OperatingSystem.IsWindows() && new[] { p.Written.Absolute, p.Absolute }.Any(at =>
            !at.StartsWith("/dev/shm/", StringComparison.Ordinal) && _devices.Any(folder => at.StartsWith(folder, StringComparison.Ordinal)));

    private readonly string[] _devices = ["/dev/", "/proc/", "/sys/"];

    // The file at p, open: looked at once it is, so what is read and written is what was judged, whatever is put on the way
    // there. Never emptied by the opening: that is for after the look. On Linux it opens only what is there: one that isn't
    // is made first, in its folder (New), so the opening makes nothing where a link leads by now.
    private System.IO.FileStream Opened(Place p, System.IO.FileStreamOptions options)
    {
        var at = Named(p).Absolute;
        if (!OperatingSystem.IsLinux()) return new System.IO.FileStream(at, options);
        var (mode, permissions) = (options.Mode, options.UnixCreateMode);
        if (mode == System.IO.FileMode.CreateNew) New(p, permissions);
        (options.Mode, options.UnixCreateMode) = (System.IO.FileMode.Open, null);
        // a file renamed away as it is opened (a log being rotated) is elsewhere by the look, or not there, and another is
        // in its place: that one is opened, and looked at as the first was
        const int most = 10;
        for (var opens = 1; ; opens++)
        {
            try
            {
                if (mode is System.IO.FileMode.OpenOrCreate or System.IO.FileMode.Append && !System.IO.File.Exists(at) && !System.IO.Directory.Exists(at)) New(p, permissions);
                var file = new System.IO.FileStream(at, options);
                if (IsAt(file.SafeFileHandle.DangerousGetHandle(), p.Absolute))
                {
                    if (mode == System.IO.FileMode.Append && file.CanSeek) file.Seek(0, System.IO.SeekOrigin.End);
                    return file;
                }
                file.Dispose();
            }
            // gone since it was made or seen, or made by another since it wasn't there
            catch (System.IO.IOException ex) when (opens < most && mode is System.IO.FileMode.OpenOrCreate or System.IO.FileMode.Append
                && (ex is System.IO.FileNotFoundException || ex.HResult == 17)) { continue; }   // 17: EEXIST
            if (opens == most) throw new global::app.error.AppException(p.Moved);
        }
    }

    // A new, empty file at p, made in its folder and never through a link; refused when anything is there.
    private void New(Place p, System.IO.UnixFileMode? permissions) => In(p, at =>
        new System.IO.FileStream(at, new System.IO.FileStreamOptions
        {
            Mode = System.IO.FileMode.CreateNew, Access = System.IO.FileAccess.Write, UnixCreateMode = permissions
        }).Dispose());

    // whether the open file is the one at absolute, by where the OS says the one its handle holds is (Linux only, as Look)
    private bool IsAt(nint handle, string absolute)
    {
        if (!OperatingSystem.IsLinux()) return true;
        if (Name(handle) is not { } name) return false;
        // what has no place of its own (a pipe) is named without one, by the last part of where its link leads
        if (!name.StartsWith('/')) return name == PathHelper.GetFileName(absolute);
        // a file replaced or taken away since it was opened is named by where it was, marked as gone: it was there. One whose
        // name ends so by itself is there under it, or by another name when it was moved between the two asks
        const string gone = " (deleted)";
        return name == absolute || name == absolute + gone && !System.IO.File.Exists(name) && Name(handle) == name;
    }

    // the name the OS gives what a handle holds open: where it is
    private string? Name(nint handle) => new System.IO.FileInfo($"/proc/self/fd/{handle}").LinkTarget;

    // What the OS does by name is done in the folder, held open: a link put on the way there after that leads nowhere. Held
    // only when it is the one at absolute, on the way to p. On Linux only: null elsewhere, and the name alone is used (At).
    private Microsoft.Win32.SafeHandles.SafeFileHandle? Hold(string absolute, Place p)
    {
        if (!OperatingSystem.IsLinux()) return null;
        const int path = 0x200000, closed = 0x80000;   // O_PATH: held, not read; O_CLOEXEC: no program started has it
        var handle = open(absolute, path | closed);
        if (handle < 0)
            throw System.Runtime.InteropServices.Marshal.GetLastPInvokeError() switch
            {
                2 or 20 => new System.IO.DirectoryNotFoundException($"Could not find a part of the path '{absolute}'."),   // ENOENT, ENOTDIR
                1 or 13 => new System.UnauthorizedAccessException($"Access to the path '{absolute}' is denied."),   // EPERM, EACCES
                var error => new System.IO.IOException($"{System.Runtime.InteropServices.Marshal.GetPInvokeErrorMessage(error)} : '{absolute}'"),
            };
        var held = new Microsoft.Win32.SafeHandles.SafeFileHandle(handle, ownsHandle: true);
        if (Name(handle) == absolute) return held;
        held.Dispose();
        throw new global::app.error.AppException(p.Moved);
    }

    // The OS boundary's own call (libc): a folder opened to be held. Linux only.
    [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)]
    private static extern int open([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string path, int flags);

    // what the OS is handed for name in a folder: through held, the folder held open, when it is
    private string At(Microsoft.Win32.SafeHandles.SafeFileHandle? held, string folder, string name = "")
        => PathHelper.Combine(held == null ? folder : $"/proc/self/fd/{held.DangerousGetHandle()}", name);

    // the folder p is in; the top of a drive is its own
    private string Folder(Place p) => PathHelper.GetDirectoryName(p.Absolute) is { Length: > 0 } folder ? folder : p.Absolute;

    // What act does by name at p, in its folder held open.
    private void In(Place p, Action<string> act)
    {
        var folder = Folder(p);
        using var held = Hold(folder, p);
        try { act(At(held, folder, PathHelper.GetFileName(p.Absolute))); }
        catch (System.Exception ex) when (Said(ex, held, folder) is { } said) { throw said; }
    }

    // What the OS said of a name in the folder held, said of the folder where it is; null when it names nothing there.
    private System.Exception? Said(System.Exception ex, Microsoft.Win32.SafeHandles.SafeFileHandle? held, string folder)
    {
        if (held == null || ex is not (System.IO.IOException or System.UnauthorizedAccessException)) return null;
        var at = At(held, folder);
        if (!ex.Message.Contains(at + "/") && !ex.Message.Contains($"'{at}'")) return null;
        var message = ex.Message.Replace(at + "/", folder.TrimEnd('/') + "/").Replace($"'{at}'", $"'{folder}'");
        return ex switch
        {
            System.IO.FileNotFoundException => new System.IO.FileNotFoundException(message),
            System.IO.DirectoryNotFoundException => new System.IO.DirectoryNotFoundException(message),
            System.UnauthorizedAccessException => new System.UnauthorizedAccessException(message),
            _ => new System.IO.IOException(message, ex.HResult),
        };
    }

    protected internal virtual async Task<byte[]> Read(Place p)
    {
        await using var file = Opened(p, new() { Options = System.IO.FileOptions.Asynchronous | System.IO.FileOptions.SequentialScan, BufferSize = 0 });
        // what the OS makes as it is read says no length, or none it holds to
        if (!file.CanSeek || file.Length == 0)
        {
            using var read = new System.IO.MemoryStream();
            await file.CopyToAsync(read);
            return read.ToArray();
        }
        if (file.Length > Array.MaxLength) throw new System.IO.IOException($"'{p.Written.Raw}' is too big to be read whole.");
        var content = new byte[file.Length];
        var length = await file.ReadAtLeastAsync(content, content.Length, throwOnEndOfStream: false);
        return length == content.Length ? content : content[..length];
    }

    /// <summary>Writes the file whole, making its folder when there is none — over the one that is there when
    /// <paramref name="overwrite"/>; without it the write itself refuses, so none can come in between.</summary>
    protected internal virtual async Task Write(Place p, byte[] content, bool overwrite)
    {
        Parent(p);
        await using var file = Opened(p, new()
        {
            Mode = overwrite ? System.IO.FileMode.OpenOrCreate : System.IO.FileMode.CreateNew,
            Access = System.IO.FileAccess.Write, Share = System.IO.FileShare.Read
        });
        Empty(file);
        await file.WriteAsync(content);
    }

    // what the file held is gone; what holds nothing to take away (a pipe, a device) is left
    private void Empty(System.IO.FileStream file)
    {
        if (file.CanSeek && file.Length > 0) file.SetLength(0);
    }

    /// <summary>Writes the file from <paramref name="content"/> as it is read, never held whole, making its folder when
    /// there is none. It is written beside its place and put there when the content has ended: a content that fails leaves
    /// what was there as it was. A link is written where it leads, and a file that was there keeps who may read it. What is
    /// no ordinary file (a device, a pipe) is written to as it is.</summary>
    protected internal virtual async Task Write(Place p, System.IO.Stream content, CancellationToken ct = default)
    {
        Parent(p);
        var at = p.Absolute;
        if (System.IO.Directory.Exists(at)) throw new System.IO.IOException($"'{at}' is a folder.");
        if (IsDevice(p))
        {
            await using var device = Opened(p, new() { Mode = System.IO.FileMode.OpenOrCreate, Access = System.IO.FileAccess.Write, Share = System.IO.FileShare.None });
            Empty(device);
            await content.CopyToAsync(device, ct);
            return;
        }
        var isThere = System.IO.File.Exists(at);
        System.IO.UnixFileMode? mode = null;
        if (isThere)
        {
            // opened to write, so one that may not be written refuses here, before any content is read
            await using var there = Opened(p, new() { Mode = System.IO.FileMode.Open, Access = System.IO.FileAccess.Write, Share = System.IO.FileShare.ReadWrite });
            if (!there.CanSeek)
            {
                await content.CopyToAsync(there, ct);
                return;
            }
            // who may read, write and run it; never that it runs as its owner
            if (!OperatingSystem.IsWindows()) mode = System.IO.File.GetUnixFileMode(there.SafeFileHandle) & (System.IO.UnixFileMode)0b111_111_111;
        }

        var folder = Folder(p);
        using var held = Hold(folder, p);
        var beside = At(held, folder, $".{Guid.NewGuid():N}.part");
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
                    $"The folder '{folder}' can't be written, so '{at}' in it can't be either: it is written beside its place first.");
            }
            await using (file)
            {
                await content.CopyToAsync(file, ct);
                if (mode is { } kept && !OperatingSystem.IsWindows()) System.IO.File.SetUnixFileMode(file.SafeFileHandle, kept);
            }
            // the content may have been long in coming, and the folder moved since
            if (held != null && Name(held.DangerousGetHandle()) != folder) throw new global::app.error.AppException(p.Moved);
            // a replace on Windows keeps who may read the file that was there
            if (isThere && OperatingSystem.IsWindows()) System.IO.File.Replace(beside, at, null);
            else System.IO.File.Move(beside, At(held, folder, PathHelper.GetFileName(at)), overwrite: true);
        }
        catch (System.Exception ex)
        {
            System.IO.File.Delete(beside);
            if (Said(ex, held, folder) is { } said) throw said;
            throw;
        }
    }

    /// <summary>The file, to be read as it streams.</summary>
    protected internal virtual Task<System.IO.Stream> Open(Place p) => Task.FromResult<System.IO.Stream>(Opened(p, new()));

    protected internal virtual async Task Append(Place p, string text)
    {
        Parent(p);
        await using var file = Opened(p, new() { Mode = System.IO.FileMode.Append, Access = System.IO.FileAccess.Write });
        await file.WriteAsync(System.Text.Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Removes the file, or the folder — with what it holds when <paramref name="recursive"/>. A link is
    /// removed itself, never what it leads to.</summary>
    protected internal virtual void Delete(Place p, bool recursive) => In(p, at =>
    {
        // a link to a folder (a junction too) is removed as a folder is, alone: a file's delete refuses it on Windows
        if (LinkAt(at) != null) { if (System.IO.Directory.Exists(at)) System.IO.Directory.Delete(at, recursive: false); else System.IO.File.Delete(at); }
        else if (System.IO.File.Exists(at)) System.IO.File.Delete(at);
        else System.IO.Directory.Delete(at, recursive);
    });

    /// <summary>What the link at <paramref name="p"/> leads to, as it is written — the link itself read, never followed;
    /// null when <paramref name="p"/> is no link.</summary>
    protected internal virtual string? Link(file.@this p) => LinkAt(p.Absolute);

    // what the link the OS finds at a name says; null when it is none
    private string? LinkAt(string at) => new System.IO.FileInfo(at).LinkTarget;

    /// <summary>Makes a link at <paramref name="p"/> leading to <paramref name="target"/>, as it is written, making its
    /// folder when there is none. A file that is there gives way to it; a link or a folder doesn't.</summary>
    protected internal virtual void Link(Place p, string target)
    {
        Parent(p);
        In(p, at =>
        {
            if (LinkAt(at) != null || !System.IO.File.Exists(at))
            {
                System.IO.File.CreateSymbolicLink(at, target);
                return;
            }
            // made beside the file and put in its place, so a link that can't be made leaves the file as it was
            var beside = PathHelper.Combine(PathHelper.GetDirectoryName(at)!, $".{Guid.NewGuid():N}.part");
            System.IO.File.CreateSymbolicLink(beside, target);
            var isFolder = System.IO.Directory.Exists(beside);
            try
            {
                // a link to a folder is moved as a folder is, over nothing
                if (isFolder) System.IO.File.Delete(at);
                if (isFolder) System.IO.Directory.Move(beside, at);
                else System.IO.File.Move(beside, at, overwrite: true);
            }
            catch
            {
                if (isFolder) System.IO.Directory.Delete(beside); else System.IO.File.Delete(beside);
                throw;
            }
        });
    }

    /// <summary>Sets who may read, write and run what is at <paramref name="p"/>.</summary>
    protected internal virtual void Mode(Place p, System.IO.UnixFileMode mode)
    {
        // what is there is held itself, so it is no link by now
        using var held = Hold(p.Absolute, p);
        try { System.IO.File.SetUnixFileMode(At(held, p.Absolute), mode); }
        catch (System.Exception ex) when (Said(ex, held, p.Absolute) is { } said) { throw said; }
    }

    /// <summary>Makes the folder, and the folders above it.</summary>
    protected internal virtual void Create(Place p)
    {
        Make(p.Absolute, p);
        // one that was there is where it was judged
        Hold(p.Absolute, p)?.Dispose();
    }

    // The folder at absolute, on the way to p, made when there is none: each in the one above it, held.
    private void Make(string absolute, Place p)
    {
        if (System.IO.Directory.Exists(absolute) || PathHelper.GetDirectoryName(absolute) is not { Length: > 0 } folder) return;
        Make(folder, p);
        using var held = Hold(folder, p);
        try { System.IO.Directory.CreateDirectory(At(held, folder, PathHelper.GetFileName(absolute))); }
        catch (System.Exception ex) when (Said(ex, held, folder) is { } said) { throw said; }
    }

    /// <summary>The files in <paramref name="folder"/>, or the folders, as <paramref name="entry"/> says (none: both),
    /// whose name matches <paramref name="pattern"/>; those under its folders too when <paramref name="recursive"/>. A
    /// link is what it leads to. Each holds the folder's type.</summary>
    protected internal virtual IEnumerable<file.@this> List(Place folder, string pattern, bool recursive, Entry? entry = null)
    {
        var under = recursive ? System.IO.SearchOption.AllDirectories : System.IO.SearchOption.TopDirectoryOnly;
        // the folder itself is held, and read whole while it is; what it holds is named from the place
        using var held = Hold(folder.Absolute, folder);
        var at = At(held, folder.Absolute);
        try
        {
            var found = entry switch
            {
                Entry.file => System.IO.Directory.EnumerateFiles(at, pattern, under),
                Entry.folder => System.IO.Directory.EnumerateDirectories(at, pattern, under),
                _ => System.IO.Directory.EnumerateFileSystemEntries(at, pattern, under),
            };
            return found.Select(each => new file.@this(held == null ? each : PathHelper.Combine(folder.Absolute, each[(at.Length + 1)..]), folder.Type)).ToList();
        }
        catch (System.Exception ex) when (Said(ex, held, folder.Absolute) is { } said) { throw said; }
    }

    /// <summary>Moves the file — over the one at <paramref name="to"/> when <paramref name="overwrite"/> — or the folder
    /// whole, to where nothing is: what was there is the path's to take away. A link is moved as the link, to another disk
    /// too, never what it leads to.</summary>
    protected internal virtual async Task Move(Place from, Place to, bool overwrite)
    {
        Parent(to);
        var (folder, target) = (Folder(from), Folder(to));
        using var held = Hold(folder, from);
        using var into = Hold(target, to);
        var at = At(held, folder, PathHelper.GetFileName(from.Absolute));
        var lands = At(into, target, PathHelper.GetFileName(to.Absolute));
        try
        {
            // the OS renames on one disk alone, and .NET's own copy to another opens by name, through a link
            var isOne = held == null || into == null || Mount(held) == Mount(into);
            var link = isOne ? null : LinkAt(at);
            if (link == null && !System.IO.File.Exists(at)) System.IO.Directory.Move(at, lands);
            else if (isOne) System.IO.File.Move(at, lands, overwrite);
            else
            {
                var isLink = LinkAt(lands) != null;
                if (!overwrite && (isLink || System.IO.File.Exists(lands))) throw new System.IO.IOException($"The file '{to.Absolute}' already exists.");
                if (isLink) System.IO.File.Delete(lands);
                if (link != null) Link(to, link); else await Copy(from, to, overwrite);
                System.IO.File.Delete(at);
            }
        }
        catch (System.Exception ex) when (Said(ex, held, folder) is { } said) { throw Said(said, into, target) ?? said; }
        catch (System.Exception ex) when (Said(ex, into, target) is { } said) { throw said; }
    }

    // the mounted disk a folder held open is on, as the OS numbers it
    private string? Mount(Microsoft.Win32.SafeHandles.SafeFileHandle held)
        => System.IO.File.ReadLines($"/proc/self/fdinfo/{held.DangerousGetHandle()}").FirstOrDefault(line => line.StartsWith("mnt_id:", StringComparison.Ordinal));

    /// <summary>Copies the file, with who may read, write and run it and when it was written.</summary>
    protected internal virtual async Task Copy(Place from, Place to, bool overwrite)
    {
        Parent(to);
        if (!OperatingSystem.IsLinux())
        {
            System.IO.File.Copy(from.Absolute, to.Absolute, overwrite);
            return;
        }
        // both ends open, so what is read and what is written are the places that were judged
        await using var source = Opened(from, new() { BufferSize = 0 });
        var mode = System.IO.File.GetUnixFileMode(source.SafeFileHandle) & (System.IO.UnixFileMode)0b111_111_111;
        await using var target = Opened(to, new()
        {
            Mode = overwrite ? System.IO.FileMode.OpenOrCreate : System.IO.FileMode.CreateNew,
            Access = System.IO.FileAccess.Write, Share = System.IO.FileShare.None, BufferSize = 0,
            // its owner may write it until it is written
            UnixCreateMode = mode | System.IO.UnixFileMode.UserWrite
        });
        Empty(target);
        await source.CopyToAsync(target);
        if (IsDevice(from) || IsDevice(to)) return;
        try
        {
            System.IO.File.SetUnixFileMode(target.SafeFileHandle, mode);
            System.IO.File.SetLastWriteTimeUtc(target.SafeFileHandle, System.IO.File.GetLastWriteTimeUtc(source.SafeFileHandle));
        }
        // a file that was there and is another user's keeps both: only its owner changes them
        catch (System.UnauthorizedAccessException) { }
    }

    /// <summary>A file said to be at <paramref name="p"/> — with <paramref name="content"/>, or empty when what it
    /// holds is not known yet. The disk holds only what is written: nothing changes here. An overlay holds it.</summary>
    protected internal virtual void Add(file.@this p, byte[]? content = null) { }

    /// <summary>A file or folder said to be gone from <paramref name="p"/>. The disk loses only what is deleted:
    /// nothing changes here. An overlay hides it.</summary>
    protected internal virtual void Remove(file.@this p) { }

    /// <summary>What is at the path: a file with its size (in <paramref name="context"/>'s standard), a folder, or
    /// nothing.</summary>
    protected internal virtual StatInfo Stat(Place p, actor.context.@this context)
    {
        var at = Named(p);
        StatInfo stat = new(Exists: false);
        if (IsFile(at))
        {
            var info = new System.IO.FileInfo(at.Absolute);
            stat = new StatInfo(Exists: true, IsFile: true, Size: global::app.type.item.size.@this.Create(info.Length, context),
                Modified: info.LastWriteTimeUtc);
        }
        else if (IsFolder(at))
            stat = new StatInfo(Exists: true, IsFile: false, Modified: new System.IO.DirectoryInfo(at.Absolute).LastWriteTimeUtc);
        // what was read is what was judged, or it isn't answered
        Look(p);
        return stat;
    }

    // The folder a file lands in, made when there is none.
    private void Parent(Place p)
    {
        // a pipe's place is in no folder that could be made
        if (!IsDevice(p)) Make(Folder(p), p);
    }
}
