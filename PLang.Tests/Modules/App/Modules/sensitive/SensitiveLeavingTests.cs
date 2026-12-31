using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;
using System.Net;
using System.Net.Http;
using app.module.http.code;
using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// Stage 2, the other places a value leaves: an archive, a window's page, the link between an app and its parent, a url
/// written as a file, and another plang.
/// </summary>
[Category("2")]
public class SensitiveLeavingTests : SensitiveFixture
{
    private async Task Held()
    {
        await Secret("password");
        await Run("variable.set(Name=%form%, Value={\"user\": \"ingi\", \"password\": %password%})");
        await IsSecret("form.password");
    }

    // no secret goes there, so the stop says what the secret is and never to name it by itself
    private async Task StopsSaying(global::app.data.@this result, string secret)
    {
        await StopsKeeping(result);
        await Assert.That(result.Error!.Key).IsEqualTo("SecretInside").Because(result.Error.Message);
        await Assert.That(result.Error.Message).StartsWith($"{secret} is a secret, and this step");
        await Assert.That(result.Error.Message).DoesNotContain("name it by itself");
    }

    // ── an archive ──

    [Test]
    [Arguments("%password%", "the value")]
    [Arguments("%form%", "form.password")]
    [Arguments("{\"data\": %form%}", "Value.data.password")]
    public async Task AnArchive_OfASecret_Stops(string value, string secret)
    {
        await Held();

        var result = await Run($"archive.pack(Value={value}); variable.set(Name=%packed%, Value=%!data%)");

        await StopsSaying(result, secret);
        await Assert.That(await IsSet("packed")).IsFalse();
    }

    // ── a window's page ──

    // the window is never shown: a step that reached for its page would wait 30 seconds and say there is none, so one
    // that says the secret stopped before the page
    [Test]
    [Arguments("window.post(Data=%password%, Window=%window%)", "the value")]
    [Arguments("window.post(Data=%form%, Window=%window%)", "password")]
    [Arguments("window.post(Data={\"data\": %form%}, Window=%window%)", "data.password")]
    [Arguments("window.call(Name=\"Show\", Parameter=[{code: %password%}], Window=%window%)", "code")]
    [Arguments("window.call(Name=\"Show\", Parameter=[{form: %form%}], Window=%window%)", "form.password")]
    public async Task AWindowsPage_GivenASecret_Stops(string step, string secret)
    {
        await Held();
        await Ctx.Variable.Set("window", new global::app.module.window.type.window.@this());

        var result = await Run(step);

        await StopsSaying(result, secret);
    }

    // ── the link to the parent app ──

    // a parent that answers every call at once, and keeps what it was sent
    private List<string> Parent()
    {
        var up = new List<string>();
        App.parent.Link = json =>
        {
            up.Add(json);
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            App.parent.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement.Clone());
            return Task.CompletedTask;
        };
        return up;
    }

    private const string CallParent = "goal.call(Name=\"%!app.parent.goal[\\\"Claude\\\"]%\", Parameter=[{code: VALUE}])";

    [Test] // stays green: the link takes what holds no secret
    public async Task ACallToTheParent_WithNoSecret_GoesUp()
    {
        var up = Parent();

        var result = await Run(CallParent.Replace("VALUE", "\"hello\""));

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(up.Single()).Contains("hello");
    }

    [Test]
    [Arguments("%password%", "the value")]
    [Arguments("%form%", "password")]
    [Arguments("\"code %password%\"", "the value")]
    public async Task ACallToTheParent_WithASecret_Stops_AndSendsNothing(string value, string secret)
    {
        await Held();
        var up = Parent();

        var result = await Run(CallParent.Replace("VALUE", value));

        await StopsSaying(result, secret);
        await Assert.That(up).IsEmpty();
    }

    // the same link the other way: a call down to a plang this app started
    [Test]
    [Arguments("%password%", "the value")]
    [Arguments("%form%", "password")]
    [Arguments("\"code %password%\"", "the value")]
    [Arguments("\"hello\"", null)]
    public async Task ACallToAStartedPlang_WithASecret_Stops_AndSendsNothing(string value, string? secret)
    {
        await Held();
        var process = new global::app.module.terminal.type.process.@this(App.type.list[typeof(global::app.module.terminal.type.process.@this)]);
        var down = new List<string>();
        process.Remote.Link = json =>
        {
            down.Add(json);
            var id = System.Text.Json.JsonDocument.Parse(json).RootElement.GetProperty("call").GetProperty("id").GetString();
            process.Remote.Answered(System.Text.Json.JsonDocument.Parse("{\"id\":\"" + id + "\",\"result\":\"ok\"}").RootElement.Clone());
            return Task.CompletedTask;
        };
        await Ctx.Variable.Set("container", process);

        var result = await Run("goal.call(Name=\"%container.goal[\\\"Question\\\"]%\", Parameter=[{code: VALUE}])".Replace("VALUE", value));

        if (secret == null)
        {
            await Assert.That(result.Success).IsTrue().Because(Why(result));
            await Assert.That(down.Single()).Contains("hello");
            return;
        }
        await StopsSaying(result, secret);
        await Assert.That(down).IsEmpty();
    }

    // ── a url written as a file ──

    private async Task Allowing(string url)
    {
        App.TestIdentity();
        await App.Give(global::app.type.item.path.@this.Resolve(url, Ctx), global::app.type.item.path.verb.read, global::app.type.item.path.verb.write);
        await Held();
    }

    [Test]
    [Arguments("%password%")]
    [Arguments("\"key=%password%\"")]
    public async Task AUrlSaved_NamingTheSecret_GetsItsCharacters(string value)
    {
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl();
        await Allowing(url);

        var result = await Run($"file.save(Path=\"{url}\", Value={value})");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        using var client = new HttpClient();
        var stored = await client.GetStringAsync(url);
        await Assert.That(stored).Contains(Password);
        await Assert.That(stored).DoesNotContain("****");
    }

    [Test]
    [Arguments("%form%")]
    [Arguments("\"Got %form%\"")]
    public async Task AUrlSaved_OfAValueHoldingOne_Stops_AndSendsNothing(string value)
    {
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl();
        await Allowing(url);

        var result = await Run($"file.save(Path=\"{url}\", Value={value})");

        await StopsKeeping(result);
        await Assert.That(result.Error!.Message).Contains("password");
        await Assert.That(server.Requests.Where(r => r.Method is "PUT" or "POST")).IsEmpty();
    }

    // ── a secret another plang sent, inside a dict nobody opened (decision 46) ──

    // the wire as another plang would send it: the characters are in it (the store's view writes them)
    private async Task Received()
    {
        await Held();
        var wire = await Written(await Ctx.Variable.Get("form"), global::app.View.Store);
        await Assert.That(wire).Contains(Password);
        var message = await Ctx.Signing(PLang.Tests.Shared.SignatureExtensions.Record(System.Text.Encoding.UTF8.GetBytes(wire)));
        var received = await App.type.list.Plang.Decode(message, Ctx, view: global::app.View.Out);
        await received.IsSuccess();
        received.Name = "got";
        await Ctx.Variable.Set(received);
    }

    [Test]
    public async Task AReceivedDict_WrittenToAJsonChannel_ShowsTheMask()
    {
        await Received();
        var user = App.actor.list.User;
        var sent = new System.IO.MemoryStream();
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Output, sent,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "application/json", Framed = true });

        var result = await Run("output.write(Data=%got%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var text = System.Text.Encoding.UTF8.GetString(sent.ToArray());
        await Assert.That(text).Contains("****");
        await Assert.That(text).DoesNotContain(Password);
    }

    [Test]
    public async Task AReceivedDict_SavedToAFile_Stops()
    {
        await Received();

        var result = await Run("file.save(Path=\"/got.json\", Value=%got%)");

        await StopsKeeping(result);
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(Dir, "got.json"))).IsFalse();
    }

    // ── plang to plang (decision 47) ──

    private sealed class Wire : HttpMessageHandler
    {
        public string Body { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    // a named secret sent to another plang: what went over
    private async Task<string> SentToAPlang()
    {
        App.TestIdentity();
        await Secret("password");
        var wire = new Wire();
        App.Code.Register<IHttp>(new Default(wire) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");

        var result = await Run("http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%password%, Content={\"mime\": \"application/plang\"}, Unsigned=true)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(wire.Body).Contains(Password);
        return wire.Body;
    }

    private async Task<global::app.data.@this> Arrives(string wire)
    {
        var received = await App.type.list.Plang.Decode(System.Text.Encoding.UTF8.GetBytes(wire), Ctx, view: global::app.View.Out);
        if (received.Success) await received.Value();
        return received;
    }

    [Test]
    public async Task ASecretSentToAPlang_ArrivesAsASecret()
    {
        var received = await Arrives(await SentToAPlang());
        await received.IsSuccess();
        received.Name = "msg";
        await Ctx.Variable.Set(received);
        Listen();

        await IsSecret("msg");
        var result = await Run("signing.verify(Data=%msg%)", "crypto.hash(Data=%msg%); variable.set(Name=%theirs%, Value=%!data%)",
            "crypto.hash(Data=%password%); variable.set(Name=%mine%, Value=%!data%)", "output.write(Data=%msg%)");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("theirs")).IsEqualTo(await Held("mine"));
        await Assert.That(Output).IsEqualTo("****\n");
    }

    [Test]
    public async Task ASecretChangedOnTheWay_IsRefused()
    {
        var wire = (await SentToAPlang()).Replace("Zq7xK", "Zq7xL");

        var received = await Arrives(wire);
        if (!received.Success) return;
        received.Name = "msg";
        await Ctx.Variable.Set(received);
        var result = await Run("signing.verify(Data=%msg%)");

        await Assert.That(result.Success).IsFalse().Because("the signature is over the characters that were sent");
    }
}
