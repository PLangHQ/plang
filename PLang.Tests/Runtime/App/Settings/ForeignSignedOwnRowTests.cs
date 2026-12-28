using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.Runtime.App.Settings;

/// Security: a signature verifies against the public key it carries, so an access row signed by ANY key verifies. An app
/// shipped with its `.data/` store (a cloned repo) can carry an access row an attacker signed with their own key; it
/// counts only when its giver is the app the path is in, so in the victim's app it opens nothing.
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

    // whether the gate lets the app read the file
    private static async Task<global::app.data.@this?> Read(global::app.@this app, string file)
        => await app.actor.list.User.Context.File(file).Authorize(Verb.read, app.actor.list.User.Context);

    [Test]
    public async Task AnAccessRow_SignedByAnotherKey_IsNotTheAppsAccess()
    {
        var root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-foreign-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        var outside = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-foreign-out-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        var secret = System.IO.Path.Combine(outside, "secret.txt");
        System.IO.File.WriteAllText(secret, "outside");

        // the attacker, in their own checkout, gives the app the secret file and ships the store
        await using (var shipped = global::PLang.Tests.Root.App(root))
        {
            shipped.Code.Register<global::app.module.identity.code.IIdentity>(new Attacker { IsBuiltIn = true });
            shipped.Code.SetDefault<global::app.module.identity.code.IIdentity>("attacker-identity");
            await shipped.Give(shipped.actor.list.User.Context.File(secret), Verb.read);
            await (await Read(shipped, secret)).IsAllowed();
        }

        // the victim opens the cloned app with their own identity: the shipped row verifies, but its giver isn't the
        // app the path is in, so it opens nothing
        await using var victim = global::PLang.Tests.Root.App(root).TestIdentity();
        var read = await Read(victim, secret);
        await Assert.That(read?.Error?.Key).IsEqualTo("PermissionDenied");
    }
}
