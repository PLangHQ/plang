using AppEngine = global::app.@this;
using Ctx = global::app.actor.context.@this;

namespace PLang.Tests.App.Types.PathTests.Http;

/// <summary>A save to a url sends the value it is handed; a signed value that arrived changed holds nothing, so nothing
/// is sent.</summary>
public class HttpPathSaveTests
{
    private static (AppEngine app, Ctx context) MakeApp()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-http-save-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        var app = global::PLang.Tests.Parent.App(dir);
        app.TestSigning();
        return (app, app.actor.list.User.Context);
    }

    // signed bytes sent between actors, as the wire carries them
    private static async Task<string> Wire(Ctx context)
    {
        var bytes = new global::app.data.@this("", new byte[] { 1, 2, 3, 4 }, context: context);
        var signed = await (await context.App.Identity()).Sign(bytes, global::app.View.Out, null, null, context);
        using var wire = new System.IO.MemoryStream();
        await (await context.App.type.list.Mime("application/plang").Encode(wire, signed, context, global::app.View.Out)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(wire.ToArray());
    }

    [Test]
    public async Task ASignedValueChangedOnTheWire_IsRefusedAtItsRead_AndNothingIsSent()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();
        var url = server.NewResourceUrl();
        await context.App.Give(context.Url(url));
        var node = System.Text.Json.Nodes.JsonNode.Parse(await Wire(context))!;
        global::PLang.Tests.Shared.WireLayers.Record(node)["value"] = System.Convert.ToBase64String(new byte[] { 9, 9, 9, 9 });
        var arrived = await context.App.type.list.Mime("application/plang").Decode(
            System.Text.Encoding.UTF8.GetBytes(node.ToJsonString()), context, global::app.View.Out);

        await arrived.IsFailure();
        await Assert.That(arrived.Error!.Key).IsEqualTo("DataHashMismatch");
        await Assert.That(server.Requests.Count(r => r.Method == "POST")).IsEqualTo(0);
    }

    [Test]
    public async Task WhatIsAdded_IsOnePost_WithWhatStandsAroundIt()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();
        var url = context.Url(server.NewResourceUrl());
        await context.App.Give(url);
        var action = new global::app.module.file.Append(context)
        {
            Value = context.Ok("done"), Prefix = (global::app.type.item.text.@this)"- ", Postfix = (global::app.type.item.text.@this)"\n"
        };

        await (await url.Append(action, context)).IsSuccess();

        await Assert.That(server.Requests.Count(r => r.Method == "POST")).IsEqualTo(1);
        await Assert.That((await (await url.Touch(context)).Value())?.ToString()).IsEqualTo("- done\n");
    }

    [Test]
    public async Task ASignedValueThatArrivedAsSigned_IsSent()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();
        var url = server.NewResourceUrl();
        await context.App.Give(context.Url(url));
        var arrived = await context.App.type.list.Mime("application/plang").Decode(
            System.Text.Encoding.UTF8.GetBytes(await Wire(context)), context, global::app.View.Out);

        await (await context.Url(url).Save(arrived, context)).IsSuccess();

        await Assert.That(server.Requests.Count(r => r.Method == "POST")).IsEqualTo(1);
    }
}
