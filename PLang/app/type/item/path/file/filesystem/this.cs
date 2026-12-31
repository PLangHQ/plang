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

    private readonly Lazy<IReadOnlyList<global::app.type.item.path.file.@this>> _system;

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
        _system = new(() => IsTop ? [os.Combine("system")] : [root.Combine("system"), os.Combine("system")]);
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
        // the os's own is the last of them
        var shipped = system[^1];
        var comparison = global::app.type.item.path.@this.RootComparison;
        if (shipped.Holds(absolute, comparison))
            return path.At(absolute, "/system" + absolute[shipped.Absolute.Length..].Replace('\\', '/'));
        if (!root.Holds(absolute, comparison)) return path.Full;
        if (absolute.Length == folder.Length) return path.At(absolute, "/");
        if (IsMachine(absolute)) return path.Full;
        // from the separator the folder ends with or is followed by
        var isSeparated = folder.EndsWith(PathHelper.DirectorySeparatorChar) || folder.EndsWith(PathHelper.AltDirectorySeparatorChar);
        return path.At(absolute, absolute[(isSeparated ? folder.Length - 1 : folder.Length)..].Replace('\\', '/'));
    }

    /// <summary>The disk of a sub app whose folder is <paramref name="folder"/>, its stores in it: a file it writes is its
    /// maker's too, so their locks are one (<see cref="@lock"/>).</summary>
    internal @this(global::app.type.item.path.file.@this folder, @this maker) : this(folder, folder) => _filesystem = maker;

    /// <summary>A filesystem over <paramref name="under"/>: its folders are the ones under it.</summary>
    protected @this(@this under)
        => (_root, _top, _os, _system, _store, _filesystem) = (under._root, under._top, under._os, under._system, under._store, under);

    // the filesystem whose locks are this one's too: a sub app's maker's, the one under an overlay; null for the root's
    private readonly @this? _filesystem;

    private @lock.list.@this? _lock;

    /// <summary>The files being written or read whole, each with its lock: the root's, made by the first who asks.</summary>
    internal @lock.list.@this @lock
        => _filesystem != null ? _filesystem.@lock : LazyInitializer.EnsureInitialized(ref _lock, () => new());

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
    internal IReadOnlyList<global::app.type.item.path.file.@this> system => _system.Value;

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
    private bool IsDevice(Place p) => IsDevice(p.Written.Absolute) || IsDevice(p.Absolute);

    private bool IsDevice(string at)
        => !OperatingSystem.IsWindows() && !at.StartsWith("/dev/shm/", StringComparison.Ordinal)
            && (at.StartsWith("/dev/", StringComparison.Ordinal) || at.StartsWith("/proc/", StringComparison.Ordinal) || at.StartsWith("/sys/", StringComparison.Ordinal));

    // The file at p, open: looked at once it is, so what is read and written is what was judged, whatever is put on the way
    // there. Never emptied by the opening: that is for after the look. On Linux it opens only what is there: one that isn't
    // is made in its folder (New), so the opening makes nothing where a link leads by now, and is the one opened.
    private System.IO.FileStream Opened(Place p, System.IO.FileStreamOptions options) => Opened(p, options, out _);

    // isNew: this opening made the file; known on Linux, elsewhere never said
    private System.IO.FileStream Opened(Place p, System.IO.FileStreamOptions options, out bool isNew)
    {
        isNew = false;
        var at = Named(p).Absolute;
        if (!OperatingSystem.IsLinux()) return new System.IO.FileStream(at, options);
        var (mode, permissions) = (options.Mode, options.UnixCreateMode);
        // a file renamed away as it is opened (a log being rotated) is elsewhere by the look, or not there, and another is
        // in its place: that one is opened, and looked at as the first was. Never where only a new one will do
        const int most = 10;
        for (var opens = 1; ; opens++)
        {
            try
            {
                isNew = mode == System.IO.FileMode.CreateNew
                    || mode is System.IO.FileMode.OpenOrCreate or System.IO.FileMode.Append && !System.IO.File.Exists(at) && !System.IO.Directory.Exists(at);
                (options.Mode, options.UnixCreateMode) = isNew ? (System.IO.FileMode.CreateNew, permissions) : (System.IO.FileMode.Open, null);
                var file = isNew ? New(p, options) : new System.IO.FileStream(at, options);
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
            if (opens == most || mode == System.IO.FileMode.CreateNew) throw new global::app.error.AppException(p.Moved);
        }
    }

    // A new, empty file at p, open: made in its folder and never through a link; refused when anything is there.
    private System.IO.FileStream New(Place p, System.IO.FileStreamOptions options)
    {
        using var folder = new Folder(this, p.Parent, p);
        System.IO.FileStream? file = null;
        folder.Do(() =>
        {
            // the OS's handle alone is kept: .NET names a file it opened by its name in every error, and that is the folder's
            // for as long as it is held
            using var made = new System.IO.FileStream(folder[p], options);
            var handle = made.SafeFileHandle;
            file = new(new Microsoft.Win32.SafeHandles.SafeFileHandle(handle.DangerousGetHandle(), ownsHandle: true), options.Access, options.BufferSize);
            handle.SetHandleAsInvalid();
        });
        return file!;
    }

    // whether the open file is the one at absolute, by where the OS says the one its handle holds is (Linux only, as Look)
    private bool IsAt(nint handle, string absolute)
    {
        if (!OperatingSystem.IsLinux()) return true;
        var link = $"/proc/self/fd/{handle}";
        if (Leads(link, absolute)) return true;
        if (LinkAt(link) is not { } name) return false;
        // what has no place of its own (a pipe) is named without one, by the last part of where its link leads
        if (!name.StartsWith('/')) return name == PathHelper.GetFileName(absolute);
        // a file replaced or taken away since it was opened is named by where it was, marked as gone: it was there. One whose
        // name ends so by itself is there under it, or by another name when it was moved between the two asks
        const string gone = " (deleted)";
        return name == absolute + gone && !System.IO.File.Exists(name) && LinkAt(link) == name;
    }

    // whether the link at a name says absolute, compared as the OS holds it, with no text made of it. Linux only.
    private bool Leads(string link, string absolute)
    {
        Span<byte> says = stackalloc byte[4096], asked = stackalloc byte[4096];   // PATH_MAX, the most either is
        var length = readlink(link, ref System.Runtime.InteropServices.MemoryMarshal.GetReference(says), says.Length);
        return length >= 0 && System.Text.Encoding.UTF8.TryGetBytes(absolute, asked, out var written)
            && says[..(int)length].SequenceEqual(asked[..written]);
    }

    // The OS boundary's own call (libc): what a link says. Linux only.
    [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)]
    private static extern nint readlink([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string path, ref byte says, nint size);

    /// <summary>
    /// A folder held open, on the way to a place: what the OS does by name is done in it, so a link put on the way there
    /// after that leads nowhere. Made only when it is where it was judged. Held on Linux only: elsewhere it goes by its name.
    /// </summary>
    private sealed class Folder : IDisposable
    {
        private readonly filesystem.@this _filesystem;
        private readonly string _absolute;
        private readonly Microsoft.Win32.SafeHandles.SafeFileHandle? _handle;

        public Folder(filesystem.@this filesystem, global::app.type.item.path.@this folder, Place p)
        {
            _filesystem = filesystem;
            At = _absolute = folder.Absolute;
            if (!OperatingSystem.IsLinux()) return;
            const int path = 0x200000, closed = 0x80000;   // O_PATH: held, not read; O_CLOEXEC: no program started has it
            var handle = open(_absolute, path | closed);
            if (handle < 0) throw Refused(System.Runtime.InteropServices.Marshal.GetLastPInvokeError(), _absolute);
            _handle = new(handle, ownsHandle: true);
            At = $"/proc/self/fd/{handle}";
            if (IsThere) return;
            Dispose();
            throw new global::app.error.AppException(p.Moved);
        }

        /// <summary>What the OS is handed for the folder itself.</summary>
        public string At { get; }

        /// <summary>What the OS is handed for <paramref name="entry"/>, by its name in this folder.</summary>
        public string this[global::app.type.item.path.@this entry] => PathHelper.Combine(At, PathHelper.GetFileName(entry.Absolute));

        /// <summary>Whether it is still where it was.</summary>
        public bool IsThere => _handle == null || _filesystem.Leads(At, _absolute);

        /// <summary>Renames <paramref name="from"/> in this folder to <paramref name="to"/> in <paramref name="into"/>, in
        /// one step: without <paramref name="overwrite"/> what is there refuses it. False when the OS can't rename there:
        /// it is another disk, or neither it nor the libc can refuse in one step. Linux only.</summary>
        public bool Move(global::app.type.item.path.@this from, Folder into, global::app.type.item.path.@this to, bool overwrite)
        {
            if (from.Absolute == to.Absolute) return true;
            const int working = -100, keep = 1;   // AT_FDCWD, which a rooted path makes no use of; RENAME_NOREPLACE
            var (at, lands) = (this[from], into[to]);
            // renameat2 is missing in an older libc (musl's); rename is in every one
            try { if ((overwrite ? rename(at, lands) : renameat2(working, at, working, lands, keep)) == 0) return true; }
            catch (System.EntryPointNotFoundException) { return false; }
            var error = System.Runtime.InteropServices.Marshal.GetLastPInvokeError();
            if (error == 18 || !overwrite && error is 22 or 38) return false;   // EXDEV; EINVAL, ENOSYS: no RENAME_NOREPLACE
            throw Refused(error, error is 17 or 21 ? lands : at);
        }

        private System.Exception Refused(int error, string at) => error switch
        {
            2 or 20 => new System.IO.DirectoryNotFoundException($"Could not find a part of the path '{at}'."),   // ENOENT, ENOTDIR
            1 or 13 => new System.UnauthorizedAccessException($"Access to the path '{at}' is denied."),   // EPERM, EACCES
            17 => new System.IO.IOException($"The file '{at}' already exists.", error),   // EEXIST
            _ => new System.IO.IOException($"{System.Runtime.InteropServices.Marshal.GetPInvokeErrorMessage(error)} : '{at}'", error),
        };

        /// <summary>Does <paramref name="act"/>; what the OS says of a name in it is said of where the folder is.</summary>
        public void Do(Action act)
        {
            try { act(); }
            catch (System.Exception ex) when (Said(ex) is { } said) { throw said; }
        }

        /// <inheritdoc cref="Do(Action)"/>
        public async Task Do(Func<Task> act)
        {
            try { await act(); }
            catch (System.Exception ex) when (Said(ex) is { } said) { throw said; }
        }

        // null when it names nothing in this folder
        private System.Exception? Said(System.Exception ex)
        {
            if (_handle == null || ex is not (System.IO.IOException or System.UnauthorizedAccessException)) return null;
            if (!ex.Message.Contains(At + "/") && !ex.Message.Contains($"'{At}'")) return null;
            var message = ex.Message.Replace(At + "/", _absolute.TrimEnd('/') + "/").Replace($"'{At}'", $"'{_absolute}'");
            return ex switch
            {
                System.IO.FileNotFoundException => new System.IO.FileNotFoundException(message),
                System.IO.DirectoryNotFoundException => new System.IO.DirectoryNotFoundException(message),
                System.UnauthorizedAccessException => new System.UnauthorizedAccessException(message),
                _ => new System.IO.IOException(message, ex.HResult),
            };
        }

        public void Dispose() => _handle?.Dispose();

        // The OS boundary's own call (libc): a folder opened to be held. Linux only.
        [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)]
        private static extern int open([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string path, int flags);

        // The OS boundary's own call (libc): a rename over what is there. Linux only.
        [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)]
        private static extern int rename(
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string from,
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string to);

        // The OS boundary's own call (libc): a rename that can refuse what is there. Linux only.
        [System.Runtime.InteropServices.DllImport("libc", SetLastError = true)]
        private static extern int renameat2(
            int folder, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string from,
            int into, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string to, uint flags);
    }

    /// <summary>The file, read whole: it waits for the file's lock (<see cref="@lock"/>) itself, so none is read half
    /// written. Not for one who holds a lock: they <see cref="Open"/> it.</summary>
    protected internal virtual async Task<byte[]> Read(Place p)
    {
        await using var file = Opened(p, new()
        {
            Share = System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete,
            Options = System.IO.FileOptions.Asynchronous | System.IO.FileOptions.SequentialScan, BufferSize = 0
        });
        // waited for once it is open: whoever writes into a pipe holds its lock until somebody opens it to read, so a pipe
        // or a device is read with none
        using var _ = file.CanSeek && !IsDevice(p) ? await @lock.Wait(p, default) : null;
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
    /// no ordinary file (a device, a pipe) is written to as it is. It waits for the file's lock (<see cref="@lock"/>)
    /// itself, once the content is here; for every other write the caller does.</summary>
    protected internal virtual async Task Write(Place p, System.IO.Stream content, CancellationToken ct = default)
    {
        Parent(p);
        var at = p.Absolute;
        if (System.IO.Directory.Exists(at)) throw new System.IO.IOException($"'{at}' is a folder.");
        if (IsDevice(p))
        {
            using var _ = await @lock.Wait(p, ct);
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
                using var _ = await @lock.Wait(p, ct);
                await content.CopyToAsync(there, ct);
                return;
            }
            // who may read, write and run it; never that it runs as its owner
            if (!OperatingSystem.IsWindows()) mode = System.IO.File.GetUnixFileMode(there.SafeFileHandle) & (System.IO.UnixFileMode)0b111_111_111;
        }

        using var folder = new Folder(this, p.Parent, p);
        var beside = folder[Beside(p)];
        await folder.Do(async () =>
        {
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
                        $"The folder '{p.Parent.Absolute}' can't be written, so '{at}' in it can't be either: it is written beside its place first.");
                }
                await using (file)
                {
                    await content.CopyToAsync(file, ct);
                    if (mode is { } kept && !OperatingSystem.IsWindows()) System.IO.File.SetUnixFileMode(file.SafeFileHandle, kept);
                }
                using var _ = await @lock.Wait(p, ct);
                // the content may have been long in coming, and the folder moved since
                if (!folder.IsThere) throw new global::app.error.AppException(p.Moved);
                // a replace on Windows keeps who may read the file that was there
                if (isThere && OperatingSystem.IsWindows()) System.IO.File.Replace(beside, at, null);
                else System.IO.File.Move(beside, folder[p], overwrite: true);
            }
            catch
            {
                System.IO.File.Delete(beside);
                throw;
            }
        });
    }

    // a name of its own beside p, for what is made whole before it is put there
    private global::app.type.item.path.file.@this Beside(Place p) => (file.@this)p.WithName($".{Guid.NewGuid():N}.part");

    /// <summary>The file, to be read as it streams, which waits for no lock and holds nobody else up: it is written to and
    /// taken away meanwhile as if it wasn't open, since whoever reads it may be long about it.</summary>
    protected internal virtual Task<System.IO.Stream> Open(Place p) => Task.FromResult<System.IO.Stream>(
        Opened(p, new() { Share = System.IO.FileShare.ReadWrite | System.IO.FileShare.Delete }));

    /// <summary>Adds <paramref name="end"/> to the file, making it, and its folder, when there is none: at its end, or over
    /// what it holds from <paramref name="from"/> on, and that is then its end. One that breaks halfway (a full disk) leaves
    /// the file as it was.</summary>
    protected internal virtual async Task Append(Place p, byte[] end, long? from = null)
    {
        Parent(p);
        // unbuffered, so what the disk refuses is refused by the write itself
        await using var file = Opened(p, new()
        {
            Mode = from == null ? System.IO.FileMode.Append : System.IO.FileMode.OpenOrCreate,
            Access = from == null ? System.IO.FileAccess.Write : System.IO.FileAccess.ReadWrite, BufferSize = 0
        }, out var isNew);
        var length = file.CanSeek ? file.Length : 0;
        var old = new byte[from is { } start ? length - start : 0];
        if (from is { } at)
        {
            file.Position = at;
            await file.ReadExactlyAsync(old);
            file.Position = at;
        }
        try
        {
            await file.WriteAsync(end);
            if (from != null) file.SetLength(file.Position);
        }
        catch (System.Exception ex)
        {
            try
            {
                // its old end fits where it was, on a full disk too
                if (file.CanSeek && file.Length > length) file.SetLength(length);
                if (old.Length > 0)
                {
                    file.Position = length - old.Length;
                    await file.WriteAsync(old);
                }
                if (isNew) Delete(p, recursive: false);
            }
            catch
            {
                throw new global::app.error.AppException(new global::app.error.@this(
                    $"what was to be added to {p.Written.Raw} was not all written, and the file isn't as it was", "AppendLeftover", 500)
                    { list = [global::app.error.@this.FromException(ex)] });
            }
            throw;
        }
    }

    /// <summary>Removes the file, or the folder — with what it holds when <paramref name="recursive"/>. A link is
    /// removed itself, never what it leads to.</summary>
    protected internal virtual void Delete(Place p, bool recursive)
    {
        using var folder = new Folder(this, p.Parent, p);
        folder.Do(() => Delete(folder[p], recursive));
    }

    // the delete, by the name the OS is handed
    private void Delete(string at, bool recursive)
    {
        // a link to a folder (a junction too) is removed as a folder is, alone: a file's delete refuses it on Windows
        if (LinkAt(at) != null) { if (System.IO.Directory.Exists(at)) System.IO.Directory.Delete(at, recursive: false); else System.IO.File.Delete(at); }
        else if (System.IO.File.Exists(at)) System.IO.File.Delete(at);
        else System.IO.Directory.Delete(at, recursive);
    }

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
        using var folder = new Folder(this, p.Parent, p);
        folder.Do(() =>
        {
            var at = folder[p];
            if (LinkAt(at) != null || !System.IO.File.Exists(at))
            {
                System.IO.File.CreateSymbolicLink(at, target);
                return;
            }
            // made beside the file and put in its place, so a link that can't be made leaves the file as it was
            var beside = folder[Beside(p)];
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
        // what is there is held itself, a file as a folder is, so it is no link by now
        using var held = new Folder(this, p, p);
        held.Do(() => System.IO.File.SetUnixFileMode(held.At, mode));
    }

    /// <summary>Makes the folder, and the folders above it.</summary>
    protected internal virtual void Create(Place p)
    {
        Make(p, p);
        // one that was there is where it was judged
        new Folder(this, p, p).Dispose();
    }

    // The folder at, on the way to p, made when there is none: each in the one above it, held.
    private void Make(global::app.type.item.path.@this at, Place p)
    {
        if (System.IO.Directory.Exists(at.Absolute)) return;
        var parent = at.Parent;
        // the top of a drive is in no folder
        if (ReferenceEquals(parent, at)) return;
        Make(parent, p);
        using var folder = new Folder(this, parent, p);
        folder.Do(() => System.IO.Directory.CreateDirectory(folder[at]));
    }

    /// <summary>The files in <paramref name="folder"/>, or the folders, as <paramref name="entry"/> says (none: both),
    /// whose name matches <paramref name="pattern"/>; those under its folders too when <paramref name="recursive"/>. A
    /// link is what it leads to. Each holds the folder's type.</summary>
    protected internal virtual IEnumerable<file.@this> List(Place folder, string pattern, bool recursive, Entry? entry = null)
    {
        var under = recursive ? System.IO.SearchOption.AllDirectories : System.IO.SearchOption.TopDirectoryOnly;
        // the folder itself is held, and read whole while it is; what it holds is named from the place
        using var held = new Folder(this, folder, folder);
        List<file.@this> entries = [];
        held.Do(() =>
        {
            var found = entry switch
            {
                Entry.file => System.IO.Directory.EnumerateFiles(held.At, pattern, under),
                Entry.folder => System.IO.Directory.EnumerateDirectories(held.At, pattern, under),
                _ => System.IO.Directory.EnumerateFileSystemEntries(held.At, pattern, under),
            };
            foreach (var each in found)
                entries.Add(new(PathHelper.Combine(folder.Absolute, each[held.At.Length..].TrimStart(PathHelper.DirectorySeparatorChar)), folder.Type));
        });
        return entries;
    }

    /// <summary>Moves the file, or the folder whole, over what is at <paramref name="to"/> when <paramref name="overwrite"/>:
    /// a file over a file, a folder in place of a folder, whose entries the path has asked about. One that can't be moved
    /// leaves the folder that was there as it was. A link is moved as the link, to another disk too, never what it leads
    /// to.</summary>
    protected internal virtual async Task Move(Place from, Place to, bool overwrite)
    {
        Parent(to);
        using var folder = new Folder(this, from.Parent, from);
        using var into = new Folder(this, to.Parent, to);
        var (source, target) = (folder[from], into[to]);
        // what the OS says may name either folder
        await folder.Do(() => into.Do(async () =>
        {
            // the folder there is beside its place until the other is in it
            var targetPart = overwrite && System.IO.Directory.Exists(source) && System.IO.Directory.Exists(target) ? Beside(to) : null;
            var entries = targetPart != null ? Entries(to) : [];
            if (targetPart != null) System.IO.Directory.Move(target, into[targetPart]);
            List<file.@this> parts = [];
            try
            {
                if (await Move(from, folder, to, into, overwrite) is { } sourcePart) parts.Add(sourcePart);
            }
            catch
            {
                if (targetPart != null) System.IO.Directory.Move(into[targetPart], target);
                throw;
            }
            // the other is in its place, so the move is done whatever is left of what was there, and of where it was
            if (targetPart != null && !Delete(targetPart, to, entries)) parts.Add(targetPart);
            if (parts.Count > 0)
                throw new System.IO.IOException("it is moved, but something came there meanwhile, or can't be deleted: that is in "
                    + string.Join(" and ", parts.Select(part => $"'{Relative(part).Raw}'")));
        }));
    }

    // The folder at p and all it holds, a folder before what it holds, each covered by p's yes: what is deleted when
    // another folder goes in its place. A link is the one entry.
    private IReadOnlyList<Place> Entries(Place p)
    {
        List<Place> entries = [p];
        if (Link(p) != null) return entries;
        foreach (var (entry, _, _) in p.Tree(this))
            entries.Add(p.Under(entry, this)
                ?? throw new System.IO.IOException($"'{Relative(entry).Raw}' can't be deleted with the folder it is in, so nothing is moved."));
        return entries;
    }

    // Deletes the folder at part, whose entries are listed as they are under p: only what is on the list, children first,
    // each alone with its own folder held where it is by now, a link as the link. What can't be deleted stays, and the rest
    // goes: an entry not on the list, what is in a folder that is a link by now, or what the OS refuses. Whether the folder
    // itself is gone, which is the last: it isn't while something is left in it.
    private bool Delete(file.@this part, Place p, IReadOnlyList<Place> entries)
    {
        var isGone = false;
        foreach (var entry in entries.Reverse())
        {
            var under = new file.@this(part.Absolute + entry.Absolute[p.Absolute.Length..], p.Type);
            try
            {
                using var folder = new Folder(this, under.Parent, p);
                Delete(folder[under], recursive: false);
                isGone = true;
            }
            catch (System.IO.DirectoryNotFoundException) { isGone = true; }
            catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException or global::app.error.AppException)
            {
                isGone = false;
            }
        }
        return isGone;
    }

    // The move, each end's folder held. It answers the part the rest of from is in when not all of it could be deleted once
    // it was at to; one that throws has nothing at to.
    private async Task<file.@this?> Move(Place from, Folder folder, Place to, Folder into, bool overwrite)
    {
        var (source, target) = (folder[from], into[to]);
        var isFile = System.IO.File.Exists(source);
        var link = OperatingSystem.IsLinux() ? LinkAt(source) : null;
        if (!OperatingSystem.IsLinux())
        {
            if (isFile) System.IO.File.Move(source, target, overwrite); else System.IO.Directory.Move(source, target);
            return null;
        }
        // a folder, and a link to one or to nothing, goes where nothing is
        overwrite &= isFile;
        if (folder.Move(from, into, to, overwrite)) return null;
        // copied to the other disk, then deleted here; .NET's own way there opens by name, through a link
        if (!isFile && link == null)
        {
            if (to.IsUnder(from).Value) throw new System.IO.IOException($"'{from.Written.Raw}' can't be moved into itself.");
            if (System.IO.Directory.Exists(target) || System.IO.File.Exists(target) || LinkAt(target) != null) throw new System.IO.IOException($"'{to.Written.Raw}' already exists.");
            var sourcePart = Beside(from);
            List<Place> entries = [];
            try
            {
                await Copy(from, to, entries);
                // out of its place in one step, so it is gone from there whole or not at all
                System.IO.Directory.Move(source, folder[sourcePart]);
            }
            catch (System.Exception ex)
            {
                if (entries.Count == 0) throw;
                // the copy is out of the way in one step too, and only what was copied is deleted
                var targetPart = Beside(to);
                System.IO.Directory.Move(target, into[targetPart]);
                if (Delete(targetPart, to, entries)) throw;
                throw new global::app.error.AppException(new global::app.error.@this(
                    $"{from.Written.Raw} was not moved to {to.Written.Raw}, and what was copied couldn't all be deleted: the rest is in '{Relative(targetPart).Raw}'",
                    "MoveLeftover", 500) { list = [global::app.error.@this.FromException(ex)] });
            }
            return Delete(sourcePart, to, entries) ? null : sourcePart;
        }
        if (overwrite && LinkAt(target) != null) System.IO.File.Delete(target);
        if (link == null) await Copy(from, to, overwrite);
        else if (overwrite) Link(to, link);
        else System.IO.File.CreateSymbolicLink(target, link);
        System.IO.File.Delete(source);
        return null;
    }

    // A folder copied whole to where nothing is, each folder in it with who may read, write and run it and when it was
    // written, and each link as the link. Each entry there is put on the list once it is, a folder before what it holds.
    // Linux only.
    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private async Task Copy(Place from, Place to, List<Place> entries)
    {
        System.IO.UnixFileMode mode;
        DateTime written;
        using (var held = new Folder(this, from, from))
        {
            mode = System.IO.File.GetUnixFileMode(held.At) & (System.IO.UnixFileMode)0b111_111_111;
            written = System.IO.Directory.GetLastWriteTimeUtc(held.At);
        }
        Create(to);
        entries.Add(to);
        // as closed as the one it is from before anything is in it, and open to its owner until all is
        Mode(to, mode | System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute);
        foreach (var entry in List(from, "*", recursive: false))
        {
            // what neither folder's yes covers (an app's stores) goes nowhere with it
            if (from.Under(entry, this) is not { } source
                || to.Under(new file.@this(PathHelper.Combine(to.Absolute, PathHelper.GetFileName(entry.Absolute)), to.Type), this) is not { } target)
                throw new System.IO.IOException($"'{Relative(entry).Raw}' can't be moved with the folder it is in.");
            if (Link(entry) == null && IsFolder(entry))
            {
                await Copy(source, target, entries);
                continue;
            }
            if (Link(entry) is { } link) Link(target, link);
            else await Copy(source, target, overwrite: false);
            entries.Add(target);
        }
        Mode(to, mode);
        using var folder = new Folder(this, to, to);
        System.IO.Directory.SetLastWriteTimeUtc(folder.At, written);
    }

    /// <summary>Copies the file, with who may read, write and run it and when it was written.</summary>
    protected internal virtual async Task Copy(Place from, Place to, bool overwrite)
    {
        Parent(to);
        if (!OperatingSystem.IsLinux())
        {
            System.IO.File.Copy(from.Absolute, to.Absolute, overwrite);
            return;
        }
        if (string.Equals(from.Absolute, to.Absolute, global::app.type.item.path.@this.RootComparison))
            throw new System.IO.IOException($"'{from.Written.Raw}' can't be copied onto itself.");
        // both ends open, so what is read and what is written are the places that were judged
        await using var source = Opened(from, new() { BufferSize = 0 });
        var mode = System.IO.File.GetUnixFileMode(source.SafeFileHandle) & (System.IO.UnixFileMode)0b111_111_111;
        await using var target = Opened(to, new()
        {
            Mode = overwrite ? System.IO.FileMode.OpenOrCreate : System.IO.FileMode.CreateNew,
            Access = System.IO.FileAccess.Write, Share = System.IO.FileShare.ReadWrite, BufferSize = 0, UnixCreateMode = mode
        });
        try
        {
            // written over and then cut, never emptied first: a hard link is the same file by another name
            await source.CopyToAsync(target);
            if (target.CanSeek && target.Length > target.Position) target.SetLength(target.Position);
        }
        catch when (!overwrite)
        {
            // the part of it that this made
            Delete(to, recursive: false);
            throw;
        }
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
        var named = Named(p);
        var parent = p.Parent;
        // what goes by its name, and the top of a drive, which is in no folder
        if (!OperatingSystem.IsLinux() || !ReferenceEquals(named, p) || ReferenceEquals(parent, p))
        {
            StatInfo stat = new(Exists: false);
            if (IsFile(named)) stat = Said(new(named.Absolute), isFile: true, context);
            else if (IsFolder(named)) stat = Said(new(named.Absolute), isFile: false, context);
            // what was read is what was judged, or it isn't answered
            Look(p);
            return stat;
        }
        // what is made, renamed or taken away as it is asked about is asked about again
        const int most = 10;
        for (var asks = 1; asks <= most; asks++)
        {
            // the nearest folder that is there says what is in it
            global::app.type.item.path.@this entry = p, above = parent;
            while (!ReferenceEquals(above, entry) && !System.IO.Directory.Exists(above.Absolute)) (entry, above) = (above, above.Parent);
            try
            {
                using var folder = new Folder(this, above, p);
                var info = new System.IO.FileInfo(folder[entry]);
                System.IO.FileAttributes attributes;
                try { attributes = info.Attributes; }
                // what the OS can't look at (a name too long for the disk, a folder that may not be looked in) isn't there
                catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException) { return new(Exists: false); }
                if (attributes == (System.IO.FileAttributes)(-1)) return new(Exists: false);
                // a link by now, itself asked and never what it leads to
                if ((attributes & System.IO.FileAttributes.ReparsePoint) != 0) continue;
                var isFile = (attributes & System.IO.FileAttributes.Directory) == 0;
                if (ReferenceEquals(entry, p)) return Said(info, isFile, context);
                // nothing is in a file; a folder was made since
                if (isFile) return new(Exists: false);
            }
            catch (System.Exception ex) when (ex is System.IO.DirectoryNotFoundException or global::app.error.AppException) { }
        }
        throw new global::app.error.AppException(p.Moved);

        static StatInfo Said(System.IO.FileInfo info, bool isFile, actor.context.@this context) => isFile
            ? new(Exists: true, IsFile: true, Size: global::app.type.item.size.@this.Create(info.Length, context), Modified: info.LastWriteTimeUtc)
            : new(Exists: true, IsFile: false, Modified: info.LastWriteTimeUtc);
    }

    // The folder a file lands in, made when there is none.
    private void Parent(Place p)
    {
        // a pipe's place is in no folder that could be made
        if (!IsDevice(p)) Make(p.Parent, p);
    }
}
