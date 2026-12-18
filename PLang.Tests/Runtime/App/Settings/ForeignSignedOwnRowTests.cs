using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using Identity = global::app.module.identity.Identity;
using IdData = global::app.data.@this<global::app.module.identity.Identity>;
using Grant = global::app.type.item.permission.@this;
using Verb = global::app.type.item.permission.Verb;

namespace PLang.Tests.Runtime.App.Settings;

/// Security (item-doors re-check, L(1)): an actor's own row is read only when it is signed — but a signature verifies
/// against the public key it carries, so a row signed by ANY key passes. An app shipped with its `.data/` store (a
/// cloned repo) can carry a permission row an attacker signed with their own key. Red if that row's grant answers.
public class ForeignSignedOwnRowTests
{
    private static readonly (string PublicKey, string PrivateKey) AttackerKeys = Generate();

    private static (string, string) Generate()
    {
        var (kp, _) = new global::app.module.signing.code.Ed25519().GenerateKeyPair();
        return (kp!.PublicKey, kp.PrivateKey);
    }

    // an identity provider holding the attacker's keypair
    private sealed class Attacker() : PLang.Tests.Shared.OneIdentity("attacker-identity", AttackerKeys.PublicKey, AttackerKeys.PrivateKey);

    [Test]
    public async Task APermissionRow_SignedByAnotherKey_IsNotTheActorsGrant()
    {
        var root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-foreign-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        var outside = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-foreign-out-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        var secret = System.IO.Path.Combine(outside, "secret.txt");
        System.IO.File.WriteAllText(secret, "outside");

        // the attacker, in their own checkout, grants the user the secret file and ships the store
        await using (var shipped = global::PLang.Tests.Root.App(root))
        {
            shipped.Code.Register<global::app.module.identity.code.IIdentity>(new Attacker { IsBuiltIn = true });
            shipped.Code.SetDefault<global::app.module.identity.code.IIdentity>("attacker-identity");
            var user = shipped.actor.list.User;
            await user.Permission.Add(new global::app.data.@this<Grant>("", Grant.Request(user, secret, Verb.read), context: user.Context), persist: true);
            await Assert.That(await user.Permission.Find(user.Context.File(secret), Verb.read)).IsNotNull();
        }

        // the victim opens the cloned app with their own identity: the shipped row isn't theirs — refused loud, as an
        // unsigned own row is, never a grant
        await using var victim = global::PLang.Tests.Root.App(root).TestIdentity();
        var victimUser = victim.actor.list.User;
        var refused = await Assert.ThrowsAsync<global::app.error.AppException>(
            async () => await victimUser.Permission.Find(victimUser.Context.File(secret), Verb.read));
        await Assert.That(refused!.Error.Key).IsEqualTo("SettingForeign");
        var read = await victimUser.Setting.Get("app.actor.permission.setting");
        await Assert.That(read.Error!.Key).IsEqualTo("SettingForeign");
    }
}
