using System.Globalization;
using Disk = global::app.type.item.path.file.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;

namespace app.module.webserver.type.file;

/// <summary>
/// A file as it is sent to the visitor who asked for it, whoever sends it: a static route, whose answer is the file and
/// nothing else, or a goal that writes it out, whose answer may hold more. It says what goes back for it
/// (<see cref="Part"/>): that the visitor has it already, the part they asked for, packed for one who takes it packed, or
/// all of it as it is.
/// </summary>
internal sealed class @this
{
    private readonly Disk _path;
    private readonly global::app.data.@this _allowed;
    private readonly global::app.actor.context.@this _context;
    private readonly message.@this _message;
    private readonly string? _cache;
    private readonly answer.content.@this _content;
    private readonly long _length;
    private readonly System.DateTime _modified;

    /// <summary>The file at the place the gate <paramref name="allowed"/> for <paramref name="path"/>, as
    /// <paramref name="stat"/> found it, for who sent <paramref name="message"/>. <paramref name="cache"/> is what a browser
    /// is told of keeping it, when the file is all of the answer; null when a goal writes it out.</summary>
    internal @this(Disk path, global::app.data.@this allowed, StatInfo stat, message.@this message, global::app.actor.context.@this context,
        string? cache = null)
    {
        (_path, _allowed, _message, _context, _cache) = (path, allowed, message, context, cache);
        Kind = path.Kind(context)?.kind;
        _content = new(Kind);
        _length = stat.Size?.Value ?? 0;
        // a header has no part of a second
        var modified = stat.Modified ?? default;
        _modified = modified.AddTicks(-(modified.Ticks % System.TimeSpan.TicksPerSecond));
        Tag = $"{modified.Ticks:x}-{_length:x}";
    }

    /// <summary>The format its name says it is in; null when it says none.</summary>
    internal global::app.type.kind.@this? Kind { get; }

    // changes when the file does
    private string Tag { get; }

    /// <summary>What goes back for it in an answer that has the status <paramref name="status"/>, is
    /// <paramref name="isStarted"/> or not, and has had <paramref name="header"/> said of it: or why it can't be sent.
    /// Only a file that is the first of an answer nobody gave another status is judged by what the visitor asked; any other
    /// goes as it is.</summary>
    internal async System.Threading.Tasks.Task<(part.@this? part, global::app.data.@this? refused)> Part(int status, bool isStarted,
        IReadOnlyList<KeyValuePair<string, string>> header)
    {
        // a goal's text is a page, and more of it may come: it goes as it is
        var isAsked = !isStarted && status == 200 && (_cache != null || !_content.IsText);
        var range = isAsked ? Range() : null;
        var encoding = isAsked && range == null && _content.IsText && _length > 0
            && !header.Any(said => string.Equals(said.Key, "Content-Encoding", System.StringComparison.OrdinalIgnoreCase)) ? Encoding() : null;
        var tag = $"\"{Tag}{(encoding == null ? "" : "-" + encoding)}\"";

        var says = new List<KeyValuePair<string, string>>();
        if (isAsked) says.Add(new("Accept-Ranges", "bytes"));
        if (_cache != null && !isStarted)
        {
            says.Add(new("Cache-Control", _cache));
            if (_content.IsText) says.Add(new("Vary", "Accept-Encoding"));
            if (isAsked)
            {
                says.Add(new("ETag", tag));
                says.Add(new("Last-Modified", _modified.ToString("r", CultureInfo.InvariantCulture)));
                if (Has(tag)) return (new(304, says, isEnd: true), null);
            }
        }
        if (encoding != null) says.Add(new("Content-Encoding", encoding));

        // its bytes are never asked for: nothing is opened
        var isHead = _message.Method == "HEAD";
        System.IO.Stream? file = null;
        if (!isHead && _length > 0)
        {
            (file, var refused) = await _path.Open(_allowed, _context);
            if (file == null) return (null, refused);
        }
        // as long as it is by now: what is opened is what is sent
        var length = file is { CanSeek: true } ? file.Length : _length;
        if (range is (var from, var to))
        {
            var start = from ?? length - System.Math.Min(to!.Value, length);
            if (start >= length)
            {
                if (file != null) await file.DisposeAsync();
                says.Add(new("Content-Range", $"bytes */{length}"));
                return (new(416, says, isEnd: true), null);
            }
            var end = from == null ? length - 1 : System.Math.Min(to ?? long.MaxValue, length - 1);
            says.Add(new("Content-Range", $"bytes {start}-{end}/{length}"));
            says.Add(new("Content-Length", (end - start + 1).ToString(CultureInfo.InvariantCulture)));
            file!.Position = start;
            return (new(206, says, isEnd: true, file, end - start + 1), null);
        }
        if (_cache != null && encoding == null) says.Add(new("Content-Length", length.ToString(CultureInfo.InvariantCulture)));
        return (new(status, says, isEnd: _cache != null, file, length, encoding), null);
    }

    // Whether the visitor has it already: the tag they were given decides, and only one who was given none is asked by the
    // time.
    private bool Has(string tag)
    {
        var given = Asked("If-None-Match").SelectMany(each => each.Split(',')).Select(each => each.Trim()).ToList();
        if (given.Count > 0) return given.Any(each => each == "*" || (each.StartsWith("W/") ? each[2..] : each) == tag);
        return Asked("If-Modified-Since").FirstOrDefault() is { } since && Time(since) is { } time && _modified <= time;
    }

    // The part asked for, from a byte to a byte: with no from the last `to` of them, with no to all that follow. Null when
    // none is, it doesn't read, there are several, or it is of another file than this is by now: all of it is sent.
    private (long? from, long? to)? Range()
    {
        if (_message.Method != "GET" || Asked("Range").ToList() is not [var asked]
            || !asked.StartsWith("bytes=", System.StringComparison.OrdinalIgnoreCase)) return null;
        if (Asked("If-Range").FirstOrDefault() is { } wanted
            && (_cache == null || wanted != $"\"{Tag}\"" && Time(wanted) != _modified)) return null;
        if (asked["bytes=".Length..].Split('-') is not [var first, var last]) return null;
        long? from = first.Length == 0 ? null : Number(first), to = last.Length == 0 ? null : Number(last);
        // one that was written and is no number
        if (from == null && first.Length > 0 || to == null && last.Length > 0) return null;
        return from == null && to == null || from > to ? null : (from, to);
    }

    private long? Number(string text) => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    private System.DateTime? Time(string text)
        => System.DateTime.TryParseExact(text, "r", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time) ? time : null;

    // How the visitor takes it packed: the one of the two they would rather have, br when they don't say; null when they
    // take neither.
    private string? Encoding()
    {
        var taken = new Dictionary<string, double>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var each in Asked("Accept-Encoding").SelectMany(each => each.Split(',')))
        {
            var said = each.Split(';').Select(part => part.Trim()).ToArray();
            var q = said.Skip(1).FirstOrDefault(part => part.StartsWith("q=", System.StringComparison.OrdinalIgnoreCase));
            taken[said[0]] = q == null ? 1 : double.TryParse(q[2..], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var weight) ? weight : 0;
        }
        return new[] { "br", "gzip" }.Where(name => Weight(name) > 0).OrderByDescending(Weight).FirstOrDefault();

        double Weight(string name) => taken.TryGetValue(name, out var weight) ? weight : taken.GetValueOrDefault("*");
    }

    private IEnumerable<string> Asked(string name)
        => _message.Header.Where(each => string.Equals(each.Key, name, System.StringComparison.OrdinalIgnoreCase)).Select(each => each.Value);
}
