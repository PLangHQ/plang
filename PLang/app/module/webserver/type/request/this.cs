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

    private readonly message.@this _message;
    private readonly answer.@this _answer;
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly System.Threading.Tasks.TaskCompletionSource _answered = new(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);

    // what it may send and how long it may take, once its route is known
    private global::app.type.item.size.@this _size = null!;
    private System.TimeSpan _timeout;

    // cuts it when its time is up; null when it makes no app
    private System.Threading.CancellationTokenSource? _time;

    /// <summary>The request <paramref name="message"/> is, made to <paramref name="webserver"/> and answered through
    /// <paramref name="answer"/>.</summary>
    internal @this(webserver.@this webserver, message.@this message, answer.@this answer) : base(webserver.App.type.list[typeof(@this)])
    {
        (Webserver, _message, _answer) = (webserver, message, answer);
        Method = message.Method;
    }

    /// <summary>A request is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>A request is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>The server it came to.</summary>
    internal webserver.@this Webserver { get; }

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
        => _answer.Redirect(location, context);

    /// <summary>Whether a step bound an event to an address that covers it (<c>before request to /video/**</c>). One bound to
    /// each request there is names none.</summary>
    internal async System.Threading.Tasks.Task<bool> IsNamed()
    {
        var user = Webserver.App.actor.list.User;
        await user.@event.Loaded(user.Context.CancellationToken);
        return user.@event.Items().Any(each => each.Item is pattern.@this { IsNamed: true } pattern && pattern.Has(this));
    }

    /// <summary>Sends its answer the file <paramref name="make"/> makes for what the visitor sent, in
    /// <paramref name="context"/>. One that isn't <paramref name="isTimed"/> takes as long as the visitor takes to get it:
    /// the request's time stands still meanwhile, and goes on for what its events started.</summary>
    internal async System.Threading.Tasks.Task<global::app.data.@this> Send(System.Func<message.@this, file.@this> make,
        global::app.actor.context.@this context, bool isTimed)
    {
        if (!isTimed) _time?.CancelAfter(System.Threading.Timeout.InfiniteTimeSpan);
        var sent = await _answer.Send(make(_message), context, context.CancellationToken);
        if (!isTimed) _time?.CancelAfter(_timeout);
        return sent;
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
            var user = Webserver.App.actor.list.User;
            var error = global::app.error.@this.FromException(ex);
            await End(() => _answer.End(500, error.Id));
            await user.Channel.Report(user.Context.Error(error));
        }
        finally { _answered.TrySetResult(); }
    }

    private async System.Threading.Tasks.Task Respond()
    {
        var context = Webserver.App.actor.list.User.Context;
        try { Path = new path.@this(_message.Target, Webserver.Address, Webserver.App.type.list[typeof(path.@this)]); }
        catch (global::app.error.AppException) { await Refuse(400); return; }

        var routes = Webserver.Route.At(Path, context);
        if (routes.Count == 0) { await Refuse(404); return; }
        var (route, given) = routes.FirstOrDefault(each => each.Route.Takes(Method));
        if (route == null)
        {
            await Refuse(405, string.Join(", ", routes.Select(each => each.Route.Method.ToString())
                .SelectMany(method => method == "GET" ? new[] { "GET", "HEAD" } : [method]).Distinct()));
            return;
        }
        // what writes is signed, so it is known who asks: nobody's signature is taken yet
        if (Method is not ("GET" or "HEAD") && !route.Unsigned.IsTruthy()) { await Refuse(401); return; }

        var setting = (await context.Setting.Get<setting.@this>()).Request;
        _size = route.Size ?? setting.Size;
        _timeout = System.TimeSpan.FromMilliseconds(System.Math.Clamp((route.Timeout ?? setting.Timeout).Value.TotalMilliseconds, 0, int.MaxValue));
        if (_message.Length > _size.Value) { await Refuse(413); return; }
        await route.Start(this, given);
    }

    // The answer to what no goal of the app's is asked about: its status alone.
    private System.Threading.Tasks.Task Refuse(int status, string? allow = null) => End(() => _answer.End(status, allow: allow));

    /// <summary>Answers with <paramref name="work"/>, which runs nothing of the app's: no app is made for it.</summary>
    internal async System.Threading.Tasks.Task Run(System.Func<System.Threading.Tasks.Task<global::app.data.@this>> work)
    {
        var user = Webserver.App.actor.list.User;
        var result = await Answer(work, user.Context);
        await End(() => result.Success ? _answer.End() : _answer.End(Code(result.Error!), Told(result.Error!)));
        if (!result.Success) await user.Channel.Report(result);
    }

    /// <summary>Runs <paramref name="work"/> as the caller, in an app made for this request, its address's values
    /// <paramref name="given"/> its variables, and answers with it. What runs before a request runs once those are set, so
    /// what it sets stands; what runs after one runs when the answer has ended. It all has the request's time, what the work
    /// started on its own too; the app goes when that has ended.</summary>
    internal async System.Threading.Tasks.Task Run(IReadOnlyList<global::app.data.@this> given,
        System.Func<global::app.actor.context.@this, System.Threading.Tasks.Task<global::app.data.@this>> work)
    {
        await using var app = Webserver.Make(_answer);
        var context = app.actor.list.User.Context;
        app.property.Add("request", new global::app.data.@this("request", this, context: app.actor.list.System.Context));
        Send(app.actor.list.User);

        var life = context.CancellationToken;
        using var time = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(life);
        var timeout = new System.Threading.Tasks.TaskCompletionSource(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = time.Token.Register(() => { Cut(app); timeout.TrySetResult(); });
        time.CancelAfter(_timeout);
        _time = time;
        context.PushCancellation(time);

        // on a thread of its own, so the time is held whatever the goal does with the one it is on
        var running = System.Threading.Tasks.Task.Run(() => Answer(given, work, context));
        // one that its time cut ends at once, and may be seen to before the time is: it is late as it ends
        var isLate = running.ContinueWith(_ => time.IsCancellationRequested, System.Threading.CancellationToken.None,
            System.Threading.Tasks.TaskContinuationOptions.ExecuteSynchronously, System.Threading.Tasks.TaskScheduler.Default);
        global::app.data.@this result;
        if (await System.Threading.Tasks.Task.WhenAny(isLate, timeout.Task) == isLate && !await isLate || life.IsCancellationRequested)
        {
            result = await running;
            await End(() => result.Success ? _answer.End() : _answer.End(Code(result.Error!), Told(result.Error!)));
        }
        else
        {
            result = context.Error(new global::app.error.@this(
                $"{this} took longer than the {_timeout.TotalSeconds:0.###}s it may", "RequestTimeout", 503));
            await End(() => _answer.Cut(503, result.Error!.Id));
        }
        if (!result.Success) await context.Actor!.Channel.Report(result);
        // a goal that doesn't end when it is cut has its context still: nothing else runs in it
        if (!await Ends(running)) return;
        context.PopCancellation();

        var on = await context.Actor!.@event.On(this, life);
        if (on.after.Count == 0) { await Settle(app, time.Token); return; }
        using var after = System.Threading.CancellationTokenSource.CreateLinkedTokenSource(life);
        after.CancelAfter(_timeout);
        context.PushCancellation(after);
        var answer = await Answer(() => on.after.Start(this, result, context).AsTask(), context);
        if (!answer.Success && !ReferenceEquals(answer.Error, result.Error)) await context.Actor.Channel.Report(answer);
        await Settle(app, after.Token);
    }

    // What the request's goal answers: its address's values set, what runs before it run, then the work, unless one of those
    // stopped it or answered the request itself. A redirect's return, out of every goal, ends here.
    private System.Threading.Tasks.Task<global::app.data.@this> Answer(IReadOnlyList<global::app.data.@this> given,
        System.Func<global::app.actor.context.@this, System.Threading.Tasks.Task<global::app.data.@this>> work, global::app.actor.context.@this context)
        => Answer(async () =>
        {
            foreach (var value in given)
                if (await context.Variable.Set(value.Name, value.Peek()) is { Success: false } refused) return refused;
            var on = await context.Actor!.@event.On(this, context.CancellationToken);
            var result = await on.before.Start(this, context);
            if (!_answer.HasEnded && result is null or { Success: true, Handled: false }) result = await work(context);
            return result is { Success: false } || !_answer.HasEnded ? result! : context.Ok();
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
