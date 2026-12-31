using app.Attributes;

namespace app.module.webserver.type.path;

/// <summary>
/// The address a request asked for — <c>%!user.path%</c>: made once from what came in, settled as it is made, and asked by
/// all who judge the request (its route, what guards it). Every way to write one address (<c>/order//5</c>,
/// <c>/ORDER/5/</c>, <c>/order%2F5</c>, <c>/x/../order/5</c>) is the same path. What can't be made into one is refused.
/// </summary>
[PlangType("webserver.path")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A request holds one: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly string[] _segment;

    // what stood after the ?, as it came
    private readonly string _query;

    // where the server answers, by its own name: http://plang.is
    private readonly string _address;

    /// <summary>The path <paramref name="target"/> is, what a request's first line asks for, on the server that answers at
    /// <paramref name="address"/>. One that can't be read as a single path is refused, thrown.</summary>
    internal @this(string target, string address, global::app.type.@this type) : base(type)
    {
        var at = target.IndexOf('?');
        _query = at < 0 ? "" : target[at..];
        _address = address;
        _segment = Settled(Decoded(at < 0 ? target : target[..at]));
    }

    /// <summary>The path the characters of <paramref name="text"/> are, on no server and with no query. One that leaves the
    /// root is refused, thrown.</summary>
    internal @this(string text, global::app.type.@this type) : base(type)
        => (_query, _address, _segment) = ("", "", Settled(text.Normalize()));

    /// <summary>A path is one text: it is written so.</summary>
    public override bool IsLeaf => true;

    /// <summary>The names between its slashes, decoded.</summary>
    internal IReadOnlyList<string> Segment => _segment;

    /// <summary>The path, settled: <c>/order/5</c>.</summary>
    [global::app.LlmBuilder, Out, Store] public string Text => "/" + string.Join('/', _segment);

    /// <summary>The whole address, with the server's own name and never one the request gave.</summary>
    [global::app.LlmBuilder, Out] public string Url => _address + "/" + string.Join('/', _segment.Select(System.Uri.EscapeDataString)) + _query;

    /// <summary>What stands after the <c>?</c>, by its names (<c>%!user.path.query.from%</c>): a name sent several times
    /// holds a list, one not sent is empty.</summary>
    [global::app.LlmBuilder] public global::app.type.item.dict.@this Query
    {
        get
        {
            if (_field != null) return _field;
            var fields = new request.field.list.@this(Type.Types!);
            try
            {
                foreach (var pair in new Microsoft.AspNetCore.WebUtilities.QueryStringEnumerable(_query))
                    fields.Add(pair.DecodeName().ToString(), pair.DecodeValue().ToString());
            }
            catch (global::app.error.AppException ex)
            {
                throw new global::app.error.AppException(System.Threading.Interlocked.CompareExchange(ref _refused, ex.Error, null) ?? ex.Error);
            }
            return _field = fields.Dict();
        }
    }

    // the query's names, read when they are first asked for
    private global::app.type.item.dict.@this? _field;

    /// <summary>Why its query can't be read, the one error every asker is given; null until one has asked, and when it
    /// can.</summary>
    internal global::app.error.@this? Refused => _refused;
    private global::app.error.@this? _refused;

    public override string ToString() => Text;

    /// <summary>A path writes its text.</summary>
    protected internal override System.Threading.Tasks.ValueTask Write(global::app.type.format.IWriter w) { w.String(Text); return default; }

    public override int Rank => 130;

    /// <summary>Equality only: a path equals another, or a text that settles to it (<c>if %!user.path% is "/order/"</c>),
    /// whatever case either is in, as a route takes it. A text that is no address equals none.</summary>
    protected override System.Threading.Tasks.ValueTask<global::app.data.Comparison> Order(
        global::app.type.item.@this other, global::app.actor.context.@this context)
        => other is not global::app.type.item.text.@this text ? base.Order(other, context)
            : new(Is(text.ToString()) ? global::app.data.Comparison.Equal : global::app.data.Comparison.NotEqual);

    private bool Is(string text)
    {
        if (!text.StartsWith('/')) return false;
        try { return Equals(new @this(text, Type)); }
        catch (global::app.error.AppException) { return false; }
    }

    // the one place two paths are compared
    public override bool Equals(object? obj)
        => obj is @this other && _segment.SequenceEqual(other._segment, System.StringComparer.OrdinalIgnoreCase);

    public override int GetHashCode() => System.StringComparer.OrdinalIgnoreCase.GetHashCode(Text);

    /// <summary>A path passes through; none is made from another value: it is what a request came to.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this path) return path;
        data.Fail(new global::app.error.@this($"%{data.Name}% is no path a request came to", "CreateItemDeclined", 400));
        return null;
    }

    // The characters the target stands for, each %XX read once: one that isn't two hex digits, bytes that are no UTF-8, a
    // character outside ASCII that wasn't encoded, a control character or a \ is no path.
    private static string Decoded(string target)
    {
        if (!target.StartsWith('/')) throw Unreadable();
        var bytes = new byte[target.Length];
        var count = 0;
        for (var i = 0; i < target.Length; i++)
        {
            if (target[i] > 127) throw Unreadable();
            if (target[i] != '%') { bytes[count++] = (byte)target[i]; continue; }
            if (i + 2 >= target.Length || !char.IsAsciiHexDigit(target[i + 1]) || !char.IsAsciiHexDigit(target[i + 2])) throw Unreadable();
            bytes[count++] = System.Convert.ToByte(target.Substring(i + 1, 2), 16);
            i += 2;
        }
        string text;
        // an é written as one character or as two is the same é. Bytes that are no UTF-8, and a character Unicode keeps
        // for no one (U+FFFE), are an ArgumentException
        try { text = new System.Text.UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes, 0, count).Normalize(); }
        catch (System.ArgumentException) { throw Unreadable(); }
        if (text.Any(c => char.IsControl(c) || c == '\\')) throw Unreadable();
        return text;
    }

    // The names the path goes through: an empty one and a . say nothing, a .. takes the one before it back. One that
    // leaves the root is no path.
    private static string[] Settled(string text)
    {
        var settled = new List<string>();
        foreach (var name in text.Split('/'))
        {
            if (name is "" or ".") continue;
            if (name != "..") { settled.Add(name); continue; }
            if (settled.Count == 0) throw Unreadable();
            settled.RemoveAt(settled.Count - 1);
        }
        return settled.ToArray();
    }

    private static global::app.error.AppException Unreadable()
        => new(new global::app.error.@this("the address can't be read as a path", "PathUnreadable", 400));
}
