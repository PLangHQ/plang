using app.Attributes;

namespace app.module.webserver.type.request;

/// <summary>
/// One request to a web server, from what came in to its answer's end — what <c>before request</c> and <c>after request</c>
/// run for (<c>%!event!item%</c>). Its path is made, its route picked, and the route answers it; what no route takes is
/// refused before anything of an app is made. It may send so much and take so long, both the server's setting or the
/// route's own. A visitor is told what a step threw for them, and of any other error a number, under which the app's
/// <c>error</c> channel has it whole.
/// </summary>
[PlangType("webserver.request")]
public sealed partial class @this : global::app.type.item.@this, global::app.type.item.ICreate<@this>
{
    /// <summary>A web server makes one: no step names it as a type.</summary>
    public static bool Internal => true;

    // how long what is cut gets to end by itself, before it is waited for no more
    private static readonly System.TimeSpan Grace = System.TimeSpan.FromSeconds(5);

    private readonly answer.@this _answer;
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly System.Threading.Tasks.TaskCompletionSource _answered = new(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);

    // who asks, settled before anything else is
    private ip.@this _ip = null!;

    // what it may send and how long it may take, once its route is known
    private global::app.type.item.size.@this _size = null!;
    private System.TimeSpan _timeout;

    // how much of what it sends is read before it waits for its turn, and how long it waits
    private global::app.type.item.size.@this _ahead = null!;
    private System.TimeSpan _wait;

    // its time, its turn, and its place among those whose body is still arriving; null when it makes no app
    private time.@this? _time;
    private turn.@this? _turn;
    private turn.@this? _place;

    // the route that let it in, until it is counted there; and when a file that takes its visitor's time began to go out
    private route.@this? _route;
    private System.TimeSpan? _sent;

    /// <summary>The request <paramref name="message"/> is, made to <paramref name="webserver"/> and answered through
    /// <paramref name="answer"/>.</summary>
    internal @this(webserver.@this webserver, message.@this message, answer.@this answer) : this(webserver.Take(), message, answer) { }

    private @this(setup.@this setup, message.@this message, answer.@this answer) : base(setup.App.type.list[typeof(@this)])
    {
        (Setup, Message, _answer) = (setup, message, answer);
        Method = message.Method;
    }

    /// <summary>A request is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>A request is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>The server it came to.</summary>
    internal webserver.@this Webserver => Setup.Webserver;

    /// <summary>What the server was set up as when it came: its events, its settings and its app are that one's to the end,
    /// however long it takes and whatever the server is set up as by then.</summary>
    internal setup.@this Setup { get; }

    /// <summary>What the visitor sent, as it came.</summary>
    internal message.@this Message { get; }

    /// <summary>Whether it came through a proxy the app named, whose word on who asks is taken.</summary>
    internal bool IsProxied => _ip.Proxy != null;

    /// <summary>Whether the visitor asked over https: the server's own, or that of a proxy the app named, as it
    /// says.</summary>
    internal bool IsSecure { get; private set; }

    /// <summary>The address it asked for; null for one that is no path, which nothing of the app's sees.</summary>
    [global::app.LlmBuilder, Out] public path.@this? Path { get; private set; }

    /// <summary>The method it asked by.</summary>
    [global::app.LlmBuilder, Out] public string Method { get; }

    /// <summary>The status its answer goes with, as it stands.</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.status.@this Status => _answer.Status;

    /// <summary>How long it took to answer; so far, while it is being answered.</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.duration.@this Duration => _clock.Elapsed;

    public override string ToString() => $"{Method} {Path}";

    /// <summary>The end of its answer. What its goal started on its own may run on.</summary>
    internal System.Threading.Tasks.Task Answered => _answered.Task;

    /// <summary>A request passes through; none is made from another value: it is what came in.</summary>
    public static @this? Create(object? raw, global::app.type.@this? type, global::app.data.@this data)
    {
        if (raw is @this request) return request;
        data.Fail(new global::app.error.@this($"%{data.Name}% is no request a web server answers", "CreateItemDeclined", 400));
        return null;
    }

    /// <summary>The request <paramref name="context"/> answers, handed to <paramref name="then"/>; refused when it answers
    /// none.</summary>
    internal static System.Threading.Tasks.Task<global::app.data.@this> Use(global::app.actor.context.@this context,
        System.Func<@this, System.Threading.Tasks.Task<global::app.data.@this>> then)
        => context.App.property["request"]?.Peek() is @this request ? then(request)
            : System.Threading.Tasks.Task.FromResult(context.Error(new global::app.error.@this(
                "no request is being answered here: a status, a header, a cookie and a redirect are said in a goal a route runs", "NoRequest", 400)));

    /// <summary>Says its answer's status and headers, before anything is written out.</summary>
    internal System.Threading.Tasks.Task<global::app.data.@this> Head(int? status, IReadOnlyList<KeyValuePair<string, string>> header,
        global::app.actor.context.@this context) => _answer.Head(status, header, context);

    /// <summary>Answers it by sending the visitor to <paramref name="location"/>: from then on nothing can be written to it,
    /// and no goal of it starts.</summary>
    internal System.Threading.Tasks.Task<global::app.data.@this> Redirect(string location, global::app.actor.context.@this context)
        => _answer.Redirect(302, location, context);

    /// <summary>Whether a step bound an event to an address that covers it (<c>before request to /video/**</c>). One bound to
    /// each request there is names none.</summary>
    internal async System.Threading.Tasks.Task<bool> IsNamed()
    {
        var user = Setup.App.actor.list.User;
        await user.@event.Loaded(user.Context.CancellationToken);
        return user.@event.Items().Any(each => each.Item is pattern.@this { IsNamed: true } pattern && pattern.Has(this));
    }

    /// <summary>Sends its answer <paramref name="file"/>, in <paramref name="context"/>; or answers why it can't be sent. The
    /// request's time stands still while one that isn't timed is sent, and goes on with what was left for what its events
    /// started; its turn is another's meanwhile.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Send(file.@this file, global::app.actor.context.@this context)
    {
        // before the answer is held: what the gate asks may write to it too
        var found = await file.Found();
        if (!found.Success) return found;
        if (!file.IsTimed)
        {
            _sent = _clock.Elapsed;
            _turn?.Give();
        }
        using var still = file.IsTimed ? null : _time?.Stand();
        return await _answer.Send(file, context, context.CancellationToken);
    }

    /// <summary>Answers that there is nothing at its address, and says no more.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Absent(global::app.actor.context.@this context)
    {
        await _answer.End(404);
        return context.Ok();
    }

    /// <summary>Answers it, and ends when all it started has. Whatever goes wrong is told here: nothing is thrown.</summary>
    internal async System.Threading.Tasks.Task Start()
    {
        try { await Respond(); }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            var user = Setup.App.actor.list.User;
            var error = global::app.error.@this.FromException(ex);
            await End(() => _answer.End(500, error.Id));
            Count(500);
            await user.Channel.Report(user.Context.Error(error));
        }
        finally
        {
            _answered.TrySetResult();
            await Setup.Release();
        }
    }

    private async System.Threading.Tasks.Task Respond()
    {
        var user = Setup.App.actor.list.User;
        var context = user.Context;
        var types = Setup.App.type.list;
        var setting = await context.Setting.Get<setting.@this>();
        _ip = new(Message, setting.Proxy, types[typeof(ip.@this)]);
        IsSecure = Message.IsSecure || IsProxied
            && string.Equals(Message.Header["X-Forwarded-Proto"].LastOrDefault()?.Split(',')[^1].Trim(), "https", System.StringComparison.OrdinalIgnoreCase);
        // the port that isn't https only sends to the one that is
        var isPlain = Webserver.IsSecure && !Message.IsSecure;
        // a browser that hears it asks by https on every port of the name: on this machine those are the developer's others,
        // unless a proxy stands there for somebody else
        if (IsSecure && !isPlain && (IsProxied || !Webserver.Name.IsLocal)) _answer.Header.Add("Strict-Transport-Security", "max-age=2592000");
        // whoever is sent on has nothing more to ask there
        if (isPlain) _answer.Header.Add("Connection", "close");
        var origin = new origin.@this(this, setting.Origin);
        // what a page may read is another answer for each website, for whoever keeps it on the way
        if (!await setting.Origin.IsEmpty(context)) _answer.Header.Add("Vary", "Origin");
        if (origin.IsNamed)
        {
            _answer.Header.Add("Access-Control-Allow-Origin", origin.ToString());
            _answer.Header.Add("Access-Control-Allow-Credentials", "true");
        }

        // a proxy the app named may ask by any name
        var name = IsProxied ? host.Fit.same : Webserver.Name.Of(Message.Host);
        if (name == host.Fit.other) { await End(421); return; }
        try { Path = new path.@this(Message.Target, Webserver.Address, types[typeof(path.@this)]); }
        catch (global::app.error.AppException) { await End(400); return; }
        if (isPlain || name == host.Fit.www)
        {
            // where it is sent is the server's to say, but for the path and the query, which go as they came
            await End(async () =>
            {
                if (!(await _answer.Redirect(308, Webserver.Address + Message.Target, context)).Success) await _answer.End(400);
            });
            return;
        }

        var routes = Webserver.Covering(Path, Setup);
        if (routes.Count == 0) { await End(404); return; }
        var methods = string.Join(", ", routes.Select(each => each.Route.Method.ToString())
            .SelectMany(method => method == "GET" ? new[] { "GET", "HEAD" } : [method]).Distinct());
        // the browser asks before it lets the page send: what the address takes, and any header the page wants to send
        if (Method == "OPTIONS" && origin.IsNamed && Message.Header["Access-Control-Request-Method"].Any())
        {
            _answer.Header.Add("Access-Control-Allow-Methods", methods);
            var header = Message.Header["Access-Control-Request-Headers"].SelectMany(each => each.Split(','))
                .Select(each => each.Trim()).Where(each => new answer.name.@this(each).IsAllowed).ToList();
            if (header.Count > 0) _answer.Header.Add("Access-Control-Allow-Headers", string.Join(", ", header));
            await End(204);
            return;
        }
        var (route, given) = routes.FirstOrDefault(each => each.Route.Takes(Method));
        if (route == null) { await End(405, methods); return; }
        // the visitor's browser sends their cookies along with what another website's page sends
        if (origin.IsAnother && Method is not ("GET" or "HEAD" or "OPTIONS"))
        {
            await End(403);
            await user.Channel.Report(context.Error(new global::app.error.@this(
                $"{this} was refused: a page of the website {origin} sent it. One whose pages may is named in `set %!webserver.setting.origin%`", "OriginRefused", 403)));
            return;
        }
        // what writes is signed, so it is known who asks: nobody's signature is taken yet
        if (Method is not ("GET" or "HEAD") && !route.Unsigned.IsTruthy()) { await End(401); return; }

        _size = route.Size ?? setting.Request.Size;
        _timeout = Timer(route.Timeout ?? setting.Request.Timeout);
        (_ahead, _wait) = (setting.Request.Size, Timer(setting.Request.Wait));
        if (Message.Length > _size.Value) { await End(413); return; }
        _route = route;
        await route.Start(this, given);

        // as a timer takes it
        static System.TimeSpan Timer(global::app.type.item.duration.@this duration)
            => System.TimeSpan.FromMilliseconds(System.Math.Clamp(duration.Value.TotalMilliseconds, 0, int.MaxValue));
    }

    // Counts it with its route, once, as answered with `status`: how long it took to answer, and a file to begin to be sent,
    // since the rest is the visitor's line.
    private void Count(int status)
    {
        _route?.Count(_sent ?? _clock.Elapsed, status >= 500);
        _route = null;
    }

    // The status `result` is answered with.
    private int Of(global::app.data.@this result) => result.Success ? _answer.Status : Code(result.Error!);

    // The answer to what no goal of the app's is asked about: its status alone, and what every head says.
    private System.Threading.Tasks.Task End(int status, string? allow = null) => End(() => _answer.End(status, allow: allow));

    /// <summary>Answers with <paramref name="work"/>, which runs nothing of the app's: no app is made for it.</summary>
    internal async System.Threading.Tasks.Task Run(System.Func<System.Threading.Tasks.Task<global::app.data.@this>> work)
    {
        var user = Setup.App.actor.list.User;
        var result = await Answer(work, user.Context);
        await End(() => result.Success ? _answer.End() : _answer.End(Code(result.Error!), Told(result.Error!)));
        Count(Of(result));
        if (!result.Success) await user.Channel.Report(result);
    }

    /// <summary>Runs <paramref name="work"/> as the caller, in an app made for this request, its address's values
    /// <paramref name="given"/> its variables, and answers with it. What runs before a request runs once those are set, so
    /// what it sets stands; what runs after one runs when the answer has ended. It all has the request's time, which holds
    /// what the visitor sends and what the work started on its own too; the app goes when that has ended. It has a turn for as
    /// long as the app is there; when none comes in time nothing runs, and the visitor is told to come again.</summary>
    internal async System.Threading.Tasks.Task Run(IReadOnlyList<global::app.data.@this> given,
        System.Func<global::app.actor.context.@this, System.Threading.Tasks.Task<global::app.data.@this>> work)
    {
        var life = Webserver.Life;
        using var time = _time = new time.@this(_timeout, life);
        // whoever sends slowly keeps nobody waiting: what is sent is here before a turn is taken
        if (await Refused(time.Token) is { } status) { await End(status); return; }
        using var place = _place = new turn.@this(Webserver.Upload);
        using var turn = _turn = new turn.@this(Webserver.Turn);
        // what is still arriving holds its turn for as long as the visitor likes, so only some may: it has a place among
        // those before its turn, and waits for both no longer than for one
        var waited = _clock.Elapsed;
        if (!_body.HasEnded && !await place.Take(_wait, time.Token)
            || !await turn.Take(Left(), time.Token)) { await Late(); return; }
        // nothing begins for a visitor who left while they waited
        if (_answer.IsGone) { await End(503); return; }

        await using var app = Setup.Make(_answer);
        var context = app.actor.list.User.Context;
        app.property.Add("request", new global::app.data.@this("request", this, context: app.actor.list.System.Context));
        Give(app.actor.list.User);

        var timeout = new System.Threading.Tasks.TaskCompletionSource(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = time.Token.Register(() => { Cut(app); timeout.TrySetResult(); });
        context.PushCancellation(time.Source);

        // on a thread of its own, so the time is held whatever the goal does with the one it is on
        var running = System.Threading.Tasks.Task.Run(() => Answer(given, work, context));
        // one that its time cut ends at once, and may be seen to before the time is: it is late as it ends
        var isLate = running.ContinueWith(_ => time.Source.IsCancellationRequested, System.Threading.CancellationToken.None,
            System.Threading.Tasks.TaskContinuationOptions.ExecuteSynchronously, System.Threading.Tasks.TaskScheduler.Default);
        global::app.data.@this result;
        if (await System.Threading.Tasks.Task.WhenAny(isLate, timeout.Task) == isLate && !await isLate || life.IsCancellationRequested)
        {
            result = await running;
            await End(() => result.Success ? _answer.End() : _answer.End(Code(result.Error!), Told(result.Error!)));
            Count(Of(result));
        }
        else
        {
            result = context.Error(new global::app.error.@this(
                $"{this} took longer than the {_timeout.TotalSeconds:0.###}s it may", "RequestTimeout", 503));
            await End(() => _answer.Cut(503, result.Error!.Id));
            Count(503);
        }
        if (!result.Success) await context.Actor!.Channel.Report(result);
        // a goal that doesn't end when it is cut has its context still: nothing else runs in it
        if (!await Ends(running)) return;
        context.PopCancellation();

        var on = await context.Actor!.@event.On(this, life);
        if (on.after.Count == 0) { await Settle(app, time.Token); return; }
        // one that sent a file gave its turn back; what runs now runs, though the server is closing
        await turn.Take(System.Threading.Timeout.InfiniteTimeSpan, life);
        using var after = new time.@this(_timeout, life);
        context.PushCancellation(after.Source);
        var answer = await Answer(() => on.after.Start(this, result, context).AsTask(), context);
        if (!answer.Success && !ReferenceEquals(answer.Error, result.Error)) await context.Actor.Channel.Report(answer);
        await Settle(app, after.Token);

        // what is left of the wait
        System.TimeSpan Left() => _wait - (_clock.Elapsed - waited) is { Ticks: > 0 } left ? left : System.TimeSpan.Zero;
    }

    // Tells the visitor to come again, and the app that its turns were all taken; that the server stops is no trouble of the
    // app's. One who has left is told nothing, and counted nowhere.
    private async System.Threading.Tasks.Task Late()
    {
        if (_answer.IsGone) { await End(503); return; }
        var user = Setup.App.actor.list.User;
        var result = user.Context.Error(new global::app.error.@this(
            $"{this} got no turn within {_wait.TotalSeconds:0.###}s: the server runs as many at once as webserver.setting.request.concurrent says",
            "RequestWaited", 503));
        _answer.Header.Add("Retry-After", "1");
        await End(() => _answer.End(503, result.Error!.Id));
        Count(503);
        if (!Webserver.HasEnded) await user.Channel.Report(result);
    }

    // What the request's goal answers: its address's values set, what runs before it run, then the work, unless one of those
    // stopped it, answered the request itself, or ended with a status that says it is refused (400 or more): then those
    // after it don't start either, and the answer goes as it was said. A redirect's return, out of every goal, ends here.
    private System.Threading.Tasks.Task<global::app.data.@this> Answer(IReadOnlyList<global::app.data.@this> given,
        System.Func<global::app.actor.context.@this, System.Threading.Tasks.Task<global::app.data.@this>> work, global::app.actor.context.@this context)
        => Answer(async () =>
        {
            foreach (var value in given)
                if (await context.Variable.Set(value.Name, value.Peek()) is { Success: false } refused) return refused;
            var on = await context.Actor!.@event.On(this, context.CancellationToken);
            global::app.data.@this? result = null;
            var isStopped = false;
            // each by itself, since what one says of the answer decides whether the next starts
            foreach (var @event in on.before)
            {
                result = await new global::app.@event.on.before(on.before.on) { @event }.Start(this, context);
                isStopped = result is { Success: false } or { Handled: true } || _answer.HasEnded || _answer.Status >= 400;
                if (isStopped) break;
            }
            if (!isStopped) result = await work(context);
            return result is { Success: false } || !_answer.HasEnded ? result ?? context.Ok() : context.Ok();
        }, context);

    // What `work` answers, whatever it throws its failure. A question left waiting has nobody to answer it.
    private async System.Threading.Tasks.Task<global::app.data.@this> Answer(
        System.Func<System.Threading.Tasks.Task<global::app.data.@this>> work, global::app.actor.context.@this context)
    {
        try
        {
            return await work() is var result && result is { Success: true, Exits: true, Handled: false }
                ? context.Error(new global::app.error.@this("a request can't wait for an answer yet: `ask` on the web isn't built", "NotBuiltYet", 501))
                : result;
        }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            return context.Error(global::app.error.@this.FromException(ex));
        }
    }

    // Whether what is `running` ends, now or soon after it was cut.
    private async System.Threading.Tasks.Task<bool> Ends(System.Threading.Tasks.Task running)
    {
        try { await running.WaitAsync(Grace); return true; }
        catch (System.TimeoutException) { return false; }
    }

    // Waits for all the work started on its own, until `time` is up: then it is cut.
    private async System.Threading.Tasks.Task Settle(global::app.@this app, System.Threading.CancellationToken time)
    {
        var settling = app.Settle();
        try { await settling.WaitAsync(time); }
        catch (System.OperationCanceledException) { Cut(app); await Ends(settling); }
    }

    // Tells every task of `app` to stop.
    private void Cut(global::app.@this app)
    {
        foreach (var actor in app.actor.list.Items())
            foreach (var task in actor.Task.list) _ = task.Cancel();
    }

    // The answer ends, whoever is at its other end or not. From then on nothing more of what came in is read: the
    // provider has it back.
    private async System.Threading.Tasks.Task End(System.Func<System.Threading.Tasks.Task> end)
    {
        try { await end(); }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException)) { }
        _clock.Stop();
        await Close();
        _answered.TrySetResult();
    }

    // The status an error answers with: its own when a step threw it, for the visitor, and it is an error's on the web, or
    // when it is of what the visitor sent. Any other is the app's own trouble, whatever its status is: a goal or a variable
    // that isn't there is no address that isn't.
    private int Code(global::app.error.@this error)
        => (error.IsThrown || error is Refusal) && error.Status.Code.ToInt32() is >= 400 and <= 599 and var status ? status : 500;

    // What the visitor is told of an error: what a step threw is said to them; of any other, the number it is found by.
    private string Told(global::app.error.@this error) => error.IsThrown ? error.Message : error.Id;
}
