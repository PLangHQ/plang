using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>A save to a url reads the value before it sends it: one with a secret inside, or a message that came twice,
/// stops the step and nothing is sent, also when it is a file no step has read.</summary>
public class SavedToAUrlTests : SensitiveFixture
{
    private readonly HttpTestServer _server = new();

    private async Task<string> Url()
    {
        var url = _server.NewResourceUrl();
        await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read, global::app.type.item.path.verb.write);
        return url;
    }

    private string File(string name) => System.IO.Path.Combine(Dir, name);

    // %got% is the file at name, as a folder's listing holds it: no step has read it
    private async Task Unread(string name)
        => await Ctx.Variable.Set(new global::app.data.@this("got", new global::app.type.item.file.@this(
            global::app.type.item.path.@this.Resolve(name, Ctx), Ctx), context: Ctx));

    [Test]
    public async Task AMessageThatCameTwice_Stops_AndSendsNothing()
    {
        App.TestIdentity();
        await (await Run("variable.set(Name=%d%, Value={\"user\": \"bob\"})")).IsSuccess();
        using var stream = new MemoryStream();
        await (await App.type.list.Plang.Encode(stream, await Ctx.Variable.Get("d"), Ctx, global::app.View.Out)).IsSuccess();
        await (await App.type.list.Plang.Decode(stream.ToArray(), Ctx, view: global::app.View.Out)).IsSuccess();
        await System.IO.File.WriteAllBytesAsync(File("again.plang"), stream.ToArray());
        await Unread("again.plang");

        var ran = await Run($"file.save(Path=\"{await Url()}\", Value=%got%)");

        await Assert.That(ran.Success).IsFalse();
        await Assert.That(ran.Error!.Key).IsEqualTo("NonceReplay").Because(Why(ran));
        await Assert.That(_server.Requests.Count).IsEqualTo(0);
    }

    [Test]
    [Arguments("held")]
    [Arguments("a slice")]
    [Arguments("a file")]
    public async Task AFormWithASecretInside_Stops_AndSendsNothing(string how)
    {
        App.TestIdentity();
        var form = global::app.type.item.@this.Create(
            new Dictionary<string, object?> { ["user"] = "bob", ["password"] = Sensitive(Password) }, Ctx);
        if (how == "held") await Ctx.Variable.Set(new global::app.data.@this("got", form, context: Ctx));
        else if (how == "a slice") await Ctx.Variable.Set(new global::app.data.@this("got",
            await global::app.type.item.wire.@this.Of(form, global::app.View.Store, Ctx), context: Ctx));
        else
        {
            using var stream = new MemoryStream();
            await (await App.type.list.Plang.Encode(stream, new global::app.data.@this("form", form, context: Ctx), Ctx, global::app.View.Store)).IsSuccess();
            // the store's form holds the characters; signed over those bytes, it is a file somebody could make
            await System.IO.File.WriteAllBytesAsync(File("form.plang"),
                await Ctx.Signing(PLang.Tests.Shared.SignatureExtensions.Record(stream.ToArray())));
            await Unread("form.plang");
        }

        var ran = await Run($"file.save(Path=\"{await Url()}\", Value=%got%)");

        await StopsKeeping(ran);
        await Assert.That(ran.Error!.Key).IsEqualTo("SecretInside").Because(Why(ran));
        await Assert.That(_server.Requests.Count).IsEqualTo(0);
    }

    [After(Test)]
    public void Closed() => _server.Dispose();
}
