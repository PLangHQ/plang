namespace app.module.webserver.type.listener;

/// <summary>Where a web server listens: its port, opened and closed. The code provider makes it, and hands each request that
/// comes to the server (<see cref="webserver.@this.Answer"/>).</summary>
public abstract class @this
{
    /// <summary>The port: the one asked for, and once open the one it is, when any free one was asked for (0).</summary>
    [global::app.LlmBuilder, Out] public abstract int Port { get; }

    /// <summary>Opens the port; or why it can't be.</summary>
    public abstract System.Threading.Tasks.Task<global::app.data.@this> Open(global::app.actor.context.@this context);

    /// <summary>Closes the port at once, and answers when the requests that came before have been answered, or when
    /// <paramref name="cut"/> is cancelled: those left are cut off. One never opened closes as it is.</summary>
    public abstract System.Threading.Tasks.Task Close(System.Threading.CancellationToken cut);
}
