using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// The ways a value that arrived closed may be signed or kept by the app (security v11). By none of them does it open by
/// itself in a later run: the app signing it says who handed it on, never that the app encrypted it. Each ends with a
/// decrypt, so "closed" is said of a value that is there.
/// </summary>
public partial class EncryptionTests
{
    private async Task StaysClosed(string at)
    {
        await Closed(at);
        await Into("back", $"crypto.decrypt(Value=%{at}%)");
        await Holds("back");
    }

    // loaded, never read or asked: the way a goal that signs what it is handed reaches it
    [Test]
    public async Task AFileOnlyLoaded_SignedAndSaved_StaysClosed()
    {
        await SignedByAnother();
        await Load("order.plang", "got");
        await Into("signed", "signing.sign(Data=%got%)");
        await Save("signed", "again.plang");
        await NextRun();

        await Load("again.plang", "kept");

        await StaysClosed("kept");
    }

    // what it is encrypted inside opens, being the app's own; what arrived is still closed in there
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnArrivedValue_EncryptedByTheApp_IsStillClosedInside(bool read)
    {
        await SignedByAnother();
        await Load("order.plang", "got");
        if (read) await Read("got!signature.identity");
        await Encrypt("got", "twice");
        await Save("twice", "twice.plang");
        await NextRun();

        await Load("twice.plang", "kept");

        // one decrypt gives the order only when the outer layer opened by itself and the inner one did not
        await StaysClosed("kept");
        // and saved again and read again, each read in a run of its own: twice in one run is a replay
        await NextRun();
        await Load("twice.plang", "once");
        await Save("once", "once.plang");
        await NextRun();
        await Load("once.plang", "last");
        await StaysClosed("last");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnArrivedValue_InARunSavedAndResumed_StaysClosed(bool read)
    {
        await SignedByAnother();
        await Load("order.plang", "got");
        if (read) await Read("got!signature.identity");
        var saved = await _app.Snapshot(Ctx).Saved().Text(Ctx);
        await NextRun();

        await _app.Restore(await Ctx.Snapshot(saved), Ctx);

        await StaysClosed("got");
    }

    [Test]
    public async Task AnArrivedValue_InASavedSetting_StaysClosed()
    {
        await Arrived();
        await Done("variable.set(Name=%!terminal.setting.environment%, Value={\"form\": %got%})");
        await Done("setting.save(Setting=%!terminal.setting%)");
        await NextRun();

        await Into("kept", "variable.set(Name=%kept%, Value=%!terminal.setting.environment%)");

        await StaysClosed("kept.form");
    }

    [Test]
    public async Task AnArrivedValue_ThroughTheCache_ThenSigned_StaysClosed()
    {
        await Arrived();
        await _app.Cache.SetAsync("order", await Ctx.Variable.Get("got"),
            new global::app.goal.step.CacheSettings { DurationMs = 60_000 });
        await Ctx.Variable.Set("cached", await _app.Cache.GetAsync("order"));
        await Into("signed", "signing.sign(Data=%cached%)");
        await Save("signed", "again.plang");
        await NextRun();

        await Load("again.plang", "kept");

        await StaysClosed("kept");
    }

    // no action of plang's calls a sub app, so the test hands the value over as goal.call binds a parameter, a copy under
    // the name, and takes the answer back
    [Test]
    public async Task AnArrivedValue_ToASubAppAndBack_ThenSigned_StaysClosed()
    {
        await Arrived();
        var maker = _app;
        var sub = maker.actor.list.User.Sub(System.IO.Directory.CreateDirectory(File("sub")).FullName);
        _apps.Insert(0, sub);
        var got = await Ctx.Variable.Get("got");

        _app = sub;
        await Ctx.Variable.Set("form", got.Copy("form"));
        var answer = await Done("signing.sign(Data=%form%)");
        _app = maker;
        await Ctx.Variable.Set("answer", answer.Copy("answer"));
        await Into("signed", "signing.sign(Data=%answer%)");
        await Save("signed", "again.plang");
        await NextRun();

        await Load("again.plang", "kept");

        await StaysClosed("kept");
    }
}
