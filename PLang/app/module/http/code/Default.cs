using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using app.actor.context;
using app.error;
using app.goal;
using PlangType = app.type.@this;
using app.module.signing;
using AppType = app.@this;
using SysHttpMethod = System.Net.Http.HttpMethod;
using Call = app.goal.step.action.@this;

namespace app.module.http.code;

/// <summary>
/// Default HTTP provider. Owns all HTTP behavior — actions delegate to this via `this`.
/// Lazily creates HttpClient on first request. Swappable via app.Code.
/// </summary>
public sealed class Default : IHttp
{
    public string Name { get; init; } = "default";
    public bool IsBuiltIn { get; set; }
    public string? Source { get; set; }

    private readonly HttpMessageHandler? _handler;
    // one client, made by its first asker and shared by every request: it follows no redirect itself, since each one is
    // asked what may go there, and it has no time limit, since the step's Timeout is the request's only one
    private readonly Lazy<HttpClient> _client;

    public Default() => _client = new(() => new HttpClient(
        _handler ?? new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2), AllowAutoRedirect = false },
        disposeHandler: _handler == null) { Timeout = System.Threading.Timeout.InfiniteTimeSpan });

    /// <summary>
    /// Test constructor: injects a custom HttpMessageHandler.
    /// All real provider logic runs — only the HTTP transport is swapped.
    /// </summary>
    public Default(HttpMessageHandler handler) : this() => _handler = handler;

    // --- IHttp: action-level methods ---

    public Task<data.@this> SendAsync(request action) => Exchange(action, async url =>
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var app = action.Context.App;
        // T? convention — plang-null pass converts these !/Clr reads (value-door-plang-null branch)
        var unsigned = (await action.Unsigned.Value())!.Value;
        System.TimeSpan timeout = (await action.Timeout.Value())!;
        var content = (await action.Content.Value())!;
        var contentType = content.Mime.ToString();
        var encoding = content.Encoding.ToString();
        var redirect = (await action.Redirect.Value())!;

        var headers = await Headers(action, action.Header, action.DefaultHeaders);
        // One Content-Type: a Content-Type header is the content type, in place of the parameter — it names the
        // format the body is written in, and it is sent once, never joined with the parameter's.
        if (headers.Remove("Content-Type", out var named)) contentType = named.Sent;

        // Build body
        HttpContent? httpContent = null;
        var holdsSecret = false;
        // A body is content when given — presence, not truthiness: a body of 0 or false is sent. One left
        // out (or null) is none, so a no-body request (GET, etc.) skips serialization. Presence is read by
        // Peek (HasValue), never by Value — a body still unread ({item, json} holding its raw bytes) stays
        // unread until it is actually written, so it rides verbatim rather than parsed-then-re-encoded.
        if (action.Body != null && action.Body.HasValue)
        {
            // the content type as sent: its media type and parameters; the encoding is its charset unless it names one
            var mediaType = MediaTypeHeaderValue.Parse(contentType);
            mediaType.CharSet ??= encoding;
            // a form body IS a dict — materialize it (a form is key/value, never raw bytes to relay)
            if (string.Equals(mediaType.MediaType, "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase)
                && await global::app.View.Send.Judge(action.Body, action.Context) is var (judged, view)
                && await Fields(judged, action.Context) is { } fields)
            {
                var form = new Dictionary<string, string>();
                foreach (var field in fields.Entries(action.Context))
                    form[field.Name] = await view.Text(field, action.Context) ?? "";
                httpContent = new FormUrlEncodedContent(form);
                holdsSecret = view.HoldsSecret;
            }
            else
            {
                // The value is sent as a file's is written: judged, opened (a file sends its content), and written by the
                // content type's format.
                var format = app.type.list.Mime(contentType);
                var (body, send) = await format.View.Sent.Judge(action.Body, action.Context);
                if (await body.Peek().Open(action.Context) is { } error) return action.Context.Error(error);
                using var encoded = new MemoryStream();
                var written = await format.Encode(encoded, body, action.Context, send);
                if (!written.Success) return written;
                httpContent = new ByteArrayContent(encoded.ToArray());
                httpContent.Headers.ContentType = mediaType;
                holdsSecret = send.HoldsSecret;
            }
        }

        var requestMessage = Message(ToSystemMethod((await action.Method.Value())!.Value), url, httpContent, headers, holdsSecret);

        var onStream = action.OnStream == null ? null : await action.OnStream.Value();
        var completionOption = onStream != null
            ? HttpCompletionOption.ResponseHeadersRead
            : HttpCompletionOption.ResponseContentRead;

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(action.Context.CancellationToken);
        cts.CancelAfter(timeout);

        var response = await Send(url.Address, requestMessage, completionOption, redirect, cts.Token);
        requestMessage = response.RequestMessage!;

        if (onStream != null)
        {
            var maxSSEBuffer = (await action.MaxSSEBufferSize.Value())!.ToInt64();
            return await HandleStreamingAsync(
                response, requestMessage, onStream, (action.StreamAs == null ? null : await action.StreamAs.Value())?.Value,
                unsigned, app, action.Context, maxSSEBuffer, cts.Token);
        }

        var maxResponseSize = (await action.MaxResponseSize.Value())!.ToInt64();

        using (response)
        {
            return await ParseResponseAsync(response, requestMessage, unsigned, app, action.Context, maxResponseSize, sw.Elapsed);
        }
    });

    public Task<data.@this> DownloadAsync(download action) => Exchange(action, async url =>
    {
        var app = action.Context.App;
        // T? convention — plang-null pass converts these (value-door-plang-null branch)
        var unsigned = (await action.Unsigned.Value())!.Value;
        System.TimeSpan timeout = (await action.Timeout.Value())!;
        var redirect = (await action.Redirect.Value())!;

        var headers = await Headers(action, action.Header, action.DefaultHeaders);
        var requestMessage = Message(SysHttpMethod.Get, url, null, headers);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(action.Context.CancellationToken);
        cts.CancelAfter(timeout);

        using var response = await Send(url.Address, requestMessage, HttpCompletionOption.ResponseHeadersRead, redirect, cts.Token);
        requestMessage = response.RequestMessage!;

        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorResponseAsync(response, requestMessage, action.Context, cts.Token);
        }

        var totalBytes = response.Content.Headers.ContentLength;
        var maxDownloadSize = (await action.MaxDownloadSize.Value())!;
        var onProgress = action.OnProgress == null ? null : await action.OnProgress.Value();
        System.Func<data.@this, Task>? report = onProgress == null ? null
            : progress => RunCallbackAsync(onProgress, progress, null, "progress", app, action.Context, cts.Token);

        // the digest the body must have, its algorithm the value's
        var expected = action.Hash == null || !action.Hash.IsInitialized ? null : await action.Hash.Value();
        if (action.Hash != null && action.Hash.IsInitialized && !action.Hash.Success) return action.Hash;
        if (expected != null && expected.Algorithm == null)
            return action.Context.Error(new global::app.error.@this(
                "a download's Hash names its algorithm: sha256:<hex>", "HashInvalid", 400));
        using var digest = expected?.Algorithm!.Digest();

        using var responseStream = await response.Content.ReadAsStreamAsync(cts.Token);
        await using var body = new body(responseStream, totalBytes, maxDownloadSize, sent: false, report, digest, action.Context);

        var path = action.Path == null || !action.Path.IsInitialized ? null : await action.Path.Value();
        if (action.Path != null && action.Path.IsInitialized && !action.Path.Success) return action.Path;
        if (path == null)
        {
            using var buffer = new MemoryStream();
            await body.CopyToAsync(buffer, cts.Token);
            var refused = expected?.Mismatch(digest!.Hash);
            await body.Done(refused);
            return refused != null ? action.Context.Error(refused) : action.Context.Ok(buffer.ToArray());
        }

        // the body goes beside the path under a temporary name, and moves in only when it is whole and matches: a
        // failed or mismatched download leaves nothing at the path
        var part = global::app.type.item.path.@this.Resolve(path.Raw + ".part", action.Context);
        data.@this written;
        try { written = await part.Write(body, action.Context); }
        catch (System.Exception)
        {
            // a body cut short (over its cap, too slow, cancelled) leaves no part behind; the failure is still the answer
            await part.Delete(action.Context);
            throw;
        }
        var mismatch = written.Success ? expected?.Mismatch(digest!.Hash) : written.Error;
        await body.Done(mismatch);
        if (!written.Success) return written;
        if (mismatch != null)
        {
            await part.Delete(action.Context);
            return action.Context.Error(mismatch);
        }
        var moved = await part.MoveTo(path, (global::app.type.item.@bool.@this)true, action.Context);
        return moved.Success ? action.Context.Ok<global::app.type.item.path.@this>(path) : moved;
    });

    public Task<data.@this> UploadAsync(upload action) => Exchange(action, async url =>
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var app = action.Context.App;
        // T? convention — plang-null pass converts these (value-door-plang-null branch)
        var unsigned = (await action.Unsigned.Value())!.Value;
        System.TimeSpan timeout = (await action.Timeout.Value())!;
        var encoding = (await action.Encoding.Value())!.Clr<string>()!;
        var redirect = (await action.Redirect.Value())!;

        var headers = await Headers(action, action.Header, action.DefaultHeaders);

        // whatever the content goes as: a secret the step names is sent, one inside something bigger stops the upload
        var (judged, view) = await global::app.View.Send.Judge(action.Content, action.Context);
        var (httpContent, contentErr) = await ResolveUploadContentAsync(action, judged, view, app, encoding);
        if (contentErr != null) return action.Context.Error(contentErr);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(action.Context.CancellationToken);
        cts.CancelAfter(timeout);

        // with a progress goal, the content is sent through a body that reports it
        var onProgress = action.OnProgress == null ? null : await action.OnProgress.Value();
        if (onProgress != null && httpContent != null)
            httpContent = new content(httpContent,
                progress => RunCallbackAsync(onProgress, progress, null, "progress", app, action.Context, cts.Token), action.Context);

        var requestMessage = Message(ToSystemMethod((await action.Method.Value())!.Value), url, httpContent, headers, view.HoldsSecret);

        using var response = await Send(url.Address, requestMessage, HttpCompletionOption.ResponseContentRead, redirect, cts.Token);
        requestMessage = response.RequestMessage!;

        var maxResponseSize = (await action.MaxResponseSize.Value())!.ToInt64();
        return await ParseResponseAsync(response, requestMessage, unsigned, app, action.Context, maxResponseSize, sw.Elapsed);
    });

    // --- Unified error handling ---

    // The url the action goes to — the one its build expected — is worked out here, once: what is sent, what is kept of it
    // and what a failure says are of the same one.
    private async Task<data.@this> Exchange(global::app.module.http.IAddressed action,
        Func<(global::app.type.item.path.http.@this Address, string? Shown), Task<data.@this>> operation)
    {
        var context = action.Context;
        string? shown = null;
        try
        {
            var target = await action.Target();
            shown = target.shown;
            if (!target.url.Success) return target.url;
            return await operation(((await target.url.Value())!, shown));
        }
        catch (HttpRequestException ex) when (ex.StatusCode == null && shown != null)
        {
            return context.Error(new failure(ex, shown));
        }
        catch (Exception ex) when (ex is TaskCanceledException or HttpRequestException
            or IOException or UnauthorizedAccessException or FormatException)
        {
            return context.Error(new failure(ex));
        }
    }

    // --- Size-limited reads (security: untrusted external data) ---

    private const long DefaultMaxResponseSize = 100 * 1024 * 1024; // 100MB
    private const long MaxErrorBodySize = 4 * 1024; // 4KB for error messages

    /// <summary>
    /// Reads HTTP content as byte array with a size cap and slow-loris guard.
    /// Returns Data so the size/throughput failures carry their own keys instead
    /// of being laundered through the outer catch.
    /// </summary>
    private static async Task<data.@this<global::app.type.item.binary.@this>> ReadLimitedBytesAsync(
        HttpContent content, long maxBytes, actor.context.@this context, CancellationToken ct = default)
    {
        using var stream = await content.ReadAsStreamAsync(ct);
        using var limited = new MemoryStream();
        var buffer = new byte[8192];
        long totalRead = 0;
        int bytesRead;
        var throughputStart = DateTimeOffset.UtcNow;
        long throughputBytes = 0;

        while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
        {
            totalRead += bytesRead;
            if (totalRead > maxBytes)
                return context.Error<global::app.type.item.binary.@this>(new ServiceError(
                    $"Response body exceeds maximum size of {(global::app.type.item.size.@this.Create(maxBytes, context))}",
                    "ResponseTooLarge", 413));
            limited.Write(buffer, 0, bytesRead);

            throughputBytes += bytesRead;
            var elapsed = (DateTimeOffset.UtcNow - throughputStart).TotalSeconds;
            if (elapsed >= 30)
            {
                if (throughputBytes / elapsed < 1024)
                    return context.Error<global::app.type.item.binary.@this>(new ServiceError(
                        "Response too slow — possible slow-loris attack",
                        "SlowResponse", 408));
                throughputStart = DateTimeOffset.UtcNow;
                throughputBytes = 0;
            }
        }

        return context.Ok<global::app.type.item.binary.@this>(limited.ToArray());
    }

    /// <summary>
    /// Reads HTTP content as UTF-8 string with a byte size limit. Thin wrapper
    /// over <see cref="ReadLimitedBytesAsync"/> — size-cap / slow-loris logic
    /// lives in one place.
    /// </summary>
    private static async Task<data.@this<global::app.type.item.text.@this>> ReadLimitedStringAsync(
        HttpContent content, long maxBytes, actor.context.@this context, CancellationToken ct = default)
    {
        var bytes = await ReadLimitedBytesAsync(content, maxBytes, context, ct);
        if (!bytes.Success) return context.Error<global::app.type.item.text.@this>(bytes.Error!);
        return context.Ok<global::app.type.item.text.@this>(Encoding.UTF8.GetString((await bytes.Value())!.Clr<byte[]>()!));
    }

    // --- Internal HTTP transport ---

    // The request sent, and each redirect followed as the step's `redirect` says, up to its max: every request goes this
    // one way. `address` is the url the step named. The answer knows the request it answers, the last one sent.
    private async Task<HttpResponseMessage> Send(global::app.type.item.path.http.@this address, HttpRequestMessage request,
        HttpCompletionOption completionOption, global::app.module.http.type.redirect.@this redirect, CancellationToken ct)
    {
        for (var followed = 0; ; followed++)
        {
            // only the last answer's content is ever read
            var response = await _client.Value.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (followed < redirect.Max.ToInt32() && redirect.Next(request, response) is { } next)
            {
                var method = redirect.Method(request.Method, response.StatusCode);
                response.Dispose();
                request = Hop(address, request, next, method);
                continue;
            }
            response.RequestMessage = request;
            if (completionOption == HttpCompletionOption.ResponseHeadersRead) return response;
            try { await response.Content.LoadIntoBufferAsync(ct); }
            catch { response.Dispose(); throw; }
            return response;
        }
    }

    // The request that goes on to `next`: the one before it, but for its Authorization, which .NET never sends on, and for
    // its body when the method turned into a GET. To another origin than `address`, the step's own, no header that holds
    // a secret goes, and as each hop is made from the one before, none comes back; a body that holds one stops the step.
    private HttpRequestMessage Hop(global::app.type.item.path.http.@this address, HttpRequestMessage request, Uri next, SysHttpMethod method)
    {
        var hop = new HttpRequestMessage(method, next) { Content = method == request.Method ? request.Content : null };
        foreach (var option in request.Options) ((IDictionary<string, object?>)hop.Options)[option.Key] = option.Value;
        foreach (var header in request.Headers.NonValidated) hop.Headers.TryAddWithoutValidation(header.Key, header.Value);
        hop.Headers.Authorization = null;
        if (hop.Content == null && hop.Headers.TransferEncodingChunked == true) hop.Headers.TransferEncodingChunked = false;
        if (address.IsOrigin(next)) return hop;

        if (hop.Content != null && request.Options.TryGetValue(new HttpRequestOptionsKey<bool>(SecretContent), out var holdsSecret) && holdsSecret)
            throw new global::app.error.AppException(address.Elsewhere(next));
        request.Options.TryGetValue(new HttpRequestOptionsKey<Dictionary<string, string>>(ShownHeaders), out var secret);
        foreach (var name in secret?.Keys.AsEnumerable() ?? [])
        {
            Remove(name, hop.Headers);
            Remove(name, hop.Content?.Headers);
        }
        return hop;
    }

    // .NET throws on a name these headers can't hold: one that isn't among them has nothing to remove
    private void Remove(string name, HttpHeaders? headers)
    {
        if (headers?.NonValidated.Contains(name) == true) headers.Remove(name);
    }

    public void Dispose()
    {
        if (_client.IsValueCreated) _client.Value.Dispose();
    }

    // --- Header helpers ---

    // The headers a request goes with, each as it is sent and as it shows (a secret is ****): the step's own over the
    // defaults.
    private async Task<Dictionary<string, (string Sent, string Shown)>> Headers(global::app.module.http.IAddressed action,
        data.@this<global::app.type.item.dict.@this>? header, data.@this<global::app.type.item.dict.@this>? defaults)
    {
        var headers = new Dictionary<string, (string Sent, string Shown)>(StringComparer.OrdinalIgnoreCase);
        var asking = action.Context.call.Current?.Action;
        foreach (var (given, name) in new[] { (defaults, "DefaultHeaders"), (header, "Header") })
        {
            if (given == null) continue;
            // what the step wrote is judged as one: a secret inside a dict it only names stops. A setting's headers, and
            // plang's own (the llm's key), were named by whoever wrote each one, so each is judged by itself.
            var isStep = asking == null || asking.Property[name] != null;
            var (option, send) = await (isStep ? global::app.View.Send : global::app.View.Use).Option(given, action.Context);
            if (option == null) continue;
            var dict = option.As<global::app.type.item.dict.@this>();
            if (await dict.Value() is not { } entries) throw new global::app.error.AppException(dict.Error!);
            foreach (var entry in entries.Entries(action.Context))
            {
                // a content type is read here, for the format it names: a secret there stops
                var view = entry.Name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase) ? global::app.View.Use
                    : isStep ? send : global::app.View.Send;
                headers[entry.Name] = (await view.Text(entry, action.Context) ?? "", await global::app.View.Out.Text(entry, action.Context) ?? "");
            }
        }
        return headers;
    }

    // what a request's options hold of its secrets: its url as it shows, each header that holds one as it shows, and
    // whether its content holds one
    private const string ShownUrl = "plang.url", ShownHeaders = "plang.headers", SecretContent = "plang.content";

    // The request as it is sent, knowing how it shows. One that holds a secret, wherever in it, shows the url the step
    // named: a server it is redirected by can write the secret into the next.
    private HttpRequestMessage Message(SysHttpMethod method, (global::app.type.item.path.http.@this Address, string? Shown) url,
        HttpContent? content, Dictionary<string, (string Sent, string Shown)> headers, bool holdsSecret = false)
    {
        var request = new HttpRequestMessage(method, url.Address.ToString()) { Content = content };
        var secret = headers.Where(header => header.Value.Sent != header.Value.Shown)
            .ToDictionary(header => header.Key, header => header.Value.Shown, StringComparer.OrdinalIgnoreCase);
        if (url.Shown != null || secret.Count > 0 || holdsSecret)
            request.Options.Set(new HttpRequestOptionsKey<string>(ShownUrl), url.Shown ?? request.RequestUri!.ToString());
        request.Options.Set(new HttpRequestOptionsKey<Dictionary<string, string>>(ShownHeaders), secret);
        request.Options.Set(new HttpRequestOptionsKey<bool>(SecretContent), holdsSecret);
        foreach (var (name, header) in headers)
        {
            // Sanitize CRLF to prevent header injection
            var value = header.Sent.Replace("\r", "").Replace("\n", "");
            // one the request doesn't take is its content's, when it has one, and replaces what the content already
            // carries: one value, never joined
            if (request.Headers.TryAddWithoutValidation(name, value)) continue;
            Remove(name, content?.Headers);
            content?.Headers.TryAddWithoutValidation(name, value);
        }
        return request;
    }

    // What a form is made of: the dict a value is; null for a value that is none.
    private async Task<global::app.type.item.dict.@this?> Fields(data.@this value, actor.context.@this context)
        => await value.Value() switch
        {
            global::app.type.item.dict.@this dict => dict,
            { IsLeaf: false } item when item.Clr<Dictionary<string, object>>() is { } map
                => global::app.type.item.@this.Create(map, context) as global::app.type.item.dict.@this,
            _ => null,
        };

    // --- Response parsing ---

    private async Task<data.@this> ParseResponseAsync(
        HttpResponseMessage response,
        HttpRequestMessage request,
        bool unsigned,
        AppType app,
        actor.context.@this context,
        long maxResponseSize = DefaultMaxResponseSize,
        System.TimeSpan duration = default)
    {
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "";

        if (!response.IsSuccessStatusCode)
        {
            return await ReadErrorResponseAsync(response, request, context);
        }

        // application/plang response — keeps the historic shape (deserialized
        // Data flows through); no Response wrapping here.
        if (contentType.StartsWith("application/plang", StringComparison.OrdinalIgnoreCase))
        {
            if (unsigned)
            {
                var err = context.Error(new ServiceError(
                    "Unsigned request received application/plang response — this is not allowed",
                    "UnsignedPlang", 403));
                BuildProperties(err, request, response);
                return err;
            }

            return await ParsePlangResponseAsync(response, request, app, context, maxResponseSize);
        }

        // The response body is decoded by its Content-Type's format into LAZY Data, born with the asker's
        // context — the body is NOT deserialized at read time, it materializes on first touch (navigation /
        // As<T>). A status check (%response!status%) reads a Property and never touches the body. A response
        // with no Content-Type is web text.
        var bytesRead = await ReadLimitedBytesAsync(response.Content, maxResponseSize, context);
        if (!bytesRead.Success)
        {
            BuildProperties(bytesRead, request, response);
            return bytesRead;
        }

        var format = context.App.type.list.Mime(string.IsNullOrEmpty(contentType) ? "text/plain" : contentType);
        var result = await format.Decode((await bytesRead.Value())!.Clr<byte[]>()!, context, "http");
        // Metadata (status, headers, duration, url, ...) rides as Properties —
        // read with `!`. BuildProperties populates the protocol metadata; duration
        // is the one timing fact only this layer knows.
        BuildProperties(result, request, response);
        // Duration as seconds (double) — Properties hold wire-supported primitives,
        // so a raw TimeSpan can't ride; total-seconds is queryable (%resp!Duration%).
        result.Properties["Duration"] = duration.TotalSeconds;
        return result;
    }

    /// <summary>
    /// An application/plang response is a whole Data, read by plang's own format and checked here, where it
    /// arrives, so the answer is the Data sent — or the failure it carries, or why it couldn't be trusted. Same door serves <c>StreamPlangAsync</c>'s per-line NDJSON read.
    /// </summary>
    private async Task<data.@this> ParsePlangResponseAsync(
        HttpResponseMessage response,
        HttpRequestMessage request,
        AppType app,
        actor.context.@this context,
        long maxResponseSize = DefaultMaxResponseSize)
    {
        var bodyRead = await ReadLimitedStringAsync(response.Content, maxResponseSize, context);
        if (!bodyRead.Success)
        {
            BuildProperties(bodyRead, request, response);
            return bodyRead;
        }
        var body = (await bodyRead.Value())!.Clr<string>()!;

        // Read in the transport's own view — the sender signed what it sent in Out. Decode checks the signature where
        // the response arrives, before this read's own facts are written onto it: a refusal, or a parse failure
        // (PlangDeserializeError), is the read's error; the value stays unparsed until it is used.
        var read = await context.App.type.list.Plang.Decode(Encoding.UTF8.GetBytes(body), context);
        BuildProperties(read, request, response);
        return read;
    }

    /// <summary>
    /// Reads an error HTTP response and builds a Data error with properties. The body the service sent is kept under the
    /// error's details (<c>%!error.details.body%</c>), of its content type and unread, as a good answer's is.
    /// </summary>
    private static async Task<data.@this> ReadErrorResponseAsync(
        HttpResponseMessage response, HttpRequestMessage request, actor.context.@this context, CancellationToken ct = default)
    {
        var errorBody = "";
        data.@this? body = null;
        global::app.error.@this? unread = null;
        // An error body that can't be read (size cap, slow sender, network) is said on the error — the status
        // still answers, and why its body is missing isn't lost.
        try
        {
            var read = await ReadLimitedBytesAsync(response.Content, MaxErrorBodySize, context, ct);
            if (read.Success)
            {
                var bytes = (await read.Value())!.Clr<byte[]>()!;
                errorBody = Encoding.UTF8.GetString(bytes);
                body = await context.App.type.list.Mime(response.Content.Headers.ContentType?.MediaType ?? "text/plain").Decode(bytes, context, "http");
            }
            else unread = read.Error;
        }
        catch (Exception ex) when (ex is not (NullReferenceException or OutOfMemoryException or StackOverflowException))
        {
            unread = new ServiceError($"the error response's body couldn't be read: {ex.Message}", "HttpBodyUnreadable", 500) { Exception = ex };
        }
        var err = context.Error(new ServiceError(
            $"{(int)response.StatusCode} {response.ReasonPhrase}: {errorBody}".Trim(),
            "HttpError", (int)response.StatusCode)
        {
            // one that isn't what its content type says is the text it is
            Details = unread != null ? null : new() { ["body"] = body is { Success: true } ? body : context.Ok(errorBody) },
        });
        if (unread != null) err.Error!.list.Add(unread);
        BuildProperties(err, request, response);
        return err;
    }

    // --- Response metadata ---

    private static void BuildProperties(data.@this data, HttpRequestMessage request, HttpResponseMessage response)
    {
        var props = data.Properties;

        // a url or a header that holds a secret is kept as it shows
        props["Url"] = request.Options.TryGetValue(new HttpRequestOptionsKey<string>(ShownUrl), out var url)
            ? url : request.RequestUri?.ToString();
        props["Method"] = request.Method.Method;

        request.Options.TryGetValue(new HttpRequestOptionsKey<Dictionary<string, string>>(ShownHeaders), out var shown);
        var reqHeaders = new Dictionary<string, object?>();
        foreach (var h in request.Headers)
            reqHeaders[h.Key] = shown != null && shown.TryGetValue(h.Key, out var header) ? header : string.Join(", ", h.Value);
        props["RequestHeaders"] = reqHeaders;

        if (request.Content != null)
        {
            props["ContentType"] = request.Content.Headers.ContentType?.ToString();
            props["ContentLength"] = request.Content.Headers.ContentLength;
        }

        // %response!status% — its code, the server's own reason (%response!status.text%), whether it is a success
        // (%response!status.ok%); it compares with a number by its code (%response!status% == 200).
        props["Status"] = new global::app.type.item.status.@this((int)response.StatusCode, response.ReasonPhrase ?? "");

        var respHeaders = new Dictionary<string, object?>();
        foreach (var h in response.Headers)
            respHeaders[h.Key] = string.Join(", ", h.Value);
        props["Headers"] = respHeaders;

        var contentHeaders = new Dictionary<string, object?>();
        foreach (var h in response.Content.Headers)
            contentHeaders[h.Key] = string.Join(", ", h.Value);
        props["ContentHeaders"] = contentHeaders;

        if (response.Content.Headers.ContentType?.CharSet != null)
            props["Charset"] = response.Content.Headers.ContentType.CharSet;
    }

    // --- Streaming ---

    private async Task<data.@this> HandleStreamingAsync(
        HttpResponseMessage response,
        HttpRequestMessage request,
        Call onStream,
        StreamFormat? streamAs,
        bool unsigned,
        AppType app,
        actor.context.@this context,
        long maxSSEBufferSize,
        CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            using (response)
            {
                return await ReadErrorResponseAsync(response, request, context, ct);
            }
        }

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
        var format = streamAs ?? DetectStreamFormat(contentType);

        var isPlang = contentType.StartsWith("application/plang", StringComparison.OrdinalIgnoreCase);
        if (isPlang && unsigned)
        {
            using (response)
            {
                var err = context.Error(new ServiceError(
                    "Unsigned request received application/plang streaming response — this is not allowed",
                    "UnsignedPlang", 403));
                BuildProperties(err, request, response);
                return err;
            }
        }

        using (response)
        {
            using var stream = await response.Content.ReadAsStreamAsync(ct);

            switch (format)
            {
                case StreamFormat.Bytes:
                    await StreamBytesAsync(stream, onStream, app, context, ct);
                    break;

                case StreamFormat.SSE:
                    await StreamSSEAsync(stream, onStream, app, context, maxSSEBufferSize, ct);
                    break;

                default:
                    if (isPlang)
                        await StreamPlangAsync(stream, onStream, app, context, ct);
                    else
                        await StreamLinesAsync(stream, onStream, app, context, ct);
                    break;
            }

            var result = context.Ok();
            BuildProperties(result, request, response);
            return result;
        }
    }

    /// <summary>
    /// Runs the callback <paramref name="call"/> once for one runtime value. The value is run-state: it binds as
    /// the variable <paramref name="name"/> (the name the slot's <c>[GoalCallback]</c> advertises —
    /// <c>%chunk%</c>, <c>%progress%</c>) in the context the call runs under; the call then runs
    /// as itself, binding its authored arguments after, so an authored name wins a collision.
    /// </summary>
    private static async Task RunCallbackAsync(
        Call call, object? value, PlangType? type, string name,
        AppType app, actor.context.@this context, CancellationToken ct)
    {
        // A Data payload rides AS the variable — re-boxing would nest a bare Data, which the store
        // seam rejects.
        data.@this bound;
        if (value is data.@this dv) { dv.Name = name; bound = dv; }
        else bound = new data.@this(name, value, type, context: context);
        await context.Variable.Set(name, bound);

        var result = await call.Start(context);
        if (!result.Success)
            await app.actor.list.System.Channel[global::app.channel.list.@this.Error].WriteText(result.Error?.Message ?? "");
    }

    private static StreamFormat DetectStreamFormat(string contentType)
    {
        if (contentType.Equals("text/event-stream", StringComparison.OrdinalIgnoreCase))
            return StreamFormat.SSE;
        return StreamFormat.Line;
    }

    private static async Task StreamLinesAsync(
        Stream stream, Call onStream,
        AppType app, actor.context.@this context, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line == null) break;
            if (string.IsNullOrEmpty(line)) continue;

            await RunCallbackAsync(onStream, line, context.App.type.list["text"], "chunk", app, context, ct);
        }
    }

    private static async Task StreamSSEAsync(
        Stream stream, Call onStream,
        AppType app, actor.context.@this context, long maxBufferSize, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var dataBuffer = new StringBuilder();
        int consecutiveOverflows = 0;
        const int maxConsecutiveOverflows = 3;

        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line == null)
            {
                if (dataBuffer.Length > 0)
                    await RunCallbackAsync(onStream, dataBuffer.ToString(), context.App.type.list["text"], "chunk", app, context, ct);
                break;
            }

            if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                var data = line.Length > 5 ? line[5..].TrimStart() : "";

                // Guard against unbounded SSE messages (no blank-line boundary)
                if (dataBuffer.Length + data.Length + 1 > maxBufferSize)
                {
                    consecutiveOverflows++;
                    if (consecutiveOverflows >= maxConsecutiveOverflows)
                        throw new global::app.error.AppException(
                            $"SSE stream disconnected after {maxConsecutiveOverflows} consecutive buffer overflows — possible attack",
                            "SSEBufferOverflow", 413);

                    await app.actor.list.System.Channel[global::app.channel.list.@this.Error].WriteAsync(
                        context.Error(new ServiceError(
                            $"SSE message exceeds maximum buffer size of {maxBufferSize / (1024 * 1024)}MB",
                            "SSEBufferOverflow", 413)));
                    dataBuffer.Clear();
                    continue;
                }

                if (dataBuffer.Length > 0) dataBuffer.Append('\n');
                dataBuffer.Append(data);
            }
            else if (line.Length == 0 && dataBuffer.Length > 0)
            {
                consecutiveOverflows = 0; // successful event resets counter
                await RunCallbackAsync(onStream, dataBuffer.ToString(), context.App.type.list["text"], "chunk", app, context, ct);
                dataBuffer.Clear();
            }
        }
    }

    private static async Task StreamBytesAsync(
        Stream stream, Call onStream,
        AppType app, actor.context.@this context, CancellationToken ct)
    {
        var buffer = new byte[8192];
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, ct)) > 0)
        {
            var chunk = new byte[bytesRead];
            System.Buffer.BlockCopy(buffer, 0, chunk, 0, bytesRead);

            await RunCallbackAsync(onStream, chunk, null, "chunk", app, context, ct);
        }
    }

    private async Task StreamPlangAsync(
        Stream stream, Call onStream,
        AppType app, actor.context.@this context, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);

        while (!ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line == null) break;
            if (string.IsNullOrEmpty(line)) continue;

            // Each NDJSON line is a whole Data in plang's own format; Decode checks its signature where it arrives. What
            // the read answers is that chunk's answer — the Data sent, the failure it carries, or why it couldn't be
            // read or trusted — so the callback's on error sees every one.
            var data = await context.App.type.list.Plang.Decode(Encoding.UTF8.GetBytes(line), context, ct: ct);
            await RunCallbackAsync(onStream, data, null, "chunk", app, context, ct);
        }
    }

    // --- Upload content resolution ---

    // HttpContent is a transport artifact, never a PLang value — it rides as a plain
    // (HttpContent?, error) tuple, not Data<HttpContent>.
    private async Task<(HttpContent? Content, global::app.error.@this? Error)> ResolveUploadContentAsync(
        upload action, data.@this judged, global::app.View view, global::app.@this app, string encoding)
    {
        var context = action.Context;
        var characters = await view.Secret(judged, context);
        var content = await judged.Value();

        // The value writes ITSELF in the body's format — no Lower + STJ (which emits the wrapper's C#
        // property bag), no type-shape branch. Text writes a leaf bare and a container as json; json writes json.
        // One that can't be written is why nothing is sent.
        async Task<string> Body(string mime)
        {
            using var ms = new MemoryStream();
            var written = await context.App.type.list.Mime(mime).Encode(ms, judged, context, view, Encoding.GetEncoding(encoding));
            if (written.Error is { } error) throw new global::app.error.AppException(error);
            return Encoding.GetEncoding(encoding).GetString(ms.ToArray());
        }

        if ((action.As == null ? null : await action.As.Value()) is { } asChoice && (ContentAs?)asChoice is { } contentAs)
        {
            switch (contentAs)
            {
                // a file is found by its name: a secret names none
                case ContentAs.File: return await CreateFileContentAsync(app, context, await global::app.View.Use.Text(judged, context) ?? "");
                case ContentAs.Base64: return (CreateBase64Content(await view.Text(judged, context) ?? ""), null);
                case ContentAs.Form: return await Form(judged, view, context);
                case ContentAs.Text:
                    return (new StringContent(await Body("text/plain"), Encoding.GetEncoding(encoding)), null);
                default:
                    return (new StringContent(await view.Text(judged, context) ?? "", Encoding.GetEncoding(encoding)), null);
            }
        }

        // Auto-detect
        if (content is global::app.type.item.dict.@this
            || content is Clr { Value: Dictionary<string, object> })
        {
            return await Form(judged, view, context);
        }

        // a secret goes as a text does, bare; it is never tried as a file's name
        if (characters != null)
            return (new StringContent(characters, Encoding.GetEncoding(encoding)), null);

        if (content is global::app.type.item.text.@this)
        {
            var str = content.ToString()!;
            // Try as file path — gated through path.Exists (AuthGate(Read)).
            // Out-of-root probes prompt or deny; in-root fast-passes. Any failure
            // (including denial) falls through to "treat as a string body" —
            // matches the prior "if not a file, send as string" shape.
            var p = global::app.type.item.path.@this.Resolve(str, context);
            var exists = await p.Exists(context);
            if (exists.Success && await exists.ToBooleanAsync())
                return await CreateFileContentAsync(app, context, str);

            return (new StringContent(str, Encoding.GetEncoding(encoding)), null);
        }

        // The native value writes ITSELF as json content (list/object), never the C# property bag.
        return (new StringContent(
            await Body("application/json"),
            Encoding.GetEncoding(encoding),
            "application/json"), null);
    }

    // internal so HttpStaticFileDenialTests can invoke the handler's read
    // path directly (driving the full upload action requires a real HTTP
    // endpoint).
    internal static async Task<(HttpContent? Content, global::app.error.@this? Error)> CreateFileContentAsync(global::app.@this app, actor.context.@this context, string path)
    {
        // The file's raw bytes, through the gate — out-of-root paths the actor hasn't granted bubble up as Fail.
        var resolved = global::app.type.item.path.@this.Resolve(path, context);
        var read = await resolved.Bytes(context);
        if (!read.Success || await read.Value() == null)
            return (null, read.Error
                ?? new ServiceError($"Could not read file: {path}", "FileReadError", 500));
        var content = new ByteArrayContent((await read.Value())!.Clr<byte[]>()!);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return (content, null);
    }

    private static HttpContent CreateBase64Content(string base64)
    {
        var bytes = Convert.FromBase64String(base64);
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return content;
    }

    // A form of the content's fields, each in the view the content is sent in; content that is no dict is its one field, data.
    private async Task<(HttpContent? Content, global::app.error.@this? Error)> Form(data.@this content, global::app.View view, actor.context.@this context)
    {
        var form = new MultipartFormDataContent();
        var fields = await Fields(content, context) is { } dict
            ? dict.Entries(context).Select(entry => (entry.Name, entry)) : [("data", content)];

        foreach (var (name, field) in fields)
        {
            // @ names a file as it is written, so it is what the field shows that says so: a secret that begins with one
            // is sent, and one inside a file's name stops
            if (await global::app.View.Out.Text(field, context) is { } shown && shown.StartsWith('@'))
            {
                var value = (await global::app.View.Use.Text(field, context))!;
                // The file's raw bytes, through the gate: out-of-root form fields the actor hasn't
                // authorized get denied at the gate, not silently exfiltrated.
                var fp = global::app.type.item.path.@this.Resolve(value[1..], context);
                var read = await fp.Bytes(context);
                if (!read.Success || await read.Value() == null)
                    return (null, read.Error
                        ?? new ServiceError($"Could not read form file: {value[1..]}", "FileReadError", 500));
                var fileContent = new ByteArrayContent((await read.Value())!.Clr<byte[]>()!);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                form.Add(fileContent, name, fp.Name.ToString());
            }
            else
            {
                form.Add(new StringContent(await view.Text(field, context) ?? ""), name);
            }
        }

        return (form, null);
    }

    // --- Static utilities ---

    private static SysHttpMethod ToSystemMethod(HttpMethod method) => method switch
    {
        HttpMethod.GET => SysHttpMethod.Get,
        HttpMethod.POST => SysHttpMethod.Post,
        HttpMethod.PUT => SysHttpMethod.Put,
        HttpMethod.DELETE => SysHttpMethod.Delete,
        HttpMethod.PATCH => SysHttpMethod.Patch,
        HttpMethod.HEAD => SysHttpMethod.Head,
        HttpMethod.OPTIONS => SysHttpMethod.Options,
        HttpMethod.QUERY => new SysHttpMethod("QUERY"),
        _ => SysHttpMethod.Get
    };
}
