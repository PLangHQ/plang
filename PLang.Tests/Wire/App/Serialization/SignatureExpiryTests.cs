namespace PLang.Tests.App.Serialization;

/// <summary>
/// A signature read live off the wire is good for %!signing.setting.expiry% after it was made: the window is given at
/// birth by the read, so its Expires is Created + that window when its signer signed none.
/// </summary>
public class SignatureExpiryTests
{
    private static async Task<global::app.type.item.signature.@this> ReadBack(global::app.@this app, string value)
    {
        var ctx = app.actor.list.User.Context;
        var plang = ctx.Format("application/plang");
        var wire = (await plang.Serialize(new global::app.data.@this("x", value, context: ctx), ctx).Value())!.Clr<string>()!;
        var back = plang.Deserialize(wire, ctx);
        // opened, as a use does: the open checks the arrival, which reads the window
        await back.Value();
        await back.IsSuccess();
        return back.Signature!;
    }

    // why a value signed ago earlier is refused when it is read off the wire; null when it arrives
    private static async Task<string?> Refusal(global::app.@this app, TimeSpan ago)
    {
        var ctx = app.actor.list.User.Context;
        var plang = ctx.Format("application/plang");
        var signed = await (await app.Identity()).Sign(new global::app.data.@this("x", "sent", context: ctx), null, null, null, ctx);
        await signed.IsSuccess();
        using var wire = new System.IO.MemoryStream();
        await (await plang.Encode(wire, signed.Earlier(ago), ctx, global::app.View.Out)).IsSuccess();
        return (await plang.Decode(wire.ToArray(), ctx, global::app.View.Out)).Error?.Key;
    }

    // A live read whose signer named no expiry has none of its own; the setting's window after Created ends it.
    [Test] public async Task LiveRead_EndsTheSettingsWindowAfterCreated()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-sigexp-" + Guid.NewGuid().ToString("N")[..8])).Testing();
        var ctx = app.actor.list.User.Context;

        await Assert.That((await ReadBack(app, "first")).Expires).IsNull();
        await Assert.That(await Refusal(app, TimeSpan.FromMinutes(4))).IsNull();
        await Assert.That(await Refusal(app, TimeSpan.FromMinutes(6))).IsEqualTo("Expired");

        ctx.Setting.Set("app.module.signing.setting.expiry", ctx.Ok(ctx.Duration(TimeSpan.FromMinutes(1))));
        await Assert.That(await Refusal(app, TimeSpan.FromSeconds(20))).IsNull();
        await Assert.That(await Refusal(app, TimeSpan.FromMinutes(2))).IsEqualTo("Expired");
    }
}
