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
/// 127.0.0.1, the page asked over DevTools. <see cref="Contract"/> is every plang.js name the tests of the Data stand
/// on; <see cref="Site"/> is a page with plang.js on it, and the names the tests of that stand on.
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
                const at = method === 'importKey' ? 2 : 0;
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
    private Site? _site;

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
    public static Task<Page> Open(bool withoutEd25519 = false) => Open(withoutEd25519, null, "/");

    /// <summary>A Chromium showing <paramref name="site"/>'s page at <paramref name="path"/>, plang.js on it.</summary>
    public static Task<Page> Open(Site site, string path = "/") => Open(false, site, path);

    private static async Task<Page> Open(bool withoutEd25519, Site? site, string path)
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "plang_js_" + Guid.NewGuid().ToString("N"))).FullName;
        var (listener, address) = Listen();
        var page = new Page(root, listener, address, global::PLang.Tests.Parent.App("/").Testing());
        page._site = site;
        try
        {
            _ = page.Serve();
            await page.Start();
            if (site == null) await page.Load(withoutEd25519);
            // a site's page is ready when its script has made the app
            else await page.Load(path.TrimStart('/'), "window.app && document.readyState === 'complete'");
            return page;
        }
        catch
        {
            await page.DisposeAsync();
            throw;
        }
    }

    /// <summary>Loads the test page (again: the same origin and profile, so what was kept is there).</summary>
    public Task Load(bool withoutEd25519 = false) => Load(withoutEd25519 ? "?noed25519" : "", "window.ready");

    private async Task Load(string path, string ready)
    {
        await Ask("Page.navigate", new JsonObject { ["url"] = _address + path });
        for (var tries = 0; tries < 100; tries++)
        {
            await Task.Delay(100);
            var state = await Evaluate($"return ({ready}) ? 'ready' : window.failed || ''");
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

    /// <summary>The address of <paramref name="path"/> on the page's own site.</summary>
    public string At(string path) => _address + path.TrimStart('/');

    /// <summary>What <paramref name="body"/> returns, once it returns <paramref name="expected"/>, else what it last
    /// returned after five seconds.</summary>
    public async Task<string> Until(string body, string expected)
    {
        var said = "";
        for (var tries = 0; tries < 100; tries++)
        {
            // a page that is loading anew can't be asked just then
            try { said = await Text(body); }
            catch (Exception) when (tries < 99) { }
            if (said == expected) break;
            await Task.Delay(50);
        }
        return said;
    }

    /// <summary>Clicks the element <paramref name="selector"/> names.</summary>
    public Task Click(string selector) => Evaluate("document.querySelector(a0).click()", selector);

    /// <summary>Clicks it as a person does, with the mouse: the browser then runs what the click brings before it submits a
    /// form, which it doesn't for <see cref="Click"/>.</summary>
    public async Task Press(string selector)
    {
        var at = await Evaluate("""
            const element = document.querySelector(a0);
            element.scrollIntoView();
            const { x, y, width, height } = element.getBoundingClientRect();
            return { x: x + width / 2, y: y + height / 2 };
            """, selector);
        foreach (var type in new[] { "mousePressed", "mouseReleased" })
            await Ask("Input.dispatchMouseEvent", new JsonObject
            {
                ["type"] = type, ["button"] = "left", ["clickCount"] = 1,
                ["x"] = at.GetProperty("x").GetDouble(), ["y"] = at.GetProperty("y").GetDouble(),
            });
    }

    /// <summary>Presses Enter in the input <paramref name="selector"/> names.</summary>
    public async Task Enter(string selector)
    {
        await Evaluate("document.querySelector(a0).focus()", selector);
        foreach (var type in new[] { "keyDown", "keyUp" })
            await Ask("Input.dispatchKeyEvent", new JsonObject
            {
                ["type"] = type, ["key"] = "Enter", ["code"] = "Enter", ["windowsVirtualKeyCode"] = 13,
                ["text"] = type == "keyDown" ? "\r" : "",
            });
    }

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
            listener.Prefixes.Add($"http://localhost:{port}/");   // another site, to the browser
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
            _ = Handle(context);   // an answer that waits holds no other back
        }
    }

    private async Task Handle(HttpListenerContext context)
    {
        try
        {
            var path = context.Request.Url!.AbsolutePath;
            if (path.StartsWith("/js/plang/") && File.Exists(Path.Combine(AppContext.BaseDirectory, path[1..])))
                await Send(context, File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, path[1..])), "text/javascript; charset=utf-8");
            else if (_site != null) await Answer(context, _site);
            else if (path == "/") await Send(context, Encoding.UTF8.GetBytes(Html), "text/html; charset=utf-8");
            else if (path == "/page.js") await Send(context, Encoding.UTF8.GetBytes(Contract), "text/javascript; charset=utf-8");
            else await Send(context, [], "", 404);
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or IOException) { }
    }

    private static async Task Send(HttpListenerContext context, byte[] body, string type, int status = 200)
    {
        context.Response.StatusCode = status;
        if (type.Length > 0) context.Response.ContentType = type;
        context.Response.ContentLength64 = body.Length;
        await context.Response.OutputStream.WriteAsync(body);
        context.Response.Close();
    }

    // the browser's own load of a page gets the page; everything else is plang.js's, or a form the browser sent itself
    private static async Task Answer(HttpListenerContext context, Site site)
    {
        var arrived = context.Request;
        var path = arrived.Url!.AbsolutePath;
        if (arrived.Url.Host == "localhost")
        {
            // the other site lets every site ask it
            foreach (var allowed in new[] { "Origin", "Headers", "Methods" })
                context.Response.Headers["Access-Control-Allow-" + allowed] = "*";
            if (arrived.HttpMethod == "OPTIONS") { await Send(context, [], ""); return; }
        }
        var plang = arrived.Headers["Accept"]?.Contains("application/plang") == true;
        if (!plang && arrived.HttpMethod == "GET")
        {
            if (await site.Load(path) is { } page) await Send(context, page.body, page.type);
            else await Send(context, [], "", 404);
            return;
        }

        using var reader = new StreamReader(arrived.InputStream, Encoding.UTF8);
        var header = arrived.Headers.AllKeys.ToDictionary(k => k!.ToLowerInvariant(), k => arrived.Headers[k]!);
        var reply = site.Take(new Request(arrived.HttpMethod, arrived.Url, header, await reader.ReadToEndAsync()));
        if (reply.Dropped)
        {
            // an answer cut off before it is whole: the browser's read of it fails
            context.Response.ContentType = "application/plang; charset=utf-8";
            context.Response.ContentLength64 = 1000;
            await context.Response.OutputStream.WriteAsync("{"u8.ToArray());
            await context.Response.OutputStream.FlushAsync();
            context.Response.Abort();
            return;
        }

        if (reply.Elsewhere != null)
        {
            context.Response.Headers["Location"] = $"http://localhost:{arrived.Url.Port}{reply.Elsewhere}";
            await Send(context, [], "", 307);
            return;
        }

        context.Response.StatusCode = reply.Status;
        context.Response.ContentType = "application/plang; charset=utf-8";
        context.Response.SendChunked = true;
        var output = context.Response.OutputStream;
        for (var line = 0; line < reply.Lines.Count; line++)
        {
            if (line == 1 && reply.Rest != null) await reply.Rest;
            await output.WriteAsync(Encoding.UTF8.GetBytes(reply.Lines[line] + (reply.Unended && line == reply.Lines.Count - 1 ? "" : "\n")));
            await output.FlushAsync();
        }
        context.Response.Close();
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
