using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.Runtime.App.Settings;

/// Security (item-doors re-check 3): an [Own] row is read only when one of the app's identities signed it — but the
/// app's identities are themselves a row of the same store. DOCUMENTATION TESTS, green by design today: they pin what
/// the R1 fix does and does not cover. A cloned app shipping its whole <c>.data/</c> (identity row AND access row, both
/// the author's) is read as the victim's own: indistinguishable from the app's own store reopened (test 1), until the
/// app's identity lives outside the store (open design question, Ingi).
public class ShippedIdentityStoreTests
{
    private static string Temp(string tag) => System.IO.Directory.CreateDirectory(System.IO.Path.Combine(
        System.IO.Path.GetTempPath(), "plang-" + tag + "-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;

    // whether the gate lets the app read the file
    private static async Task<global::app.data.@this?> Read(global::app.@this app, string file)
        => await app.actor.list.User.Context.File(file).Authorize(Verb.read, app.actor.list.User.Context);

    [Test]
    public async Task TheAppsOwnStore_ReopenedWithItsRealIdentity_StillGrants()
    {
        var root = Temp("own");
        var secret = System.IO.Path.Combine(Temp("own-out"), "secret.txt");
        System.IO.File.WriteAllText(secret, "outside");
        await using (var first = global::PLang.Tests.Root.App(root))
            await first.Give(first.actor.list.User.Context.File(secret), Verb.read);
        await using var again = global::PLang.Tests.Root.App(root);
        await (await Read(again, secret)).IsAllowed();
    }

    [Test]
    public async Task AStoreShippedWithItsOwnIdentityRow_IsReadAsTheVictimsOwn_UntilTheIdentityLivesOutsideTheStore()
    {
        var root = Temp("ship");
        var secret = System.IO.Path.Combine(Temp("ship-out"), "secret.txt");
        System.IO.File.WriteAllText(secret, "outside");
        // the attacker, in their checkout with the REAL identity provider: the access is signed with the identity the
        // app made for them, and that identity row is in the same store they ship
        await using (var shipped = global::PLang.Tests.Root.App(root))
            await shipped.Give(shipped.actor.list.User.Context.File(secret), Verb.read);
        // the victim clones it (store included) and opens it with no identity of their own
        await using var victim = global::PLang.Tests.Root.App(root);
        var answered = false;
        try { answered = (await Read(victim, secret))!.IsYes(); }
        catch (global::app.error.AppException) { answered = false; }
        await Assert.That(answered).IsTrue();   // documents the residual: closes only with the design change
    }
}
