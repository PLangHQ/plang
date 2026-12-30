namespace app.channel.type.request;

/// <summary>
/// The channels of a request to a web server: its <c>output</c> is its answer, each write sent at once, a dict or a list as json and anything
/// else as text; its <c>input</c> is nobody's. A question asked in a request has no one to answer it yet, so it is
/// refused, and nothing of the run's state leaves with it.
/// </summary>
internal sealed class @this : global::app.channel.type.message.@this
{
    private readonly global::app.module.webserver.type.answer.@this _answer;

    /// <summary>The channel <paramref name="name"/> of a request's actor, over its <paramref name="answer"/>.</summary>
    internal @this(global::app.channel.list.@this channels, string name, global::app.channel.ChannelDirection direction,
        global::app.module.webserver.type.answer.@this answer)
        : base(channels) => (Name, Direction, _answer) = (name, direction, answer);

    /// <summary>What leaves is what the value stands for, read now and opened, before the answer is held: what the read runs
    /// may write to it too.</summary>
    public override async System.Threading.Tasks.Task<global::app.data.@this> Write(global::app.data.@this data, System.Threading.CancellationToken ct = default)
    {
        var context = Context;
        if (!CanWrite) return context.Error(new global::app.error.ServiceError($"Channel '{Name}' does not support writing", "ChannelReadOnly", 400));
        try
        {
            var types = context.App.type.list;
            var settled = await data.Settle(global::app.View.Out);
            if (await settled.Peek().Open(context) is { } unopened) return context.Error(unopened);
            // read, it says what it is: one still as it was written is a text of it
            var value = await settled.Value();
            if (!settled.Success) return settled;
            var kind = types.Mime(value is { IsLeaf: false } ? "application/json" : "text/plain");
            return await _answer.Write(kind, (format, stream) => format.Encode(stream, settled, context, encoding: ResolveEncoding(), ct: ct), context, ct);
        }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
    }

    /// <summary>Refused: what a request sent is its user's, never read off a channel.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this> Read(System.Threading.CancellationToken ct = default)
        => System.Threading.Tasks.Task.FromResult(Context.Error(new global::app.error.ServiceError(
            $"Channel '{Name}' does not support reading in a request", "ChannelWriteOnly", 400)));

    /// <summary>Refused: <c>ask</c> on the web isn't built.</summary>
    public override System.Threading.Tasks.Task<global::app.data.@this> Ask(global::app.module.output.ask action, System.Threading.CancellationToken ct = default)
        => System.Threading.Tasks.Task.FromResult(action.Context.Error(new global::app.error.ActionError(
            "nobody can be asked in a request: `ask` on the web isn't built yet", "NotBuiltYet", 501)));
}
