using System.Net;
using System.Net.Http;
using app.module.http.code;
using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// Stage 0, where a program meets it (security's run): a secret saved in a setting, read in the next run, and sent on
/// before anything opened it. Two apps on one folder are the two runs; the store is on disk.
/// </summary>
[Category("0")]
public class SensitiveSettingTests
{
    private const string Token = "Zq7xK-only-in-the-secret";

    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-secret-" + System.Guid.NewGuid().ToString("N")[..10]);

    [After(Test)]
    public void Cleanup()
    {
        if (System.IO.Directory.Exists(_dir)) System.IO.Directory.Delete(_dir, true);
    }

    private sealed class Sent : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    // one run of the program: its saved rows are read when it loads
    private async Task<global::app.@this> Run(Sent sent)
    {
        System.IO.Directory.CreateDirectory(_dir);
        var app = global::PLang.Tests.Root.App(_dir).TestSigning().TestIdentity();
        app.Code.Register<IHttp>(new Default(sent) { Name = "sent" });
        app.Code.SetDefault<IHttp>("sent");
        await app.Load();
        return app;
    }

    private static async Task<global::app.data.@this> Step(global::app.@this app, string formal)
    {
        var context = app.actor.list.User.Context;
        return await (await context.Action(formal)).Start(context);
    }

    public static IEnumerable<string> Settings() => ["%!terminal.setting.environment%", "%!http.request.setting.defaultheaders%"];

    /// <summary>The first run saves a dict holding a secret in <paramref name="setting"/>.</summary>
    private async Task Saved(string setting)
    {
        await using var app = await Run(new Sent());
        var context = app.actor.list.User.Context;
        await context.Variable.Set(new global::app.data.@this("token",
            new sensitive(Token, app.type.list[typeof(sensitive)]), context: context));
        var set = await Step(app, $"variable.set(Name={setting}, Value={{\"token\": %token%}})");
        await set.IsSuccess();
        var saved = await Step(app, $"setting.save(Setting={setting[..setting.LastIndexOf('.')]}%)");
        await saved.IsSuccess();
    }

    /// <summary>The next run reads it: the setting was kept, or the sink's silence means nothing.</summary>
    private static async Task Kept(global::app.@this app, string setting)
    {
        var there = await Step(app, $"variable.exists(Name={setting[..^1]}.token%)");
        await Assert.That((await there.Value())?.ToString()).IsEqualTo("true").Because($"{setting} should hold the saved token");
    }

    private async Task<string> Text(string file) => await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(_dir, file));

    public static IEnumerable<(string, string)> Sinks()
    {
        foreach (var setting in Settings())
        {
            yield return (setting, "out.json");
            yield return (setting, "out.plang");
        }
    }

    [Test]
    [MethodDataSource(nameof(Sinks))]
    public async Task SavedToAFile_ItIsTheMask(string setting, string file)
    {
        await Saved(setting);
        await using var app = await Run(new Sent());

        await Kept(app, setting);

        var written = await Step(app, $"file.save(Path=\"/{file}\", Value={setting})");

        // the mask (stage 0), or the step stops, the setting only holding the secret (stage 2): never the characters
        if (written.Success) await Assert.That(await Text(file)).Contains("****");
        else await Assert.That(written.Error!.Message).DoesNotContain(Token);
        if (System.IO.File.Exists(System.IO.Path.Combine(_dir, file)))
            await Assert.That(await Text(file)).DoesNotContain(Token);
    }

    public static IEnumerable<(string, string)> Bodies()
    {
        foreach (var setting in Settings())
        {
            yield return (setting, "application/json");
            yield return (setting, "application/plang");
        }
    }

    [Test]
    [MethodDataSource(nameof(Bodies))]
    public async Task SentAsABody_ItIsTheMask(string setting, string mime)
    {
        await Saved(setting);
        var sent = new Sent();
        await using var app = await Run(sent);

        await Kept(app, setting);

        var result = await Step(app,
            $"http.request(Url=\"http://api.test/x\", Method=\"POST\", Body={setting}, Content={{\"mime\": \"{mime}\"}}, Unsigned=true)");

        // the mask (stage 0), or nothing sent, the setting only holding the secret (stage 2): never the characters
        if (result.Success) await Assert.That(sent.Body ?? "").Contains("****");
        else await Assert.That(result.Error!.Message).DoesNotContain(Token);
        await Assert.That(sent.Body ?? "").DoesNotContain(Token);
    }

    private async Task<string> Written(global::app.@this app, global::app.data.@this data, global::app.View view)
    {
        using var stream = new System.IO.MemoryStream();
        await (await app.type.list.Plang.Encode(stream, data, app.actor.list.User.Context, view)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    private static async Task<global::app.data.@this> Read(global::app.@this app, string setting)
    {
        await (await Step(app, $"variable.set(Name=%read%, Value={setting})")).IsSuccess();
        return await app.actor.list.User.Context.Variable.Get("read");
    }

    [Test]
    [MethodDataSource(nameof(Settings))]
    public async Task InDebug_ItIsTheMask(string setting)
    {
        await Saved(setting);
        await using var app = await Run(new Sent());
        await Kept(app, setting);

        var text = await Written(app, await Read(app, setting), global::app.View.Debug);

        await Assert.That(text).DoesNotContain(Token);
        await Assert.That(text).Contains("****");
    }

    // the snapshot's view is made from the store's class: asking by class would paste the stored bytes
    [Test]
    [MethodDataSource(nameof(Settings))]
    public async Task InASnapshot_ItIsEmpty(string setting)
    {
        await Saved(setting);
        await using var app = await Run(new Sent());
        var context = app.actor.list.User.Context;
        await Kept(app, setting);
        await Read(app, setting);

        var text = await app.Snapshot(context).Saved().Text(context);

        await Assert.That(text).Contains("read");
        await Assert.That(text).DoesNotContain(Token);
    }
}
