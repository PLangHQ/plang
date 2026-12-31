using Disk = global::app.type.item.path.file.@this;
using Verb = global::app.type.item.path.verb;

namespace app.module.webserver.channel;

/// <summary>
/// The channel a web server's answer is written to, the <c>output</c> of who asked: each write is sent at once, as
/// what the value is: a page as html, a file in its own format, a dict or a list as json, any other as text. Their <c>input</c> is one too, which nobody is at. A question asked on it has no
/// one to answer it yet, so it is refused, and nothing of the run's state leaves with it.
/// </summary>
internal sealed class @this : global::app.channel.type.message.@this
{
    private readonly type.answer.@this _answer;

    /// <summary>The channel <paramref name="name"/> of who asked, over their <paramref name="answer"/>.</summary>
    internal @this(global::app.channel.list.@this channels, string name, global::app.channel.ChannelDirection direction,
        type.answer.@this answer)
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
            if (!ct.CanBeCanceled) ct = context.CancellationToken;
            // a file nobody has read goes from the disk as it is, never held. One in plang's own format is signed as it is
            // sent, and a template is what it renders
            if (settled.Peek() is global::app.type.item.file.@this { IsLoaded: false, Type.Template: null, Path: Disk path }
                && path.Kind(types).kind is not global::app.type.item.wire.kind.plang.@this)
                return await Send(path, context);
            if (await settled.Peek().Open(context) is { } unopened) return context.Error(unopened);
            // read, it says what it is: one still as it was written is a text of it
            var value = await settled.Value();
            if (!settled.Success) return settled;
            return await _answer.Write(Kind(value, types), (format, stream) => format.Encode(stream, settled, context, encoding: ResolveEncoding(), ct: ct), context, ct);
        }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
    }

    // Sends the file at `path`, once the gate says the app may read it.
    private async System.Threading.Tasks.Task<global::app.data.@this> Send(Disk path, global::app.actor.context.@this context)
    {
        var allowed = await path.Authorize(Verb.read, context);
        if (!allowed.Success) return allowed;
        // a question about it has nobody here to answer it
        if (allowed.Exits) return context.Error(new global::app.error.PermissionDenied(path, Verb.read));
        var stat = await path.Stat(context);
        if (!stat.Success || await stat.Value() is not { } found) return stat;
        if (found.IsFile != true) return context.Error(new global::app.error.ServiceError($"File not found: {path}", "NotFound", 404));
        return await type.request.@this.Use(context, request => request.Send(message => new(path, allowed, found, message, context), context, isTimed: true));
    }

    // The format a value goes out in: its own (a pdf's, a picture's), the one a text is written in (a page's html), else
    // json for one that holds others, its bytes for bytes, and text.
    private global::app.type.kind.@this Kind(global::app.type.item.@this value, global::app.type.list.@this types)
    {
        if (value.Type.kind is { IsEmpty: false } kind)
        {
            if (kind.Mime.Count > 0) return kind;
            if (value is global::app.type.item.text.@this or global::app.type.item.sensitive.@this
                && types.Format(kind.Name) is { Mime.Count: > 0 } format) return format;
        }
        return types.Mime(!value.IsLeaf ? "application/json" : value.Plain != null ? "application/octet-stream" : "text/plain");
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
