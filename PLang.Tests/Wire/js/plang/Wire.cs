using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PLang.Tests.Js;

/// <summary>plang's side of a test: what it writes for the page, and what it reads of the page's writing.</summary>
public static class Wire
{
    /// <summary>A test's app signs through a mock that accepts any math; this one makes keys and signs with plang's own
    /// Ed25519. Asked before the app's first sign.</summary>
    public static global::app.@this RealSigning(this global::app.@this app)
    {
        foreach (var chosen in new[]
                 {
                     app.Code.SetDefault<global::app.module.signing.code.ISigning>("ed25519"),
                     app.Code.SetDefault<global::app.module.signing.code.IKey>("ed25519"),
                 })
            if (!chosen.Success) throw new global::app.error.AppException(chosen.Error!);
        return app;
    }

    /// <summary>The Data as plang's format writes it, unsigned, in <paramref name="view"/>.</summary>
    public static async Task<string> Written(this Data data, global::app.View view)
    {
        using var stream = new MemoryStream();
        await using (var utf8 = new Utf8JsonWriter(stream))
            await data.Output(new global::app.type.item.wire.kind.plang.Writer(utf8, view, data.Context), layer: true);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>The Data as plang sends it to another actor: signed.</summary>
    public static async Task<string> Sent(this Data data)
    {
        using var stream = new MemoryStream();
        var encoded = await data.Context.App.type.list.Plang.Encode(stream, data, data.Context, global::app.View.Out);
        await encoded.IsSuccess();
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>plang's read of an unsigned writing.</summary>
    public static async Task<Data> Read(this global::app.actor.context.@this context, string wire)
    {
        var read = await context.App.type.list.Plang.Decode(Encoding.UTF8.GetBytes(wire), context, global::app.View.Store);
        await read.IsSuccess();
        return read;
    }

    /// <summary>The value, every part of it read by its type: a dict or list as one, anything else its own text.</summary>
    public static async Task<string> Plain(this Data data)
    {
        var value = await data.Value();
        await data.IsSuccess();
        if (value is null or global::app.type.item.@null.@this) return "null";
        if (value is global::app.type.item.dict.@this)
        {
            var entries = new List<string>();
            foreach (var (_, entry) in await data.EnumerateItems())
                entries.Add($"{entry.Name}:{await entry.Plain()}");
            return "{" + string.Join(",", entries) + "}";
        }
        if (value is global::app.type.item.list.@this)
        {
            var entries = new List<string>();
            foreach (var (_, entry) in await data.EnumerateItems())
                entries.Add(await entry.Plain());
            return "[" + string.Join(",", entries) + "]";
        }
        return value.ToString()!;
    }

    /// <summary>Two writings say the same: the same JSON, however its characters are escaped.</summary>
    public static bool Same(string plang, string page)
        => JsonNode.DeepEquals(JsonNode.Parse(plang), JsonNode.Parse(page));
}
