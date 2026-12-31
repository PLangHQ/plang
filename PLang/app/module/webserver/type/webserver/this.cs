using app.Attributes;

namespace app.module.webserver.type.webserver;

/// <summary>
/// PLang <c>webserver</c> value — a web server the app started (<c>webserver.start</c>). A step names it by the variable
/// that holds it (<c>to %server%</c>) or by its host (<c>to webserver plang.is</c>).
/// <para>It has an app of its own, made over the actor that started it: its <c>on start</c> goal runs there, which holds
/// its events and settings, and each request's app is made over that one. It lives as one of the starting actor's tasks:
/// the task's cancel is the server's stop, and the app stays up until it has ended.</para>
/// </summary>
[PlangType("webserver")]
public sealed class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>,
    global::app.type.item.IList<@this, list.@this>, global::app.type.item.setting.ISetting<setting.@this>, System.IAsyncDisposable
{
    private readonly global::app.actor.@this _actor;
    private readonly list.@this _list;
    private readonly code.IWebserver _code;
    private readonly listener.@this _listener;
    private readonly certificate.@this? _certificate;

    // cancelled, whatever the server and its requests still run is cut. Never disposed: a request that doesn't end when it
    // is cut still reads it, and it holds no timer
    private readonly System.Threading.CancellationTokenSource _life = new();

    // the requests being answered, and what they started that still runs
    private readonly System.Collections.Concurrent.ConcurrentDictionary<request.@this, System.Threading.Tasks.Task> _running = new();

    private readonly object _gate = new();
    private System.Threading.Tasks.Task? _ending;
    private global::app.task.@this? _task;

    /// <summary>The server <paramref name="actor"/> starts, not yet listening: at <paramref name="host"/>, this machine only
    /// when it is null; on <paramref name="port"/>, when null 443 with a <paramref name="certificate"/>, whose
    /// <paramref name="key"/> stands beside it, and else 8080; <paramref name="code"/> listens for it.</summary>
    internal @this(global::app.type.item.text.@this? host, int? port, global::app.type.item.path.@this? certificate,
        global::app.type.item.path.@this? key, global::app.actor.@this actor, code.IWebserver code) : base(actor.App.type.list[typeof(@this)])
    {
        _actor = actor;
        _code = code;
        _list = Of(actor.Context);
        _certificate = certificate != null && key != null ? new(this, certificate, key, actor) : null;
        Host = host ?? new global::app.type.item.text.@this("localhost", actor.App.type.list[typeof(global::app.type.item.text.@this)]);
        Name = new(Host.ToString());
        App = new global::app.@this(actor.App.filesystem.root, new global::app.origin.server(actor, _life.Token));
        App.property.Add("webserver", new global::app.data.@this("webserver", this, context: App.actor.list.System.Context));
        Request = new(this, App.type.list[typeof(request.pattern.@this)]);
        _listener = Listen(port ?? (certificate != null ? 443 : 8080), _certificate);
    }

    private listener.@this Listen(int port, certificate.@this? certificate) => _code.Listen(this, Host.ToString(), port, certificate);

    /// <summary>A server is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>A server is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>The name it answers for; <c>localhost</c> when it answers this machine only.</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.text.@this Host { get; }

    /// <summary>The port it listens on; with <c>port 0</c> the free one it was given.</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.number.@this Port => _listener.Port;

    /// <summary>Where it answers plain http, only to send whoever asks to its https address (<c>%server.http.port%</c>);
    /// null when it doesn't.</summary>
    [global::app.LlmBuilder, Out] public http.@this? Http { get; private set; }

    /// <summary>The connections it has open, to both its ports.</summary>
    public connection.@this Connection { get; private set; } = new(int.MaxValue);

    /// <summary>Each request it answers, for an event to run on (<c>%!webserver.request.on.start%</c>); in brackets, those to
    /// the addresses a pattern covers (<c>%!webserver.request["/order/**"]%</c>).</summary>
    [global::app.LlmBuilder] public request.pattern.@this Request { get; }

    /// <summary>The name it answers for, which says of one it is asked by whether it is that.</summary>
    internal host.@this Name { get; }

    /// <summary>Whether it answers https. Whether a request came over it is the request's to say.</summary>
    internal bool IsSecure => _certificate != null;

    /// <summary>Whether the file at <paramref name="place"/> is the key of its certificate, or of another server's of the
    /// app.</summary>
    internal bool IsKey(global::app.type.item.path.file.place.@this place) => _list.Items().Append(this).Any(each => each.Holds(place));

    private bool Holds(global::app.type.item.path.file.place.@this key) => _certificate?.IsKey(key, App.filesystem) == true;

    /// <summary>The app its <c>on start</c> goal runs in, whose events and settings are the server's.</summary>
    internal global::app.@this App { get; }

    /// <summary>The addresses it answers.</summary>
    internal route.list.@this Route { get; } = new();

    /// <summary>Whether it has stopped, or is stopping.</summary>
    internal bool HasEnded { get { lock (_gate) return _life.IsCancellationRequested || _ending != null; } }

    /// <summary>Where it answers, by its own name: <c>http://localhost:8080</c>. Never by a name a request gives.</summary>
    internal string Address => new System.UriBuilder(IsSecure ? "https" : "http", Name.Text, _listener.Port)
        .Uri.GetLeftPart(System.UriPartial.Authority);

    // its host as it stands before a port: as the step wrote it, a number of version 6 in [ ]
    private string At => Host.ToString().Contains(':') ? Name.ToString() : Host.ToString();

    public override string ToString() => $"{At}:{_listener.Port}";

    /// <summary>Whether <paramref name="host"/> names it: its host, or its host and port.</summary>
    internal bool IsNamed(string host)
        => new[] { Host.ToString(), At, ToString() }.Contains(host, System.StringComparer.OrdinalIgnoreCase);

    /// <summary>The server <paramref name="context"/> runs for, a goal of its own or one that answers its request; null when
    /// none does.</summary>
    internal static @this? Here(global::app.actor.context.@this context) => context.App.property["webserver"]?.Peek() as @this;

    /// <summary>A server is selected by its host: one that runs, never made from a value.</summary>
    public static bool IsSelected => true;

    /// <summary>The running server a text names by its host. Any other value names none.</summary>
    public static System.Threading.Tasks.ValueTask<global::app.data.@this<@this>?> Select(global::app.type.item.@this key,
        global::app.actor.context.@this asker)
        => new(key is global::app.type.item.text.@this host ? Of(asker).Find(host.ToString(), asker) : null);

    /// <summary>The servers of an app, none yet.</summary>
    public static list.@this List(global::app.@this app) => new(app);

    /// <summary>The servers the asker sees: those of its app; for a goal a server runs, those of the app that started
    /// it.</summary>
    public static list.@this Of(global::app.actor.context.@this context)
        => Here(context)?._list
           ?? ((System.Lazy<list.@this>)context.App.actor.list.System.Context.GetModuleStatic("webserver")
               .GetOrAdd("list", _ => new System.Lazy<list.@this>(() => List(context.App)))!).Value;

    /// <summary>A server passes through; none is made from another value.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this webserver) return webserver;
        data.Fail(new global::app.error.@this(raw is global::app.type.item.text.@this host
                ? $"no web server {host} runs in this app: one is started with `start webserver, host {host}`"
                : $"%{data.Name}% is no running web server: one is started with `start webserver`",
            "WebserverNotFound", 404));
        return null;
    }

    /// <summary>Reads its certificate, in <paramref name="context"/>, runs <paramref name="setup"/>, which sets the server up,
    /// as the user of its app, then opens the port: from then on it runs as a task of the actor that started it, for
    /// <paramref name="goal"/>. What fails is the answer, a setup that stops the server too, and nothing of the server is
    /// left. A plain port that can't be opened is told on the <c>error</c> channel, and the server runs without.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Start(global::app.goal.@this goal,
        System.Func<global::app.actor.context.@this, System.Threading.Tasks.Task<global::app.data.@this>> setup, global::app.actor.context.@this context)
    {
        var started = false;
        try
        {
            if (_certificate != null && await _certificate.Read(context) is { Success: false } unread) return unread;
            var ready = await setup(App.actor.list.User.Context);
            var setting = await App.actor.list.User.Context.Setting.Get<setting.@this>();
            Connection = new(setting.Connection.Concurrent.ToInt32());
            // the task first, so whoever reaches the server through its open port can stop it
            lock (_gate)
            {
                // a goal that stops it is cut with it, so how that goal ended says nothing
                if (_life.IsCancellationRequested)
                    return _actor.Context.Error(new global::app.error.@this($"the web server {this} never started: its `on start` goal stopped it", "WebserverStopped", 409));
                if (!ready.Success || ready.Exits) return ready;
                _task = _actor.Task.Start(goal, Run);
            }
            var opened = await _listener.Open(_actor.Context);
            if (!opened.Success) return opened;
            await Open(setting.Http);
            _list.Hold(this);
            started = true;
            // stopped while a port opened, it closed what was open by then
            if (HasEnded) await Close(new(canceled: true));
            if (_certificate != null) await _certificate.Report();
            return opened;
        }
        finally { if (!started) await DisposeAsync(); }
    }

    // Opens the plain port: the one `setting` says, else 80 beside 443. One that can't be opened stops nothing.
    private async System.Threading.Tasks.Task Open(setting.http.@this setting)
    {
        if (!IsSecure || (setting.Port?.ToInt32() ?? (_listener.Port == 443 ? 80 : null)) is not { } port) return;
        var user = App.actor.list.User;
        // whoever came there would be sent to the name they asked by, and that is never theirs to say
        if (Name.IsAny)
        {
            if (setting.Port != null)
                await user.Channel.Report(user.Context.Error(new global::app.error.@this(
                    $"the plain port {port} isn't opened: {this} has no name to send anybody to. Start the web server with its name as `host`", "NoName", 400)));
            return;
        }
        var http = new http.@this(Listen(port, null), App.type.list[typeof(http.@this)]);
        var opened = await http.Open(user.Context);
        if (opened.Success) Http = http;
        else await user.Channel.Report(opened);
    }

    private System.Threading.Tasks.Task Close(System.Threading.CancellationToken cut)
        => System.Threading.Tasks.Task.WhenAll(_listener.Close(cut), Http?.Close(cut) ?? System.Threading.Tasks.Task.CompletedTask);

    // The server's run: until it is told to stop, then as long as what runs gets to finish.
    private async System.Threading.Tasks.Task<global::app.data.@this> Run(System.Threading.CancellationToken stop)
    {
        var stopped = new System.Threading.Tasks.TaskCompletionSource(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        using var told = stop.Register(() => stopped.TrySetResult());
        using var cut = _life.Token.Register(() => stopped.TrySetResult());
        await stopped.Task;
        await End();
        return _actor.Context.Ok();
    }

    /// <summary>Stops it: nothing new is taken, and what runs gets to finish, for as long as its setting
    /// <c>stop.wait</c> says. Answers when it has ended; asked by a goal the server runs, at once, since that goal is among
    /// what is waited for. One that doesn't run yet, asked by the goal that sets it up, never does.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Stop(global::app.actor.context.@this asker)
    {
        lock (_gate)
            if (_task == null) { _ = _life.CancelAsync(); return asker.Ok(); }
        _ = End();
        var task = _task;
        await task.Cancel();
        if (!ReferenceEquals(Here(asker), this)) await task.Done;
        return asker.Ok();
    }

    /// <summary>Ends it now: what it runs is cut.</summary>
    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await _life.CancelAsync();
        await End();
    }

    private System.Threading.Tasks.Task End()
    {
        lock (_gate) return _ending ??= System.Threading.Tasks.Task.Run(Ending);
    }

    private async System.Threading.Tasks.Task Ending()
    {
        _list.Release(this);
        using var cut = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(_life.Token);
        if (!cut.IsCancellationRequested) cut.CancelAfter(await Wait());
        await Close(cut.Token);
        try { await Running().WaitAsync(cut.Token); }
        catch (System.OperationCanceledException) { }
        await _life.CancelAsync();
        // what is cut ends by itself; what doesn't is not waited for
        try { await Running().WaitAsync(System.TimeSpan.FromSeconds(5)); }
        catch (System.TimeoutException) { }
        await App.DisposeAsync();
    }

    private System.Threading.Tasks.Task Running() => System.Threading.Tasks.Task.WhenAll(_running.Values);

    // how long what runs gets, as a timer takes it
    private async System.Threading.Tasks.Task<System.TimeSpan> Wait()
    {
        var wait = (await App.actor.list.User.Context.Setting.Get<setting.@this>()).Stop.Wait.Value;
        return System.TimeSpan.FromMilliseconds(System.Math.Clamp(wait.TotalMilliseconds, 0, int.MaxValue));
    }

    /// <summary>Answers the request <paramref name="message"/> is, through <paramref name="answer"/>. Ends with the answer;
    /// nothing is thrown.</summary>
    public System.Threading.Tasks.Task Answer(message.@this message, answer.@this answer)
    {
        var request = new request.@this(this, message, answer);
        var run = _running[request] = request.Start();
        _ = run.ContinueWith(_ => _running.TryRemove(request, out var _), System.Threading.Tasks.TaskScheduler.Default);
        return request.Answered;
    }

    /// <summary>The app one request runs in, made over this server's: its user the caller, nobody while no signature is
    /// taken, its output <paramref name="answer"/>.</summary>
    internal global::app.@this Make(answer.@this answer)
    {
        var app = new global::app.@this(App.filesystem.root, new global::app.origin.request(App.actor.list.User, _life.Token,
            new global::app.actor.role.user(), answer, _actor.App));
        app.property.Add("webserver", new global::app.data.@this("webserver", this, context: app.actor.list.System.Context));
        return app;
    }
}
