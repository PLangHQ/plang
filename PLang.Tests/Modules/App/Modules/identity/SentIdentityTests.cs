using Built = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.identity;

/// <summary>An identity sent by itself to another app arrives, the one it was, and never its private key or its name. Signed for real:
/// what is checked where it arrives is the hash of the identity as it was read.</summary>
public class SentIdentityTests : variable.NeverSetFixture
{
    [Test]
    [Arguments("a new one")]
    [Arguments("%MyIdentity%")]
    public async Task AnIdentitySentByItself_ArrivesAsItWas(string which)
    {
        await using var here = global::PLang.Tests.Root.App(Folder("here"));
        await using var there = global::PLang.Tests.Root.App(Folder("there"));
        var (from, to) = (here.actor.list.User.Context, there.actor.list.User.Context);
        var sent = which == "%MyIdentity%" ? await from.Variable.Get("MyIdentity")
            : await Built.Action(from, "identity", "create", ("Name", "work")).Start(from);
        await sent.IsSuccess();
        var identity = (global::app.module.identity.Identity)(await sent.Value())!;

        using var bytes = new System.IO.MemoryStream();
        await (await here.type.list.Plang.Encode(bytes, sent, from, global::app.View.Out)).IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes.ToArray())).DoesNotContain(identity.Secret!.Characters);
        // its name is for its own app (decision 11): it is in nothing that is sent
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes.ToArray())).DoesNotContain($"\"{identity.Name}\"");
        var arrived = await there.type.list.Plang.Decode(bytes.ToArray(), to, global::app.View.Out);

        await Assert.That(arrived.Success).IsTrue().Because(Why(arrived));
        var back = await arrived.Value() as global::app.module.identity.Identity;
        await Assert.That(back).IsNotNull();
        await Assert.That(back!.PublicKey).IsEqualTo(identity.PublicKey);
        await Assert.That(back.Name).IsNotEqualTo(identity.Name);
        await Assert.That(back.Secret).IsNull();
    }

    private string Folder(string name)
    {
        var folder = System.IO.Path.Combine(Dir, name);
        System.IO.Directory.CreateDirectory(folder);
        return folder;
    }
}
