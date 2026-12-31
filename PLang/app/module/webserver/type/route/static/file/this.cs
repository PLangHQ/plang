using System.Globalization;
using Disk = global::app.type.item.path.file.@this;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.module.webserver.type.route.@static.file;

/// <summary>
/// A file a static route sends: all of its answer, told with how long a browser may keep it, and not sent again to one that
/// has it. The visitor names it, so it is judged by where it lies too: a file out of the app, a goal, a .pr and one with a
/// name that begins with a dot are not there for who asks.
/// </summary>
internal sealed class @this : type.file.@this
{
    /// <summary>The folder whose files are for whoever asks, though its name begins with a dot.</summary>
    internal const string WellKnown = ".well-known";

    private readonly string _cache;
    private readonly bool _isWellKnown;

    /// <summary>The file at <paramref name="path"/> for who sent <paramref name="message"/>. <paramref name="cache"/> is what
    /// a browser is told of keeping it; <paramref name="isWellKnown"/>, that the route says <c>/.well-known</c>
    /// itself.</summary>
    internal @this(Disk path, message.@this message, global::app.actor.context.@this context, string cache, bool isWellKnown)
        : base(path, message, context) => (_cache, _isWellKnown) = (cache, isWellKnown);

    // it takes as long as the visitor takes to get it
    internal override bool IsTimed => false;

    protected override bool IsWhole => true;

    protected override bool HasPart => true;

    // One a link leads out of the app isn't asked about: a visitor would have a person asked.
    protected override async System.Threading.Tasks.Task<global::app.data.@this> Allowed()
    {
        if (Path.Location(Context.Filesystem) is { } at && !at.IsUnder(Context.Filesystem.root).Value)
            return Context.Error(new global::app.error.PermissionDenied(at, Verb.read));
        var allowed = await base.Allowed();
        return !allowed.Success || allowed.Peek() is Place place && IsSent(place) ? allowed : Context.Error(Absent);
    }

    // Whether the file at `place`, where the disk opens it, is one that is sent: in the app's folder, no goal and no .pr of
    // one, and nothing on the way to it, nor itself, with a name that begins with a dot, but for /.well-known when the route
    // says it.
    private bool IsSent(Place place)
    {
        var root = Context.Filesystem.root;
        if (!place.IsUnder(root).Value) return false;
        for (global::app.type.item.path.@this at = place; !root.IsUnder(at).Value; at = at.Parent)
        {
            var name = at.Name.ToString();
            if (IsGoal(name)) return false;
            if (name.StartsWith('.') && !(_isWellKnown && root.IsUnder(at.Parent).Value
                && string.Equals(name, WellKnown, System.StringComparison.OrdinalIgnoreCase))) return false;
        }
        return true;
    }

    // Whether a disk may open a goal or a .pr by `name`: in any case, with dots and spaces after it, and on either side of a
    // `:`, which one disk has before a stream of the file and the next takes as any other letter.
    private bool IsGoal(string name) => name.Split(':').Select(part => part.TrimEnd('.', ' ')).Any(part
        => part.EndsWith(".goal", System.StringComparison.OrdinalIgnoreCase) || part.EndsWith(".pr", System.StringComparison.OrdinalIgnoreCase));

    protected override void Head(header.list.@this header, string? encoding, bool isAsked)
    {
        header.Add("Cache-Control", _cache);
        if (IsText) header.Add("Vary", "Accept-Encoding");
        if (!isAsked) return;
        header.Add("ETag", Tag(encoding));
        header.Add("Last-Modified", Modified.ToString("r", CultureInfo.InvariantCulture));
    }

    // the tag they were given decides, and only one who was given none is asked by the time
    protected override bool Has(string? encoding)
    {
        var given = Message.Header["If-None-Match"].SelectMany(each => each.Split(',')).Select(each => each.Trim()).ToList();
        if (given.Count > 0) return given.Any(each => each == "*" || (each.StartsWith("W/") ? each[2..] : each) == Tag(encoding));
        return Message.Header["If-Modified-Since"].FirstOrDefault() is { } since && Time(since) is { } time && Modified <= time;
    }

    protected override bool Fits(string wanted) => wanted == Tag(null) || Time(wanted) == Modified;

    // changes when the file does, and is another for each way it is packed
    private string Tag(string? encoding)
        => $"\"{(Stat.Modified ?? default).Ticks:x}-{Length:x}{(encoding == null ? "" : "-" + encoding)}\"";

    // a header has no part of a second
    private System.DateTime Modified
    {
        get
        {
            var time = Stat.Modified ?? default;
            return time.AddTicks(-(time.Ticks % System.TimeSpan.TicksPerSecond));
        }
    }

    private System.DateTime? Time(string text)
        => System.DateTime.TryParseExact(text, "r", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time) ? time : null;
}
