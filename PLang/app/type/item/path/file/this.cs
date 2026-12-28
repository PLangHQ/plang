using app.Utils;

namespace app.type.item.path.file;

/// <summary>
/// Concrete <c>file://</c> Path. Holds today's filesystem implementation
/// (verb methods, ctor, normalization). Subclass of the abstract
/// <see cref="app.type.item.path.@this"/> base. Constructed exclusively through
/// the scheme registry (<c>App.Types.Scheme.From</c>) or directly when a
/// caller already knows it wants a file Path (test fixtures, internal cleanup).
/// </summary>
[PathScheme("file")]
public partial class @this : global::app.type.item.path.@this
{
    /// <summary>A path of this kind at <paramref name="absolute"/>, written as <paramref name="raw"/> (none: as it is
    /// placed): every path this one is derived into (its folder, a child, where the OS lands for it) is born here, so a
    /// kind stays itself. The stores' own kind of path answers its own.</summary>
    internal virtual @this At(string absolute, string? raw = null) => new(absolute, Type) { Raw = raw ?? "" };

    /// <summary>
    /// Constructs a FilePath. The incoming <paramref name="absolutePath"/> is
    /// canonicalized via <see cref="Canonicalize"/> before being stored, so
    /// every code path that produces a FilePath (Resolve, derivation verbs,
    /// scheme registry, implicit <c>string→path</c>) gets the canonical
    /// invariant for free. Born holding <paramref name="type"/>, the app's <c>{path, file}</c>.
    /// </summary>
    public @this(string absolutePath, global::app.type.@this type)
        : base(Canonicalize(absolutePath), type)
    {
    }

    // Invariant: Absolute always names the same OS file as the same
    // string handed to System.IO would. The permission gate's prefix-match
    // on Absolute is only sound when this holds — `..` and `.` segments
    // must be resolved before the string is stored.
    private static string Canonicalize(string absolutePath)
    {
        if (string.IsNullOrEmpty(absolutePath)) return absolutePath;
        // Relative inputs anchor to CWD inside GetFullPath, which would
        // silently change their identity. They never reach IO without first
        // being routed through a producer that knows the intended anchor.
        if (!PathHelper.IsPathRooted(absolutePath)) return absolutePath;
        // The "//x" prefix is an OS-rooted out-of-root form preserved
        // verbatim for idempotency under repeat normalization. GetFullPath
        // would collapse "//tmp/x" to "/tmp/x" and break that.
        // "//" is the filesystem's root: a typed //x is the OS place /x (its written form stays //x)
        if (absolutePath.StartsWith("//")) return Trimmed(PathHelper.GetFullPath(absolutePath[1..]));
        // GetFullPath throws on inputs that can't be a real OS path
        // (ArgumentException, PathTooLongException, NotSupportedException,
        // SecurityException). Let those escape — the invariant above can't
        // hold for a string that isn't a path, and a silent fallback would
        // store a value whose textual form lies about what it points to.
        return Trimmed(PathHelper.GetFullPath(absolutePath));
    }

    // A trailing separator names no other place ("dl/" is the entry "dl"), and the OS reads one after a link as
    // through it: dropped, so the string the gate judges is the string the OS is handed. A root keeps its own.
    private static string Trimmed(string absolutePath)
    {
        var trimmed = absolutePath.TrimEnd(PathHelper.DirectorySeparatorChar, PathHelper.AltDirectorySeparatorChar);
        return trimmed.Length <= PathHelper.GetPathRoot(absolutePath).Length ? absolutePath : trimmed;
    }

    [Out, Store] public override string Scheme => "file";

    /// <summary>Files compare as the OS's disk names them: in any case on Windows, as written elsewhere.</summary>
    internal override StringComparison Comparison => RootComparison;

    // A file is kept, not sent: what is signed in it is good until its signer's own end, if it named one.
    internal override data.@this<global::app.type.item.duration.@this> Window(
        global::app.module.signing.setting.@this setting, actor.context.@this context)
        => context.Ok<global::app.type.item.duration.@this>(null!);

    // Where the OS lands for this file: each link on the way followed (the OS-rooted //x form read as /x, its ..
    // resolved), each part as the OS holds its name (an 8.3 short part long), written in plang's form. Links that loop
    // or run past 40 land nowhere the gate can tell: null, never the path as written (an OS that follows more links may
    // land elsewhere).
    internal override @this? Location(global::app.type.item.path.file.filesystem.@this filesystem)
        => filesystem.Land(this, last: true);

    // The entry an unlink or a rename acts on: where the OS lands for its folder, and its own name as written — a link
    // there is the entry, never followed — written in plang's form. Null when its folder's links loop or run past 40.
    internal override global::app.type.item.path.@this? Spot(global::app.type.item.path.file.filesystem.@this filesystem)
        => filesystem.Land(this, last: false);

    // Every app keeps its stores in a folder of plang's reserved name, and no app's folder is in one, so a part of that
    // name marks a store, whichever app's and whoever asks — by the name a disk opens it as, the same on every OS: in any
    // case (.DATA), without what follows a : (Windows opens .data::$INDEX_ALLOCATION as the folder) and without its
    // trailing dots and spaces (Windows drops them). Only the parts the os folder itself lies under don't count (plang
    // installed under one still reads its own goals; unpinned: no test filesystem can name its own os, so none lies
    // under a .data ancestor; <os>/.data itself is a store). A path that holds the name nowhere has no such part.
    internal override bool IsStore(global::app.type.item.path.file.filesystem.@this filesystem)
        => Absolute.Contains(global::app.store.@this.Folder, StringComparison.OrdinalIgnoreCase)
            && (IsUnder(filesystem.os).Value ? Absolute[filesystem.os.Absolute.Length..] : Absolute)
                .Split(PathHelper.DirectorySeparatorChar, PathHelper.AltDirectorySeparatorChar)
                .Select(part => part.Split(':')[0].TrimEnd('.', ' '))
                .Contains(global::app.store.@this.Folder, StringComparer.OrdinalIgnoreCase);

    /// <summary>How big the file at this path is, as its asker may read it — through the gate; a size, written in the
    /// asker's standard; 0 when nothing is there.</summary>
    [LlmBuilder] public async Task<data.@this<global::app.type.item.size.@this>> Size(actor.context.@this context)
    {
        var stat = await Stat(context);
        if (!stat.Success || stat.Exits) return data.@this<global::app.type.item.size.@this>.From(stat);
        return context.Ok((await stat.Value())?.Size ?? global::app.type.item.size.@this.Create(0, context));
    }

    /// <summary>The .pr this file, a <c>.goal</c>, is built to: <c>X.goal</c> → <c>.build/x.pr</c> beside it. Worked out
    /// once: a path doesn't change.</summary>
    internal global::app.type.item.path.@this Pr
        => _pr ??= Parent.Combine(".build").Combine(Stem.ToString().ToLowerInvariant() + ".pr");
    private global::app.type.item.path.@this? _pr;

    /// <summary>
    /// FilePath-specific resolve: applies relative-path-to-goal-folder
    /// resolution and ValidatePath normalization. Called by the scheme
    /// registry's "file" factory. Bare paths (no scheme) also land here.
    /// </summary>
    public static new @this Resolve(string rawPath, actor.context.@this context)
    {
        ArgumentNullException.ThrowIfNull(rawPath);
        ArgumentNullException.ThrowIfNull(context);

        // A file URL names an OS location — its local path, shown in plang form.
        if (global::app.type.item.path.scheme.@this.ParseScheme(rawPath).Equals("file", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(rawPath, UriKind.Absolute, out var url) && url.IsFile)
            return new @this(Canonicalize(url.LocalPath), context);
        var type = context.App.type.list["path"].Kinded("file");

        var resolved = rawPath;

        // Relative paths resolve against the running goal's folder.
        if (!rawPath.StartsWith('/') && !rawPath.StartsWith('\\') && !rawPath.Contains("://")
            && context.call.Goal?.Folder is { } folder)
            resolved = PathHelper.Combine(folder.Absolute, rawPath);

        var absolute = ValidatePath(resolved, context.App);
        // Its text is fixed here, from the root of the app it is born in, and written as is by whoever writes it: a
        // location typed from a root (/x, //x, c:/x) as typed; an OS location handed in (C# infra, a listing root) or a
        // location typed from its goal's folder (own/x.txt) in its plang form (/goals/own/x.txt).
        // both sides canonical: an out-of-root location comes back as given, so an OS path written with "/" on Windows
        // (C:\app/x) is still the location it names
        var isOsLocation = PathHelper.IsPathRooted(rawPath)
            && string.Equals(Canonicalize(rawPath), Canonicalize(absolute), RootComparison);
        return isOsLocation || !PathHelper.IsPathRooted(rawPath) ? new @this(absolute, context) : new @this(absolute, type) { Raw = rawPath };
    }

    /// <summary>This file written from the root of the asker's app, as its filesystem writes a place: <c>/system/…</c> in
    /// the runtime's system folder, which is every app's <c>/system/</c> wherever the app sits (an app whose folder holds
    /// the os too); <c>/data/a.json</c> under the root, <c>/</c> for the root itself, <c>//x</c> anywhere else
    /// (<c>c:/x</c> on Windows); "/" as its separator on every OS (as a goal's path is written in its .pr). Before the
    /// app is up there is no root, and it is written as typed.</summary>
    public override global::app.type.item.path.@this Relative(actor.context.@this context)
        => context.App?.filesystem.Relative(this) ?? (global::app.type.item.path.@this)this;

    /// <summary>This file written from the top of the disk, whichever app asks: <c>//x</c> (<c>c:/x</c> on Windows), "/" as
    /// its separator on every OS.</summary>
    internal @this Full
        => At(Absolute, Absolute.StartsWith("//") || OperatingSystem.IsWindows() ? Absolute.Replace('\\', '/') : "/" + Absolute);

    /// <summary>An OS location, shown as a plang form under <paramref name="context"/>'s root —
    /// never the install root. The context is not kept.</summary>
    private @this(string absolute, actor.context.@this context)
        : this(absolute, context.App.type.list["path"].Kinded("file"))
        => Raw = Relative(context).Raw;
}
