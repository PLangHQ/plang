using app.error;
using Place = global::app.type.item.path.file.place.@this;
using Verb = global::app.type.item.path.verb;

namespace app.channel.type.file;

/// <summary>
/// A file as a channel. A value written to it is opened at the last moment, encoded in the format the file's
/// extension names (<c>.pr</c> → goal's, <c>.json</c> → json, <c>.txt</c> → text), and lands in one write, so
/// a failed encode leaves the file as it was. The file's format writes the value, or asks its type to be born
/// from it; when nothing can, the write fails with the format's reason. Write-only.
/// </summary>
public sealed class @this : global::app.channel.@this
{
    /// <summary>The file written — it owns the gate and the bytes on disk.</summary>
    [global::app.Debug] public global::app.type.item.path.file.@this Path { get; }

    /// <summary>A channel to <paramref name="path"/>, born of the asking actor's channels and never named in them: a
    /// write's own, made per write.</summary>
    public @this(global::app.type.item.path.file.@this path, global::app.actor.context.@this context) : base(context.Actor.Channel)
    {
        Path = path ?? throw new ArgumentNullException(nameof(path));
        Name = path.ToString();
        Direction = ChannelDirection.Output;
        Mime = path.Mime(context).ToString();
    }

    // where it is written is asked first, before the value is opened, and it is written there
    public override async Task<global::app.data.@this> Write(global::app.data.@this data, CancellationToken ct = default)
        => await (await Path.Authorize(Verb.write, data.Context)).Use<Place>(place =>
            Use(data, content => Path.Write(place, content, overwrite: true, data.Context), ct));

    /// <summary><paramref name="data"/> as it is written in this file, handed to <paramref name="then"/>, whose answer is
    /// this one's; a value that can't be written there is the answer instead. The value is opened here, so whoever asks
    /// has asked the gate first.</summary>
    internal async Task<global::app.data.@this> Use(global::app.data.@this data,
        Func<byte[], Task<global::app.data.@this>> then, CancellationToken ct = default)
    {
        var context = data.Context;
        try
        {
            var format = Path.Kind(context).kind;
            // a step sends the value here: a secret it names lands whole, one inside something bigger stops the write
            (data, var view) = await format.View.Saved.Judge(data, context);
            var opened = await data.Peek().Open(context);
            if (opened != null) return context.Error(opened);
            // plain bytes land as they are, whatever the file's name says; a typed value goes through its format
            if (data.Peek().Plain is { } plain) return await then(plain);

            using var encoded = new MemoryStream();
            var result = await format.Encode(encoded, data, context, view, ct: ct);
            if (!result.Success) return result;
            return await then(encoded.ToArray());
        }
        catch (global::app.error.AppException ex) { return context.Error(ex.Error); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return context.Error(new ServiceError(ex.Message, "IOError", 500));
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            return context.Error(new ServiceError(ex.Message, "SerializationError", 500));
        }
    }

    public override Task<global::app.data.@this> Read(CancellationToken ct = default)
        => Task.FromResult(global::app.data.@this.FromError(new ServiceError(
            $"Channel '{Name}' does not support reading", "ChannelWriteOnly", 400), Context!));

    public override Task<global::app.data.@this> Ask(module.output.ask action, CancellationToken ct = default)
        => Task.FromResult(action.Context.Error(new ServiceError(
            $"Channel '{Name}' does not support asking", "ChannelWriteOnly", 400)));
}
