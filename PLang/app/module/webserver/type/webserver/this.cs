using app.Attributes;

namespace app.module.webserver.type.webserver;

/// <summary>
/// PLang <c>webserver</c> value — a web server the app started (<c>webserver.start</c>). A step names it by the variable
/// that holds it (<c>to %server%</c>) or by its host (<c>to webserver plang.is</c>).
/// <para>Its <c>on start</c> goal runs in an app of its own, made over the actor that started the server, which holds the
/// server's events and settings, and each request's app is made over that one (<see cref="setup.@this"/>). The goal runs
/// again when it has changed. The server lives as one of the starting actor's tasks: the task's cancel is the server's stop,
/// and the app stays up until it has ended.</para>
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

    // how long what the setup's goals were is taken for the requests that come
    private static readonly System.TimeSpan Second = System.TimeSpan.FromSeconds(1);

    private readonly object _gate = new();
    private System.Threading.Tasks.Task? _ending;
    private global::app.task.@this? _task;

    // the call of its `on start` goal, the goal whose step wrote it, and a context with what the step's variables were then:
    // each run of it is given the same. Null when it has none, or none has run
    private global::app.goal.step.action.@this? _call;
    private global::app.goal.@this? _caller;
    private global::app.actor.context.@this? _given;

    // what the server is set up as, by the last run of the goal that went well
    private volatile setup.@this _setup;

    // when the setup's goals were last asked about, on the server's clock, never yet to come while they are; and the asking
    private long _asked = long.MaxValue;
    private System.Threading.Tasks.Task _asking = System.Threading.Tasks.Task.CompletedTask;

    // its settings as they stood when its ports opened
    private setting.@this? _opened;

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
        Route = new(this);
        Metric = new(Clock, Types[typeof(metric.@this)]);
        _setup = new(this, actor, _life.Token);
        Request = new(this, Types[typeof(request.pattern.@this)]);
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

    /// <summary>The addresses it answers, each asked for in brackets as the step that added it wrote it
    /// (<c>%!webserver.route["/order"]%</c>): those of its setup, and those added once it ran, which it holds here and which
    /// stay whatever setup comes.</summary>
    [global::app.LlmBuilder] public route.list.@this Route { get; }

    /// <summary>What it has counted of the requests its goals answered: how many, how many went wrong, how long they took
    /// (<c>%!webserver.metric.hour.p95%</c>). A file is counted by its route alone.</summary>
    [global::app.LlmBuilder] public metric.@this Metric { get; }

    /// <summary>The types what it holds is made of: those of the app that started it, which lives as long as it.</summary>
    internal global::app.type.list.@this Types => Type.Types!;

    /// <summary>The turns it gives those who run a goal, whatever setup they came to.</summary>
    internal turn.list.@this Turn { get; } = new();

    /// <summary>Cancelled, whatever it and its requests still run is cut.</summary>
    internal System.Threading.CancellationToken Life => _life.Token;

    /// <summary>The clock it goes by.</summary>
    internal System.TimeProvider Clock => _code.Clock;

    /// <summary>The name it answers for, which says of one it is asked by whether it is that.</summary>
    internal host.@this Name { get; }

    /// <summary>Whether it answers https. Whether a request came over it is the request's to say.</summary>
    internal bool IsSecure => _certificate != null;

    /// <summary>Whether the file at <paramref name="place"/> is the key of its certificate, or of another server's of the
    /// app.</summary>
    internal bool IsKey(global::app.type.item.path.file.place.@this place) => _list.Items().Append(this).Any(each => each.Holds(place));

    private bool Holds(global::app.type.item.path.file.place.@this key) => _certificate?.IsKey(key, App.filesystem) == true;

    /// <summary>What it is set up as now. A request asks the one it came to, never this.</summary>
    internal setup.@this Setup => _setup;

    /// <summary>The app its <c>on start</c> goal ran in, whose events and settings are the server's now.</summary>
    internal global::app.@this App => _setup.App;

    /// <summary>What it is set up as now, held for the request that comes, until that lets it go. When the goals that ran in
    /// it were last asked about a second ago or more, they are asked now, beside it.</summary>
    internal setup.@this Take()
    {
        Ask();
        while (true)
            if (_setup is var setup && setup.Hold()) return setup;
    }

    /// <summary>The routes whose address covers <paramref name="path"/>, for a request that came to
    /// <paramref name="setup"/>: those it added, and those added once the server ran, which answer first.</summary>
    internal IReadOnlyList<(route.@this Route, IReadOnlyList<global::app.data.@this> Given)> Covering(path.@this path, setup.@this setup)
        => Route.At(path, setup.Route, setup.App.actor.list.User.Context);

    /// <summary>Adds <paramref name="route"/>, for a goal in <paramref name="context"/>: to the setup it runs in, or to the
    /// running server, where it stays whatever setup comes.</summary>
    internal void Add(route.@this route, global::app.actor.context.@this context)
    {
        if (Within(context) is { } setup) setup.Route.Add(route);
        else Route.Add(route, _setup.Route);
    }

    /// <summary>Takes the routes at <paramref name="address"/> out, for a goal in <paramref name="context"/>, of the setup it
    /// runs in, or of the running server, whichever added them; false when there is none. One the <c>on start</c> goal adds
    /// is back when that runs again.</summary>
    internal bool Remove(global::app.module.route.type.address.segment.list.@this address, global::app.actor.context.@this context)
        => Within(context) is { } setup ? setup.Route.Remove(address) : Route.Remove(address) | _setup.Route.Remove(address);

    // The setup of this server `context` runs in; null when it runs in none.
    private setup.@this? Within(global::app.actor.context.@this context)
        => setup.@this.Here(context) is { } within && ReferenceEquals(within.Webserver, this) ? within : null;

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

    /// <summary>Reads its certificate, in <paramref name="context"/>, runs the goal <paramref name="call"/> calls, which sets
    /// the server up, as the user of its app (none when it is null), then opens the port: from then on it runs as a task of
    /// the actor that started it, for <paramref name="goal"/>, whose step starts it. What fails is the answer, a setup that
    /// stops the server too, and nothing of the server is left. A plain port that can't be opened is told on the
    /// <c>error</c> channel, and the server runs without.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Start(global::app.goal.@this goal,
        global::app.goal.step.action.@this? call, global::app.actor.context.@this context)
    {
        var started = false;
        try
        {
            if (_certificate != null && await _certificate.Read(context) is { Success: false } unread) return unread;
            var ready = context.Ok();
            if (call != null)
            {
                (_call, _caller) = (call, goal);
                if (await Give(call, context) is { Success: false } ungiven) return ungiven;
                ready = await _setup.Start(call, _given!, goal);
            }
            var setting = _opened = await App.actor.list.User.Context.Setting.Get<setting.@this>();
            Connection = new(setting.Connection.Concurrent.ToInt32());
            Turn.Limit = setting.Request.Concurrent.ToInt32();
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
            if (call != null) System.Threading.Volatile.Write(ref _asked, Clock.GetTimestamp());
            // stopped while a port opened, it closed what was open by then
            if (HasEnded) await Close(new(canceled: true));
            if (_certificate != null) await _certificate.Report();
            return opened;
        }
        finally { if (!started) await DisposeAsync(); }
    }

    // Keeps what `call` reads as it is in `context` now, in a context of the server's own: a value never changes, so each
    // run is given what the first was, whatever the variables hold by then.
    private async System.Threading.Tasks.Task<global::app.data.@this> Give(global::app.goal.step.action.@this call, global::app.actor.context.@this context)
    {
        _given = new(_actor.App, _actor, parentToken: _life.Token, filesystem: context.Filesystem);
        var variables = call.Variable(context).ToList();
        foreach (var name in variables.Concat(variables.SelectMany(variable => variable.Code.Items().SelectMany(hop => hop.Inside)))
                     .Select(variable => variable.Code.Root.Name).Where(name => !name.StartsWith('!')).Distinct(System.StringComparer.OrdinalIgnoreCase))
        {
            var value = await context.Variable.Get(name);
            if (value.IsInitialized && await _given.Variable.Set(name, value) is { Success: false } refused) return refused;
        }
        return context.Ok();
    }

    // Asks whether a goal that ran in the setup has changed, beside what asks: at most once a second, one at a time.
    private void Ask()
    {
        var asked = System.Threading.Volatile.Read(ref _asked);
        if (Clock.GetElapsedTime(asked) < Second
            || System.Threading.Interlocked.CompareExchange(ref _asked, long.MaxValue, asked) != asked) return;
        lock (_gate)
        {
            if (_ending != null) return;
            // none of what the request that asks runs in goes with it
            using (System.Threading.ExecutionContext.SuppressFlow()) _asking = System.Threading.Tasks.Task.Run(Renew);
        }
    }

    // Runs the `on start` goal again when it changed, beside the setup there is, and puts the new one in its place at once:
    // whoever comes gets one or the other, whole. One that fails is told, and the one before stays.
    private async System.Threading.Tasks.Task Renew()
    {
        var user = App.actor.list.User;
        try
        {
            if (!await _setup.IsChanged()) return;
            var next = new setup.@this(this, _actor, _life.Token);
            var isTaken = false;
            try
            {
                var ready = _setup.Unread is { } unread ? user.Context.Error(unread) : await next.Start(_call!, _given!, await Caller());
                // one that asks something has nobody to answer it
                if (ready is { Success: true, Exits: true }) ready = user.Context.Error(new global::app.error.@this(
                    "it asks something, and nobody is there to answer once the server runs", "NobodyToAnswer", 400));
                if (HasEnded) return;
                if (!ready.Success)
                {
                    _setup.Stay(next);
                    await user.Channel.Report(user.Context.Error(new global::app.error.@this(
                        $"what sets {this} up changed, and it can't be taken, so the server stays as it was: {ready.Error!.Message}",
                        "SetupNotRenewed", 500) { list = [ready.Error] }));
                    return;
                }
                var setting = await next.App.actor.list.User.Context.Setting.Get<setting.@this>();
                await Report(next, setting);
                var before = _setup;
                next.Route.Follow(before.Route);
                lock (_gate)
                    if (_ending == null) (_setup, isTaken) = (next, true);
                if (!isTaken) return;
                Turn.Limit = setting.Request.Concurrent.ToInt32();
                await before.Release();
            }
            finally { if (!isTaken) await next.Release(); }
        }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            await user.Channel.Report(user.Context.Error(global::app.error.@this.FromException(ex)));
        }
        finally { System.Threading.Volatile.Write(ref _asked, Clock.GetTimestamp()); }
    }

    // The goal whose step started the server, as its file has it now; as it was when that can't be read, or has none of the
    // name.
    private async System.Threading.Tasks.Task<global::app.goal.@this> Caller()
    {
        var root = _caller!;
        while (root.Parent is { } parent) root = parent;
        if (root.Path is not { } path || (await _actor.App.goal.list.Load(path)) is not { Success: true } loaded
            || loaded.Peek() is not global::app.goal.@this now) return _caller!;
        return now.Child.Items().Prepend(now).FirstOrDefault(goal => string.Equals(goal.Name, _caller!.Name, System.StringComparison.OrdinalIgnoreCase)) ?? _caller!;
    }

    // Tells what of `setting`, those `next` sets, was read as the ports opened, and is another now than it was then.
    private async System.Threading.Tasks.Task Report(setup.@this next, setting.@this setting)
    {
        var user = next.App.actor.list.User;
        if (IsSecure && setting.Http.Port?.ToInt32() != _opened!.Http.Port?.ToInt32()) await Say("http.port", setting.Http.Port);
        if (setting.Connection.Concurrent.ToInt32() != _opened!.Connection.Concurrent.ToInt32()) await Say("connection.concurrent", setting.Connection.Concurrent);

        System.Threading.Tasks.Task Say(string name, global::app.type.item.number.@this? value)
            => user.Channel.Report(user.Context.Error(new global::app.error.@this(
                $"the setting webserver.{name} of {this} is {value?.ToString() ?? "not set"} now, and it takes a restart: the server reads it as it starts", "RestartNeeded", 409)));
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
        // who waits for a turn has begun nothing: they are told now, and only what runs is waited for
        Turn.Close();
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

    private System.Threading.Tasks.Task Running() => System.Threading.Tasks.Task.WhenAll(_running.Values.Append(_asking));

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
}
