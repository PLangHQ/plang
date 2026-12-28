using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using app.error;
using Verb = global::app.type.item.path.verb;

namespace app.type.item.path.http;

/// <summary>
/// <c>http://</c> / <c>https://</c> Path — the second scheme, proving
/// polymorphism with a non-filesystem backend. Verb impls map onto HTTP
/// methods (GET/POST/DELETE/HEAD). Every request is signed with PLang's
/// built-in identity unless the resource is hit unsigned. Every verb acts as the
/// caller: its context carries the actor asked for consent and the identity that
/// signs, and is the context the result Data is born with.
/// </summary>
/// <remarks>
/// <para>
/// <b>Error shape — "let the server respond".</b> A non-2xx response is NOT
/// an exception: it becomes <c>data.@this.Fail</c> carrying the status
/// (<c>Error.Key</c> = "NotFound"/"MethodNotAllowed"/… , <c>StatusCode</c> =
/// the HTTP code). Network failures (DNS, connection refused, timeout) become
/// <c>data.@this.Fail</c> with <c>Error.Key = "NetworkError"</c>. PLang
/// programs branch on these via <c>on error</c>.
/// </para>
/// <para>
/// <b>HttpClient lifecycle.</b> One <c>static readonly</c> client shared
/// process-wide — the dotnet-recommended lifecycle (connection pooling, DNS
/// caching). Stateless after init, so multi-App-safe. No per-instance caching:
/// each <c>HttpPath</c> constructs a fresh request every verb call.
/// </para>
/// </remarks>
[PathScheme("http")]
[PathScheme("https")]
public sealed partial class @this : global::app.type.item.path.@this
{
    /// <summary>Process-shared HTTP client — see the class remarks.</summary>
    /// <remarks>
    /// <c>AllowAutoRedirect = false</c> by design. Letting
    /// the client follow 3xx silently lets a consented host trade us into
    /// reading something else — IMDS at <c>169.254.169.254</c>, loopback
    /// services, private-IP ranges — with the user only ever consenting to
    /// the original URL. Redirects are handled in <see cref="SendWithHops"/>:
    /// each hop builds a fresh <see cref="@this"/>, calls <see cref="@this.Authorize"/>
    /// on it (separate consent prompt for the new host), and signs the new
    /// destination's URL fresh — the prior hop's <c>X-Signature</c> never
    /// reaches a different origin.
    /// </remarks>
    private static readonly HttpClient _client = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        AllowAutoRedirect = false,
    })
    {
        Timeout = TimeSpan.FromSeconds(100),
    };

    /// <summary>Maximum redirect hops a single verb call will follow. Each
    /// hop costs the user a fresh consent prompt; the cap protects against
    /// loops and exhaustion attacks regardless.</summary>
    private const int MaxRedirectHops = 5;

    private readonly Uri _uri;

    /// <summary>The url <paramref name="raw"/>, born holding <paramref name="type"/> — the app's
    /// <c>{path, http}</c> or <c>{path, https}</c>, as its scheme is.</summary>
    public @this(string raw, global::app.type.@this type)
        : base(raw, type)
    {
        // an IPv6 address with a scope ([fe80::1%25eth0]) is no URL: the scope is any text, and stands in the host's
        // place without being one
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            || uri.HostNameType == UriHostNameType.IPv6 && uri.IdnHost.Contains('%'))
            throw new ArgumentException($"Not a valid http(s) URL: '{raw}'", nameof(raw));

        // Strip embedded userinfo at construction.
        // Otherwise the consent prompt (which renders Absolute) hides the
        // userinfo while _uri still carries it on the wire — and the
        // userinfo-stripped Absolute persists as the grant key, so an
        // attacker-controlled redirect to `user:pwd@trusted-host/` would
        // silently match the existing grant for `trusted-host/`. Stripping
        // here makes Absolute, the fetched URL, and the grant key all the
        // same string.
        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var builder = new UriBuilder(uri) { UserName = "", Password = "" };
            uri = builder.Uri;
        }
        _uri = uri;
    }

    /// <summary>Scheme registry factory entry — mirrors FilePath.Resolve.</summary>
    public static new @this Resolve(string rawPath, actor.context.@this context)
    {
        ArgumentNullException.ThrowIfNull(rawPath);
        ArgumentNullException.ThrowIfNull(context);
        return new @this(rawPath, Typed(rawPath, context)) { Raw = rawPath };
    }

    // The app's type for a url — {path, http} or {path, https}, as its scheme is.
    private static global::app.type.@this Typed(string url, actor.context.@this context)
        => context.App.type.list["path"].Kinded(global::app.type.item.path.scheme.@this.ParseScheme(url).ToLowerInvariant());

    [Out, Store] public override string Scheme => _uri.Scheme.ToLowerInvariant();

    /// <summary>The parsed request URI.</summary>
    public Uri Uri => _uri;

    /// <summary>Whether <paramref name="address"/> is at this location's own origin: its scheme, host and port. The same
    /// host's https is too, for an http one, each on its default port; a subdomain is another.</summary>
    internal bool IsOrigin(Uri address)
        => string.Equals(_uri.IdnHost, address.IdnHost, StringComparison.OrdinalIgnoreCase)
           && (_uri.Scheme == address.Scheme && _uri.Port == address.Port
               || _uri is { Scheme: "http", IsDefaultPort: true } && address is { Scheme: "https", IsDefaultPort: true });

    /// <summary>Why a body with a secret, sent here, isn't sent again to <paramref name="address"/>, where the server
    /// redirects it. Only the origin is named: the rest of the address is the server's to write, and may hold the secret.</summary>
    internal Error Elsewhere(Uri address)
        => new($"The server redirects to {Origin(address)}, which this step didn't name, and what would be sent again holds a secret: "
               + "it was not sent there", "SecretRedirected", 400);

    // an address without what its server wrote after the host
    private string Origin(Uri address)
        => new UriBuilder(address.Scheme, address.IdnHost, address.IsDefaultPort ? -1 : address.Port).ToString().TrimEnd('/');

    /// <summary>
    /// Canonical-form URL — two HttpPaths addressing the same logical resource
    /// produce the same <c>Absolute</c>, so an access matches reliably.
    /// Rules:
    /// <list type="number">
    ///   <item>Scheme + host lowercased.</item>
    ///   <item>Default port stripped (80 for http, 443 for https); non-default kept.</item>
    ///   <item>Path normalized (<c>/a/../b</c> → <c>/b</c>) via <see cref="Uri"/>.</item>
    ///   <item>Root path is the single-slash form (<c>https://host/</c>).</item>
    ///   <item>Query parameters sorted by key; duplicate keys keep original order.</item>
    ///   <item>Fragment stripped (client-side, addresses no server resource).</item>
    /// </list>
    /// </summary>
    internal override string Absolute
    {
        get
        {
            var scheme = _uri.Scheme.ToLowerInvariant();
            // Use IdnHost (punycode) instead of Host (Unicode) so a homograph
            // attack on the consent prompt — e.g. Cyrillic 'а' in аpple.com —
            // renders as `xn--pple-43d.com` and the user sees that something
            // is off. Same canonical form lands in the persisted grant key,
            // so cache hits also use punycode and a homograph variant doesn't
            // silently match a previously-trusted ASCII host.
            // An IPv6 address is Host's, which keeps its brackets, its number already in one form.
            var host = _uri.HostNameType == UriHostNameType.IPv6 ? _uri.Host : _uri.IdnHost.ToLowerInvariant();

            // Rule 2: strip default port.
            var sb = new StringBuilder();
            sb.Append(scheme).Append("://").Append(host);
            bool isDefaultPort = _uri.IsDefaultPort
                || (scheme == "http" && _uri.Port == 80)
                || (scheme == "https" && _uri.Port == 443);
            if (!isDefaultPort && _uri.Port >= 0)
                sb.Append(':').Append(_uri.Port);

            // Rule 3 + 4: normalized path; root collapses to "/".
            var path = _uri.AbsolutePath;
            if (string.IsNullOrEmpty(path)) path = "/";
            sb.Append(path);

            // Rule 5: sort query keys; preserve order within a repeated key.
            if (_uri.Query.Length > 1)
            {
                var pairs = _uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
                var sorted = pairs
                    .Select((p, i) => (Pair: p, Key: p.Split('=', 2)[0], Index: i))
                    .OrderBy(x => x.Key, StringComparer.Ordinal)
                    .ThenBy(x => x.Index)
                    .Select(x => x.Pair);
                sb.Append('?').Append(string.Join('&', sorted));
            }

            // Rule 6: fragment dropped (never appended).
            return sb.ToString();
        }
    }

    /// <summary>This URL in its one form, the address a request goes to (<see cref="Absolute"/>), however it was typed:
    /// what a permission is asked for, signed and kept on. Itself when it is written so already.</summary>
    public override global::app.type.item.path.@this Relative(actor.context.@this context)
        => Absolute is var address && address == Raw ? this : new @this(address, Type);

    /// <summary>A URL's glob: only a <c>*</c> before its query is a wildcard. From the <c>?</c> on, every character is as
    /// written, so an address with a query is that one address.</summary>
    internal override Glob? Glob
    {
        get
        {
            var url = Absolute;
            var query = url.IndexOf('?') is var at and >= 0 ? at : url.Length;
            return url.IndexOf('*', 0, query) < 0 ? null : new Glob(url[..query], Comparison, url[query..]);
        }
    }

    // --- Reads ---------------------------------------------------------------

    /// <summary>A remote location lands as a <c>url</c> reference, born through its type — no fetch: consent
    /// and I/O come at first touch, through the reference's own value. A template read marks it, as a file's.</summary>
    public override async Task<data.@this> Read(actor.context.@this context, global::app.type.item.template.kind.@this? template = null)
    {
        // born with its template: the url type makes the reference from this location, as it declares
        return await context.App.type.list["url"].Kinded(null, template)
            .Create(this, context, "url");
    }

    /// <summary>The URL's own extension: its path's, without the query or fragment (<c>…/data.json?v=2</c> is
    /// <c>.json</c>).</summary>
    public override global::app.type.item.text.@this Extension
    {
        get
        {
            var cut = Raw.IndexOfAny(['?', '#']);
            return Text(global::app.Utils.PathHelper.GetExtension(cut < 0 ? Raw : Raw[..cut]));
        }
    }

    /// <summary>The <c>url</c> reference's type — the build asks nothing of the remote.</summary>
    public override Task<data.@this> Expect(actor.context.@this context)
        => Task.FromResult<data.@this>(context.Ok(Reference("url", context)));

    internal override async Task<data.@this<global::app.type.item.binary.@this>> Bytes(actor.context.@this context)
        => data.@this<global::app.type.item.binary.@this>.From(await (await Authorize(Verb.read, context)).Use<global::app.type.item.path.@this>(_ =>
            Send(HttpMethod.Get, content: null, readBody: true, Verb.read, context)));

    public override async Task<data.@this<global::app.type.item.@bool.@this>> Exists(actor.context.@this context)
        => data.@this<global::app.type.item.@bool.@this>.From(await (await Authorize(Verb.read, context)).Use<global::app.type.item.path.@this>(async _ =>
        {
            var (head, error) = await Head(context);
            if (error != null) return context.Error(error);
            using var resp = head!;
            // Exists answers a question — 2xx → true, 4xx → false, both Success.
            if ((int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300)
                return context.Ok<global::app.type.item.@bool.@this>(true);
            if ((int)resp.StatusCode >= 400 && (int)resp.StatusCode < 500)
                return context.Ok<global::app.type.item.@bool.@this>(false);
            return context.Error(MapStatus(resp.StatusCode));
        }));

    // The resource's head, signed and sent; or why it couldn't be asked (unsigned, or the network failed).
    private async Task<(HttpResponseMessage? Response, Error? Error)> Head(actor.context.@this context)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Head, _uri);
            if (await Sign(req, null, "HEAD", context) is { } unsigned) return (null, unsigned);
            return (await _client.SendAsync(req), null);
        }
        catch (System.Exception ex) when (IsNetworkError(ex))
        {
            return (null, NetworkError(ex, Raw));
        }
    }

    /// <summary>
    /// HTTP has no universal directory listing. <paramref name="pattern"/> /
    /// <paramref name="recursive"/> are filesystem-only — no-ops here. Returns a
    /// Fail, but routes through <see cref="@this.Authorize"/> first so the verb
    /// surface is consistent with every other HttpPath verb.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>> List(global::app.type.item.text.@this pattern, global::app.type.item.@bool.@this recursive, actor.context.@this context, Entry entry = Entry.file)
        => data.@this<global::app.type.item.list.@this<global::app.type.item.path.@this>>.From(await (await Authorize(Verb.read, context)).Use<global::app.type.item.path.@this>(_ =>
            Task.FromResult(context.Error(new Error("HTTP scheme does not support directory listing.", "NotSupported", 400)))));

    /// <summary>
    /// Truthiness of an http path is "does the resource exist" — an HTTP HEAD.
    /// Reuses <see cref="Exists"/>; a denied or errored probe answers false.
    /// </summary>
    public override async Task<bool> AsBooleanAsync(actor.context.@this context)
    {
        var existsResult = await Exists(context);
        return existsResult.Success && await existsResult.ToBooleanAsync();
    }

    public override async Task<data.@this<global::app.type.item.path.@this.StatInfo>> Stat(actor.context.@this context)
        => data.@this<global::app.type.item.path.@this.StatInfo>.From(await (await Authorize(Verb.read, context)).Use<global::app.type.item.path.@this>(async _ =>
        {
            var (head, error) = await Head(context);
            if (error != null) return context.Error(error);
            using var resp = head!;
            if ((int)resp.StatusCode == 404)
                return context.Ok<global::app.type.item.path.@this.StatInfo>(new StatInfo(Exists: false));
            if (!resp.IsSuccessStatusCode) return context.Error(MapStatus(resp.StatusCode));
            return context.Ok<global::app.type.item.path.@this.StatInfo>(new StatInfo(
                Exists: true,
                IsFile: true,
                Size: resp.Content.Headers.ContentLength is { } length ? global::app.type.item.size.@this.Create(length, context) : null,
                Modified: resp.Content.Headers.LastModified?.UtcDateTime));
        }));

    // --- Writes --------------------------------------------------------------

    public override Task<data.@this<global::app.type.item.path.@this>> WriteText(string content, actor.context.@this context)
        => Post(new StringContent(content, Encoding.UTF8), context);

    /// <summary>A post, whatever <paramref name="overwrite"/> says: what it replaces is its server's to say.</summary>
    public override Task<data.@this<global::app.type.item.path.@this>> WriteBytes(byte[] content, global::app.type.item.@bool.@this overwrite, actor.context.@this context)
        => Post(new ByteArrayContent(content), context);

    /// <summary>HTTP append maps onto a second POST — servers that support
    /// appending interpret it; others overwrite or 405. "Let the server respond."</summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Append(global::app.module.file.Append action, actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(await Use(action.Value, async (content, holdsSecret) =>
            await action.Added(await content.ReadAsByteArrayAsync(), async text =>
                await Post(new StringContent(text, Encoding.UTF8), context, holdsSecret)), context));

    // A write: the content posted here, through the write gate; this location when the server takes it. Content that holds
    // a secret goes to no other origin.
    private async Task<data.@this<global::app.type.item.path.@this>> Post(HttpContent content, actor.context.@this context,
        bool holdsSecret = false)
        => data.@this<global::app.type.item.path.@this>.From(await (await Authorize(Verb.write, context)).Use<global::app.type.item.path.@this>(async _ =>
        {
            var sent = await Send(HttpMethod.Post, content, readBody: false, Verb.write, context, holdsSecret ? this : null);
            return sent.Success && !sent.Exits ? context.Ok<global::app.type.item.path.@this>(this) : sent;
        }));

    /// <summary>
    /// HTTP has no mkdir — Fail, routed through <see cref="@this.Authorize"/>
    /// first for verb-surface consistency.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Mkdir(actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(await (await Authorize(Verb.write, context)).Use<global::app.type.item.path.@this>(_ =>
            Task.FromResult(context.Error(new Error("HTTP scheme does not support directory creation.", "NotSupported", 400)))));

    /// <summary>
    /// Write the value to the resource: plain bytes POST as they are,
    /// everything else POSTs as the text it writes itself as.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Save(data.@this? value, actor.context.@this context)
        => value == null ? await WriteText("", context)
            : data.@this<global::app.type.item.path.@this>.From(await Use(value, async (content, holdsSecret) =>
                await Post(content, context, holdsSecret), context));

    // The value as it is sent, and whether it holds a secret, handed to then: plain bytes as they are, anything else as the
    // text it writes itself as. The value is read first, so content nobody has read (a plang file) is judged by what it
    // holds; json is written again, not sent with the spaces it came with. A value its own open refuses is the answer, and
    // nothing is sent.
    private async Task<data.@this> Use(data.@this value, Func<HttpContent, bool, Task<data.@this>> then, actor.context.@this context)
    {
        try
        {
            (value, var view) = await global::app.View.Send.Judge(value, context);
            var item = await value.Value();
            if (!value.Success) return value;
            if (item.Plain is { } plain) return await then(new ByteArrayContent(plain), false);
            using var text = new System.IO.MemoryStream();
            var written = await context.App.type.list.Mime("text/plain").Encode(text, value, context, view);
            if (!written.Success) return written;
            return await then(new StringContent(Encoding.UTF8.GetString(text.ToArray()), Encoding.UTF8), view.HoldsSecret);
        }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
    }

    // --- Destructive ---------------------------------------------------------

    /// <summary>
    /// HTTP DELETE. <paramref name="recursive"/> is filesystem-only — a no-op here; the server decides, and a
    /// missing resource is its 404.
    /// </summary>
    public override async Task<data.@this<global::app.type.item.path.@this>> Delete(global::app.type.item.@bool.@this recursive, actor.context.@this context)
        => data.@this<global::app.type.item.path.@this>.From(await (await Authorize(Verb.delete, context)).Use<global::app.type.item.path.@this>(async _ =>
        {
            var sent = await Send(HttpMethod.Delete, content: null, readBody: false, Verb.delete, context);
            return sent.Success && !sent.Exits ? context.Ok<global::app.type.item.path.@this>(this) : sent;
        }));

    // --- HTTP plumbing -------------------------------------------------------

    /// <summary>
    /// Issues an HTTP request and shapes the response. 2xx → Ok (body when
    /// <paramref name="readBody"/>); non-2xx (non-3xx) → Fail with the status;
    /// network failure → Fail/NetworkError. 3xx responses delegate to
    /// <see cref="FollowRedirect"/> — each hop costs a fresh
    /// <see cref="@this.Authorize"/> prompt on the new URL and signs with that
    /// host's destination, so the user's consent and identity never cross
    /// the trust boundary of an origin they didn't explicitly OK.
    ///
    /// <paramref name="verb"/> rides along so the redirect hop's Authorize
    /// uses the same verb the calling FS-action started with. <paramref name="step"/> is the location the step
    /// named, when the content holds a secret: no hop sends it to another origin. Null when it holds none.
    /// </summary>
    private Task<data.@this> Send(HttpMethod method, HttpContent? content, bool readBody, Verb verb, actor.context.@this context,
        @this? step = null)
        => SendWithHops(method, content, readBody, verb, MaxRedirectHops, context, step);

    private async Task<data.@this> SendWithHops(HttpMethod method, HttpContent? content, bool readBody, Verb verb, int hopsLeft,
        actor.context.@this context, @this? step)
    {
        try
        {
            using var req = new HttpRequestMessage(method, _uri) { Content = content };
            string? bodyForSign = content is StringContent sc ? await sc.ReadAsStringAsync() : null;
            if (await Sign(req, bodyForSign, method.Method, context) is { } unsigned) return context.Error(unsigned);

            using var resp = await _client.SendAsync(req);

            // 3xx → manual redirect with consent + fresh signing on each hop.
            if ((int)resp.StatusCode >= 300 && (int)resp.StatusCode < 400 && resp.Headers.Location != null)
                return await FollowRedirect(resp, method, content, readBody, verb, hopsLeft, context, step);

            if (!resp.IsSuccessStatusCode)
                return context.Error(MapStatus(resp.StatusCode));

            if (!readBody) return context.Ok();

            // Wrap bytes born-native so Bytes→From<binary> extracts the value
            // (From's `source.Value is T` test matches only the wrapper, not raw byte[]).
            // The response Content-Type rides as a Property so the url door can stamp
            // by it (Content-Type rules over the URL extension); empty when the server
            // sent none.
            var bytesData = context.Ok((object)new global::app.type.item.binary.@this(await resp.Content.ReadAsByteArrayAsync(), context.App.type.list[typeof(global::app.type.item.binary.@this)]));
            bytesData.Properties.Set("contentType", resp.Content.Headers.ContentType?.MediaType ?? "");
            return bytesData;
        }
        catch (System.Exception ex) when (IsNetworkError(ex))
        {
            // a redirect's address is the server's to write, and may hold the secret the step sent
            return context.Error(NetworkError(ex, step == null || step == this ? Raw : Origin(_uri)));
        }
    }

    /// <summary>
    /// Handles a 3xx by resolving the Location header against the current
    /// URI, constructing a fresh <see cref="@this"/>, gating it through
    /// <see cref="@this.Authorize"/> (the user sees and consents to the new
    /// URL), and sending the next request from that path. Method/body
    /// preservation mirrors RFC 7231: 303 → GET (no body); 301/302/307/308 →
    /// keep method and body.
    /// </summary>
    private async Task<data.@this> FollowRedirect(HttpResponseMessage resp, HttpMethod method, HttpContent? content,
        bool readBody, Verb verb, int hopsLeft, actor.context.@this context, @this? step)
    {
        if (hopsLeft <= 0)
            return context.Error(new Error(
                $"Too many redirects (>{MaxRedirectHops}) — refusing to follow further.",
                "TooManyRedirects", 508));

        var target = resp.Headers.Location!.IsAbsoluteUri
            ? resp.Headers.Location
            : new Uri(_uri, resp.Headers.Location);

        if (target.Scheme != "http" && target.Scheme != "https")
            return context.Error(new Error(
                $"Redirect target uses unsupported scheme '{target.Scheme}'.",
                "UnsupportedRedirectScheme", 400));

        // Method/body downgrade per RFC 7231 §6.4.4 — 303 is "see other" with GET.
        var nextMethod = (int)resp.StatusCode == 303 ? HttpMethod.Get : method;

        // Re-buffer the body for the next hop. HttpContent is single-send —
        // .NET disposes the underlying stream after the first SendAsync, so
        // passing the same instance into the next request fails with
        // "The request message was already sent." Buffer once into a
        // ByteArrayContent that can be (re-)read per hop, preserving any
        // headers the caller set on the original (Content-Type etc.).
        HttpContent? nextContent = null;
        if (nextMethod != HttpMethod.Get && content != null)
        {
            if (step != null && !step.IsOrigin(target)) return context.Error(step.Elsewhere(target));
            var bytes = await content.ReadAsByteArrayAsync();
            var rebuilt = new ByteArrayContent(bytes);
            foreach (var h in content.Headers)
                rebuilt.Headers.TryAddWithoutValidation(h.Key, h.Value);
            nextContent = rebuilt;
        }

        var nextPath = new @this(target.ToString(), Typed(target.ToString(), context));

        // The consent prompt for the new host.
        // Whoever is asked is asked about the whole address; the refusal of a write that held a secret names only its origin,
        // and leaves its cause out, which names it whole.
        var allowed = await nextPath.Authorize(verb, context);
        if (step != null && allowed is { Exits: false, Error: { } refused })
            return context.Error(new Error($"The server redirects to {Origin(target)}, and going on there wasn't allowed", refused.Key, refused.Status));

        return await allowed.Use<global::app.type.item.path.@this>(_ =>
            nextPath.SendWithHops(nextMethod, nextContent, readBody, verb, hopsLeft - 1, context, step));
    }

    /// <summary>
    /// Signs the request with PLang's built-in identity via the
    /// <c>signing.sign</c> action — same mechanism the http module uses — as the
    /// caller. Adds the <c>X-Signature</c> header. A request that can't be signed doesn't go out: the
    /// signing failure is answered, and is the request's error.
    /// </summary>
    private async Task<Error?> Sign(HttpRequestMessage request, string? body, string method, actor.context.@this context)
    {
        // Sign over a canonical request line — method, path, then the body. This
        // binds WHAT the request does (method + path) into the signed value, so it
        // is never empty (a bodyless GET still signs) and a redirect to a different
        // path produces a fresh, destination-specific signature. Path only by
        // design — the recipient validates the host against itself.
        var canonical = $"{method}\n{_uri.PathAndQuery}\n{body ?? ""}";
        var sign = new module.signing.sign(context)
        {
            Data = new data.@this("", canonical, context: context),
        };
        var signResult = await new global::app.goal.step.action.composed.@this(sign, context).Start(context);
        if (!signResult.Success) return signResult.Error!;
        // The header carries the signed Data as plang writes it on the wire.
        using var wire = new System.IO.MemoryStream();
        var answer = await context.App.type.list.Mime("application/plang").Encode(wire, signResult, context, global::app.View.Out);
        if (!answer.Success) return answer.Error!;
        request.Headers.TryAddWithoutValidation("X-Signature", System.Text.Encoding.UTF8.GetString(wire.ToArray()));
        return null;
    }

    /// <summary>Maps an HTTP status code to a typed Error (status preserved).</summary>
    private static Error MapStatus(HttpStatusCode status)
    {
        int code = (int)status;
        string key = code switch
        {
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "NotFound",
            405 => "MethodNotAllowed",
            408 => "RequestTimeout",
            429 => "TooManyRequests",
            >= 500 => "ServerError",
            _ => "HttpError",
        };
        return new Error($"HTTP {code} {status}", key, code);
    }

    private static bool IsNetworkError(System.Exception ex) =>
        ex is HttpRequestException or TaskCanceledException or System.Net.Sockets.SocketException
            or System.IO.IOException;

    // the network failed on the way to `address`: said as such, the failure whole as its cause
    private Error NetworkError(System.Exception ex, string address) =>
        new($"Network failure reaching {address}","NetworkError", 503) { list = [Error.FromException(ex)] };
}
