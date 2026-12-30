using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// A replay is a wire arriving twice: an arrival's nonce is presented once — by the first verify of the layer that
/// arrival's read birthed — and every copy of that Data shares it. So a value that arrived verifies and names its signer
/// as often as it is asked; the same wire decoded again is NonceReplay.
/// </summary>
public class ArrivedSignatureTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_arrived_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir);
        _app.TestIdentity();
    }

    [After(Test)]
    public async Task Cleanup()
    {
        await _app.DisposeAsync();
        if (System.IO.Directory.Exists(_tempDir)) System.IO.Directory.Delete(_tempDir, true);
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;
    private global::app.type.kind.@this Plang => _app.type.list.Mime("application/plang");

    // the wire read and opened: the Data checks the signature it arrived in at its first open
    private async Task<Data> Opened(byte[] wire)
    {
        var read = await Plang.Decode(wire, Ctx, global::app.View.Out);
        if (read.Success) await read.Value();
        return read;
    }

    private async Task<Data> Program(string module, string action, params (string, object?)[] properties)
        => await global::PLang.Tests.Shared.Make.Action(Ctx, module, action, properties).Start(Ctx);

    private async Task<Data> Read(string path)
        => await new global::app.type.item.variable.@this(path, _app.type.list).Start(Ctx);

    // a signed order, sent: the bytes that cross
    private async Task<byte[]> Sent()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var signed = await Program("signing", "sign", ("Data", "%order%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("signed", signed);
        using var wire = new System.IO.MemoryStream();
        await (await Plang.Encode(wire, signed, Ctx, global::app.View.Out)).IsSuccess();
        return wire.ToArray();
    }

    private async Task<Data> Arrived(byte[] wire)
    {
        var arrived = await Opened(wire);
        await arrived.IsSuccess();
        await Ctx.Variable.Set("arrived", arrived);
        return arrived;
    }

    [Test]
    public async Task AnArrivedValue_Verifies()
    {
        await Arrived(await Sent());

        await (await Program("signing", "verify", ("Data", "%arrived%"))).IsSuccess();
        await (await Program("signing", "verify", ("Data", "%arrived%"))).IsSuccess();
    }

    [Test]
    public async Task AnArrivedValue_NamesItsSigner()
    {
        await Arrived(await Sent());
        var signer = await Read("signed!signature.identity");
        await signer.IsSuccess();

        var identity = await Read("arrived!signature.identity");

        await identity.IsSuccess();
        await Assert.That((await identity.Value())?.ToString()).IsEqualTo((await signer.Value())?.ToString());
    }

    // a copy holds the same arrival: its nonce already presented, never presented again
    [Test]
    public async Task ACopyOfAnArrivedValue_Verifies()
    {
        var arrived = await Arrived(await Sent());
        await (await Program("signing", "verify", ("Data", "%arrived%"))).IsSuccess();
        await Ctx.Variable.Set("copy", arrived.Copy("copy"));

        await (await Program("signing", "verify", ("Data", "%copy%"))).IsSuccess();
    }

    [Test]
    public async Task TheSameWire_DecodedTwice_IsReplayTheSecondTime()
    {
        var wire = await Sent();
        await (await Opened(wire)).IsSuccess();

        var again = await Opened(wire);

        await Assert.That(again.Error?.Key).IsEqualTo("NonceReplay");
    }

    // A step that caches under an arrival's nonce: a step named "nonce:<n>" as its key, kept for a minute.
    private async Task<Data> CachedUnder(string signer, string nonce, string variable)
    {
        var set = global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(Ctx, "Name", $"%{variable}%", "variable"), ("Value", "the step's own"));
        var cached = global::PLang.Tests.Shared.Make.Action(Ctx, "on", "cache",
            ("Duration", TimeSpan.FromMinutes(1)), ("Key", $"nonce:{signer}:{nonce}"));
        var goal = global::PLang.Tests.Shared.Make.Goal(Ctx, "Cached",
            global::PLang.Tests.Shared.Make.Step($"set %{variable}%, cache it under the nonce", set, cached));
        return await goal.Start(Ctx);
    }

    // a step's cache key is the step's, never an arrival's nonce: one cached under it first leaves the arrival to arrive
    // once, and the same wire again is replay
    [Test]
    public async Task AStepCachedUnderANonceFirst_TheArrivalArrivesOnce()
    {
        var wire = await Sent();
        // the nonce as the wire says it, read off its bytes: a decode between actors would arrive it
        var nonce = System.Text.Json.Nodes.JsonNode.Parse(wire)!["nonce"]!.GetValue<string>();
        var signer = System.Text.Json.Nodes.JsonNode.Parse(wire)!["identity"]!.GetValue<string>();
        await (await CachedUnder(signer, nonce, "first")).IsSuccess();

        await (await Opened(wire)).IsSuccess();
        await Assert.That((await Opened(wire)).Error?.Key).IsEqualTo("NonceReplay");
    }

    // a step cached under a nonce that arrived does its own work: it never reads the arrival's entry
    [Test]
    public async Task AStepCachedUnderANonceThatArrived_DoesItsOwnWork()
    {
        var wire = await Sent();
        // the send's: only the nonce on top is counted
        var sender = (await Arrived(wire)).Sender!;
        var (signer, nonce) = (sender.Identity.PublicKey, sender.Nonce.ToString());
        await Assert.That(nonce).IsEqualTo(System.Text.Json.Nodes.JsonNode.Parse(wire)!["nonce"]!.GetValue<string>());

        // the step names the very key the arrival is kept under, or this guards nothing
        await Assert.That(await _app.Cache.GetAsync($"nonce:{signer}:{nonce}")).IsNotNull();

        await (await CachedUnder(signer, nonce, "after")).IsSuccess();

        await Assert.That((await (await Read("after")).Value())?.ToString()).IsEqualTo("the step's own");
        await Assert.That((await Opened(wire)).Error?.Key).IsEqualTo("NonceReplay");
    }

    // a callback off the wire arrives once, as any signed value from another actor does: the first goes on through the
    // resume door (an empty one holds no frame to go on from), the same wire read again is replay
    [Test]
    public async Task ACallbackWire_DecodedTwice_IsReplayTheSecondTime()
    {
        var context = _app.actor.list.User.Context;
        var signed = await (await context.App.Identity()).Sign(
            new Data("callback", context.EmptySnapshot(), context: context), global::app.View.Snapshot, null, null, context,
            asserted: _ => [global::app.snapshot.@this.Contract]);
        using var sent = new System.IO.MemoryStream();
        await (await Plang.Encode(sent, signed, context, global::app.View.Out)).IsSuccess();

        var first = await new global::app.module.callback.start(context) { Callback = await Plang.Decode(sent.ToArray(), context, global::app.View.Out) }.Start();
        await Assert.That(first.Error?.Key).IsEqualTo("NoFrameToResume");

        // the same wire again never arrives: its read is the replay
        var again = await Plang.Decode(sent.ToArray(), context, global::app.View.Out);
        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");
    }

    [Test]
    public async Task TheSameWire_DecodedAtOnce_ArrivesOnce()
    {
        var wire = await Sent();

        var reads = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Opened(wire))));

        await Assert.That(reads.Count(r => r.Success)).IsEqualTo(1);
        await Assert.That(reads.Where(r => !r.Success).All(r => r.Error!.Key == "NonceReplay")).IsTrue();
    }

    // the nonce is remembered while the arrival's window runs: the same wire inside it is replay; past it, expired
    [Test]
    public async Task TheNonce_IsRememberedForTheWindow()
    {
        var wire = await Sent();
        await Arrived(wire);

        await Assert.That((await Opened(wire)).Error?.Key).IsEqualTo("NonceReplay");

        // a window the wire is past already
        Ctx.Setting.Set("app.module.signing.setting.expiry", Ctx.Ok(Ctx.Duration(TimeSpan.FromMilliseconds(1))));
        await Assert.That((await Opened(wire)).Error?.Key).IsEqualTo("Expired");
    }

    // how long a nonce is remembered is the machine's time, never a variable's: a program that sets %NowUtc% to the last
    // moment of the window has it forgotten no sooner, and moving it after, either way, opens the wire no second time
    [Test]
    public async Task AWireSeenOnce_IsAReplay_WhateverNowUtcIsSetTo()
    {
        var wire = await Sent();
        // the window runs from when it was sent
        var created = System.Text.Json.Nodes.JsonNode.Parse(wire)!["created"]!.GetValue<DateTimeOffset>();
        await Ctx.SetNowUtc(created.AddMinutes(5).AddMilliseconds(-1));
        await (await Opened(wire)).IsSuccess();
        await Task.Delay(50);

        foreach (var at in new[] { created, created.AddYears(-20), created.AddYears(20) })
        {
            await Ctx.SetNowUtc(at);
            await Assert.That((await Opened(wire)).Error?.Key).IsEqualTo("NonceReplay").Because($"%NowUtc% is {at:O}");
        }
    }

    // a signature's nonce is the machine's, never a variable's: a program that names a variable %GUID% signs each with
    // another
    [Test]
    public async Task TwoSignatures_AfterGuidIsSet_HoldTwoNonces()
    {
        await (await Step("variable.set(Name=%GUID%, Value=\"11111111-1111-1111-1111-111111111111\", Type=\"guid\")")).IsSuccess();
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });

        var first = await Program("signing", "sign", ("Data", "%order%"));
        var second = await Program("signing", "sign", ("Data", "%order%"));

        await first.IsSuccess();
        await second.IsSuccess();
        await Assert.That(second.Signature!.First.Nonce.ToString()).IsNotEqualTo(first.Signature!.First.Nonce.ToString());
    }

    // a signature layer planted inside a signed value, claiming another signer: refused with the outer, or the inner
    // reads as unsigned — never as signed by whom it claims
    // the wire with its value changed after signing, its signature kept
    private async Task<byte[]> Tampered()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(await Sent())!;
        global::PLang.Tests.Shared.WireLayers.Record(node)["value"]!["total"] = 500;
        return System.Text.Encoding.UTF8.GetBytes(node.ToJsonString());
    }

    // the read that sets a signature checks it, in plang's own store's view too: a value changed after signing is the
    // read's failure, and nothing is handed on
    [Test]
    public async Task ATamperedLayer_ReadFromTheStore_IsRefusedAtItsRead()
    {
        var read = await Plang.Decode(await Tampered(), Ctx, global::app.View.Store);

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // between actors the decode is the truster: a value changed after signing never arrives
    [Test]
    public async Task ATamperedWire_DecodedBetweenActors_IsRefused()
    {
        var arrived = await Opened(await Tampered());

        await arrived.IsFailure();
        await Assert.That(arrived.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    // a read hands the Data it read on as it is: the signed Data is the one its layer holds, never a copy of it
    [Test]
    public async Task AnArrivedValue_IsTheDataItsLayerHolds()
    {
        var arrived = await Arrived(await Sent());

        await Assert.That(ReferenceEquals(arrived.Signature!.First.Data, arrived)).IsTrue();
    }

    // a value signed while its content is still unread (json not yet parsed, as a step's literal is) verifies after it is
    // read: what a signature covers is the value, never the form it was held in when it was signed
    [Test]
    public async Task AValueSignedUnread_VerifiesAfterItIsRead()
    {
        await (await (await Ctx.Action("variable.set(Name=%order%, Value={\"total\": 5})")).Start(Ctx)).IsSuccess();
        var signed = await Program("signing", "sign", ("Data", "%order%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("signed", signed);

        await Assert.That((await (await Read("signed.total")).Value())?.ToString()).IsEqualTo("5");
        await (await Program("signing", "verify", ("Data", "%signed%"))).IsSuccess();
    }

    // a change drops the signature of the Data it changes, and of the Data that holds it; a copy that changes nothing keeps it
    // a step as the builder writes it, run
    private async Task<global::app.data.@this> Step(string formal) => await (await Ctx.Action(formal)).Start(Ctx);

    private async Task<global::app.data.@this> SignedOrder()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["a"] = new Dictionary<string, object?> { ["b"] = 1L } });
        var signed = await Program("signing", "sign", ("Data", "%order%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("signed", signed);
        return signed;
    }

    // trust is settled by the read; time is a live fact the signature answers now: past the expiry its signer named, the
    // Data still opens, and its signature says it has expired, for whoever trusts a window to ask
    [Test]
    public async Task AValueSignedHere_PastItsExpiry_OpensAndSaysItHasExpired()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var signed = await Program("signing", "sign", ("Data", "%order%"), ("Expires", Ctx.Duration(TimeSpan.FromSeconds(3))));
        await signed.IsSuccess();
        await Assert.That((await signed.Signature!.First.Expired(Ctx)).Value).IsFalse();

        while (DateTimeOffset.UtcNow <= signed.Signature!.First.Expires!.Value) await Task.Delay(100);
        await signed.Value();

        await signed.IsSuccess();
        await Assert.That((await signed.Signature!.First.Expired(Ctx)).Value).IsTrue();
    }

    [Test]
    public async Task AWriteIntoAMember_UnsignsTheValue()
    {
        await SignedOrder();
        await (await Step("variable.set(Name=%signed.a%, Value=2)")).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("signed")).Signature).IsNull();
    }

    [Test]
    public async Task AWriteThroughAHop_UnsignsTheValueItIsIn()
    {
        await SignedOrder();
        await (await Step("variable.set(Name=%signed.a.b%, Value=2)")).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("signed")).Signature).IsNull();
    }

    [Test]
    public async Task ASignedValueNestedInAnother_LosesItsSignature_WhenAWriteLandsBelowIt()
    {
        await Ctx.Variable.Set("inner", new Dictionary<string, object?> { ["b"] = new Dictionary<string, object?> { ["c"] = 1L } });
        var signed = await Program("signing", "sign", ("Data", "%inner%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("outer", new Dictionary<string, object?> { ["a"] = signed });
        await Assert.That((await Read("outer.a")).Signature).IsNotNull();

        await (await Step("variable.set(Name=%outer.a.b.c%, Value=2)")).IsSuccess();

        await Assert.That((await Read("outer.a")).Signature).IsNull();
    }

    // on the value it is a change to what was signed; about the value it isn't
    [Test]
    [Arguments(".", false)]
    [Arguments("!", true)]
    public async Task AWrittenProperty_UnsignsTheValue_UnlessItIsAboutIt(string on, bool signed)
    {
        await SignedOrder();
        await (await Step($"variable.set(Name=%signed{on}note%, Value=\"changed\")")).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("signed")).Signature != null).IsEqualTo(signed);
    }

    // an edit in place (the list actions) changes the very Data the name holds: it holds no signature after, and verify
    // names it unsigned
    [Test]
    [Arguments("list.add(ListName=%items%, Value=3)")]
    [Arguments("list.remove(ListName=%items%, Value=1)")]
    [Arguments("list.reverse(ListName=%items%)")]
    [Arguments("list.set(ListName=%items%, Index=0, Value=9)")]
    public async Task AnEditInPlace_UnsignsTheList(string edit)
    {
        await Ctx.Variable.Set("raw", new List<object?> { 1L, 2L });
        var signed = await Program("signing", "sign", ("Data", "%raw%"));
        await signed.IsSuccess();
        await Ctx.Variable.Set("items", signed);
        await Assert.That((await Ctx.Variable.Get("items")).Signature).IsNotNull();

        await (await Step(edit)).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("items")).Signature).IsNull();
        await Assert.That((await Program("signing", "verify", ("Data", "%items%"))).Error?.Key).IsEqualTo("NoSignature");
    }

    // signing owns what it signs: a change to the value it was signed from never reaches the signed one, which stays
    // signed and verifies
    [Test]
    public async Task AChangeToTheValueSignedFrom_LeavesTheSignedOne()
    {
        await Ctx.Variable.Set("x", new Dictionary<string, object?> { ["total"] = 5L });
        await Ctx.Variable.Set("sx", await Program("signing", "sign", ("Data", "%x%")));

        await (await Step("variable.set(Name=%x.total%, Value=9)")).IsSuccess();

        await Assert.That((await (await Read("sx.total")).Value())?.ToString()).IsEqualTo("5");
        await Assert.That((await Ctx.Variable.Get("sx")).Signature).IsNotNull();
        await (await Program("signing", "verify", ("Data", "%sx%"))).IsSuccess();
    }

    [Test]
    public async Task AnAddToTheListSignedFrom_LeavesTheSignedOne()
    {
        await Ctx.Variable.Set("x", new List<object?> { 1L, 2L });
        await Ctx.Variable.Set("sx", await Program("signing", "sign", ("Data", "%x%")));

        await (await Step("list.add(ListName=%x%, Value=3)")).IsSuccess();

        await Assert.That((await (await Read("sx")).Value())?.ToString()).DoesNotContain("3");
        await Assert.That((await Ctx.Variable.Get("sx")).Signature).IsNotNull();
        await (await Program("signing", "verify", ("Data", "%sx%"))).IsSuccess();
    }

    [Test]
    public async Task ACopyThatChangesNothing_KeepsItsSignature()
    {
        await SignedOrder();
        await (await Step("variable.set(Name=%copy%, Value=%signed%)")).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("copy")).Signature).IsNotNull();
        await (await Program("signing", "verify", ("Data", "%copy%"))).IsSuccess();
    }

    // a signed value set to a second variable is held twice: a change through the copy leaves the first as it was
    // signed, and still signed; the copy holds no signature
    [Test]
    public async Task AChangeThroughACopy_LeavesTheSignedValueItCameFrom()
    {
        await SignedOrder();
        await (await Step("variable.set(Name=%copy%, Value=%signed%)")).IsSuccess();

        await (await Step("variable.set(Name=%copy.a.b%, Value=9)")).IsSuccess();

        await Assert.That((await (await Read("signed.a.b")).Value())?.ToString()).IsEqualTo("1");
        await (await Program("signing", "verify", ("Data", "%signed%"))).IsSuccess();
        await Assert.That((await Ctx.Variable.Get("copy")).Signature).IsNull();
    }

    // a signed value added to a list is held twice: a change through the list's row leaves the variable's value as it
    // was signed, and still signed
    [Test]
    public async Task AChangeThroughAListRow_LeavesTheSignedValueItCameFrom()
    {
        await SignedOrder();
        await Ctx.Variable.Set("outer", new List<object?>());
        await (await Step("list.add(ListName=%outer%, Value=%signed%)")).IsSuccess();

        await (await Step("variable.set(Name=%outer[0].a.b%, Value=9)")).IsSuccess();

        await Assert.That((await (await Read("signed.a.b")).Value())?.ToString()).IsEqualTo("1");
        await (await Program("signing", "verify", ("Data", "%signed%"))).IsSuccess();
        await Assert.That((await Read("outer[0]")).Signature).IsNull();
    }

    // ... and the other way: a change through the variable leaves the list's row as it was signed, and still signed
    [Test]
    public async Task AChangeThroughTheVariable_LeavesTheSignedRowInTheList()
    {
        await SignedOrder();
        await Ctx.Variable.Set("outer", new List<object?>());
        await (await Step("list.add(ListName=%outer%, Value=%signed%)")).IsSuccess();

        await (await Step("variable.set(Name=%signed.a.b%, Value=9)")).IsSuccess();

        await Assert.That((await (await Read("outer[0].a.b")).Value())?.ToString()).IsEqualTo("1");
        await (await Program("signing", "verify", ("Data", "%outer[0]%"))).IsSuccess();
        await Assert.That((await Ctx.Variable.Get("signed")).Signature).IsNull();
    }

    // a signed value handed to a goal call and changed inside leaves the caller's value as it was signed, and still signed
    [Test]
    public async Task ASignedArgument_ChangedInTheCalledGoal_LeavesTheCallersSigned()
    {
        await SignedOrder();
        _app.goal.list.Add(global::PLang.Tests.Shared.Make.Goal(Ctx, "Change",
            global::PLang.Tests.Shared.Make.Step("set %order.a.b% = 9",
                global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
                    global::PLang.Tests.Shared.Make.Param(Ctx, "Name", "%order.a.b%", "variable"), ("Value", 9L)))));

        await (await global::PLang.Tests.Shared.Make.Call(Ctx, "Change", ("order", "%signed%")).Start(Ctx)).IsSuccess();

        await Assert.That((await (await Read("signed.a.b")).Value())?.ToString()).IsEqualTo("1");
        await (await Program("signing", "verify", ("Data", "%signed%"))).IsSuccess();
    }

    [Test]
    public async Task ChangingACopy_LeavesTheOriginalSigned()
    {
        await SignedOrder();
        await (await Step("variable.set(Name=%copy%, Value=%signed%)")).IsSuccess();
        await (await Step("variable.set(Name=%copy.a.b%, Value=2)")).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("copy")).Signature).IsNull();
        await Assert.That((await Ctx.Variable.Get("signed")).Signature).IsNotNull();
        await (await Program("signing", "verify", ("Data", "%signed%"))).IsSuccess();
    }

    // a value whose read throws: what a failed Data holds is never read
    private sealed class Unreadable : global::app.type.item.@this
    {
        public Unreadable(global::app.type.@this type) : base(type) { }

        public override System.Threading.Tasks.ValueTask<global::app.type.item.@this> Value(global::app.data.@this data)
            => throw new System.InvalidOperationException("a failed Data's value was read");
    }

    // a failed Data is signed as its failure: signing it answers the signed failure, its value its app's null
    [Test]
    public async Task AFailedData_IsSignedAsItsFailure()
    {
        var failed = new global::app.data.@this("order", new Dictionary<string, object?> { ["total"] = 5L }, context: Ctx);
        failed.Fail(new global::app.error.@this("the order could not be read", "OrderUnread", 400));
        await Ctx.Variable.Set("order", failed);

        var signed = await Program("signing", "sign", ("Data", "%order%"));

        await Assert.That(signed.Error?.Key).IsEqualTo("OrderUnread");
        await Assert.That(signed.Signature).IsNotNull();
        await Assert.That(await signed.Value()).IsTypeOf<global::app.type.item.@null.@this>();
    }

    // a failed Data gives nothing: its value is its app's null, and what it holds is never read
    [Test]
    public async Task AFailedData_GivesItsEmptyValue_AndNeverReadsWhatItHolds()
    {
        var failed = new global::app.data.@this("order", new Unreadable(Ctx.App.type.list["item"]), context: Ctx);
        failed.Fail(new global::app.error.@this("the order could not be read", "OrderUnread", 400));

        await Assert.That(await failed.Value()).IsTypeOf<global::app.type.item.@null.@this>();
        await Assert.That(failed.Peek()).IsTypeOf<Unreadable>();
    }

    // the wire signs the write, not the Data it carries: a literal sent unread, then read, then sent again arrives good
    // both times, each send with its own nonce, and the variable holds no signature after either
    private async Task<global::app.data.@this> Sent(global::app.data.@this data)
    {
        using var wire = new System.IO.MemoryStream();
        await (await Plang.Encode(wire, data, Ctx, global::app.View.Out)).IsSuccess();
        return await Plang.Decode(wire.ToArray(), Ctx, global::app.View.Out);
    }

    [Test]
    public async Task ALiteralSentUnread_ThenRead_ThenSentAgain_ArrivesGoodBothTimes()
    {
        await (await (await Ctx.Action("variable.set(Name=%order%, Value={\"total\": 5})")).Start(Ctx)).IsSuccess();
        var order = await Ctx.Variable.Get("order");

        var first = await Sent(order);
        await first.IsSuccess();
        await Assert.That((await (await Read("order.total")).Value())?.ToString()).IsEqualTo("5");
        var second = await Sent(order);
        await second.IsSuccess();
        await Ctx.Variable.Set("first", first);
        await Ctx.Variable.Set("second", second);
        await (await Program("signing", "verify", ("Data", "%first%"))).IsSuccess();
        await (await Program("signing", "verify", ("Data", "%second%"))).IsSuccess();
    }

    [Test]
    public async Task TwoSendsOfOneUnsignedData_CarryTwoNonces()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var order = await Ctx.Variable.Get("order");

        var first = await Sent(order);
        var second = await Sent(order);
        await first.IsSuccess();
        await second.IsSuccess();
        await Assert.That(second.Signature!.First.Nonce.ToString()).IsNotEqualTo(first.Signature!.First.Nonce.ToString());
    }

    [Test]
    public async Task AfterASend_TheVariableHoldsNoSignature()
    {
        await (await (await Ctx.Action("variable.set(Name=%order%, Value={\"total\": 5})")).Start(Ctx)).IsSuccess();
        await (await Sent(await Ctx.Variable.Get("order"))).IsSuccess();

        await Assert.That((await Ctx.Variable.Get("order")).Signature).IsNull();
    }

    // signing puts the signature on the Data it signs: the signed Data is the one its layer holds, as after a read
    [Test]
    public async Task ASignedValue_IsTheDataItsLayerHolds()
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5 });
        var signed = await Program("signing", "sign", ("Data", "%order%"));

        await signed.IsSuccess();
        await Assert.That(ReferenceEquals(signed.Signature!.First.Data, signed)).IsTrue();
    }

    // signing makes a new signed value: a literal is the program's, shared by every run, and a run never writes it — two
    // runs sign twice (two nonces), and the step's literal holds no signature after either
    [Test]
    public async Task ALiteralSignedTwice_IsTwoSignatures_AndTheLiteralStaysUnsigned()
    {
        var action = global::PLang.Tests.Shared.Make.Action(Ctx, "signing", "sign", ("Data", "hello"));

        var first = await action.Start(Ctx);
        var second = await action.Start(Ctx);

        await first.IsSuccess();
        await second.IsSuccess();
        await Assert.That(first.Signature!.First.Nonce.ToString()).IsNotEqualTo(second.Signature!.First.Nonce.ToString());
        await Assert.That(action["Data"]!.Data(Ctx).Signature).IsNull();
    }

    [Test]
    public async Task ANestedLayer_PlantedInASignedValue_IsRefusedWithTheOuter()
    {
        var planted = System.Text.Json.Nodes.JsonNode.Parse(await Sent())!;
        planted["identity"] = "someone-else";
        await Ctx.Variable.Set("outer", new Dictionary<string, object?> { ["inner"] = "placeholder" });
        var outer = await Program("signing", "sign", ("Data", "%outer%"));
        await outer.IsSuccess();
        using var stream = new System.IO.MemoryStream();
        await (await Plang.Encode(stream, outer, Ctx, global::app.View.Out)).IsSuccess();
        var node = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        global::PLang.Tests.Shared.WireLayers.Record(node)["value"]!["inner"] = planted;

        var arrived = await Opened(System.Text.Encoding.UTF8.GetBytes(node.ToJsonString()));

        await arrived.IsFailure();
        await Assert.That(arrived.Error!.Key).IsEqualTo("DataHashMismatch");
    }
}
