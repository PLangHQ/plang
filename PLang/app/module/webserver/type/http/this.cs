using app.Attributes;

namespace app.module.webserver.type.http;

/// <summary>
/// Where a web server with a certificate answers plain http — <c>%server.http%</c>: only to send whoever asks to its https
/// address.
/// </summary>
[PlangType("webserver.http")]
public sealed class @this : global::app.type.item.@this
{
    /// <summary>A web server opens it: no step names it as a type.</summary>
    public static bool Internal => true;

    private readonly listener.@this _listener;

    /// <summary>What <paramref name="listener"/> listens for, held as <paramref name="type"/>.</summary>
    internal @this(listener.@this listener, global::app.type.@this type) : base(type) => _listener = listener;

    /// <summary>It is a structure, navigated by its members.</summary>
    public override bool IsLeaf => false;

    /// <summary>It is live: a copy of it is it.</summary>
    protected internal override global::app.type.item.@this Clone() => this;

    /// <summary>The port it listens on.</summary>
    [global::app.LlmBuilder, Out] public global::app.type.item.number.@this Port => _listener.Port;

    public override string ToString() => $"{Port}";

    /// <summary>Opens the port; or why it can't be.</summary>
    internal System.Threading.Tasks.Task<global::app.data.@this> Open(global::app.actor.context.@this context) => _listener.Open(context);

    /// <summary>Closes it, as <see cref="listener.@this.Close"/> does.</summary>
    internal System.Threading.Tasks.Task Close(System.Threading.CancellationToken cut) => _listener.Close(cut);
}
