using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using app.Utils;

namespace app.type.item.path.file;

/// <summary>
/// Path-string normalization. This is <b>not</b> a security gate:
/// out-of-root access is gated by <see cref="@this.Authorize"/> (the app's
/// own folder, else its accesses). This method
/// only resolves a raw path string to an absolute OS path:
/// <list type="bullet">
///   <item>OS-rooted paths (<c>//tmp/x</c>, <c>C:\…</c>) pass through — the
///   <c>//</c> prefix is preserved for idempotency under repeat calls.</item>
///   <item>PLang-rooted paths (single leading <c>/</c>) anchor to the App
///   root, with a <c>/system/</c> → os-folder fallback.</item>
///   <item>Bare relative paths anchor to the App root.</item>
/// </list>
/// <see cref="Resolve"/> calls this after applying goal-relative resolution.
/// Bootstrap callers with no Goal in scope (App.Load/Save, builder) call it
/// directly.
/// </summary>
public partial class @this
{
    /// <summary>
    /// Normalizes <paramref name="path"/> to an absolute OS path, anchored to
    /// the App root. See the type doc for the rules.
    /// </summary>
    public static string ValidatePath(string? path, global::app.@this app)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("path cannot be empty", nameof(path));

        // the app's folder and the runtime's os folder, as its filesystem holds them; what is in them is asked of them,
        // by the one containment rule (a sibling that starts with a folder's name is no place in it)
        var root = app.filesystem.root;
        var os = app.filesystem.os;
        var comparison = global::app.type.item.path.@this.RootComparison;
        // its separator kept: at the top of a drive it is all there is, and without it a relative path is the process's
        var rootAbsolutePath = root.Absolute.AdjustPathToOs();

        var located = IsOsRooted(path);
        if (located)
        {
            // Leave the // prefix intact for idempotency — Authorize gates these
            // out-of-root accesses; System.IO normalises // → / at the IO boundary.
        }
        else if (IsPlangRooted(path))
        {
            if (!root.Holds(path, comparison) && !os.Holds(path, comparison))
                path = PathHelper.GetFullPath(PathHelper.Join(rootAbsolutePath, path));
        }
        else
        {
            path = PathHelper.GetFullPath(PathHelper.Join(rootAbsolutePath, path));
        }

        // at the top of a drive a /system/ address is the os's: a folder of that name there is only named by its location
        if (!located && app.filesystem.IsTop && PathHelper.GetFullPath(path) is var full && app.filesystem.IsMachine(full))
            // joined, not combined: a share's top is held without its separator, so what is past it starts with one
            path = PathHelper.Join(os.Absolute, full[root.Absolute.Length..]);

        // Out-of-root paths are returned as-is — Authorize is the gate, not this method.
        if (!root.Holds(path, comparison))
            return path;

        // of the places it names, the first that is there; else the first whose folder is there (a new file lands
        // beside its siblings); else where it was written
        var places = Places(path, app);
        var file = app.type.list["path"].Kinded("file");
        return places.FirstOrDefault(Present) ?? places.FirstOrDefault(Housed) ?? path;

        // Where a /system/ path is found is decided on the app's disk: the runtime's own files are never a build's.
        bool Present(string absolute) => new @this(absolute, file) is var at && (app.filesystem.IsFile(at) || app.filesystem.IsFolder(at));
        bool Housed(string absolute) => PathHelper.GetDirectoryName(absolute) is { } folder && app.filesystem.IsFolder(new @this(folder, file));
    }

    /// <summary>The places this path names, the app's own first: a <c>/system/</c> path is the app's own
    /// (<c>&lt;root&gt;/system/…</c>) and then the os's (<c>&lt;os&gt;/system/…</c>), whichever of them it resolved to
    /// (the os's alone for an app at the top of a drive); any other path is the one place it is. What is there is the caller's to ask.</summary>
    public override IReadOnlyList<global::app.type.item.path.@this> Place(actor.context.@this context)
        => Places(Absolute, context.App).Select(place => (global::app.type.item.path.@this)new @this(place, context)).ToList();

    // The /system/ overlay: an absolute under one of the folders /system/ is (the disk says which) names the same place in
    // each, in their order.
    private static IReadOnlyList<string> Places(string absolute, global::app.@this app)
    {
        var system = app.filesystem.system;
        return system.FirstOrDefault(folder => folder.Holds(absolute, global::app.type.item.path.@this.RootComparison)) is { } held
            ? system.Select(folder => folder == held ? absolute
                : PathHelper.GetFullPath(folder.Absolute + absolute[held.Absolute.Length..])).ToList()
            : [absolute];
    }

    /// <summary>True for an OS-absolute path — <c>//x</c> on Unix, <c>C:\</c> on Windows.</summary>
    private static bool IsOsRooted(string path)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return Regex.IsMatch(path, "^[A-Z]{1}:", RegexOptions.IgnoreCase);
        return path.StartsWith("//");
    }

    /// <summary>True for a PLang-rooted path — a single leading separator.</summary>
    private static bool IsPlangRooted(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("path cannot be empty", nameof(path));
        return path.AdjustPathToOs().StartsWith(PathHelper.DirectorySeparatorChar);
    }
}
