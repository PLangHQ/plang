using PLang.Tests.App.Types.PathTests.Http;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.signing;

/// <summary>
/// `read file 'x.plang', ignore nonce`: the read's Signature names the signing options for that read alone. They are laid
/// on the read's own frame while it runs — the time, hash and signer are still checked, the app's other signing options
/// still read — and are gone when it answers: a later step, and a goal an event starts inside the read, count the nonce.
/// </summary>
public class ReadIgnoreNonceTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_ignorenonce_" + Guid.NewGuid().ToString("N")[..8]);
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

    // a signed order, as plang writes it to be sent: signed now, or ago earlier, with the end its signer named, if any
    private async Task<byte[]> Order(TimeSpan ago = default, string? expires = null)
    {
        await Ctx.Variable.Set("order", new Dictionary<string, object?> { ["total"] = 5L });
        var sign = expires == null
            ? Make.Action(Ctx, "signing", "sign", ("Data", "%order%"))
            : Make.Action(Ctx, "signing", "sign", ("Data", "%order%"), ("Expires", expires));
        var signed = await sign.Start(Ctx);
        await signed.IsSuccess();
        using var wire = new System.IO.MemoryStream();
        await (await Plang.Encode(wire, signed.Earlier(ago), Ctx, global::app.View.Out)).IsSuccess();
        return wire.ToArray();
    }

    // the signed order, written to name
    private async Task Signed(string name, TimeSpan ago = default, string? expires = null)
        => await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(_tempDir, name), await Order(ago, expires));

    // the signed order with its value changed after signing
    private async Task Tampered(string name)
    {
        await Signed(name);
        var file = System.IO.Path.Combine(_tempDir, name);
        var node = System.Text.Json.Nodes.JsonNode.Parse(await System.IO.File.ReadAllBytesAsync(file))!;
        node["value"]!["value"]!["total"] = 500;
        await System.IO.File.WriteAllTextAsync(file, node.ToJsonString());
    }

    // `read file '<name>'`, and with `ignore nonce`: the file action run, in its own frame
    private global::app.goal.step.action.@this Reading(string name, bool ignore = false)
        => ignore
            ? Make.Action(Ctx, "file", "read", ("Path", "/" + name), ("Signature", new Dictionary<string, object?> { ["nonce"] = "ignore" }))
            : Make.Action(Ctx, "file", "read", ("Path", "/" + name));

    private async Task<Data> Read(string name, bool ignore = false) => await Reading(name, ignore).Start(Ctx);

    private async Task<global::app.module.signing.setting.@this> Signing() => await Ctx.Setting.Get<global::app.module.signing.setting.@this>();

    // without the option the second read of one signed file is a replay
    [Test]
    public async Task ReadTwice_TheSecondIsAReplay()
    {
        await Signed("order.plang");
        await (await Read("order.plang")).IsSuccess();

        var again = await Read("order.plang");

        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");
    }

    // with it, the file reads as often as the program reads it
    [Test]
    public async Task IgnoreNonce_ReadTwice_BothPass()
    {
        await Signed("order.plang");

        await (await Read("order.plang", ignore: true)).IsSuccess();
        await (await Read("order.plang", ignore: true)).IsSuccess();
    }

    // the option ignores the nonce, nothing else: a changed value fails, and so does a signature past its signer's end
    [Test]
    public async Task IgnoreNonce_ATamperedFile_Fails()
    {
        await Tampered("order.plang");

        var read = await Read("order.plang", ignore: true);

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch");
    }

    [Test]
    public async Task IgnoreNonce_AnExpiredSignature_Fails()
    {
        await Signed("order.plang", ago: TimeSpan.FromMinutes(6), expires: "PT5M");

        var read = await Read("order.plang", ignore: true);

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("Expired");
    }

    // the option is that read's alone: a plain read of the same file after it counts, and the one after that is a replay
    [Test]
    public async Task AfterAnIgnoreRead_APlainReadCounts()
    {
        await Signed("order.plang");
        await (await Read("order.plang", ignore: true)).IsSuccess();
        await (await Read("order.plang")).IsSuccess();

        var again = await Read("order.plang");

        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");
    }

    // after the read, the signing setting reads as the app has it, and the value the read landed reads through the
    // step's context, never the read's layer
    [Test]
    public async Task AfterAnIgnoreRead_TheSigningSettingCounts()
    {
        await Signed("order.plang");
        var read = await Read("order.plang", ignore: true);
        await read.IsSuccess();

        await Assert.That((await Signing()).Nonce.Value).IsEqualTo(global::app.module.signing.type.nonce.count);
        await Assert.That((await read.Context.Setting.Get<global::app.module.signing.setting.@this>()).Nonce.Value)
            .IsEqualTo(global::app.module.signing.type.nonce.count);
    }

    // the step names the nonce alone: the app's own expiry (1 minute) judges a url's content, not the option's default (5)
    [Test]
    public async Task IgnoreNonce_KeepsTheAppsExpiry()
    {
        Ctx.Setting.Set(Ctx.Setting.Address(typeof(global::app.module.signing.setting.@this), "expiry"),
            (global::app.type.item.duration.@this)TimeSpan.FromMinutes(1));
        using var server = new HttpTestServer();
        var address = server.MapStoredBody(await Order(ago: TimeSpan.FromMinutes(2)), "application/plang");
        await _app.Give(Ctx.Url(address));

        var read = await Make.Action(Ctx, "file", "read", ("Path", address),
            ("Signature", new Dictionary<string, object?> { ["nonce"] = "ignore" })).Start(Ctx);
        if (read.Success) await read.Value();

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("Expired");
    }

    // a goal an event starts inside the read is another execution: its read of another signed file counts its nonce, so
    // the next read of that file is a replay
    [Test]
    public async Task AnEventsGoal_InsideAnIgnoreRead_CountsItsOwnReads()
    {
        await Signed("order.plang");
        await Signed("other.plang");
        var bound = await Make.Action(Ctx, "on", "event", ("Event", "%!app.type.file.on.create%"), ("When", "after"),
            ("Action", Make.Call(Ctx, "Other"))).Start(Ctx);
        await bound.IsSuccess();
        await Ctx.Variable.Set("binding", bound);
        // it runs once: it unbinds itself before its own read lands another file
        _app.goal.list.Add(Make.Goal(Ctx, "Other",
            Make.Step("unbind %binding%", Make.Action(Ctx, "on", "unbind", ("Event", "%binding%"))),
            Make.Step("read file '/other.plang'", Reading("other.plang"))));

        await (await Read("order.plang", ignore: true)).IsSuccess();
        var again = await Read("other.plang");

        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");
    }

    // the layer is the read's run's: what its frame still runs after it (its afters, its error clauses) reads without
    // it, whether the run answered or threw
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFramesLayer_EndsWithTheRun_TheFrameStillRunning(bool throws)
    {
        var setting = await Ctx.call.Setting();
        await using var frame = Ctx.call.Push(Reading("order.plang"), setting);
        var step = global::app.type.item.setting.@this.Create(
            global::app.type.item.@this.Create(new Dictionary<string, object?> { ["nonce"] = "ignore" }, Ctx),
            _app.type.list[typeof(global::app.module.signing.setting.@this)], Ctx.Null("Signature"))!;
        var layer = new global::app.actor.setting.@this(Ctx, Ctx.Setting, step);
        global::app.module.signing.type.nonce? inside = null;

        try
        {
            await frame.Lay(layer, async () =>
            {
                inside = (await Signing()).Nonce.Value;
                if (throws) throw new InvalidOperationException("the run ends");
                return Ctx.Ok();
            });
        }
        catch (InvalidOperationException) when (throws) { }

        await Assert.That(inside).IsEqualTo(global::app.module.signing.type.nonce.ignore);
        await Assert.That((await Signing()).Nonce.Value).IsEqualTo(global::app.module.signing.type.nonce.count);
    }

    // the step's signing options, made as the read's slot makes them
    private global::app.module.signing.setting.@this Ignoring()
        => (global::app.module.signing.setting.@this)global::app.type.item.setting.@this.Create(
            global::app.type.item.@this.Create(new Dictionary<string, object?> { ["nonce"] = "ignore" }, Ctx),
            _app.type.list[typeof(global::app.module.signing.setting.@this)], Ctx.Null("Signature"))!;

    // a copy is its own: a setting with another option set leaves what the original was named with as it was
    [Test]
    public async Task ACopyWithAnotherOption_LeavesTheOriginalsNamedOptions()
    {
        var step = Ignoring();

        await (await step.With("expiry", (global::app.type.item.duration.@this)TimeSpan.FromMinutes(1), Ctx)).IsSuccess();

        await Assert.That(step.Named(Ctx).Select(option => option.Name).ToList()).IsEquivalentTo(new[] { "nonce" });
    }

    // a read composed in C# with no frame to lay its options on judges as the settings stand: it counts its nonce
    [Test]
    public async Task AComposedRead_WithNoFrame_CountsItsNonce()
    {
        await Signed("order.plang");
        await Assert.That(Ctx.call.Current).IsNull();
        global::app.module.file.Read Composed() => new(Ctx)
        {
            Path = new global::app.data.@this<global::app.type.item.path.@this>("Path", global::app.type.item.path.@this.Resolve("/order.plang", Ctx), context: Ctx),
            Signature = new global::app.data.@this<global::app.module.signing.setting.@this>("Signature", Ignoring(), context: Ctx),
        };
        await (await Composed().Start()).IsSuccess();

        var again = await Composed().Start();

        await again.IsFailure();
        await Assert.That(again.Error!.Key).IsEqualTo("NonceReplay");
    }

    // the settings door is asked on every settings read: with no step's layer, from three frames deep under a goal's, it
    // allocates nothing — the walk is a loop over the callers (an iterator over them allocates one per ask)
    [Test]
    public async Task TheSettingsDoor_WithNoLayer_AllocatesNothing()
    {
        var goal = Make.Goal(Ctx, "Deep");
        var setting = await Ctx.call.Setting();
        await using var top = Ctx.call.Push(goal, setting);
        await using var a = Ctx.call.Push(Reading("a.plang"), setting);
        await using var b = Ctx.call.Push(Reading("b.plang"), setting);
        await using var c = Ctx.call.Push(Reading("c.plang"), setting);
        _ = Ctx.Setting;

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) _ = Ctx.Setting;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(bytes).IsLessThan(Bound).Because($"measured {bytes}");
    }

    // between the loop's bytes (0) and an iterator's for 1,000 asks (48,000)
    private const long Bound = 24_000;
}
