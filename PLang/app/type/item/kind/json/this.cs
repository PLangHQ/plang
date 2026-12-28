using System.Text.Json;

namespace app.type.item.kind.json;

/// <summary>
/// The json kind — a value of kind json rests as its raw bytes until its value is asked: its
/// untyped materialize answers an unread <c>{item, json}</c> source (<see cref="Load"/>), and its value parses it
/// once into a plang value through <see cref="Parse"/> (an object into a dict, an array into a list, a scalar
/// into its native) — no <c>JsonElement</c> carrier, no navigator.
/// </summary>
public sealed class @this : global::app.type.kind.@this<global::app.type.item.@this>,
    global::app.type.item.setting.ISetting<setting.@this>
{
    public @this(global::app.type.@this owner) : base("json", owner) { }

    public override System.Collections.Generic.IReadOnlyList<string> Mime => ["application/json", "text/json"];
    public override System.Collections.Generic.IReadOnlyList<string> Extension => [".json"];
    public override bool Compressible => true;

    /// <summary>json content is text.</summary>
    public override bool IsText => true;

    /// <summary>A test run's report in json: the run's tests, written as json.</summary>
    public override string? Report => "results.json";

    // json RESTS: its untyped materialize does NOT parse — it answers an unread {item, json}, so what carries it
    // (a variable set, passing a value on, a write) carries it unread. Asked for its value, the source parses it once
    // through Parse and the Data keeps what it parses to; a write never asks, so unread it writes its characters.
    public override System.Threading.Tasks.ValueTask<global::app.data.@this?> Load(
        object raw, global::app.actor.context.@this ctx)
        // The content carries THIS kind as the format its raw is in — the object the raw was decoded by, so a
        // re-declaration keeps it and asks it to Parse directly (never a kind-name lookup across the app).
        => new(ctx.Ok(Make(raw, ctx.App.type.list["item"].Kinded("json"), null)));

    /// <summary>json content, unread: its characters already are json, so a json document pastes them.</summary>
    public override global::app.type.item.source Make(object raw, global::app.type.@this type, global::app.type.item.path.@this? origin,
        System.Collections.Generic.IReadOnlyList<global::app.type.item.variable.@this>? variable = null, bool built = false,
        global::app.type.kind.@this? format = null)
        => new source(raw, type, this, origin, variable, built);

    /// <summary>json content written: the value alone, as json — no Data around it (the type is inferred on
    /// read), laid out as <c>%!app.type.kind.json.setting.layout%</c> says, every character as itself (json is no
    /// page: the <c>| json</c> filter makes it safe for one). The value writes itself through the json writer.</summary>
    public override async System.Threading.Tasks.Task<global::app.data.@this> Encode(System.IO.Stream stream,
        global::app.data.@this data, global::app.actor.context.@this context, global::app.View view,
        System.Text.Encoding? encoding = null, System.Threading.CancellationToken ct = default)
    {
        try
        {
            (data, view) = await view.Judge(data, context);
            var setting = await context.Setting.Get<setting.@this>();
            await using var utf8 = new Utf8JsonWriter(stream, new JsonWriterOptions
            {
                Indented = setting.Layout.Value == layout.formatted,
                // a line ends at LF on every OS, as a stream channel's does
                NewLine = "\n",
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            });
            try { await data.Output(new global::app.type.item.kind.json.Writer(utf8, view, context)); }
            // a write that stops halfway leaves nothing of the value in the stream
            catch { utf8.Reset(); throw; }
            await utf8.FlushAsync(ct);
            return context.Ok();
        }
        // a write that refused itself (a getter that threw, a type with no wire contract, a value nested past the
        // writer's depth — .NET's writer throws InvalidOperationException for that) is the encode's answer
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        catch (System.Exception ex) when (ex is JsonException or System.NotSupportedException or System.InvalidOperationException)
        {
            return context.Error(new global::app.error.ServiceError($"JSON serialize failed: {ex.Message}", "JsonSerializeError", 400) { Exception = ex });
        }
    }

    // Raw json text/bytes → a plang value. json owns its OWN parse — object is not a plang type, so this is
    // the one home. A non-raw carrier declines (null → the family reader handles it).
    public override global::app.type.item.@this? Parse(object raw, global::app.actor.context.@this ctx)
    {
        if (raw is not (string or byte[])) return null;                        // decline — not a raw json payload
        var s = new global::app.type.item.text.@this(raw, ctx.App.type.list[typeof(global::app.type.item.text.@this)]).ToString();
        if (string.IsNullOrEmpty(s)) return global::app.type.item.@this.Create(null, ctx);    // empty → the null value (NOT a decline)
        // json parses itself into a plang value: an object into a dict, an array into
        // a list, each read through its own type's reader over the json token stream — no JsonElement carrier,
        // no navigator. A scalar root IS its native value (`42` a number). A signature layer inside is handed on
        // with its Data, unverified, as every read hands it on.
        var bytes = System.Text.Encoding.UTF8.GetBytes(s);
        Whole(bytes);
        var utf8 = new Utf8JsonReader(bytes);
        utf8.Read();
        var reader = new global::app.type.item.kind.json.Reader(utf8, global::app.View.Out, ctx);
        switch (reader.Peek())
        {
            case global::app.type.format.TokenKind.Object: return new global::app.type.item.dict.serializer.Reader().Read(ref reader, null);
            case global::app.type.format.TokenKind.Array:  return new global::app.type.item.list.serializer.Reader().Read(ref reader, null);
            case global::app.type.format.TokenKind.String: return global::app.type.item.@this.Create(reader.String(), ctx);
            case global::app.type.format.TokenKind.Number: return global::app.type.item.@this.Create(reader.Number(), ctx);
            case global::app.type.format.TokenKind.Bool:   return global::app.type.item.@this.Create(reader.Bool(), ctx);
            default:                                        return global::app.type.item.@this.Create(null, ctx);
        }
    }

    // json content is one value: anything after it means the characters are no json (JsonException, as any malformed
    // json), never a value with the rest dropped
    private void Whole(byte[] content)
    {
        var reader = new Utf8JsonReader(content);
        reader.Read();
        reader.Skip();
        if (reader.Read())
            throw new JsonException($"json content is one value; '{reader.TokenType}' follows it at byte {reader.TokenStartIndex}.");
    }

    /// <summary>A json file that is added to is a list: the value is its new last row, a list its rows. In a list, only the
    /// end is read and written over, so a big file costs what a small one does; a file of one value is read whole, once,
    /// and is a list with that value first; a file with nothing in it gets a list. It only answers: the disk writes
    /// it.</summary>
    public override async System.Threading.Tasks.ValueTask<(long? From, byte[] End)> Append(byte[] value,
        System.Func<System.Threading.Tasks.Task<System.IO.Stream>> file)
    {
        try { Whole(value); }
        catch (JsonException) { throw NotAppended("what is to be added is no json value"); }
        var rows = value.AsSpan().Trim(Space).ToArray();
        if (rows[0] == '[') rows = rows.AsSpan(1, rows.Length - 2).Trim(Space).ToArray();

        await using var content = await file();
        var first = await First(content);
        if (first < 0) return (null, [(byte)'[', .. rows, (byte)']']);

        content.Position = first;
        if (content.ReadByte() == '[')
        {
            var (last, end) = await End(content, first);
            return (last + 1, last == first || rows.Length == 0 ? [.. rows, .. end] : [(byte)',', .. rows, .. end]);
        }

        content.Position = 0;
        using var stream = new System.IO.MemoryStream();
        await content.CopyToAsync(stream);
        var one = stream.ToArray();
        try { Whole(one); }
        catch (JsonException) { throw NotAppended("the file holds no valid json"); }
        return (0, rows.Length == 0 ? [(byte)'[', .. one, (byte)']'] : [(byte)'[', .. one, (byte)',', .. rows, (byte)']']);
    }

    // what json calls space
    private System.ReadOnlySpan<byte> Space => " \t\r\n"u8;

    // where the content's first character that is no space is; -1 when it holds none
    private async System.Threading.Tasks.Task<long> First(System.IO.Stream content)
    {
        var block = new byte[256];
        for (long at = 0; ; )
        {
            var length = await content.ReadAsync(block);
            if (length == 0) return -1;
            var index = block.AsSpan(0, length).IndexOfAnyExcept(Space);
            if (index >= 0) return at + index;
            at += length;
        }
    }

    // where the last row of the list that begins at first ends (at first itself when it has none), and what follows it: the
    // space there, the ], and any space after. Read back from the end, no further than that.
    private async System.Threading.Tasks.Task<(long Last, byte[] End)> End(System.IO.Stream content, long first)
    {
        for (long size = 256; ; size *= 2)
        {
            var from = System.Math.Max(first, content.Length - size);
            var end = new byte[content.Length - from];
            content.Position = from;
            await content.ReadExactlyAsync(end);

            var close = end.AsSpan().LastIndexOfAnyExcept(Space);
            if (close >= 0 && end[close] != ']') throw NotAppended("the file holds no valid json: it begins as a list and doesn't end as one");
            var last = close < 0 ? -1 : end.AsSpan(0, close).LastIndexOfAnyExcept(Space);
            if (last >= 0) return (from + last, end[(last + 1)..]);
        }
    }

    // the message never holds what the file or the value does
    private global::app.error.AppException NotAppended(string reason)
        => new(new global::app.error.@this(reason, "JsonNotAppended", 400));

    /// <summary>json characters opened: the json value they are, or why they don't read — MaterializeFailed, naming
    /// where; never a throw.</summary>
    public override global::app.data.@this? Open(string characters, global::app.actor.context.@this context)
    {
        try { return context.Ok(Parse(characters, context)); }
        catch (JsonException shape) { return context.Error(Unread(shape, "a json value").Error); }
    }

    // The format→type read: json bridges its content into a json stream and drives the declared
    // type's OWN reader (the same reader a .pr uses — so a nested goal.call param rides @schema:data
    // and dispatches), handing it the element kind.
    public override object? Read(object obj, global::app.type.reader.ITypeReader reader, string? kind,
                                 global::app.View view, global::app.actor.context.@this context)
    {
        try
        {
            var utf8 = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(((JsonElement)obj).GetRawText()));
            utf8.Read();
            var stream = new global::app.type.item.kind.json.Reader(utf8, view, context);
            return reader.Read(ref stream, kind);
        }
        catch (JsonException shape) { throw Unread(shape, kind ?? reader.GetType().Name); }
    }

    // json content that doesn't have the shape its target reads (an object where a list goes) — the program's
    // data, not a fault in plang: keyed like any content that doesn't read as its declared type, naming where.
    private static global::app.error.AppException Unread(JsonException shape, string target)
        => new(new global::app.error.@this(
            $"json content doesn't read as {target}: {shape.Message}"
            + (shape.Path != null || shape.LineNumber != null ? $" [at {shape.Path ?? "?"}, line {shape.LineNumber?.ToString() ?? "?"}]" : ""),
            "MaterializeFailed", 400) { Exception = shape }, shape);
}
