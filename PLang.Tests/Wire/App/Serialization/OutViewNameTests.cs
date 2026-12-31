using System.Text.Json.Nodes;

namespace PLang.Tests.App.Serialization;

// Between actors (the Out view) a Data's name is no part of what crosses: the writer leaves it out. A Data read off a
// peer's wire is named by its receiver — the name the decode is given — so a name its sender wrote into what they signed
// is never taken. (One added in transit is a changed byte, and refused.)
public class OutViewNameTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang-outname-" + System.Guid.NewGuid().ToString("N")[..8])).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    [Test] public async Task ANameTheSenderSignedIn_IsNotTaken_TheReceiversNameIs()
    {
        var ctx = app.actor.list.User.Context;
        var plang = app.type.list.Mime("application/plang");
        using var ms = new System.IO.MemoryStream();
        await (await plang.Encode(ms, new global::app.data.@this("", "hi", context: ctx), ctx, global::app.View.Out)).IsSuccess();

        // the record given a name and a variable list no writer of ours sends, and signed with them in
        var record = JsonNode.Parse(ms.ToArray())!["value"]!.AsObject();
        record["name"] = "forged";
        record["variable"] = new JsonArray();

        var decoded = await plang.Decode(await global::PLang.Tests.Shared.SignatureExtensions.Signing(ctx, record.ToJsonString()),
            ctx, global::app.View.Out, "received");
        await decoded.IsSuccess();
        await Assert.That(decoded.Name).IsEqualTo("received");
        await Assert.That((await decoded.Value())?.ToString()).IsEqualTo("hi");
    }
}
