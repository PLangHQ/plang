using app.module.llm;
using Dict = global::app.type.item.dict.@this;

namespace PLang.Tests.App.Modules.llm;

// The decider's key and endpoint are its own settings — %!llm.decider.setting.key% / .endpoint, a class the action
// names: set for this run or saved on the actor's row, read by TypeSafe, never shown.
public class DeciderSettingTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app;
    private readonly MockHttpMessageHandler _handler;

    public DeciderSettingTests()
    {
        _app = global::PLang.Tests.Parent.App("/tmp/decider-setting-" + System.Guid.NewGuid().ToString("N")[..8]).Testing();
        _handler = LlmTestHelper.SetupMockHttp(_app);
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    private global::app.type.item.variable.@this Variable(string path)
        => new global::app.type.item.variable.parser.@this(path, _app.type.list).Variable.Single();

    private async Task Set(string path, string value)
        => await (await Variable(path).Set(Ctx.Ok((global::app.type.item.text.@this)value), Ctx)).IsSuccess();

    [Test] public async Task TheKeyAndEndpoint_AreTheDecidersOwnSettings()
    {
        await Set("%!llm.decider.setting.endpoint%", "https://decide.example/v1");

        var endpoint = await Variable("%!llm.decider.setting.endpoint%").Start(Ctx);

        await Assert.That((await endpoint.Value())?.ToString()).IsEqualTo("https://decide.example/v1");
        await Assert.That((await Ctx.Setting.Get<decider.setting>()).Endpoint.ToString()).IsEqualTo("https://decide.example/v1");
    }

    // %!llm…% is the module llm reached by its name: a write through it lands at the module's one address,
    // app.module.<name>.setting, read back by its full path (llm's own class, the decider's)
    [Test]
    [Arguments("%!llm.decider.setting.endpoint%", "%!app.module.llm.decider.setting.endpoint%", "https://decide.example/v1")]
    [Arguments("%!llm.setting.model%", "%!app.module.llm.setting.model%", "gpt-x")]
    public async Task AWriteThroughTheModulesName_LandsAtItsOneAddress(string alias, string address, string value)
    {
        await Set(alias, value);

        var read = await Variable(address).Start(Ctx);

        await Assert.That((await read.Value())?.ToString()).IsEqualTo(value);
    }

    // a module with no setting class of its own keeps an option its actions take at the same one address, whichever name
    // wrote it: the action reads it there
    [Test]
    [Arguments("%!http.setting.timeout%")]
    [Arguments("%!app.module.http.setting.timeout%")]
    public async Task AnOptionOfAModuleWithNoClass_IsKeptAtItsOneAddress(string path)
    {
        await Set(path, "5s");

        var read = await Ctx.Setting.Get(Ctx.App.Module("http")["request"]!, "timeout");

        await Assert.That((await read.Value())?.ToString()).IsEqualTo("5s");
    }

    [Test] public async Task TypeSafe_AsksWhereTheSettingSays_WithItsKey()
    {
        await Set("%!llm.decider.setting.endpoint%", "https://decide.example/v1");
        await Set("%!llm.decider.setting.key%", "decider-key-1");
        _handler.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse("""{"answers": {"s0": {"noul": 0.9}}}"""));
        var action = new decider(Ctx)
        {
            State = new global::app.data.@this<global::app.type.item.text.@this>("", "A plang goal.", context: Ctx),
            Question = new("", (Dict)global::app.type.item.@this.Create(new Dictionary<string, object?>
            {
                ["s0"] = new Dictionary<string, object?> { ["type"] = "noul", ["instructions"] = "?" },
            }, Ctx), context: Ctx),
        };
        await action.Attach(null, Ctx);

        await (await action.Start()).IsSuccess();

        await Assert.That(_handler.LastRequest!.RequestUri!.ToString()).IsEqualTo("https://decide.example/v1");
        await Assert.That(_handler.LastRequest.Headers.Authorization?.ToString()).IsEqualTo("Bearer decider-key-1");
    }

    [Test] public async Task ASavedKey_IsReadBack()
    {
        var setting = (await Ctx.Setting.Get<decider.setting>()).Copy();
        ((decider.setting)setting).Key = Ctx.Secret("saved-key-2");

        await (await Ctx.Setting.Save(setting)).IsSuccess();

        await Assert.That((await Ctx.Setting.Get<decider.setting>()).Key.Characters).IsEqualTo("saved-key-2");
    }

    [Test] public async Task TheKey_IsNeverShown()
    {
        await Set("%!llm.decider.setting.key%", "shown-never-3");

        var setting = await Variable("%!llm.decider.setting%").Start(Ctx);
        var written = (await Ctx.Format("application/json").Serialize(setting, Ctx).Value())!.ToString();

        await Assert.That(written).DoesNotContain("shown-never-3");
    }
}
