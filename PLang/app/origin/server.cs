namespace app.origin;

/// <summary>
/// The actor that started a web server, as what the server's app is made from: it answers all the actor does, but for how
/// long the app lives. That is the server's own life, so what the server answers when its starter is cancelled gets to
/// finish.
/// </summary>
internal class server : @this
{
    // the actor's own answers
    private readonly @this _actor;
    private readonly System.Threading.CancellationToken _life;

    internal server(@this actor, System.Threading.CancellationToken life) => (_actor, _life) = (actor, life);

    public System.Threading.CancellationTokenSource Shutdown() => System.Threading.CancellationTokenSource.CreateLinkedTokenSource(_life);

    public global::app.type.item.path.file.filesystem.@this Filesystem(global::app.type.item.path.file.@this folder) => _actor.Filesystem(folder);

    public bool Console => _actor.Console;

    public global::app.channel.list.@this? Channel => _actor.Channel;

    public virtual void Wire(global::app.channel.list.@this channels) => _actor.Wire(channels);

    public global::app.actor.setting.@this? Setting => _actor.Setting;

    public virtual global::app.actor.role.@this User => _actor.User;

    public virtual System.Threading.Tasks.Task<global::app.data.@this<global::app.module.identity.Identity>> Identity(global::app.actor.context.@this context)
        => _actor.Identity(context);

    public virtual global::app.module.cache.ICache Cache(global::app.@this app) => _actor.Cache(app);

    public global::app.Mode Mode => _actor.Mode;

    public global::app.test.node.@this? Test => _actor.Test;

    public global::app.module.line.@this Line => _actor.Line;

    public int Depth => _actor.Depth;

    public global::app.type.list.@this type => _actor.type;

    public global::app.module.@this Module(global::app.@this app) => _actor.Module(app);

    public global::app.module.code.@this? Code => _actor.Code;

    public System.Threading.Tasks.ValueTask<IEnumerable<global::app.@event.@this>> @event(global::app.actor.role.@this role) => _actor.@event(role);

    public IEnumerable<global::app.type.item.path.@this> Events(global::app.@this app) => _actor.Events(app);

    public System.Threading.Tasks.Task<global::app.data.@this?> Goal(global::app.type.item.path.@this source, global::app.@this app) => _actor.Goal(source, app);

    public System.Threading.Tasks.ValueTask<global::app.data.@this<global::app.type.item.@bool.@this>> Remove(global::app.module.@this module, global::app.actor.context.@this context)
        => _actor.Remove(module, context);

    public global::app.@this App(global::app.type.item.path.@this path, global::app.@this app) => _actor.App(path, app);
}
