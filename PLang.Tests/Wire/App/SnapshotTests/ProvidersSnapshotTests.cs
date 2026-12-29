using app.module.code;

namespace PLang.Tests.App.SnapshotTests;

public class ProvidersSnapshotTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    // A provider registered in-process: no DLL brought it.
    public sealed class CustomGrep : global::app.data.code.IGrep
    {
        public string Name => "custom";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }
        public Data Grep(Data data, string pattern, int contextLines = 0) => data.Context.Ok(true);
        public Data GrepCount(Data data, string pattern) => data.Context.Ok(0L);
    }

    private static string Fixture(string name) => System.IO.Path.GetFullPath(System.IO.Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "Shared", "Fixtures", "dlls", name + ".dll"));

    // TypeProvider.dll brings one plang type (money) and no providers; TestProvider.dll brings the test-signing provider.
    private static readonly string TypeProviderDll = Fixture("TypeProvider");
    private static readonly string TestProviderDll = Fixture("TestProvider");

    // The DLL at its OS location, the app given access to read and run it: a DLL outside the app's folder is refused
    // otherwise.
    private static async Task<global::app.type.item.path.@this> Granted(global::app.@this app, string dll)
    {
        var context = app.actor.list.User.Context;
        var path = global::app.type.item.path.@this.Resolve(new System.Uri(dll).AbsoluteUri, context);
        await app.Give(path.Location(context.Filesystem)!, global::app.type.item.path.verb.read, global::app.type.item.path.verb.execute);
        return path;
    }

    // `load code '<dll>'`, as a step runs it.
    private static async Task Load(global::app.@this app, string dll)
    {
        var context = app.actor.list.User.Context;
        await (await new global::app.module.code.load(context)
        { Path = context.Ok<global::app.type.item.path.@this>(await Granted(app, dll)) }.Start()).IsSuccess();
    }

    [Test]
    public async Task Code_ThroughText_ADllThatBroughtOnlyTypes_IsLoadedAgain()
    {
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        var context = src.actor.list.User.Context;
        await Load(src, TypeProviderDll);
        var text = await src.Snapshot(context).Saved().Text(context);

        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        await Granted(dst, TypeProviderDll);
        await Assert.That(dst.type.list.Contains("money")).IsFalse();
        await dst.Restore(await into.Snapshot(text), into);

        await Assert.That(dst.type.list.Contains("money")).IsTrue();
    }

    [Test]
    public async Task Code_ThroughText_ADllAddedAsModules_IsAddedAgainTheSameWay()
    {
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        var context = src.actor.list.User.Context;
        var added = await new global::app.module.module.Add(context)
        {
            Path = context.Ok<global::app.type.item.path.@this>(await Granted(src, TypeProviderDll)),
            Namespace = context.Ok<global::app.type.item.text.@this>(new global::app.type.item.text.@this("TypeProvider", src.type.list["text"])),
        }.Start();
        await added.IsSuccess();
        var text = await src.Snapshot(context).Saved().Text(context);

        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        await Granted(dst, TypeProviderDll);
        var snap = await into.Snapshot(text);
        var record = await (await (await snap.Node("app.code")).Rows("dll", into)).Single().Value<global::app.module.code.dll.@this>();
        await Assert.That(record is global::app.module.code.dll.added.@this { Namespace: "TypeProvider" }).IsTrue();
        await dst.Restore(snap, into);

        await Assert.That(dst.type.list.Contains("money")).IsTrue();
    }

    [Test]
    public async Task Code_ThroughText_ALoadedProvider_ComesBack_WithTheDefaultChosenAfterIt()
    {
        // the DLL's provider is taken in again before the defaults are applied — a default naming it then finds it. Plain
        // apps: a test app's own signing mock answers to the fixture provider's name.
        // two folders, one app: a snapshot goes on only in the app (by name) that saved it
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-dll-" + System.Guid.NewGuid().ToString("N")[..8]);
        await using var src = global::PLang.Tests.Root.App(System.IO.Path.Combine(root, "src", "app"));
        src.TestIdentity();
        var context = src.actor.list.User.Context;
        await Load(src, TestProviderDll);
        await src.Code.SetDefault(typeof(global::app.module.signing.code.ISigning), "test-signing").IsSuccess();
        var snap = (await src.Snapshot(context).Saved());

        // one record of the DLL: its provider is no registration of its own, and the override names its kind by plang name
        await Assert.That((await snap.Node("app.code.provider")).CountRaw).IsEqualTo(0);
        await Assert.That(await (await snap.Node("app.code.default")).Text("signing", context)).IsEqualTo("test-signing");

        var text = await snap.Text(context);
        await using var dst = global::PLang.Tests.Root.App(System.IO.Path.Combine(root, "dst", "app"));
        dst.TestIdentity();
        var into = dst.actor.list.User.Context;
        await Granted(dst, TestProviderDll);
        await dst.Restore(await into.Snapshot(text), into);

        var signing = dst.Code.Get<global::app.module.signing.code.ISigning>();
        await Assert.That(signing.Error).IsNull();
        await Assert.That(((ICode)signing.Provider!).Name).IsEqualTo("test-signing");
    }

    // What a run took in is the run's: a DLL it loaded comes back in a fresh app, and its provider answers there. Read
    // only through what the app answers, never the snapshot's layout. Plain apps: a test app's own signing mock answers
    // to the fixture provider's name.
    [Test]
    public async Task ADllTheRunLoaded_ComesBackInAFreshApp_AndItsProviderAnswers()
    {
        // two folders, one app: a snapshot goes on only in the app (by name) that saved it
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-dll-" + System.Guid.NewGuid().ToString("N")[..8]);
        await using var src = global::PLang.Tests.Root.App(System.IO.Path.Combine(root, "src", "app"));
        src.TestIdentity();
        var context = src.actor.list.User.Context;
        await Load(src, TestProviderDll);
        var text = await src.Snapshot(context).Saved().Text(context);

        await using var dst = global::PLang.Tests.Root.App(System.IO.Path.Combine(root, "dst", "app"));
        dst.TestIdentity();
        var into = dst.actor.list.User.Context;
        await Granted(dst, TestProviderDll);
        await Assert.That(dst.Code.Get<global::app.module.signing.code.ISigning>("test-signing").Provider).IsNull();
        await dst.Restore(await into.Snapshot(text), into);

        var signing = dst.Code.Get<global::app.module.signing.code.ISigning>("test-signing");
        await Assert.That(signing.Error).IsNull();
        await Assert.That(((ICode)signing.Provider!).Name).IsEqualTo("test-signing");
    }

    // A DLL added for its modules comes back added again in a fresh app: what it brought answers there.
    [Test]
    public async Task ADllTheRunAdded_ComesBackInAFreshApp_AndWhatItBroughtAnswers()
    {
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        var context = src.actor.list.User.Context;
        await (await new global::app.module.module.Add(context)
        {
            Path = context.Ok<global::app.type.item.path.@this>(await Granted(src, TypeProviderDll)),
            Namespace = context.Ok<global::app.type.item.text.@this>(new global::app.type.item.text.@this("TypeProvider", src.type.list["text"])),
        }.Start()).IsSuccess();
        var text = await src.Snapshot(context).Saved().Text(context);

        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        await Granted(dst, TypeProviderDll);
        await Assert.That(dst.type.list.Contains("money")).IsFalse();
        await dst.Restore(await into.Snapshot(text), into);

        await Assert.That(dst.type.list.Contains("money")).IsTrue();
    }

    [Test]
    public async Task Code_Start_ADllThatWontLoad_IsTheAnswer()
    {
        // no silent fallback to the system defaults
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        var context = src.actor.list.User.Context;
        await Load(src, TypeProviderDll);
        var text = (await src.Snapshot(context).Saved().Text(context)).Replace("TypeProvider.dll", "ghost-provider.dll");

        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        var started = await (await into.Snapshot(text)).Start(dst, into);

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Key).IsEqualTo("DllNotLoaded");
    }

    [Test]
    public async Task Code_Start_ADllRecordThatDoesntRead_IsTheAnswer()
    {
        // a record with no source would otherwise be dropped, and the run would come back without its DLL
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        var context = src.actor.list.User.Context;
        await Load(src, TypeProviderDll);
        var text = (await src.Snapshot(context).Saved().Text(context)).Replace("\"source\"", "\"elsewhere\"");

        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        var started = await (await into.Snapshot(text)).Start(dst, into);

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Key).IsEqualTo("DllRecordIncomplete");
    }

    [Test]
    public async Task Code_Start_AProviderRegisteredInProcess_AnswersItCantComeBack()
    {
        var src = global::PLang.Tests.Parent.App("/src").Testing();
        src.Code.Register(typeof(global::app.data.code.IGrep), new CustomGrep());
        var snap = (await src.Snapshot(src.actor.list.User.Context).Saved());

        // stored by its kind's plang name and its own, never a C# type name
        var names = await (await snap.Node("app.code.provider")).Rows("grep", src.actor.list.User.Context);
        await Assert.That((await names.Single().Value())?.ToString()).IsEqualTo("custom");

        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var started = await snap.Start(dst, dst.actor.list.User.Context);

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Key).IsEqualTo("ProviderInProcess");
    }

    [Test]
    public async Task Providers_Restore_AnswersTheChoicesError_ForAKindTheRuntimeDoesntDeclare()
    {
        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        var snap = await into.Snapshot("{\"app\": {\"code\": {\"default\": {\"nosuchkind\": \"ghost\"}}}}");
        var started = await snap.Start(dst, into);

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Key).IsEqualTo("ChoiceInvalid");
    }

    [Test]
    [Arguments("\"default\": {\"grep\": null}")]
    [Arguments("\"provider\": {\"grep\": null}")]
    [Arguments("\"provider\": {\"grep\": [null]}")]
    public async Task Providers_Restore_ARowThatHoldsNothing_IsTheAnswer(string row)
    {
        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        var started = await (await into.Snapshot($"{{\"app\": {{\"code\": {{{row}}}}}}}")).Start(dst, into);

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Key).IsEqualTo("SnapshotRowUnread").Because(started.Error.Message);
        await Assert.That(started.Error.Message).Contains("grep");
    }

    [Test]
    public async Task Providers_Restore_HardErrors_OnUnresolvableDefaultSelectionName()
    {
        // the default-selection name doesn't match any registered provider → a hard error
        var dst = global::PLang.Tests.Parent.App("/dst").Testing();
        var into = dst.actor.list.User.Context;
        var snap = await into.Snapshot("{\"app\": {\"code\": {\"default\": {\"grep\": \"phantom\"}}}}");
        var started = await snap.Start(dst, into);

        await Assert.That(started.Success).IsFalse();
    }

    [Test]
    public async Task Providers_BuiltInRegistrations_NotInSnapshot()
    {
        // what a fresh app's registry holds is made again by it — nothing of it is stored
        var app = global::PLang.Tests.Parent.App("/test").Testing();
        var snap = (await app.Snapshot(app.actor.list.User.Context).Saved());

        await Assert.That((await snap.Node("app.code.provider")).CountRaw).IsEqualTo(0);
        await Assert.That((await (await snap.Node("app.code")).Rows("dll", app.actor.list.User.Context)).Count).IsEqualTo(0);
    }
}
