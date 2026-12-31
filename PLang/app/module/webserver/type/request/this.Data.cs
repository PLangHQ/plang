using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace app.module.webserver.type.request;

// What the visitor sent, as the caller's own members: %!user.path%, .ip, .header, .cookie, .data. It is data only: none of
// it is a variable, a path or a type of plang's, whatever it says it is.
public sealed partial class @this
{
    private readonly object _gate = new();

    // what the visitor sends, all of it read through this one
    private body.@this _body = null!;

    // cancelled when the answer ends: from then on the body is no longer this request's
    private readonly System.Threading.CancellationTokenSource _open = new();
    private System.Threading.Tasks.Task<global::app.data.@this>? _reading;

    // Gives `user` what was sent. The headers are taken now, while they are this request's; the body is read when it is
    // asked for.
    private void Give(global::app.actor.@this user)
    {
        var context = user.Context;
        var types = context.App.type.list;
        var header = Message.Header;
        var fields = types[typeof(global::app.type.item.dict.@this)].Kinded("text");

        Add("path", Path!);
        Add("ip", _ip);
        Add("header", new part.@this(fields, () => Read(() => System.Threading.Tasks.Task.FromResult<global::app.type.item.@this>(Header(header, types)), context)));
        Add("cookie", new part.@this(fields, () => Read(() => System.Threading.Tasks.Task.FromResult<global::app.type.item.@this>(Cookie(header, types)), context)));
        Add("data", new part.@this(types[typeof(global::app.type.item.@this)], () =>
        {
            lock (_gate)
                return _open.IsCancellationRequested
                    ? System.Threading.Tasks.Task.FromResult(context.Error(Ended()))
                    : _reading = System.Threading.Tasks.Task.Run(() => Read(() => Body(header, context), context));
        }));

        void Add(string name, global::app.type.item.@this value) => user.property.Add(name, new global::app.data.@this(name, value, context: context));
    }

    // Reads what is sent, as much of it as any request may send, until `time` is up. What it is refused with, when the visitor
    // sends too slowly, too much, or not what they said; null when it is here. What goes wrong otherwise the body
    // tells whoever reads it.
    private async System.Threading.Tasks.Task<int?> Refused(System.Threading.CancellationToken time)
    {
        _body = new(Message.Body, _size);
        try { await _body.Fill(_ahead, time); }
        catch (System.OperationCanceledException) when (time.IsCancellationRequested) { return 408; }
        catch (global::app.error.AppException ex) when (ex.Error is Refusal) { return ex.Error.Status.Code.ToInt32(); }
        catch (System.Exception ex) when (ex is IOException or System.OperationCanceledException) { return 400; }
        return null;
    }

    // Nothing more of the body is read, what is reading it has let it go, and it has no place among those still arriving.
    private async System.Threading.Tasks.Task Close()
    {
        System.Threading.Tasks.Task? reading;
        lock (_gate)
        {
            _open.Cancel();
            reading = _reading;
        }
        if (reading != null) await reading;
        _place?.Give();
    }

    private global::app.error.@this Ended()
        => new("the request has been answered: what it sent is read before that, or not at all", "RequestEnded", 409);

    // What `read` reads, or why it can't be: whatever is wrong with what was sent is the visitor's, and is told so.
    private async System.Threading.Tasks.Task<global::app.data.@this> Read(
        System.Func<System.Threading.Tasks.Task<global::app.type.item.@this>> read, global::app.actor.context.@this context)
    {
        try { return context.Ok(await read()); }
        catch (System.OperationCanceledException) { return context.Error(Ended()); }
        catch (global::app.error.AppException ex) when (ex.Error is Refusal) { return context.Error(ex.Error); }
        catch (System.Exception ex) when (ex is global::app.error.AppException or IOException or InvalidDataException
            or System.Text.Json.JsonException or System.InvalidOperationException or System.NotSupportedException)
        {
            return context.Error(new Refusal("what the request sends doesn't read as what it says it is")
                { Exception = ex, list = [global::app.error.@this.FromException(ex)] });
        }
        // any other is the app's own trouble: an answer too, since what closes the request waits for the read
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            return context.Error(global::app.error.@this.FromException(ex));
        }
    }

    // The headers by their names; one sent several times is one, its values after each other, as http has it.
    private global::app.type.item.dict.@this Header(header.list.@this header, global::app.type.list.@this types)
    {
        var fields = new field.list.@this(types);
        foreach (var named in header.GroupBy(each => each.Key, System.StringComparer.OrdinalIgnoreCase))
            fields.Add(named.Key, string.Join(", ", named.Select(each => each.Value)));
        return fields.Dict();
    }

    // The cookies by their names. The browser sends the one that fits the address best first: that one is it.
    private global::app.type.item.dict.@this Cookie(header.list.@this header, global::app.type.list.@this types)
    {
        var fields = new field.list.@this(types);
        foreach (var pair in header[HeaderNames.Cookie].SelectMany(value => value.Split(';')))
        {
            var at = pair.IndexOf('=');
            if (at <= 0 || pair[..at].Trim() is not { Length: > 0 } name || fields.Has(name)) continue;
            fields.Add(name, System.Uri.UnescapeDataString(pair[(at + 1)..].Trim().Trim('"')));
        }
        return fields.Dict();
    }

    // The body, read whole within its size and read as what it says it is: a form's fields, what the json is, a text; any
    // other is its bytes. With no body it is what stands after the ? of the address.
    private async System.Threading.Tasks.Task<global::app.type.item.@this> Body(header.list.@this header,
        global::app.actor.context.@this context)
    {
        var types = context.App.type.list;
        using var bytes = new System.IO.MemoryStream();
        try
        {
            await using var body = _body.Unpacked(string.Join(", ", header[HeaderNames.ContentEncoding]));
            await body.CopyToAsync(bytes, _open.Token);
        }
        // whole or not, nothing more of it arrives
        finally { _place?.Give(); }
        if (bytes.Length == 0) return Path!.Query;
        bytes.Position = 0;

        MediaTypeHeaderValue.TryParse(string.Join(", ", header[HeaderNames.ContentType]), out var content);
        if (content is null) return new global::app.type.item.binary.@this(bytes.ToArray(), types[typeof(global::app.type.item.binary.@this)]);
        if (content.MediaType.Equals("application/x-www-form-urlencoded", System.StringComparison.OrdinalIgnoreCase)) return await Form(bytes, types);
        if (content.MediaType.Equals("multipart/form-data", System.StringComparison.OrdinalIgnoreCase)) return await Parts(bytes, content, types);
        if (types.Mime(content.MediaType.ToString()) is global::app.type.item.kind.json.@this)
        {
            using var json = System.Text.Json.JsonDocument.Parse(bytes);
            var value = context.Json.Parse(json.RootElement);
            return value as global::app.type.item.@this ?? global::app.type.item.@this.Create(value, context);
        }
        if (content.Type.Equals("text", System.StringComparison.OrdinalIgnoreCase))
            return new global::app.type.item.text.@this((content.Encoding ?? System.Text.Encoding.UTF8).GetString(bytes.GetBuffer(), 0, (int)bytes.Length),
                types[typeof(global::app.type.item.text.@this)]);
        return new global::app.type.item.binary.@this(bytes.ToArray(), types[typeof(global::app.type.item.binary.@this)]);
    }

    private async System.Threading.Tasks.Task<global::app.type.item.@this> Form(System.IO.Stream body, global::app.type.list.@this types)
    {
        var fields = new field.list.@this(types);
        // the body's size is held already, so no field of it is held to less
        using var form = new FormReader(body) { KeyLengthLimit = int.MaxValue, ValueLengthLimit = int.MaxValue };
        while (await form.ReadNextPairAsync(_open.Token) is { } pair) fields.Add(pair.Key, pair.Value);
        return fields.Dict();
    }

    // A form sent in parts: a part that names a file is that file's bytes, any other a text.
    private async System.Threading.Tasks.Task<global::app.type.item.@this> Parts(System.IO.Stream body, MediaTypeHeaderValue content, global::app.type.list.@this types)
    {
        var boundary = HeaderUtilities.RemoveQuotes(content.Boundary).ToString();
        if (boundary.Length is 0 or > 70) throw new global::app.error.AppException(new Refusal("the form doesn't say what stands between its parts"));
        var fields = new field.list.@this(types);
        var form = new MultipartReader(boundary, body);
        while (await form.ReadNextSectionAsync(_open.Token) is { } section)
        {
            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var part)
                || HeaderUtilities.RemoveQuotes(part.Name).ToString() is not { Length: > 0 } name)
                throw new global::app.error.AppException(new Refusal("a part of the form has no name"));
            using var bytes = new System.IO.MemoryStream();
            await section.Body.CopyToAsync(bytes, _open.Token);
            if (part.FileName.HasValue || part.FileNameStar.HasValue) fields.Add(name, bytes.ToArray());
            else fields.Add(name, System.Text.Encoding.UTF8.GetString(bytes.GetBuffer(), 0, (int)bytes.Length));
        }
        return fields.Dict();
    }
}
