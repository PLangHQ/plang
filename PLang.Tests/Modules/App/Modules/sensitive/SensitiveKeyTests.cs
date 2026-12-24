using System.Net;
using System.Net.Http;
using app.module.http.code;
using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests.App.Modules.sensitive_;

/// <summary>
/// The keys are secrets: naming one shows ****, using one works. A setting written whole looks as it did, and a key saved
/// earlier as a text still works. Every key here is made up.
/// </summary>
[Category("1c")]
public class SensitiveKeyTests
{
    private const string Key = "sk-made-up-4711";

    private readonly string _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-keys-" + System.Guid.NewGuid().ToString("N")[..10]);

    [After(Test)]
    public void Cleanup()
    {
        if (System.IO.Directory.Exists(_dir)) System.IO.Directory.Delete(_dir, true);
    }

    private sealed class Llm : HttpMessageHandler
    {
        public List<string?> Authorization { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse("hello"),
                    System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }

    private System.IO.MemoryStream _written = new();

    private string Output => System.Text.Encoding.UTF8.GetString(_written.ToArray());

    // one run of a program on the folder, its saved rows read; the user's output kept, and typed is what they'd type
    private async Task<global::app.@this> Start(Llm? llm = null, string? typed = null)
    {
        System.IO.Directory.CreateDirectory(_dir);
        var app = global::PLang.Tests.Root.App(_dir).TestSigning().TestIdentity();
        app.Code.Register<IHttp>(new Default(llm ?? new Llm()) { Name = "llm" });
        app.Code.SetDefault<IHttp>("llm");
        var user = app.actor.list.User;
        _written = new System.IO.MemoryStream();
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Output, _written,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain", Framed = true });
        if (typed != null)
            user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Input,
                new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(typed)), global::app.channel.ChannelDirection.Input, ownsStream: true));
        await app.Load();
        return app;
    }

    private static async Task<global::app.data.@this> Step(global::app.@this app, string formal)
    {
        var context = app.actor.list.User.Context;
        return await (await context.Action(formal)).Start(context);
    }

    private static async Task Done(global::app.@this app, string formal) => await (await Step(app, formal)).IsSuccess();

    private const string Query = "llm.query(Message=[{Role: \"user\", Content: \"hi\"}])";

    public static IEnumerable<string> Keys() => ["%!llm.setting.key%", "%!app.module.llm.decider.setting.key%"];

    [Test]
    [MethodDataSource(nameof(Keys))]
    public async Task WritingOutAKey_ShowsTheMask(string key)
    {
        await using var app = await Start();
        await Done(app, $"variable.set(Name={key}, Value=\"{Key}\")");

        await Done(app, $"output.write(Data={key})");

        await Assert.That(Output).Contains("****");
        await Assert.That(Output).DoesNotContain(Key);
    }

    [Test]
    [MethodDataSource(nameof(Keys))]
    public async Task AKeyInAText_ShowsTheMask(string key)
    {
        await using var app = await Start();
        await Done(app, $"variable.set(Name={key}, Value=\"{Key}\")");

        await Done(app, $"output.write(Data=\"my key is {key}\")");

        await Assert.That(Output).Contains("my key is ****");
        await Assert.That(Output).DoesNotContain(Key);
    }

    // stays green: the setting written whole leaves the key out, as today
    [Test]
    [Arguments("%!llm.setting%")]
    [Arguments("%!app.module.llm.decider.setting%")]
    public async Task TheSettingWrittenWhole_HasNoKey(string setting)
    {
        await using var app = await Start();
        await Done(app, $"variable.set(Name={setting[..^1]}.key%, Value=\"{Key}\")");

        await Done(app, $"output.write(Data={setting})");

        await Assert.That(Output).Contains("endpoint");
        await Assert.That(Output).DoesNotContain(Key);
        await Assert.That(Output).DoesNotContain("\"key\"");
    }

    // using one works: the request carries the key itself
    [Test]
    public async Task ARequest_CarriesTheRealKey()
    {
        var llm = new Llm();
        await using var app = await Start(llm);
        await Done(app, $"variable.set(Name=%!llm.setting.key%, Value=\"{Key}\")");

        await Done(app, Query);

        await Assert.That(llm.Authorization).Contains($"Bearer {Key}");
    }

    // `set %!llm.setting.key% = %secret%`: the key is kept as it came, not as ****
    [Test]
    public async Task AKeySetFromASecret_IsSentAsItsCharacters()
    {
        var llm = new Llm();
        await using var app = await Start(llm);
        var context = app.actor.list.User.Context;
        await context.Variable.Set(new global::app.data.@this("secret",
            new sensitive(Key, app.type.list[typeof(sensitive)]), context: context));

        await Done(app, "variable.set(Name=%!llm.setting.key%, Value=%secret%)");
        await Done(app, Query);

        await Assert.That(llm.Authorization).Contains($"Bearer {Key}");
    }

    // a key is a text, so a null is refused and the key stays; an empty text is no key. Removing the variable is no way
    // to empty a setting's field: the key stays
    [Test]
    [Arguments("variable.set(Name=%!llm.setting.key%, Value=null)", "SecretNotText", Key)]
    [Arguments("variable.set(Name=%!llm.setting.key%, Value=\"\")", null, "")]
    [Arguments("variable.remove(Name=%!llm.setting.key%)", null, Key)]
    public async Task TakingAKeyAway(string step, string? refused, string left)
    {
        await using var app = await Start();
        await Done(app, $"variable.set(Name=%!llm.setting.key%, Value=\"{Key}\")");

        var result = await Step(app, step);

        await Assert.That(result.Error?.Key).IsEqualTo(refused);
        var key = await new global::app.type.item.variable.@this("%!llm.setting.key%", app.type.list).Start(app.actor.list.User.Context);
        await Assert.That(((sensitive)(await key.Value())!).Characters).IsEqualTo(left);
    }

    // a row as plang wrote it before the branch: the key is a plain text in it
    [Test]
    public async Task AKeySavedEarlierAsAText_StillWorks_AndShowsTheMask()
    {
        var store = System.IO.Path.Combine(_dir, ".data", "setting");
        System.IO.Directory.CreateDirectory(store);
        await using (var run = await Start())
        {
            // the row's table, made as a run makes it
            await Done(run, "setting.save(Setting=%!llm.setting%)");
        }
        using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={System.IO.Path.Combine(store, "data.sqlite")};Pooling=False"))
        {
            connection.Open();
            var write = connection.CreateCommand();
            write.CommandText = "UPDATE \"setting.user\" SET data = @data WHERE key = 'app.module.llm.setting'";
            write.Parameters.AddWithValue("@data", """{"@schema":"signature","type":"test-signing","nonce":"0e5a9329-cd60-471d-abc1-2254cff0d123","created":"2026-12-24T09:14:20.4483858\u002B00:00","identity":"nG8SSA4nVK0Ht1K1eF_UqZHl1GRPzYIGNz31FdIaW2g","hash":{"type":"keccak256","value":"65GT6Xxdw8MU9PADIMk3E\u002BgPPB\u002BCGrap0af9PVlG78g="},"signature":"","value":{"@schema":"data","name":"app.module.llm.setting","type":{"name":"app.module.llm.setting"},"value":{"cache":"use","key":"sk-old-made-up","endpoint":"https://api.openai.com/v1/chat/completions","model":"gpt-6-luna","enabled":true}}}""");
            await Assert.That(write.ExecuteNonQuery()).IsEqualTo(1);
        }
        var llm = new Llm();
        await using var app = await Start(llm);

        await Done(app, Query);
        await Done(app, "output.write(Data=%!llm.setting.key%)");

        await Assert.That(llm.Authorization).Contains("Bearer sk-old-made-up");
        await Assert.That(Output).DoesNotContain("sk-old-made-up");
    }

    // a key that was saved as the mask is no key: the user is asked
    [Test]
    public async Task AKeyOfTheMask_CountsAsNone_AndTheUserIsAsked()
    {
        var llm = new Llm();
        await using var app = await Start(llm, typed: Key + "\n");
        await Done(app, "variable.set(Name=%!llm.setting.key%, Value=\"****\")");

        await Done(app, Query);

        await Assert.That(Output).Contains("needs a key");
        await Assert.That(llm.Authorization).Contains($"Bearer {Key}");
        await Assert.That(llm.Authorization).DoesNotContain("Bearer ****");
    }

    // no route to it was found from a program; the value itself is a secret, so one opened later shows the mask
    [Test]
    public async Task AnIdentitysPrivateKey_IsASecret()
    {
        await using var app = global::PLang.Tests.Parent.App(_dir).Testing();
        var context = app.actor.list.User.Context;

        var made = await (await context.Action("identity.create(Name=\"work\")")).Start(context);

        await made.IsSuccess();
        var identity = (global::app.module.identity.Identity)(await made.Value())!;
        await Assert.That((object?)identity.Secret).IsTypeOf<sensitive>();
    }
}
