using System.Text.Json.Nodes;
using app.module.llm;

namespace PLang.Tests.App.Modules.llm;

// The decider's key, endpoint and model are its own settings — %!llm.decider.setting.key% / .endpoint / .model, a class
// the action names: set for this run or saved on the actor's row, read by TypeSafe, the key never shown.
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

    // the decider asked one question, as the builder asks it, with a made-up key
    private async Task Ask()
    {
        await Set("%!llm.decider.setting.key%", "decider-key-1");
        // as a step's action, so an option the step leaves out is asked of the settings
        var action = await Ctx.Action("llm.decider(State=\"A plang goal.\", Question={\"s0\": {\"type\": \"noul\", \"instructions\": \"?\"}})");

        await (await action.Start(Ctx)).IsSuccess();
    }

    // the model the decider's request names
    private async Task<string> Model()
    {
        string? model = null;
        _handler.Handler = async request =>
        {
            model = JsonNode.Parse(await request.Content!.ReadAsStringAsync())!["model"]!.GetValue<string>();
            return LlmTestHelper.JsonResponse("""{"answers": {"s0": {"noul": 0.9}}}""");
        };
        await Ask();
        return model!;
    }

    [Test] public async Task TypeSafe_AsksWhereTheSettingSays_WithItsKey()
    {
        await Set("%!llm.decider.setting.endpoint%", "https://decide.example/v1");
        _handler.Handler = _ => Task.FromResult(LlmTestHelper.JsonResponse("""{"answers": {"s0": {"noul": 0.9}}}"""));

        await Ask();

        await Assert.That(_handler.LastRequest!.RequestUri!.ToString()).IsEqualTo("https://decide.example/v1");
        await Assert.That(_handler.LastRequest.Headers.Authorization?.ToString()).IsEqualTo("Bearer decider-key-1");
    }

    // a pasted llm key saves llm's whole setting, its model too: the decider asks with its own
    [Test] public async Task LlmsSavedModel_IsNotTheDeciders()
    {
        var llm = (global::app.module.llm.setting.@this)(await Ctx.Setting.Get<global::app.module.llm.setting.@this>()).Copy();
        llm.Key = Ctx.Secret("llm-key-4");
        await (await Ctx.Setting.Save(llm)).IsSuccess();

        await Assert.That(await Model()).IsEqualTo("jev-latest");
    }

    [Test] public async Task LlmsModelForTheRun_IsNotTheDeciders()
    {
        await Set("%!llm.setting.model%", "gpt-x");

        await Assert.That(await Model()).IsEqualTo("jev-latest");
    }

    [Test] public async Task TheDecidersModel_IsAskedWith()
    {
        await Set("%!llm.decider.setting.model%", "jev-x");

        await Assert.That(await Model()).IsEqualTo("jev-x");
    }

    // a setting saved by one app on disk, as a new app on the same folder reads it: the row is all they share
    private async Task Saved(System.Action<decider.setting, global::app.actor.context.@this> change, System.Func<decider.setting, Task> check)
    {
        var folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "decider-setting-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(folder);
        try
        {
            await using (var first = global::PLang.Tests.Root.App(folder).TestSigning())
            {
                var context = first.actor.list.System.Context;
                var setting = (decider.setting)(await context.Setting.Get<decider.setting>()).Copy();
                change(setting, context);
                await (await context.Setting.Save(setting)).IsSuccess();
            }

            await using var again = global::PLang.Tests.Root.App(folder).TestSigning();
            await check(await again.actor.list.System.Context.Setting.Get<decider.setting>());
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }

    [Test] public async Task ASavedModel_IsReadBack()
        => await Saved((setting, _) => setting.Model = "jev-saved",
            async setting => await Assert.That(setting.Model.ToString()).IsEqualTo("jev-saved"));

    // compared here, never by the assert: one that fails shows what it was given, which may be the environment's real key
    [Test] public async Task ASavedKey_IsReadBack()
        => await Saved((setting, context) => setting.Key = context.Secret("saved-key-2"),
            async setting => await Assert.That(setting.Key.Characters == "saved-key-2").IsTrue());

    [Test] public async Task TheKey_IsNeverShown()
    {
        await Set("%!llm.decider.setting.key%", "shown-never-3");

        var setting = await Variable("%!llm.decider.setting%").Start(Ctx);
        var written = (await Ctx.Format("application/json").Serialize(setting, Ctx).Value())!.ToString();

        await Assert.That(written).DoesNotContain("shown-never-3");
    }
}
