using System.Globalization;
using Disk = global::app.type.item.path.file.@this;
using Place = global::app.type.item.path.file.place.@this;
using StatInfo = global::app.type.item.path.@this.StatInfo;
using Verb = global::app.type.item.path.verb;

namespace app.module.webserver.type.file;

/// <summary>
/// A file as it is sent to the visitor who asked: one a goal writes out, in an answer that may hold more. A route whose
/// answer is the file and nothing else has a kind of its own. It says whether it can be sent (<see cref="Found"/>) and what
/// goes back for it (<see cref="Part"/>): the part they asked for, packed for one who takes it packed, or all of it as it is.
/// </summary>
internal class @this
{
    private readonly answer.content.@this _content;
    private System.Threading.Tasks.Task<global::app.data.@this>? _found;

    /// <summary>The file at <paramref name="path"/>, for who sent <paramref name="message"/>.</summary>
    internal @this(Disk path, message.@this message, global::app.actor.context.@this context)
    {
        (Path, Message, Context) = (path, message, context);
        Kind = path.Kind(context)?.kind;
        _content = new(Kind);
    }

    /// <summary>The format its name says it is in; null when it says none.</summary>
    internal global::app.type.kind.@this? Kind { get; }

    /// <summary>Whether the request's time runs while it is sent.</summary>
    internal virtual bool IsTimed => true;

    protected Disk Path { get; }

    protected message.@this Message { get; }

    protected global::app.actor.context.@this Context { get; }

    /// <summary>What it is on the disk, once it is found.</summary>
    protected StatInfo Stat { get; private set; } = null!;

    protected long Length => Stat.Size?.Value ?? 0;

    /// <summary>Whether it is characters.</summary>
    protected bool IsText => _content.IsText;

    /// <summary>Whether it is all of its answer, so its length is the answer's and nothing comes after it.</summary>
    protected virtual bool IsWhole => false;

    /// <summary>Whether a visitor may have a part of it, or have it packed: a goal's text is a page, which more may be written
    /// to.</summary>
    protected virtual bool HasPart => !IsText;

    /// <summary>What it is when there is nothing to send.</summary>
    protected global::app.error.@this Absent => new global::app.error.ServiceError($"File not found: {Path}", "NotFound", 404);

    /// <summary>Whether it can be sent: the app may read it, and it is a file; or why it can't. The gate and the disk are
    /// asked once, by who asks first, and what they said is what is sent: one changed since goes with what it was then, and
    /// is asked for again.</summary>
    internal System.Threading.Tasks.Task<global::app.data.@this> Found() => _found ??= Find();

    private async System.Threading.Tasks.Task<global::app.data.@this> Find()
        => await (await Allowed()).Use<Place>(async place =>
        {
            var stat = await place.Stat(Context);
            if (!stat.Success) return stat;
            if (await stat.Value() is not { IsFile: true } file) return Context.Error(Absent);
            Stat = file;
            return await Refused() ?? Context.Ok<global::app.type.item.path.@this>(place);
        });

    /// <summary>Why a file that is there isn't sent as it was asked for; null when it is, as one a goal names always
    /// is.</summary>
    protected virtual System.Threading.Tasks.Task<global::app.data.@this?> Refused()
        => System.Threading.Tasks.Task.FromResult<global::app.data.@this?>(null);

    /// <summary>The place the app may read it at, or why it may not.</summary>
    protected virtual async System.Threading.Tasks.Task<global::app.data.@this> Allowed()
    {
        var allowed = await Path.Authorize(Verb.read, Context);
        // a question about it has nobody here to answer it
        return allowed.Success && allowed.Exits ? Context.Error(new global::app.error.PermissionDenied(Path, Verb.read)) : allowed;
    }

    /// <summary>What goes back for it in an answer that has the status <paramref name="status"/>, is
    /// <paramref name="isStarted"/> or not, and has the headers <paramref name="answered"/>: or why it can't be sent. Only a
    /// file that is the first of an answer nobody gave another status is judged by what the visitor asked; any other goes as
    /// it is.</summary>
    internal async System.Threading.Tasks.Task<(part.@this? part, global::app.data.@this? refused)> Part(int status, bool isStarted,
        header.list.@this answered)
    {
        var found = await Found();
        if (!found.Success) return (null, found);

        var isAsked = !isStarted && status == 200 && HasPart;
        var range = isAsked ? Range() : null;
        var encoding = isAsked && range == null && IsText && Length > 0 && !answered["Content-Encoding"].Any() ? Encoding() : null;

        var header = new header.list.@this([]);
        if (isAsked) header.Add("Accept-Ranges", "bytes");
        Head(header, encoding, isAsked);
        if (isAsked && Has(encoding)) return (new(304, header, isEnd: true), null);
        if (encoding != null) header.Add("Content-Encoding", encoding);

        // its bytes are never asked for: nothing is opened
        var isHead = Message.Method == "HEAD";
        System.IO.Stream? file = null;
        if (!isHead && Length > 0)
        {
            (file, var refused) = await Path.Open(found, Context);
            if (file == null) return (null, refused);
        }
        // as long as it is by now: what is opened is what is sent
        var length = file is { CanSeek: true } ? file.Length : Length;
        if (range is (var from, var to))
        {
            var start = from ?? length - System.Math.Min(to!.Value, length);
            if (start >= length)
            {
                if (file != null) await file.DisposeAsync();
                header.Add("Content-Range", $"bytes */{length}");
                return (new(416, header, isEnd: true), null);
            }
            var end = from == null ? length - 1 : System.Math.Min(to ?? long.MaxValue, length - 1);
            header.Add("Content-Range", $"bytes {start}-{end}/{length}");
            header.Add("Content-Length", (end - start + 1).ToString(CultureInfo.InvariantCulture));
            file!.Position = start;
            return (new(206, header, isEnd: true, file, end - start + 1), null);
        }
        if (IsWhole && encoding == null) header.Add("Content-Length", length.ToString(CultureInfo.InvariantCulture));
        return (new(status, header, isEnd: IsWhole, file, length, encoding), null);
    }

    /// <summary>Says in <paramref name="header"/> what a browser needs to keep it, sent as <paramref name="encoding"/> packs it
    /// and <paramref name="isAsked"/> to be judged by what it asked: nothing, for one a goal writes out.</summary>
    protected virtual void Head(header.list.@this header, string? encoding, bool isAsked) { }

    /// <summary>Whether the visitor has it already, as <paramref name="encoding"/> packs it.</summary>
    protected virtual bool Has(string? encoding) => false;

    /// <summary>Whether it is still the file the visitor wants a part of, told by the <paramref name="wanted"/> they were
    /// given with it.</summary>
    protected virtual bool Fits(string wanted) => false;

    // The part asked for, from a byte to a byte: with no from the last `to` of them, with no to all that follow. Null when
    // none is, it doesn't read, there are several, or it is of another file than this is by now: all of it is sent.
    private (long? from, long? to)? Range()
    {
        if (Message.Method != "GET" || Message.Header["Range"].ToList() is not [var asked]
            || !asked.StartsWith("bytes=", System.StringComparison.OrdinalIgnoreCase)) return null;
        if (Message.Header["If-Range"].FirstOrDefault() is { } wanted && !Fits(wanted)) return null;
        if (asked["bytes=".Length..].Split('-') is not [var first, var last]) return null;
        long? from = first.Length == 0 ? null : Number(first), to = last.Length == 0 ? null : Number(last);
        // one that was written and is no number
        if (from == null && first.Length > 0 || to == null && last.Length > 0) return null;
        return from == null && to == null || from > to ? null : (from, to);
    }

    private long? Number(string text) => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    // How the visitor takes it packed: the one of the two they would rather have, br when they don't say; null when they
    // take neither.
    private string? Encoding()
    {
        var taken = new Dictionary<string, double>(System.StringComparer.OrdinalIgnoreCase);
        foreach (var each in Message.Header["Accept-Encoding"].SelectMany(each => each.Split(',')))
        {
            var part = each.Split(';').Select(part => part.Trim()).ToArray();
            var q = part.Skip(1).FirstOrDefault(part => part.StartsWith("q=", System.StringComparison.OrdinalIgnoreCase));
            taken[part[0]] = q == null ? 1 : double.TryParse(q[2..], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var weight) ? weight : 0;
        }
        return new[] { "br", "gzip" }.Where(name => Weight(name) > 0).OrderByDescending(Weight).FirstOrDefault();

        double Weight(string name) => taken.TryGetValue(name, out var weight) ? weight : taken.GetValueOrDefault("*");
    }
}
