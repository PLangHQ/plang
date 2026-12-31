using System.Globalization;
using app.Utils;
using Disk = global::app.type.item.path.file.@this;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.module.webserver.type.route.@static.file;

/// <summary>
/// A file a static route sends: all of its answer, told with how long a browser may keep it, and not sent again to one that
/// has it. The visitor names it, so it is judged by where it lies too: a file out of the app, a goal, a .pr, a key, one with
/// a name that begins with a dot, and one asked for by another spelling than its name's are not there for who asks.
/// </summary>
internal sealed class @this : type.file.@this
{
    /// <summary>The folder whose files are for whoever asks, though its name begins with a dot.</summary>
    internal const string WellKnown = ".well-known";

    private readonly webserver.@this _webserver;
    private readonly type.path.@this _address;
    private readonly string _cache;
    private readonly bool _isWellKnown;

    /// <summary>The file at <paramref name="address"/> under the app's folder, for who sent <paramref name="message"/> to
    /// <paramref name="webserver"/>. <paramref name="cache"/> is what a browser is told of keeping it;
    /// <paramref name="isWellKnown"/>, that the route says <c>/.well-known</c> itself.</summary>
    internal @this(webserver.@this webserver, type.path.@this address, message.@this message, global::app.actor.context.@this context,
        string cache, bool isWellKnown) : base((Disk)context.Filesystem.root.Combine(address.Text), message, context)
        => (_webserver, _address, _cache, _isWellKnown) = (webserver, address, cache, isWellKnown);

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

    // Refused when the address doesn't spell each name as the disk does, but for its case. A disk may open a file by another
    // spelling of its name too: with a dot after it, by its short form, with ss for an ß. What guards the file's address
    // reads the letters, and wouldn't know it by that one.
    protected override async System.Threading.Tasks.Task<global::app.data.@this?> Refused()
    {
        global::app.type.item.path.@this folder = Context.Filesystem.root;
        foreach (var (index, name) in _address.Segment.Index())
        {
            var path = folder.Combine(name);
            // read as another name before any disk is asked
            if (path.Absolute != PathHelper.Join(folder.Absolute, name)) return Context.Error(Absent);
            // the last name is the file's, each before it a folder's
            var entry = index == _address.Segment.Count - 1 ? global::app.type.item.path.Entry.file : global::app.type.item.path.Entry.folder;
            if (await IsLoose(folder, name) && await Unlisted(folder, name, entry) is { } refused) return refused;
            folder = path;
        }
        return null;
    }

    // Whether the disk may open what is in `folder` by more names than one: it knows `name` in the other case too, or there
    // is no letter to tell by. One that doesn't has a name one way only, and its folder needn't be read.
    private async System.Threading.Tasks.Task<bool> IsLoose(global::app.type.item.path.@this folder, string name)
    {
        var other = string.Concat(name.Select(c => char.IsAsciiLetter(c) ? (char)(c ^ ' ') : c));
        if (other == name) return true;
        var path = folder.Combine(other);
        // where a link leads out of the app nobody is asked
        return !IsInside(path) || await path.AsBooleanAsync(Context);
    }

    // Refused when `folder` holds no `entry` of that name as it is written there, in any case, or can't be read to tell; null
    // when it does.
    private async System.Threading.Tasks.Task<global::app.data.@this?> Unlisted(global::app.type.item.path.@this folder, string name,
        global::app.type.item.path.Entry entry)
    {
        if (!IsInside(folder)) return Context.Error(Absent);
        // wider than the name: a pattern minds the case on some systems, and an é is written there as one character or as two
        var pattern = string.Concat(name.Select(c => char.IsAsciiLetter(c) ? '?' : char.IsAscii(c) ? c : '*'));
        var listed = await folder.List(pattern, recursive: false, Context, entry);
        if (!listed.Success) return listed;
        // a question about it has nobody here to answer it
        if (listed.Exits) return Context.Error(new global::app.error.PermissionDenied(folder, Verb.read));
        return await listed.Value() is { } entries && entries.Items(Context).Any(each => each.Peek() is global::app.type.item.path.@this path
            && string.Equals(path.Name.ToString().Normalize(), name, System.StringComparison.OrdinalIgnoreCase)) ? null : Context.Error(Absent);
    }

    private bool IsInside(global::app.type.item.path.@this path)
        => path.Location(Context.Filesystem) is { } at && at.IsUnder(Context.Filesystem.root).Value;

    // Whether the file at `place`, where the disk opens it, is one that is sent: in the app's folder, no goal and no .pr of
    // one, no key, the server's own whatever it is called, and nothing on the way to it, nor itself, with a name that begins
    // with a dot, but for /.well-known when the route says it.
    private bool IsSent(Place place)
    {
        var root = Context.Filesystem.root;
        if (!place.IsUnder(root).Value || _webserver.IsKey(place)) return false;
        for (global::app.type.item.path.@this at = place; !root.IsUnder(at).Value; at = at.Parent)
        {
            var name = at.Name.ToString();
            if (IsKept(name)) return false;
            if (name.StartsWith('.') && !(_isWellKnown && root.IsUnder(at.Parent).Value
                && string.Equals(name, WellKnown, System.StringComparison.OrdinalIgnoreCase))) return false;
        }
        return true;
    }

    // how the name ends of what is never sent, and of what an editor or a person keeps beside a file as it was
    private static readonly string[] Kept = [".goal", ".pr", ".pem", ".key", ".pfx", ".p12"];
    private static readonly string[] Backup = [".bak", ".old", ".orig", ".save", ".tmp", "~"];

    // Whether a disk may open a goal, a .pr or a key by `name`, or a backup of one: in any case, with dots and spaces after
    // it, and on either side of a `:`, which one disk has before a stream of the file and the next takes as any other letter.
    private bool IsKept(string name) => name.Split(':').Any(part =>
    {
        while (true)
        {
            part = part.TrimEnd('.', ' ');
            if (Backup.FirstOrDefault(end => part.EndsWith(end, System.StringComparison.OrdinalIgnoreCase)) is not { } backup)
                return Kept.Any(end => part.EndsWith(end, System.StringComparison.OrdinalIgnoreCase));
            part = part[..^backup.Length];
        }
    });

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
