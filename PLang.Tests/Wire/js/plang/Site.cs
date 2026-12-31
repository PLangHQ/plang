using System.Text.Json;
using System.Text.Json.Nodes;

namespace PLang.Tests.Js;

/// <summary>
/// The stand-in server: the pages a browser loads, and what it answers plang.js, written by plang's own serializer.
/// What a page with plang.js on it is, and every name the tests of one stand on:
/// <code>
/// &lt;script type="module" src="/js/plang/app/start.js"&gt;   the one line a page has; it makes the app, window.app,
///                                                     and takes the page's links and forms
/// app.goal[address].call(data)                        data a plain object or a Data; awaited to the answer's end
/// app.goal[address].on.call.before(run) / .after(run)
/// app.screen.element[selector].on.submit.before(run)  run answering false sends nothing
/// plang-target="selector"                             where a link's or a form's answer lands
/// .plang-error                                        an error shown on the page
/// </code>
/// </summary>
public sealed class Site : IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/app").Testing().RealSigning();
    private readonly Dictionary<string, Func<Request, Reply>> _answer = new();
    private readonly Dictionary<string, (string title, string body)> _page = new();
    private readonly Dictionary<string, (string text, Task rest)> _script = new();
    private readonly List<Request> _request = new();

    private global::app.actor.context.@this Context => _app.actor.list.User.Context;

    // ---- the pages and the answers ----------------------------------------------------------------

    /// <summary>The page a browser loads at <paramref name="path"/>.</summary>
    public Site Page(string path, string body, string title = "Start")
    {
        _page[path] = (title, body);
        return this;
    }

    /// <summary>A script at <paramref name="path"/>, sent when <paramref name="rest"/> is done.</summary>
    public Site Script(string path, string text, Task rest)
    {
        _script[path] = (text, rest);
        return this;
    }

    /// <summary>What plang.js is answered at <paramref name="path"/>.</summary>
    public Site Answer(string path, Func<Request, Reply> answer)
    {
        _answer[path] = answer;
        return this;
    }

    /// <summary>The same, one line each.</summary>
    public Site Answer(string path, params string[] lines) => Answer(path, _ => new Reply(lines));

    // ---- what plang writes ------------------------------------------------------------------------

    /// <summary>A text, as plang sends it.</summary>
    public Task<string> Text(string text) => new Data("", text, context: Context).Sent();

    /// <summary>Html, as plang sends it: <c>code</c> of kind <c>html</c>.</summary>
    public Task<string> Html(string html) => Code(html).Sent();

    private Data Code(string html) => new("", new global::app.type.code.@this(html, "html",
        _app.type.list.Stamp("text/html", Context)), context: Context);

    /// <summary>An error, as plang sends it.</summary>
    public Task<string> Error(string message, string key = "Refused", int status = 400)
        => Context.Error(new global::app.error.@this(message, key, status)).Sent();

    /// <summary>A call asking <paramref name="verb"/> of <paramref name="element"/>, with <paramref name="line"/>, a
    /// Data plang wrote. plang has no <c>call</c> type yet, so its record is made here; the values in it are plang's.
    /// </summary>
    public async Task<string> Call(string verb, string element, string line)
    {
        var said = new Data("", new Dictionary<string, object?> { ["element"] = element, ["verb"] = verb }, context: Context);
        var call = JsonNode.Parse(await said.Written(global::app.View.Out))!.AsObject();
        call["type"] = new JsonObject { ["name"] = "call" };
        call["property"] = new JsonObject { ["value"] = JsonNode.Parse(line) };
        return call.ToJsonString();
    }

    /// <summary>A call of the goal at <paramref name="address"/> (null: it names none), with <paramref name="line"/> as its input
    /// <paramref name="name"/>, or with none.</summary>
    public async Task<string> Goal(string? address, string? name = null, string? line = null)
    {
        var said = new Data("", new Dictionary<string, object?> { ["goal"] = address }, context: Context);
        var call = JsonNode.Parse(await said.Written(global::app.View.Out))!.AsObject();
        call["type"] = new JsonObject { ["name"] = "call" };
        if (name != null) call["property"] = new JsonObject { [name] = JsonNode.Parse(line!) };
        return call.ToJsonString();
    }

    // ---- what arrived -----------------------------------------------------------------------------

    /// <summary>Every request but the script's modules and the browser's own page loads.</summary>
    public IReadOnlyList<Request> Requests
    {
        get { lock (_request) return _request.ToList(); }
    }

    /// <summary>The request number <paramref name="number"/> (the first is 1), once it has arrived.</summary>
    public async Task<Request> Request(int number = 1)
    {
        for (var tries = 0; tries < 100; tries++)
        {
            var requests = Requests;
            if (requests.Count >= number) return requests[number - 1];
            await Task.Delay(50);
        }
        throw new TimeoutException($"no request number {number} arrived; these did: "
            + string.Join(", ", Requests.Select(r => r.Method + " " + r.PathAndQuery)));
    }

    // ---- serving ----------------------------------------------------------------------------------

    internal async Task<(byte[] body, string type)?> Load(string path)
    {
        if (_script.TryGetValue(path, out var script))
        {
            await script.rest;
            return (System.Text.Encoding.UTF8.GetBytes(script.text), "text/javascript; charset=utf-8");
        }
        if (!_page.TryGetValue(path, out var page)) return null;
        var html = $"""
            <!doctype html><html><head><meta charset="utf-8"><title>{page.title}</title>
            <script>
            window.addEventListener('error', e => window.failed = String(e.message || e.target.src), true);
            </script>
            <script type="module" src="/js/plang/app/start.js" onerror="window.failed='start.js or a module it imports did not load'"></script>
            </head><body>{page.body}</body></html>
            """;
        return (System.Text.Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8");
    }

    internal Reply Take(Request request)
    {
        lock (_request) _request.Add(request);
        return _answer.TryGetValue(request.Path, out var answer) ? answer(request) : new Reply { Status = 404 };
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}

/// <summary>A request as it arrived.</summary>
public sealed record Request(string Method, Uri Url, IReadOnlyDictionary<string, string> Header, string Body)
{
    public string Path => Url.AbsolutePath;
    public string PathAndQuery => Url.PathAndQuery;

    public string? this[string header] => Header.GetValueOrDefault(header.ToLowerInvariant());

    /// <summary>The signed Data it carries: the body when that is plang's format, else the <c>X-Signature</c> header.
    /// </summary>
    public JsonElement Signed
    {
        get
        {
            var text = this["content-type"]?.StartsWith("application/plang") == true ? Body : this["x-signature"];
            if (string.IsNullOrEmpty(text)) throw new InvalidOperationException($"{Method} {Url} carries no signed Data");
            return JsonDocument.Parse(text).RootElement.Clone();
        }
    }

    /// <summary>What the signature says it was signed for.</summary>
    public string Contract => string.Join(" & ", Signed.GetProperty("contracts").EnumerateArray().Select(c => c.GetString()));

    /// <summary>What the contract of this request is to say (its exact text isn't settled: it stands here alone).</summary>
    public string Expected => $"plang request {Method} {Url}";

    /// <summary>The entry <paramref name="name"/> of the dict it signed, as <c>type|value</c>.</summary>
    public string Entry(string name)
    {
        var entry = Signed.GetProperty("value").GetProperty("value").GetProperty(name);
        var value = entry.GetProperty("value");
        return entry.GetProperty("type").GetProperty("name").GetString() + "|"
            + (value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText());
    }
}

/// <summary>What the stand-in answers: lines, one Data each.</summary>
public sealed class Reply(params string[] lines)
{
    public IReadOnlyList<string> Lines => lines;
    public int Status { get; init; } = 200;

    /// <summary>The connection is cut in place of an answer.</summary>
    public bool Dropped { get; init; }

    /// <summary>The path on another site that is answered in place of this one, by a redirect that keeps the method and
    /// the body.</summary>
    public string? Elsewhere { get; init; }

    /// <summary>The last line ends with the answer, not with a newline.</summary>
    public bool Unended { get; init; }

    /// <summary>The lines after the first are sent when this is done.</summary>
    public Task? Rest { get; init; }
}
