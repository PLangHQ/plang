namespace app.module.webserver.type.request;

/// <summary>
/// One request to a web server, from what came in to its answer's end: its path is made, its route picked, and the route
/// answers it. What no route takes is refused before anything of an app is made. A visitor is told an error's status and
/// nothing else; the error, whole, goes to the app's <c>error</c> channel.
/// </summary>
internal sealed class @this
{
    private readonly answer.@this _answer;
    private readonly string _method;
    private readonly string _target;
    private readonly System.Threading.Tasks.TaskCompletionSource _answered = new(System.Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
    private path.@this? _path;

    /// <summary>The request by <paramref name="method"/> for <paramref name="target"/>, as its first line has them, made to
    /// <paramref name="webserver"/> and answered through <paramref name="answer"/>.</summary>
    internal @this(webserver.@this webserver, string method, string target, answer.@this answer)
        => (Webserver, _method, _target, _answer) = (webserver, method, target, answer);

    /// <summary>The server it came to.</summary>
    internal webserver.@this Webserver { get; }

    /// <summary>The app it runs in; null when it was refused, or before its route runs it.</summary>
    internal global::app.@this? App { get; private set; }

    /// <summary>The end of its answer. What its goal started on its own may run on.</summary>
    internal System.Threading.Tasks.Task Answered => _answered.Task;

    /// <summary>Answers it, and ends when all it started has. Whatever goes wrong is told here: nothing is thrown.</summary>
    internal async System.Threading.Tasks.Task Start()
    {
        try { await Respond(); }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
        {
            var user = Webserver.App.actor.list.User;
            await user.Channel.Report(user.Context.Error(global::app.error.@this.FromException(ex)));
            await End(500);
        }
        finally { _answered.TrySetResult(); }
    }

    private async System.Threading.Tasks.Task Respond()
    {
        var types = Webserver.App.type.list;
        try { _path = new path.@this(_target, Webserver.Address, types[typeof(path.@this)]); }
        catch (global::app.error.AppException) { await End(400); return; }

        var routes = Webserver.Route.At(_path, Webserver.App.actor.list.User.Context);
        if (routes.Count == 0) { await End(404); return; }
        var (route, given) = routes.FirstOrDefault(each => each.Route.Takes(_method));
        if (route == null)
        {
            await End(405, string.Join(", ", routes.Select(each => each.Route.Method)
                .SelectMany(method => method == "GET" ? new[] { "GET", "HEAD" } : [method]).Distinct()));
            return;
        }
        // what writes is signed, so it is known who asks: nobody's signature is taken yet
        if (_method is not ("GET" or "HEAD") && !route.IsUnsigned) { await End(401); return; }
        await route.Start(this, given);
    }

    /// <summary>Runs <paramref name="work"/> as the caller, in an app made for this request, and ends its answer with it: a
    /// failure's status when nothing was written. The app goes when all the work started has ended.</summary>
    internal async System.Threading.Tasks.Task Run(
        System.Func<global::app.actor.context.@this, System.Threading.Tasks.Task<global::app.data.@this>> work)
    {
        await using var app = Webserver.Made(_answer);
        App = app;
        var user = app.actor.list.User;
        user.property.Add("path", new global::app.data.@this("path", _path, context: user.Context));

        global::app.data.@this result;
        try { result = await work(user.Context); }
        catch (global::app.error.AppException ex) { result = user.Context.Error(ex.Error); }
        // a question left waiting has nobody to answer it
        if (result is { Success: true, Exits: true })
            result = user.Context.Error(new global::app.error.@this("a request can't wait for an answer yet: `ask` on the web isn't built", "NotBuiltYet", 501));

        await End(result.Success ? 200 : Status(result.Error!));
        if (!result.Success) await user.Channel.Report(result);
        await app.Settle();
    }

    // The answer ends, whoever is at its other end or not.
    private async System.Threading.Tasks.Task End(int status, string? allow = null)
    {
        try { await _answer.End(status, allow); }
        catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException)) { }
        _answered.TrySetResult();
    }

    // The status an error answers with: its own when a step threw it, for the visitor, and it is an error's on the web. Any
    // other is the app's own trouble, whatever its status is: a goal or a variable that isn't there is no address that isn't.
    private static int Status(global::app.error.@this error)
        => error.Action is { Module.Name: "error", Name: "throw" } && error.Status.Code.ToInt32() is >= 400 and <= 599 and var status ? status : 500;
}
