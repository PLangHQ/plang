using app.module.crypto.code;
using Binary = global::app.type.item.binary.@this;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.crypto;

/// <summary>The lock on the app's encryption keys: asked for by its name alone, <c>none</c> the one plang ships, and the
/// setting naming the one that closes new keys.</summary>
public class LockTests
{
    private PLangEngine _app = null!;

    // a lock of a program's own
    private sealed class Mine : ILock
    {
        public string Name => "mine";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }

        public Task<global::app.data.@this<Binary>> Close(Binary secret, Binary bound, global::app.actor.context.@this context)
            => Task.FromResult(context.Ok<Binary>(secret));

        public Task<global::app.data.@this<Binary>> Open(Binary closed, Binary bound, global::app.actor.context.@this context)
            => Task.FromResult(context.Ok<Binary>(closed));
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App("/tmp/lock-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();

    [After(Test)]
    public async Task Cleanup() => await _app.DisposeAsync();

    [Test]
    public async Task None_IsFoundByItsName_AndLeavesASecretAsItIs()
    {
        var (none, error) = _app.Code.Get<ILock>("none");
        await Assert.That(error).IsNull();

        Binary secret = new byte[] { 1, 2, 3 }, bound = new byte[] { 9 };
        var closed = (await (await none!.Close(secret, bound, Ctx)).Value())!;
        var open = (await (await none.Open(closed, bound, Ctx)).Value())!;

        await Assert.That(closed.Value).IsEquivalentTo(secret.Value);
        await Assert.That(open.Value).IsEquivalentTo(secret.Value);
    }

    // no name given falls back to no lock: neither the one plang ships nor the only one a program registered
    [Test]
    public async Task ALockAskedForWithoutAName_IsNone()
    {
        await _app.Code.Register<ILock>(new Mine()).IsSuccess();

        await Assert.That(_app.Code.Get<ILock>().Provider).IsNull();
        await Assert.That(_app.Code.Get<ILock>("").Error!.Key).IsEqualTo("ProviderNotFound");
        await Assert.That(_app.Code.Get<ILock>("mine").Provider).IsNotNull();
    }

    [Test]
    public async Task ALock_IsNeverSetAsADefault()
    {
        await _app.Code.Register<ILock>(new Mine()).IsSuccess();

        var set = _app.Code.SetDefault<ILock>("mine");

        await set.IsFailure();
        await Assert.That(set.Error!.Key).IsEqualTo("ProviderHasNoDefault");
        await Assert.That(_app.Code.Get<ILock>().Provider).IsNull();
    }

    [Test]
    public async Task TheSetting_IsNone_AndTakesAnyName()
    {
        var setting = await Ctx.Setting.Get<global::app.module.crypto.setting.@this>();
        await Assert.That(setting.Lock.ToString()).IsEqualTo("none");

        await (await global::PLang.Tests.Shared.Make.Action(Ctx, "variable", "set",
            global::PLang.Tests.Shared.Make.Param(Ctx, "Name", "!crypto.setting.lock", "variable"), ("Value", "mylock")).Start(Ctx)).IsSuccess();

        await Assert.That((await Ctx.Setting.Get<global::app.module.crypto.setting.@this>()).Lock.ToString()).IsEqualTo("mylock");
    }
}
