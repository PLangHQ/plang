namespace PLang.Tests.App.Serialization;

// A Data's digest covers its added properties, so it must not hang on the order they were added in: the same properties,
// added in either order, digest the same (else a signed Data with added properties fails its verify for nothing).
public class PropertyDigestOrderTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    [Test] public async Task TheSameAddedProperties_AddedInOppositeOrder_DigestTheSame()
    {
        var ctx = app.actor.list.User.Context;
        var names = Enumerable.Range(0, 100).Select(i => "member" + i).ToList();
        var forward = new global::app.data.@this("x", "value", context: ctx);
        var backward = new global::app.data.@this("x", "value", context: ctx);
        foreach (var name in names) forward.Property.Add(name, new global::app.data.@this(name, name, context: ctx));
        foreach (var name in Enumerable.Reverse(names)) backward.Property.Add(name, new global::app.data.@this(name, name, context: ctx));

        var kind = (await ctx.Setting.Get<global::app.module.signing.setting.@this>()).Hash.Value;
        var one = await Digest(forward);
        var two = await Digest(backward);

        await Assert.That(one.DigestEquals(two)).IsTrue();

        async Task<global::app.module.crypto.type.hash.@this> Digest(global::app.data.@this data)
        {
            var digest = kind.Digest();
            await digest.Add(data, global::app.View.Out, ctx);
            return digest.Hash;
        }
    }
}
