using app.Utils;

namespace app.type.item.path;

/// <summary>
/// Plain domain class representing a filesystem path.
/// NOT a Data subclass — wrapped in Data&lt;Path&gt; by handlers.
/// Stores facts about itself only — the location as typed and its absolute form.
/// Everything that needs a running scope (the root, the formats, the actor's permission)
/// takes the caller's context.
/// </summary>
[global::app.Attributes.PlangType("path"), global::app.Attributes.Kinds]
public abstract partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>
    /// Scheme name for this path (e.g. "file", "http", "https"). Subclasses
    /// implement. Used by Permission canonical-form and diagnostic surfaces.
    /// </summary>
    [Out, Store] public abstract string Scheme { get; }


    /// <summary>
    /// String comparison for "is this path under that root" checks. Linux
    /// filesystems are case-sensitive — comparing case-insensitively lets
    /// <c>/SRV/myapp</c> match <c>/srv/myapp</c> and slip past the gate.
    /// Windows is case-insensitive at the filesystem layer, so we honour
    /// that. Single home so <see cref="IsUnder"/> and
    /// <c>PLangFileSystem.ValidatePath</c> can't drift apart again.
    /// </summary>
    internal static StringComparison RootComparison =>
        OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

    // The backing is the LOCATION — the string the user gave, verbatim:
    // "//file.txt" (host-OS root), "/file.txt" (app root), "file.txt" /
    // "test/try.txt" (relative), "c:/my/path.txt" (absolute), "http://…" (url).
    // Everything else (absolute, relative, extension, …) is derived from it per
    // the scheme's resolution rules and cached. Private — the wire form comes
    // from Write reading it directly; no public raw accessor leaks it.
    // A location is the text it was given, never a template: a listed file's
    // name, a wire value, a string taken as a path stay as written. A developer's
    // `read %dir%/x.json` is a template SOURCE of type path, filled through text
    // at the source's door and then made a path from what it rendered (source.cs).
    private readonly string _location;

    // The resolved host form, given at construction (file anchors relatives to
    // the goal folder AT RESOLVE TIME — the anchor is call-stack state, so it
    // cannot be derived later). Cached string-derived properties below it.
    private readonly string _absolute;
    private string? _extension;
    private string? _name;
    private string? _stem;

    /// <summary>
    /// Creates a Path from its location, born holding <paramref name="type"/> — the app's <c>{path, &lt;scheme&gt;}</c>,
    /// handed in by its maker (a path made from another holds that one's). The scheme factories resolve it with the
    /// creating context (the running goal's folder, the root) and hand the resolved form here; nothing of that
    /// context is kept.
    /// </summary>
    protected @this(string path, global::app.type.@this type)
        : base(type)
    {
        // Producers that resolved the path hand the resolved form here and
        // override the as-typed location via the Raw init; a verbatim
        // construction is both at once. The scheme ("file", "http") is the path's kind,
        // so the value is born holding {path, <scheme>} — every scheme answers `is path` by name.
        _location = path ?? string.Empty;
        _absolute = _location;
    }

    /// <summary>THE PURE CORE — a <c>path</c> passes through; construction from a string needs the
    /// scheme registry (a context), so it lives in the courier below. Any non-path value declines
    /// (<c>null</c>) here. A compare reads a text beside a path through that courier too, so the core is never a coercion
    /// door.</summary>
    public static @this? Create(object? value) => value as @this;

    /// <summary>The ICreate courier face — a <c>path</c> passes through; a <c>directory</c> is its path; a string builds a scheme
    /// path via <see cref="Resolve"/> (uses <c>data.Context</c>); a wrong type or an unregistered
    /// scheme declines with the reason on <paramref name="data"/>.</summary>
    public static @this? Create(object? value, global::app.type.@this? type, global::app.data.@this data)
    {
        if (value is @this self) return self;
        if (value is global::app.type.item.directory.@this directory) return directory.Path;
        if (((value as global::app.type.item.@this)?.Clr<object>() ?? value) is not string raw)
        {
            data.Fail(new global::app.error.@this($"Cannot convert {((value as global::app.type.item.@this)?.Type.Name ?? value?.GetType().Name)} to path.", "PathConversionFailed", 400));
            return null;
        }
        try { return Resolve(raw, data.Context!); }
        catch (global::app.error.AppException ex)
        {
            data.Fail(ex.Error);
            return null;
        }
        catch (System.Exception ex) when (ex is not (System.NullReferenceException or System.OutOfMemoryException or System.StackOverflowException))
        {
            data.Fail(new global::app.error.@this($"'{raw}' can't be made a path", "PathConstructionFailed", 400)
                { list = [global::app.error.@this.FromException(ex)] });
            return null;
        }
    }

    /// <summary>
    /// Source generator convention — auto-wraps string parameters. The raw path's scheme is one
    /// of path's kinds, which builds the right subclass (file → FilePath, http → HttpPath, ...).
    /// Bare paths are file. A scheme that is not one of path's kinds throws
    /// <see cref="scheme.SchemeNotRegistered"/>.
    /// </summary>
    public static @this Resolve(string rawPath, actor.context.@this context)
    {
        ArgumentNullException.ThrowIfNull(rawPath);
        ArgumentNullException.ThrowIfNull(context);
        var name = scheme.@this.ParseScheme(rawPath) is { Length: > 0 } s ? s : "file";
        return context.App.type.list[global::app.type.item.@this.NameOf(typeof(@this))].kind[name] is scheme.@this kind
            ? kind.Create(rawPath, context)
            : throw new scheme.SchemeNotRegistered(name);
    }

    // --- Path properties ---

    /// <summary>
    /// The as-typed location. Init-setting it (the scheme factories do, with the
    /// string the user wrote) makes the verbatim form the value's identity while
    /// the resolved form stays a cached derivation. A dump shows it.
    /// </summary>
    [global::app.Debug]
    public string Raw { get => _location; init { if (!string.IsNullOrEmpty(value)) _location = value; } }

    // The resolved host form — INTERNAL: the raw string is the interop inch
    // (sqlite, Assembly.LoadFrom, HttpClient), reached through the type's own
    // gated edge, never the public navigable surface. The public projection is
    // `!absolute` (derived; leaks the install root, so it stays off the wire).
    internal virtual string Absolute => _absolute;

    /// <summary>The same location written from the root of the asker's app — <c>%p.relative%</c>, a path, so it chains
    /// (<c>%config!path.relative%</c>). The root is the asker's, so it is derived per ask, never kept. A location with
    /// no place under a root (a url) is written in its own one form.</summary>
    [LlmBuilder] public virtual @this Relative(actor.context.@this context) => this;

    /// <summary>The location's extension, without its dot (<c>json</c>) — <c>%p.extension%</c>; empty for a folder.</summary>
    [LlmBuilder] public virtual global::app.type.item.text.@this Extension => Text(_extension ??= PathHelper.GetExtension(_location));

    /// <summary>The location's last name, its extension with it (<c>report.json</c>) — <c>%p.name%</c>.</summary>
    [LlmBuilder] public global::app.type.item.text.@this Name => Text(_name ??= PathHelper.GetFileName(_location));

    /// <summary>The location's last name without its extension (<c>report</c>) — <c>%p.stem%</c>.</summary>
    [LlmBuilder] public global::app.type.item.text.@this Stem => Text(_stem ??= PathHelper.GetFileNameWithoutExtension(_location));

    // `part` of the location as a text of the app this path is in; one in no app is a text of none.
    private protected global::app.type.item.text.@this Text(string part)
        => Type.Types is { } types ? new global::app.type.item.text.@this(part, types["text"]) : part;

    /// <summary>The MIME of this location's extension — the format with that extension says it; a format with
    /// no MIME of its own arrives as its type's (<c>.ini</c> is text/plain); opaque bytes when neither does.</summary>
    [LlmBuilder] public global::app.type.item.text.@this Mime(actor.context.@this context)
    {
        var type = Kind(context);
        if (type.IsNull) return "application/octet-stream";
        return type.kind.Mime.FirstOrDefault()
               ?? context.App.type.list[type.Name].kind.Mime.FirstOrDefault()
               ?? "application/octet-stream";
    }

    // --- Typed surface (the navigable plane answers in PLang values; the
    //     interior string-math lives HERE, on the owner) ---

    /// <summary>
    /// Containment: does this path live under <paramref name="root"/>? The
    /// typed query that replaces consumer-side <c>Relative.StartsWith</c>
    /// string math. Same root-comparison rule the permission gate uses.
    /// </summary>
    public global::app.type.item.@bool.@this IsUnder(@this root) => root.Holds(Absolute, root.Comparison);

    /// <summary>How two paths of this scheme compare: as written, unless the scheme's places are named otherwise (a file's,
    /// as the OS's disk names it).</summary>
    internal virtual StringComparison Comparison => StringComparison.Ordinal;

    /// <summary>This path's glob when its text holds a wildcard (<c>*</c>, <c>?</c>), else null; made on the first
    /// ask.</summary>
    internal virtual Glob? Glob => _glob ??= Absolute.IndexOfAny(['*', '?']) < 0 ? null : new Glob(Absolute, Comparison);
    private Glob? _glob;

    /// <summary>Whether a person reads this path's text as it is, in quotes: it holds no character that changes how the text
    /// around it shows (a control or format character, a line's or paragraph's end, half a surrogate pair), and no
    /// <c>"</c>, which ends the quotes, so what follows it reads as the question's own words.</summary>
    internal bool IsLegible
    {
        get
        {
            var text = ToString();
            for (int at = 0; at < text.Length;)
            {
                if (!System.Text.Rune.TryGetRuneAt(text, at, out var character) || character.Value == '"'
                    || System.Text.Rune.GetUnicodeCategory(character) is System.Globalization.UnicodeCategory.Control
                        or System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.LineSeparator
                        or System.Globalization.UnicodeCategory.ParagraphSeparator)
                    return false;
                at += character.Utf16SequenceLength;
            }
            return true;
        }
    }

    /// <summary>Why nobody is asked for a permission on this path; null when a person can be. A yes gives the one place
    /// that was refused, and gives it as the person read it: a path with a wildcard is many places, and one that isn't
    /// legible shows as another than it is.</summary>
    internal string? Unasked
        => Glob is not null ? "a path with a wildcard is never asked for"
            : !IsLegible ? "a path holding a \" or a character that changes how the text around it shows is never asked for"
            : null;

    /// <summary>How long after it was made a signature read off this location is good when its signer named no end: a
    /// message's window, as <paramref name="setting"/> says, unless what is kept at the location stays good; no duration
    /// when nothing ends it.</summary>
    internal virtual global::app.data.@this<global::app.type.item.duration.@this> Window(
        global::app.module.signing.setting.@this setting, actor.context.@this context) => setting.Window(context);

    /// <summary>Whether this path covers <paramref name="other"/>: its glob matches it when it holds a wildcard, else it is
    /// the same place.</summary>
    internal bool Covers(@this other) => Glob is { } glob ? glob.Matches(other) : Equals(other);

    /// <summary>The one containment rule: whether this folder holds <paramref name="location"/>, an absolute location
    /// — the folder itself, or one under it past a separator (<c>/root2</c> is not under <c>/root</c>). Asked of a
    /// location still a string too (a path being resolved), so the rule is one wherever it is asked.</summary>
    internal bool Holds(string location, StringComparison comparison)
    {
        var folder = Absolute;
        if (string.IsNullOrEmpty(folder)) return false;
        return location.StartsWith(folder, comparison)
            && (location.Length == folder.Length || location[folder.Length] == PathHelper.DirectorySeparatorChar
                || folder.EndsWith(PathHelper.DirectorySeparatorChar) || folder.EndsWith(PathHelper.AltDirectorySeparatorChar));
    }

    /// <summary>
    /// Affix match for filter-style comparisons: a path-qualified
    /// <paramref name="other"/> matches when this relative form starts or ends
    /// with it; a bare name matches by filename. Case-insensitive — filters
    /// are user-typed.
    /// </summary>
    public global::app.type.item.@bool.@this Matches(@this other, actor.context.@this context)
    {
        var rel = other.Relative(context).Raw;
        var pathQualified = rel.Contains('/') || rel.Contains('\\');
        if (pathQualified)
        {
            var mine = Relative(context).Raw;
            return mine.EndsWith(rel, StringComparison.OrdinalIgnoreCase)
                || mine.StartsWith(rel, StringComparison.OrdinalIgnoreCase);
        }
        return Name.ToString().Equals(other.Name.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Extension → content-kind: the type entity this location's extension
    /// names (<c>.json</c> → the json-kinded entity), from the caller's format registry.
    /// Owned by the path + the type registry.
    /// </summary>
    public global::app.type.@this Kind(actor.context.@this context) =>
        context.App?.type.list is { } types ? Kind(types) : global::app.type.@this.Null;

    /// <summary>The type entity this location's extension names, among <paramref name="types"/>.</summary>
    internal global::app.type.@this Kind(global::app.type.list.@this types) => types.Extension(Extension.ToString());

    // --- Live filesystem state ---
    //
    // The base deliberately exposes NO sync live-state property: a sync `Exists`
    // or `Size` is wrong for an HttpPath, so they are FilePath's. The
    // cross-scheme liveness query is the async `path.Stat()`;
    // truthiness ("does it exist") is `AsBooleanAsync()`.

    // --- Display + wire ---

    // A path is a LOCATION value — it never carries content (content belongs
    // to the file/url reference types), so its string form is location-only.
    //
    // The location is typed text: as the developer wrote it, or — for a derived path
    // (Parent/Combine/move results) — derived from its source's typed text by the same
    // string math that derives its absolute. So a path shows one way everywhere and the
    // install root never shows. The root-relative form (Relative) is for `!relative` and
    // comparisons, not display.
    public override string ToString() => _location;

    /// <summary>A path writes its own form — its location — in every view; the resolved <see cref="Absolute"/> stays
    /// off the wire (it leaks the install root and is gated behind Authorize).</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter writer)
    {
        writer.String(ToString());
        return default;
    }

    /// <summary>Whether its letters, the location as it shows, hold the needle's, capitals or not. The needle is read
    /// through its value door; one that holds nothing is in no path.</summary>
    public override async System.Threading.Tasks.ValueTask<bool> Contains(global::app.data.@this needle)
        => await needle.Value() is { IsNull: false } value && (await Letters(needle.Context))
            .Contains(await value.Letters(needle.Context), StringComparison.OrdinalIgnoreCase);

    /// <summary>Above text: a text beside a path is read as a path.</summary>
    public override int Rank => 130;

    /// <summary>Equality only: a path equals another, or a text read as a path as a step's is, when the two name one
    /// place. A text that can be no path equals none.</summary>
    protected override async System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(
        global::app.type.item.@this other, actor.context.@this context)
        => other is not global::app.type.item.text.@this text ? await base.Order(other, context)
            : Create(text, null, new global::app.data.@this("", text, context: context)) is { } path && Equals(path)
            ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual;

    // Two paths are one when they name one place, by their scheme's comparison: /srv/x and /SRV/x are two files on
    // Linux and one on Windows, and two URLs that differ in case are two everywhere.
    public override bool Equals(object? obj) => obj is @this other && string.Equals(Absolute, other.Absolute, Comparison);

    public override int GetHashCode() =>
        StringComparer.FromComparison(Comparison).GetHashCode(Absolute);
}
