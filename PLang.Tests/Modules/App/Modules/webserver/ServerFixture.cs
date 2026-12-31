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
        var goal = await Unheld(name, steps);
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

    /// <summary>The server a step starts on a free port at <paramref name="host"/>, that answers https with
    /// <paramref name="certificate"/>, a made up one when null, from <c>certificate.pem</c> and <c>key.pem</c>.</summary>
    internal async Task<Server> ServeSecure(string[] configure, MadeCertificate? certificate = null, string host = "plang.test")
    {
        certificate ??= new();
        Put("certificate.pem", certificate.Text);
        Put("key.pem", certificate.Key);
        var started = await StartSecure(configure, host: host);
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        return (Server)(await started.Value())!;
    }

    /// <summary>What the step that starts an https server answers.</summary>
    protected async Task<global::app.data.@this> StartSecure(string[] configure, string file = "certificate.pem", string? key = "key.pem",
        string host = "plang.test", int port = 0)
    {
        var name = "Configure" + System.Guid.NewGuid().ToString("N")[..6];
        await Saved(name, configure);
        return await Run($"webserver.start(Host=\"{host}\", Port={port}, Certificate=\"{file}\"{(key == null ? "" : $", Key=\"{key}\"")}, OnStart=goal.call(Name=\"{name}\"))");
    }

    /// <summary>The step that sets the server's setting at <paramref name="path"/>, <paramref name="value"/> as formal has
    /// it.</summary>
    protected static string Setting(string path, string value) => $"variable.set(Name=%!webserver.setting.{path}%, Value={value})";

    /// <summary>A port nobody listens on.</summary>
    protected static int Free()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>A connection to the server's https, and what it showed: its certificate's print, and those of the ones sent
    /// beside it.</summary>
    protected static async Task<(System.Net.Security.SslStream Stream, string Print, string[] Beside)> Secure(int port)
    {
        var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, port);
        var (print, beside) = ("", System.Array.Empty<string>());
        var stream = new System.Net.Security.SslStream(socket.GetStream(), false, (_, certificate, chain, _) =>
        {
            print = certificate!.GetCertHashString();
            beside = chain!.ChainPolicy.ExtraStore.Select(each => each.Thumbprint).Where(each => each != print).ToArray();
            return true;
        });
        using var limit = new System.Threading.CancellationTokenSource(System.TimeSpan.FromSeconds(30));
        await stream.AuthenticateAsClientAsync(new System.Net.Security.SslClientAuthenticationOptions { TargetHost = "plang.test" }, limit.Token);
        return (stream, print, beside);
    }

    /// <summary>All that comes back over https for <paramref name="head"/>, up to the connection's end.</summary>
    protected static async Task<string> RawSecure(Server server, params string[] head)
    {
        var (stream, _, _) = await Secure(server.Port.ToInt32());
        await using (stream) return await Raw(stream, head, wholly: true);
    }

    /// <summary>The first head that comes back from the port <paramref name="port"/>, with nothing more sent.</summary>
    protected static Task<string> RawHead(int port, params string[] head) => Raw(port, head, wholly: false);

    /// <summary>The value of the header <paramref name="name"/> in a raw answer; null when it isn't there, each when it is
    /// there more than once.</summary>
    protected static string? Header(string raw, string name)
    {
        var said = raw.ReplaceLineEndings("\n").Split("\n\n")[0].Split('\n').Skip(1).Where(line => line.StartsWith(name + ":", System.StringComparison.OrdinalIgnoreCase))
            .Select(line => line[(name.Length + 1)..].Trim()).ToList();
        return said.Count == 0 ? null : string.Join(" & ", said);
    }

    /// <summary>All that comes back for <paramref name="head"/>, the lines of a request as they stand, up to the
    /// connection's end.</summary>
    protected static Task<string> Raw(Server server, params string[] head) => Raw(server.Port.ToInt32(), head, wholly: true);

    /// <summary>The first head that comes back for <paramref name="head"/>, with nothing more sent.</summary>
    protected static Task<string> RawHead(Server server, params string[] head) => Raw(server.Port.ToInt32(), head, wholly: false);

    private static async Task<string> Raw(int port, string[] head, bool wholly)
    {
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, port);
        return await Raw(socket.GetStream(), head, wholly);
    }

    private static async Task<string> Raw(System.IO.Stream stream, string[] head, bool wholly)
    {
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
        => Raw(server, $"GET {target} HTTP/1.1", "Host: localhost", "Connection: close");

    protected static int Status(string raw) => int.Parse(raw.Split(' ')[1]);

    /// <summary>A request answered with no port between: its status and what was written. <paramref name="sending"/> runs
    /// before anything of it is sent.</summary>
    internal static async Task<Answer> Asked(Server server, string method, string target, System.IO.Stream? body = null,
        System.Func<Task>? sending = null, string[]? header = null, IPAddress? ip = null, Answer? answer = null)
    {
        answer ??= new Answer(sending);
        await new global::app.module.webserver.type.request.@this(server, new Message(method, target, body, header, ip), answer).Start();
        return answer;
    }

    /// <summary>Whether a request makes an app: it takes more than half the bytes an app's birth does, each at its least of
    /// twenty.</summary>
    internal static async Task<bool> MakesAnApp(Server server, string method, string target, params string[] header)
    {
        long born = long.MaxValue, asked = long.MaxValue;
        for (var i = 0; i < 20; i++)
        {
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            var app = server.Setup.Make(new Answer());
            born = System.Math.Min(born, System.GC.GetAllocatedBytesForCurrentThread() - before);
            await app.DisposeAsync();

            before = System.GC.GetAllocatedBytesForCurrentThread();
            var answered = new global::app.module.webserver.type.request.@this(server, new Message(method, target, header: header.Length == 0 ? null : header), new Answer()).Start();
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

    /// <summary>What the error channel of the test's app gets from here on, which a server's apps report to.</summary>
    protected System.Func<string> Reported()
    {
        var said = new System.IO.MemoryStream();
        var user = App.actor.list.User;
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Error, said,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        return () => System.Text.Encoding.UTF8.GetString(said.ToArray());
    }

    /// <summary>What <paramref name="method"/> for <paramref name="path"/> answers, sent with <paramref name="body"/> and the
    /// <paramref name="header"/> lines (<c>X: y</c>).</summary>
    protected static async Task<(int Status, string Body)> Send(Server server, string method, string path, HttpContent? body = null, params string[] header)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), Url(server, path)) { Content = body };
        foreach (var line in header)
            request.Headers.TryAddWithoutValidation(line.Split(": ")[0], line.Split(": ")[1]);
        using var answer = await Client.SendAsync(request);
        return ((int)answer.StatusCode, await answer.Content.ReadAsStringAsync());
    }

    /// <summary>The step that lets the files at <paramref name="address"/> be asked for, kept by a browser for
    /// <paramref name="cache"/>.</summary>
    protected static string Static(string address, string? cache = null)
        => $"route.static(Path=[\"{address}\"]{(cache == null ? "" : $", Cache=\"{cache}\"")})";

    /// <summary>The file <paramref name="name"/> in the test's folder, holding <paramref name="content"/>: its path.</summary>
    protected string Put(string name, byte[] content)
    {
        var path = System.IO.Path.Combine(Dir, name.TrimStart('/'));
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllBytes(path, content);
        return path;
    }

    protected string Put(string name, string content) => Put(name, System.Text.Encoding.UTF8.GetBytes(content));

    /// <summary>A file of <paramref name="length"/> zeros, which takes no room on the disk.</summary>
    protected string PutBig(string name, long length)
    {
        var path = Put(name, "");
        using var file = System.IO.File.OpenWrite(path);
        file.SetLength(length);
        return path;
    }

    /// <summary>What a request with the <paramref name="header"/> lines (<c>X: y</c>) answers, its body not read yet.</summary>
    protected static async Task<HttpResponseMessage> Ask(Server server, string path, string method = "GET", params string[] header)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), Url(server, path));
        foreach (var line in header) request.Headers.TryAddWithoutValidation(line.Split(": ")[0], line.Split(": ", 2)[1]);
        return await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }

    /// <summary>A header of <paramref name="answer"/>, whichever part of it .NET keeps it in; null when it isn't there.</summary>
    protected static string? Header(HttpResponseMessage answer, string name)
        => answer.Headers.NonValidated.TryGetValues(name, out var own) ? string.Join(", ", own)
            : answer.Content.Headers.NonValidated.TryGetValues(name, out var content) ? string.Join(", ", content) : null;

    /// <summary>How many bytes are allocated, by the server and who asks it, while <paramref name="path"/> is read to its
    /// end, and how many it held.</summary>
    protected static async Task<(long Allocated, long Length)> Read(Server server, string path)
    {
        var buffer = new byte[128 * 1024];
        var before = System.GC.GetTotalAllocatedBytes(precise: true);
        using var answer = await Ask(server, path);
        await using var stream = await answer.Content.ReadAsStreamAsync();
        long length = 0;
        while (await stream.ReadAsync(buffer) is > 0 and var read) length += read;
        return (System.GC.GetTotalAllocatedBytes(precise: true) - before, length);
    }

    /// <summary>The step that runs the goal <paramref name="goal"/> <paramref name="when"/> each request, or each to
    /// <paramref name="pattern"/>.</summary>
    protected static string On(string when, string goal, string? pattern = null)
        => $"on.event(Event=%!webserver.request{(pattern == null ? "" : $"[\"{pattern}\"]")}.on.start%, When={when}, Action=goal.call(Name=\"{goal}\"))";

    /// <summary>Whether <paramref name="body"/> is an error's number and nothing else.</summary>
    protected static bool IsNumber(string body) => body.Length == 12 && body.All(char.IsAsciiHexDigitLower);

    /// <summary>The servers started from here on go by <paramref name="clock"/>.</summary>
    internal void Goes(Clock clock)
    {
        App.Code.Register<global::app.module.webserver.code.IWebserver>(new global::app.module.webserver.code.Kestrel { Name = "clocked", Clock = clock });
        App.Code.SetDefault<global::app.module.webserver.code.IWebserver>("clocked");
    }

    /// <summary>The goal <paramref name="name"/>, on disk, which runs <paramref name="work"/> wherever it is called, in the
    /// caller's context.</summary>
    protected async Task Runs(string name, System.Func<global::app.actor.context.@this, Task> work)
    {
        await Saved(name, "variable.set(Name=%ran%, Value=1)");
        var user = App.actor.list.User;
        await user.@event.Add(new global::app.@event.code.@this(App.type.list["goal"], "start", global::app.@event.When.before, async (item, result, context) =>
        {
            if (item is global::app.goal.@this goal && goal.Name == name) await work(context);
            return result;
        }, user, global::app.@event.code.@this.Always));
    }

    /// <summary>The goal <paramref name="name"/>, on disk, which ends once what is answered is set.</summary>
    protected async Task<TaskCompletionSource> Waits(string name)
    {
        var go = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Runs(name, context => go.Task.WaitAsync(context.CancellationToken));
        return go;
    }

    /// <summary>A clock that goes on by itself, and further when told.</summary>
    internal sealed class Clock : System.TimeProvider
    {
        private long _ahead;

        public void Go(double seconds) => global::System.Threading.Interlocked.Add(ref _ahead, (long)(seconds * global::System.TimeSpan.TicksPerSecond));
        public override long TimestampFrequency => global::System.TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => global::System.DateTime.UtcNow.Ticks + global::System.Threading.Interlocked.Read(ref _ahead);
        public override global::System.DateTimeOffset GetUtcNow() => new(GetTimestamp(), global::System.TimeSpan.Zero);
    }

    /// <summary>A request with no port between, over http, from this machine and for it unless told otherwise, and no body
    /// unless it is given one.</summary>
    internal sealed class Message(string method, string target, System.IO.Stream? body = null, string[]? header = null, IPAddress? ip = null)
        : global::app.module.webserver.type.message.@this
    {
        public override string Method => method;
        public override string Target => target;
        public override global::app.module.webserver.type.header.list.@this Header { get; } = new((header ?? ["Host: localhost"])
            .Select(line => new KeyValuePair<string, string>(line.Split(": ", 2)[0], line.Split(": ", 2)[1])));
        public override long? Length => null;
        public override IPAddress? Ip => ip ?? IPAddress.Loopback;
        public override bool IsSecure => false;
        public override System.IO.Stream Body => body ?? System.IO.Stream.Null;
    }

    /// <summary>An answer that keeps what it is given, each time <paramref name="sending"/> has run; <paramref name="cutting"/>
    /// runs when it is cut off.</summary>
    internal sealed class Answer(System.Func<Task>? sending = null, System.Action? cutting = null) : global::app.module.webserver.type.answer.@this
    {
        private readonly System.IO.MemoryStream _bytes = new();
        private IReadOnlyList<KeyValuePair<string, string>> _header = [];
        public new int Status { get; private set; }
        public string? Content => Of("Content-Type");
        public string? Allow => Of("Allow");
        public string Text => System.Text.Encoding.UTF8.GetString(_bytes.ToArray());

        public string? Of(string name) => _header.Where(each => each.Key == name).Select(each => each.Value).FirstOrDefault();

        protected override Task Open(int status, IReadOnlyList<KeyValuePair<string, string>> header)
        {
            (Status, _header) = (status, header.ToList());
            return Task.CompletedTask;
        }

        protected override async Task Send(System.ReadOnlyMemory<byte> bytes, System.Threading.CancellationToken ct)
        {
            if (sending != null) await sending();
            await _bytes.WriteAsync(bytes, ct);
        }

        /// <summary>Whether whoever asked has left.</summary>
        public bool HasLeft { get; set; }

        protected internal override bool IsGone => HasLeft;

        protected override Task Close() => Task.CompletedTask;

        public bool IsCut { get; private set; }

        protected override void Cut()
        {
            IsCut = true;
            cutting?.Invoke();
        }
    }
}
