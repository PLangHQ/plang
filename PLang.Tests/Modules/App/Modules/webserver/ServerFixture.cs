using System.Net;
using System.Net.Sockets;
using Server =global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>
/// A web server on a real port: its goals are written to the test's folder as the builder writes them, the server is
/// started by a <c>webserver.start</c> step, and what it answers is asked over http, or as raw lines on a socket when no
/// client would send them as they stand.
/// </summary>
public abstract class ServerFixture : variable.NeverSetFixture
{
    protected static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
    { Timeout = System.TimeSpan.FromSeconds(60) };

    /// <summary>The goal <paramref name="name"/> of the formal <paramref name="steps"/> on disk, its .goal and its .pr.</summary>
    protected async Task Saved(string name, params string[] steps)
    {
        var goal = await Goal(name, steps);
        var build = System.IO.Path.Combine(Dir, ".build");
        System.IO.Directory.CreateDirectory(build);
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, name + ".goal"), name + "\n" + string.Concat(steps.Select(step => "- " + step + "\n")));
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(build, name.ToLowerInvariant() + ".pr"), await Ctx.Pr(goal));
    }

    /// <summary>The server a step starts on a free port, set up by a goal of the formal steps <paramref name="configure"/>;
    /// <paramref name="host"/> is the host the step names, none when null.</summary>
    protected async Task<Server> ServeAt(string? host, string[] configure)
    {
        var name = "Configure" + System.Guid.NewGuid().ToString("N")[..6];
        await Saved(name, configure);
        var started = await Run($"webserver.start({(host == null ? "" : $"Host=\"{host}\", ")}Port=0, OnStart=goal.call(Name=\"{name}\"))");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        return (Server)(await started.Value())!;
    }

    protected Task<Server> Serve(params string[] configure) => ServeAt(null, configure);

    /// <summary>The step that adds a route at <paramref name="address"/>, answered by <paramref name="goal"/>, with the
    /// <paramref name="options"/> that follow.</summary>
    protected static string Route(string address, string goal, string options = "")
        => $"route.add(Path=\"{address}\", Goal=goal.call(Name=\"{goal}\"){options})";

    protected static string Url(Server server, string path) => $"http://127.0.0.1:{server.Port}{path}";

    /// <summary>What a GET for <paramref name="path"/> answers.</summary>
    protected static async Task<(int Status, string Body)> Get(Server server, string path)
    {
        using var answer = await Client.GetAsync(Url(server, path));
        return ((int)answer.StatusCode, await answer.Content.ReadAsStringAsync());
    }

    /// <summary>All that comes back for <paramref name="head"/>, the lines of a request as they stand, up to the
    /// connection's end.</summary>
    protected static Task<string> Raw(Server server, params string[] head) => Raw(server, head, wholly: true);

    /// <summary>The first head that comes back for <paramref name="head"/>, with nothing more sent.</summary>
    protected static Task<string> RawHead(Server server, params string[] head) => Raw(server, head, wholly: false);

    private static async Task<string> Raw(Server server, string[] head, bool wholly)
    {
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, server.Port.ToInt32());
        var stream = socket.GetStream();
        await stream.WriteAsync(System.Text.Encoding.Latin1.GetBytes(string.Join("\r\n", head) + "\r\n\r\n"));
        using var limit = new System.Threading.CancellationTokenSource(System.TimeSpan.FromSeconds(30));
        using var reader = new System.IO.StreamReader(stream);
        if (wholly) return await reader.ReadToEndAsync(limit.Token);
        var lines = new List<string>();
        while (await reader.ReadLineAsync(limit.Token) is { Length: > 0 } line) lines.Add(line);
        return string.Join("\n", lines);
    }

    /// <summary>What a raw GET for <paramref name="target"/> answers, the target as it stands.</summary>
    protected static Task<string> RawGet(Server server, string target)
        => Raw(server, $"GET {target} HTTP/1.1", "Host: x", "Connection: close");

    protected static int Status(string raw) => int.Parse(raw.Split(' ')[1]);

    /// <summary>A request answered with no port between: its status and what was written.</summary>
    internal static async Task<Answer> Asked(Server server, string method, string target)
    {
        var answer = new Answer();
        await new global::app.module.webserver.type.request.@this(server, method, target, answer).Start();
        return answer;
    }

    /// <summary>Whether a request makes an app: it takes more than half the bytes an app's birth does, each at its least of
    /// twenty.</summary>
    internal static async Task<bool> MakesAnApp(Server server, string method, string target)
    {
        long born = long.MaxValue, asked = long.MaxValue;
        for (var i = 0; i < 20; i++)
        {
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            var app = server.Make(new Answer());
            born = System.Math.Min(born, System.GC.GetAllocatedBytesForCurrentThread() - before);
            await app.DisposeAsync();

            before = System.GC.GetAllocatedBytesForCurrentThread();
            var answered = new global::app.module.webserver.type.request.@this(server, method, target, new Answer()).Start();
            asked = System.Math.Min(asked, System.GC.GetAllocatedBytesForCurrentThread() - before);
            await answered;
        }
        return asked > born / 2;
    }

    /// <summary>Waits until <paramref name="there"/> holds.</summary>
    protected static async Task Until(System.Func<bool> there, string what)
    {
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (!there())
        {
            if (limit.Elapsed > System.TimeSpan.FromSeconds(40)) throw new System.TimeoutException($"waited 40 seconds for {what}");
            await Task.Delay(20);
        }
    }

    protected bool IsThere(string file) => System.IO.File.Exists(System.IO.Path.Combine(Dir, file));

    /// <summary>Whether a connection to <paramref name="address"/> is taken.</summary>
    protected static async Task<bool> Connects(IPAddress address, int port)
    {
        using var socket = new TcpClient(address.AddressFamily);
        try { await socket.ConnectAsync(address, port).WaitAsync(System.TimeSpan.FromSeconds(5)); return true; }
        catch (System.Exception ex) when (ex is SocketException or System.TimeoutException) { return false; }
    }

    /// <summary>An answer that keeps what it is given.</summary>
    internal sealed class Answer : global::app.module.webserver.type.answer.@this
    {
        private readonly System.IO.MemoryStream _bytes = new();
        public int Status { get; private set; }
        public string? Content { get; private set; }
        public string? Allow { get; private set; }
        public string Text => System.Text.Encoding.UTF8.GetString(_bytes.ToArray());

        protected override Task Open(int status, string? content, string? allow)
        {
            (Status, Content, Allow) = (status, content, allow);
            return Task.CompletedTask;
        }

        protected override async Task Send(System.ReadOnlyMemory<byte> bytes, System.Threading.CancellationToken ct) => await _bytes.WriteAsync(bytes, ct);

        protected override Task Close() => Task.CompletedTask;
    }
}
