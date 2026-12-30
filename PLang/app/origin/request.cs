namespace app.origin;

/// <summary>
/// A request to a web server, what the app that answers it is made from. It answers what differs from the server's app:
/// who the user is, where the output goes and which cache its checks use. The rest is as the server's app's user, over
/// whom it is made, answers, its life the server's.
/// </summary>
internal sealed class request : server
{
    // what the answer is written to
    private readonly global::app.module.webserver.type.answer.@this _answer;

    // the app that started the server, which lives as long as the server
    private readonly global::app.@this _app;

    /// <summary>A request over <paramref name="actor"/>, the user of its server's app, answered through
    /// <paramref name="answer"/> for as long as <paramref name="life"/> isn't cancelled; <paramref name="user"/> is who
    /// asks, and <paramref name="app"/> the app that started the server.</summary>
    internal request(@this actor, System.Threading.CancellationToken life, global::app.actor.role.@this user,
        global::app.module.webserver.type.answer.@this answer, global::app.@this app) : base(actor, life)
        => (User, _answer, _app) = (user, answer, app);

    /// <summary>Who asks.</summary>
    public override global::app.actor.role.@this User { get; }

    /// <summary>The caller, also in a goal that runs as the system: never the app's own identity.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context)
        => User.Identity(context);

    /// <summary>What must be known of more than one request is kept by the app that started the server: a request's own
    /// cache goes with it.</summary>
    public override global::app.module.cache.ICache Cache(global::app.@this app) => _app.origin.Cache(_app);

    /// <summary>The output is the answer, and the input one nobody is at: a request never asks on the terminal the server
    /// was started from.</summary>
    public override void Wire(global::app.channel.list.@this channels)
    {
        channels.Register(new global::app.module.webserver.channel.@this(channels, global::app.channel.list.@this.Output, global::app.channel.ChannelDirection.Output, _answer));
        channels.Register(new global::app.module.webserver.channel.@this(channels, global::app.channel.list.@this.Input, global::app.channel.ChannelDirection.Input, _answer));
    }
}
