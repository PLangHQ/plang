using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cdp = app.module.browser.type.cdp.@this;
using Session = app.module.browser.type.cdp.session.@this;
using Program = app.module.terminal.type.process.@this;

namespace PLang.Tests.Js;

/// <summary>
/// plang.js in a real Chromium: the built modules (<c>js/plang/</c> beside the test binary) and a test page served on
/// 127.0.0.1, the page asked over DevTools. <see cref="Contract"/> is every plang.js name the tests stand on.
/// </summary>
public sealed class Page : IAsyncDisposable
{
    /// <summary>
    /// The one place the tests name plang.js. The names follow PLang/app, lowercase as plang reads them:
    /// <code>
    /// new App()                              app/this.js
    /// app.actor.user, app.actor.service      each with .context; context.app is the app
    /// context.ok(value)                      a Data of a JavaScript value: string, number, bigint, boolean, null,
    ///                                        object (dict), array (list)
    /// app.type.plang.decode(text, context)   plang's format: a Data, never an exception
    /// await app.type.plang.encode(data, context)
    ///                                        a Data whose value is the text; one that holds a signature is written in
    ///                                        its signature layer
    /// data.type.name, data.type.kind (null when none) .name, await data.value(), data.success,
    /// data.error.key / .message, data.context, data.property.get(name),
    /// data.signature (null when none) .algorithm, .identity; await identity.key() is its public key
    /// await item.letters(context)            a text's characters, a number's digits, true / false
    /// dict.get(name), list.at(index)         the entry's Data
    /// await app.actor.user.identity.sign(data)
    ///                                        the Data, holding the signature of the user's key
    /// </code>
    /// <c>plang</c> in the page is short for them: <c>app</c>, <c>read(text)</c>, <c>write(data)</c>, <c>sign(data)</c>,
    /// and <c>say(data)</c>, its value's letters.
    /// </summary>
    private const string Contract = """
        import App from '/js/plang/app/this.js';

        const app = new App();
        const succeeded = data => { if (data.success) return data; throw new Error(data.error.key + ': ' + data.error.message); };
        const say = async data => (await data.value()).letters(data.context);
        window.plang = {
            app,
            say,
            read: text => app.type.plang.decode(text, app.actor.service.context),
            write: async data => say(succeeded(await app.type.plang.encode(data, app.actor.user.context))),
            sign: async data => succeeded(await app.actor.user.identity.sign(data)),
        };
        window.ready = true;
        """;

    // ?noed25519 gives the page a browser without Ed25519, before plang.js is loaded
    private const string Html = """
        <!doctype html><meta charset="utf-8"><title>plang.js</title>
        <script>
        window.addEventListener('error', e => window.failed = String(e.message || e.target.src), true);
        window.addEventListener('unhandledrejection', e => window.failed = String(e.reason));
        if (location.search.includes('noed25519')) {
            const named = a => (typeof a === 'string' ? a : a && a.name || '').toLowerCase() === 'ed25519';
            for (const method of ['generateKey', 'importKey', 'sign', 'verify']) {
                const real = SubtleCrypto.prototype[method];
                const at = method === 'importKey' ? 2 : method === 'generateKey' ? 0 : 0;
                SubtleCrypto.prototype[method] = function (...args) {
                    return named(args[at]) ? Promise.reject(new DOMException('no Ed25519 here', 'NotSupportedError'))
                        : real.apply(this, args);
                };
            }
        }
        </script>
        <script type="module" src="/page.js" onerror="window.failed='page.js or a module it imports did not load'"></script>
        """;

    private readonly string _root;
    private readonly HttpListener _listener;
    private readonly Uri _address;
    private readonly global::app.@this _app;
    private Program? _chromium;
    private Session? _page;

    private Page(string root, HttpListener listener, Uri address, global::app.@this app)
    {
        _root = root;
        _listener = listener;
        _address = address;
        _app = app;
    }

    /// <summary>Where the build puts plang.js.</summary>
    public static string Built => Path.Combine(AppContext.BaseDirectory, "js", "plang");

    /// <summary>A Chromium showing the test page, plang.js loaded.</summary>
    public static async Task<Page> Open(bool withoutEd25519 = false)
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_js_" + Guid.NewGuid().ToString("N"))).FullName;
        var (listener, address) = Listen();
        var page = new Page(root, listener, address, global::PLang.Tests.Parent.App("/").Testing());
        try
        {
            _ = page.Serve();
            await page.Start();
            await page.Load(withoutEd25519);
            return page;
        }
        catch
        {
            await page.DisposeAsync();
            throw;
        }
    }

    /// <summary>Loads the test page (again: the same origin and profile, so what was kept is there).</summary>
    public async Task Load(bool withoutEd25519 = false)
    {
        await Ask("Page.navigate", new JsonObject { ["url"] = _address + (withoutEd25519 ? "?noed25519" : "") });
        for (var tries = 0; tries < 100; tries++)
        {
            await Task.Delay(100);
            var state = await Evaluate("return window.ready ? 'ready' : window.failed || ''");
            var said = state.GetString();
            if (said == "ready") return;
            if (!string.IsNullOrEmpty(said)) throw new InvalidOperationException($"plang.js didn't load: {said} (built into {Built})");
        }
        throw new TimeoutException($"plang.js didn't load (built into {Built})");
    }

    /// <summary>Runs <paramref name="body"/> in the page, an async function's body with <c>plang</c> in reach, its
    /// arguments <paramref name="arguments"/> as <c>a0</c>, <c>a1</c>…; what it returns, as JSON.</summary>
    public async Task<JsonElement> Evaluate(string body, params object?[] arguments)
    {
        var names = string.Join(",", arguments.Select((_, i) => "a" + i));
        var values = string.Join(",", arguments.Select(a => JsonSerializer.Serialize(a)));
        var reply = await Ask("Runtime.evaluate", new JsonObject
        {
            ["expression"] = $"(async (plang{(names.Length > 0 ? "," + names : "")}) => {{ {body} }})(window.plang{(values.Length > 0 ? "," + values : "")})",
            ["awaitPromise"] = true,
            ["returnByValue"] = true,
        });
        var result = reply.GetProperty("result");
        if (result.TryGetProperty("exceptionDetails", out var thrown))
            throw new InvalidOperationException("the page threw: " + (thrown.TryGetProperty("exception", out var e)
                && e.TryGetProperty("description", out var d) ? d.GetString() : thrown.GetProperty("text").GetString()));
        return result.GetProperty("result").TryGetProperty("value", out var value) ? value.Clone() : default;
    }

    public async Task<string> Text(string body, params object?[] arguments)
        => (await Evaluate(body, arguments)).GetString()!;

    public async Task<bool> Holds(string body, params object?[] arguments)
        => (await Evaluate(body, arguments)).GetBoolean();

    private Task<JsonElement> Ask(string method, JsonObject parameters)
        => _page!.Ask(method, parameters, TimeSpan.FromSeconds(20));

    // ---- Chromium ---------------------------------------------------------------------------------

    // the standard path, else the one under /usr/local/pw-browsers; none is a failure, never a skip
    private static string Chromium()
    {
        const string standard = "/usr/lib/chromium/chromium";
        if (File.Exists(standard)) return standard;
        var found = Directory.Exists("/usr/local/pw-browsers")
            ? Directory.GetDirectories("/usr/local/pw-browsers", "chromium-*")
                .SelectMany(folder => Directory.GetDirectories(folder, "chrome-linux*"))
                .Select(folder => Path.Combine(folder, "chrome"))
                .Where(File.Exists).OrderByDescending(path => path).FirstOrDefault()
            : null;
        return found ?? throw new InvalidOperationException($"no Chromium at {standard} nor under /usr/local/pw-browsers");
    }

    // Started as /system/browser/Headless starts it (that goal names one path, so it can't start the one found here),
    // with plang's own terminal and spoken to over its pipe by plang's own cdp. The test's app is rooted at /, so the
    // Chromium on this machine is its own to run.
    private async Task Start()
    {
        var context = _app.actor.list.User.Context;
        var parameters = new List<string>
        {
            "--headless", "--disable-gpu", "--hide-scrollbars", "--no-first-run", "--no-default-browser-check",
            $"--user-data-dir={_root}/.browser", "--remote-debugging-pipe",
        };
        // Chromium refuses to run as root with its sandbox
        if (Environment.UserName == "root") parameters.Add("--no-sandbox");
        parameters.Add("about:blank");

        var list = string.Join(", ", parameters.Select(p => JsonSerializer.Serialize(p)));
        var open = await context.Action(
            $"terminal.open(App={JsonSerializer.Serialize(Chromium())}, Parameter=[{list}], Pipe=true, Clean=true, Keep=[\"HOME\"])");
        var started = await open.Start(context);
        await started.IsSuccess();
        _chromium = (Program)(await started.Value())!;

        var cdp = new Cdp(_chromium.pipe!);
        for (var tries = 0; tries < 120; tries++)
        {
            var first = (await cdp.Pages()).FirstOrDefault();
            if (first.target != null)
            {
                _page = await cdp.Attach(first.target);
                await Ask("Page.enable", new JsonObject());
                return;
            }
            await Task.Delay(250);
        }
        throw new TimeoutException("Chromium has no page to show");
    }

    // ---- the server -------------------------------------------------------------------------------

    private static (HttpListener, Uri) Listen()
    {
        for (var attempt = 1; ; attempt++)
        {
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            var address = new Uri($"http://127.0.0.1:{port}/");
            var listener = new HttpListener();
            listener.Prefixes.Add(address.ToString());
            try { listener.Start(); return (listener, address); }
            catch (HttpListenerException) when (attempt < 20) { listener.Close(); }
        }
    }

    private async Task Serve()
    {
        while (true)
        {
            HttpListenerContext context;
            try { context = await _listener.GetContextAsync(); }
            catch { return; }   // stopped
            var path = context.Request.Url!.AbsolutePath;
            var (body, type) = path switch
            {
                "/" => (Encoding.UTF8.GetBytes(Html), "text/html; charset=utf-8"),
                "/page.js" => (Encoding.UTF8.GetBytes(Contract), "text/javascript; charset=utf-8"),
                _ when path.StartsWith("/js/plang/") && File.Exists(Path.Combine(AppContext.BaseDirectory, path[1..]))
                    => (File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, path[1..])), "text/javascript; charset=utf-8"),
                _ => (Array.Empty<byte>(), ""),
            };
            try
            {
                if (type.Length == 0) context.Response.StatusCode = 404;
                else context.Response.ContentType = type;
                context.Response.ContentLength64 = body.Length;
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or IOException) { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _chromium?.Kill();
        _listener.Close();
        await _app.DisposeAsync();
        try { Directory.Delete(_root, true); }
        catch (IOException) { }   // Chromium's profile, still letting go
        catch (UnauthorizedAccessException) { }
    }
}
