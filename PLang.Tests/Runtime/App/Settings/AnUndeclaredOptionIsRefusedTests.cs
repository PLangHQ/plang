namespace PLang.Tests.App.Settings;

/// <summary>
/// An option a setting doesn't declare is refused: a read or a write of <c>%!&lt;path&gt;.setting.&lt;name&gt;%</c> where
/// the name is no option of it answers <c>SettingUnknown</c> (400), naming the options it takes — a misspelled option is
/// never a value of its own. A declared one reads and writes as before; an actor's own setting is written by no step.
/// </summary>
public class AnUndeclaredOptionIsRefusedTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Root.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
        "plang_undeclared_" + System.Guid.NewGuid().ToString("N")[..8]));
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private global::app.actor.context.@this Context => app.actor.list.User.Context;

    private global::app.type.item.variable.@this Variable(string text)
        => new global::app.type.item.variable.parser.@this(text, app.type.list).Whole!;

    private Task<global::app.data.@this> Set(string text, object value)
        => Variable(text).Set(new global::app.data.@this("value", value, context: Context), Context).AsTask();

    [Test] public async Task AMisspelledOption_Written_IsRefused_NamingTheOptions()
    {
        var set = await Set("%!app.module.llm.setting.modle%", "x");

        await Assert.That(set.Error?.Key).IsEqualTo("SettingUnknown");
        await Assert.That(set.Error!.Status.Code.ToInt32()).IsEqualTo(400);
        await Assert.That(set.Error.Message).Contains("'modle'");
        await Assert.That(set.Error.Message).Contains("model");
        await Assert.That((await (await Variable("%!app.module.llm.setting.model%").Start(Context)).Value())?.ToString()).IsNotEqualTo("x");
    }

    [Test]
    [Arguments("%!app.module.llm.setting.modle%", "model")]
    [Arguments("%!llm.setting.modle%", "model")]
    [Arguments("%!app.module.llm.query.setting.modle%", "model")]
    [Arguments("%!app.channel.setting.formt%", "format")]
    public async Task AnUndeclaredOption_Read_IsRefused_NamingTheOptions(string text, string option)
    {
        var read = await Variable(text).Start(Context);

        await Assert.That(read.Error?.Key).IsEqualTo("SettingUnknown");
        await Assert.That(read.Error!.Message).Contains(option);
    }

    [Test]
    [Arguments("%!app.module.llm.setting.model%")]
    [Arguments("%!app.module.llm.query.setting.model%")]
    public async Task ADeclaredOption_IsWrittenAndRead(string text)
    {
        var set = await Set(text, "a-model");
        await set.IsSuccess();

        var read = await Variable(text).Start(Context);

        await read.IsSuccess();
        await Assert.That((await read.Value())?.ToString()).IsEqualTo("a-model");
    }

    // an option one of the module's actions takes is still the module's to write
    [Test] public async Task AnOptionAnActionOfTheModuleTakes_IsWritten()
    {
        var set = await Set("%!app.module.http.setting.timeout%", 5L);

        await set.IsSuccess();
    }

    // a write past a member that holds nothing names the path as written: a member's answer is named for the member
    [Test] public async Task AWriteUnderAModuleThatIsNone_NamesThePathAsWritten()
    {
        var set = await Set("%!app.module.nomodule.setting.y%", 1L);

        await Assert.That(set.Error?.Key).IsEqualTo("VariableNotFound");
        await Assert.That(set.Error!.Message).IsEqualTo("%!app.module.nomodule% holds nothing, so %!app.module.nomodule.setting.y% has nowhere to be written");
    }

    // the identity actions take a name: on the actor's own identity setting it is written by no step, as its options are
    [Test] public async Task AnActorsOwnSetting_AnOptionItsActionsTake_IsWrittenByNoStep()
    {
        var set = await Set("%!app.module.identity.setting.name%", "someone-else");

        await Assert.That(set.Error?.Key).IsEqualTo("PermissionDenied");
    }
}
