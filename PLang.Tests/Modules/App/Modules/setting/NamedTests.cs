using app.module.identity.code;
using app.module.key.code;
using Identity = global::app.module.identity.Identity;
using Key = global::app.module.crypto.type.encryption.key.@this;

namespace PLang.Tests.App.Modules.setting;

/// <summary>What the app's identities and its encryption keys share as settings of named things: the last one in use
/// stays, and what the row holds is read before it is asked for, once.</summary>
public class NamedTests : variable.NeverSetFixture
{
    // archived by force too, the app would have none, and the name `default` would be taken
    [Test]
    [Arguments("identity", false)]
    [Arguments("identity", true)]
    [Arguments("key", false)]
    [Arguments("key", true)]
    public async Task TheOnlyOneInUse_IsNeverArchived(string module, bool force)
    {
        await (await Run($"{module}.get()")).IsSuccess();
        var before = (await (await Run($"{module}.get(Name=\"default\")")).Value())!.ToString();

        var archived = await Run($"{module}.archive(Name=\"default\", Force={(force ? "true" : "false")})");

        await Assert.That(archived.Success).IsFalse().Because("the only one was archived");
        await Assert.That(archived.Error!.Message).Contains("Make another first");
        var after = await Run($"{module}.get()");
        await after.IsSuccess();
        await Assert.That((await after.Value())!.ToString()).IsEqualTo(before);
    }

    // with another in use, the default goes by force and the other takes its place
    [Test]
    [Arguments("identity")]
    [Arguments("key")]
    public async Task TheDefault_WithAnotherInUse_IsArchivedByForce(string module)
    {
        await (await Run($"{module}.get()", $"{module}.create(Name=\"work\")")).IsSuccess();

        await (await Run($"{module}.archive(Name=\"default\", Force=true)")).IsSuccess();

        var second = await Run($"{module}.archive(Name=\"work\", Force=true)");
        await Assert.That(second.Error?.Message ?? "it was archived").Contains("Make another first");
    }

    // a row of the list as the store gives it, whose value is no such thing: nobody has read it yet
    private global::app.data.@this Unread(string type)
        => new global::app.data.Wire(global::app.View.Store, context: Ctx).ReadBuffered(System.Text.Encoding.UTF8.GetBytes(
            $"{{\"@schema\":\"data\",\"type\":{{\"name\":\"{type}\"}},\"value\":5}}"))!;

    [Test]
    public async Task AKeyThatDoesntRead_IsTheErrorOfEveryAsk_AndNoneIsMadeInItsPlace()
    {
        var setting = await App.actor.list.System.Setting.Get<global::app.module.key.setting.@this>();
        setting.Key = new([Unread("encryption.key")], setting.Key.Type);
        var (keys, _) = App.Code.Get<IEncryption>();

        for (var ask = 0; ask < 2; ask++)
        {
            var asked = await keys!.Default(Ctx);
            await Assert.That(asked.Error?.Key).IsEqualTo("CreateItemDeclined").Because(asked.Error?.Message ?? "one was made");
        }
        await Assert.That(setting.Key.Items(Ctx).Count()).IsEqualTo(1);
    }

    [Test]
    public async Task AnIdentityThatDoesntRead_IsTheErrorOfEveryAsk_AndNoneIsMadeInItsPlace()
    {
        var setting = await App.actor.list.System.Setting.Get<global::app.module.identity.setting.@this>();
        setting.Identity = new([Unread("identity")], setting.Identity.Type);
        var (identities, _) = App.Code.Get<IIdentity>();

        for (var ask = 0; ask < 2; ask++)
        {
            var asked = await identities!.Default(Ctx);
            await Assert.That(asked.Error?.Key).IsEqualTo("CreateItemDeclined").Because(asked.Error?.Message ?? "one was made");
        }
        await Assert.That(setting.Identity.Items(Ctx).Count()).IsEqualTo(1);
    }

    // every signature asks for the app's identity: 1,480 bytes when the rows are read once, 2,280 when each ask goes
    // through them again
    [Test]
    public async Task AnIdentitysAsk_DoesntGoThroughTheRowsAgain()
    {
        var (identities, _) = App.Code.Get<IIdentity>();
        async Task<long> Bytes(int asks)
        {
            var from = System.GC.GetAllocatedBytesForCurrentThread();
            for (var ask = 0; ask < asks; ask++) await identities!.Default(Ctx);
            return (System.GC.GetAllocatedBytesForCurrentThread() - from) / asks;
        }
        await Bytes(100);

        var bytes = await Bytes(1000);

        await Assert.That(bytes).IsLessThan(1880L);
    }
}
