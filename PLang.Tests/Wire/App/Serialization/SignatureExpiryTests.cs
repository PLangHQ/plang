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

    // A live read whose signer named no expiry has none of its own; the setting's window after Created ends it.
    [Test] public async Task LiveRead_EndsTheSettingsWindowAfterCreated()
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-sigexp-" + Guid.NewGuid().ToString("N")[..8])).Testing();
        var ctx = app.actor.list.User.Context;
        var datetime = app.type.list[typeof(global::app.type.item.datetime.@this)];
        async Task<bool> ExpiredAt(global::app.type.item.signature.@this layer, TimeSpan after)
        {
            await ctx.Variable.Set("NowUtc", new global::app.type.item.datetime.@this(layer.Created.Value + after, datetime));
            return (await layer.Expired(ctx)).Value;
        }

        var layer = await ReadBack(app, "first");
        await Assert.That(layer.Expires).IsNull();
        await Assert.That(await ExpiredAt(layer, TimeSpan.FromMinutes(4))).IsFalse();
        await Assert.That(await ExpiredAt(layer, TimeSpan.FromMinutes(6))).IsTrue();

        ctx.Setting.Set("app.module.signing.setting.expiry", ctx.Ok(ctx.Duration(TimeSpan.FromMinutes(1))));
        await ctx.Variable.Set("NowUtc", new global::app.type.item.datetime.@this(DateTimeOffset.UtcNow, datetime));
        var shorter = await ReadBack(app, "second");
        await Assert.That(await ExpiredAt(shorter, TimeSpan.FromSeconds(50))).IsFalse();
        await Assert.That(await ExpiredAt(shorter, TimeSpan.FromMinutes(2))).IsTrue();
    }
}
