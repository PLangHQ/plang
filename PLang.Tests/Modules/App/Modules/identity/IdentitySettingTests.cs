using app.module.identity;
using PLangEngine = global::app.@this;
using Setting = global::app.module.identity.setting.@this;

namespace PLang.Tests.App.Modules.identity;

/// <summary>
/// The identity setting answers for its own identities: an identity is found by its own equality (its key), whatever
/// instance names it, and a change places the identity the setting holds. Its default's setter refuses one not in use.
/// </summary>
public class IdentitySettingTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public async Task Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_idset_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = new global::app.@this(_tempDir).TestSigning().Consenting();
        // main the default, other in use, gone archived
        foreach (var name in new[] { "main", "other", "gone" })
        {
            var create = new Create(Ctx) { Name = (global::app.type.item.text.@this)name };
            await create.Attach(null, Ctx);
            await (await create.Start()).IsSuccess();
        }
        var archive = new Archive(Ctx) { Name = (global::app.type.item.text.@this)"gone" };
        await archive.Attach(null, Ctx);
        await (await archive.Start()).IsSuccess();
    }

    [After(Test)]
    public void Cleanup()
    {
        try
        {
            _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (System.IO.Directory.Exists(_tempDir)) System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    // a copy of the setting as it is now, its own to change
    private async Task<Setting> Next() => (Setting)(await Ctx.Setting.Get<Setting>()).Copy();

    // a different instance holding the same key: the identity as a signature or a text would name it
    private Identity Same(Identity identity) => new(_app.type.list[typeof(Identity)]) { PublicKey = identity.PublicKey };

    [Test]
    public async Task TheDefaultSetter_TakesAnotherInstanceOfTheSameKey_AndMovesTheHeldOne()
    {
        var next = await Next();
        var other = next.Get("other")!;

        next.Default = Same(other);

        await Assert.That(ReferenceEquals(next.Default, other)).IsTrue().Because("the held identity moves, with its secret");
        await Assert.That(next.Default!.Secret).IsNotNull();
    }

    [Test]
    public async Task TheDefaultSetter_RefusesAForeignKey_AnArchivedOne_AndNone()
    {
        var next = await Next();
        var foreign = new Identity(_app.type.list[typeof(Identity)]) { PublicKey = "not-a-key-this-app-holds" };

        foreach (var value in new[] { foreign, next.Get("gone"), null })
        {
            var refused = Assert.Throws<global::app.error.AppException>(() => next.Default = value);
            await Assert.That(refused!.Error.Key).IsEqualTo("NotFound");
        }
        await Assert.That(next.Default!.Name).IsEqualTo("main").Because("a refused set leaves the default as it was");
    }

    [Test]
    public async Task Archive_Unarchive_Rename_FindTheHeldIdentity_ByAnotherInstanceOfTheSameKey()
    {
        var next = await Next();
        var other = next.Get("other")!;
        var gone = next.Get("gone")!;

        await Assert.That(next.Archive(Same(other), false)).IsNull();
        await Assert.That(ReferenceEquals(next.Archived.Items().Last(), other)).IsTrue();

        await Assert.That(next.Unarchive(Same(gone))).IsNull();
        await Assert.That(ReferenceEquals(next.Identity.Items().Last(), gone)).IsTrue();

        await Assert.That(next.Rename(Same(gone), "back")).IsNull();
        var back = next.Get("back")!;
        await Assert.That(back == gone).IsTrue().Because("the renamed copy is the same identity, its key");
        await Assert.That(back.Secret).IsNotNull();
        await Assert.That(back.Created).IsNotNull();
        await Assert.That(back.Created).IsEqualTo(gone.Created).Because("a rename keeps when the identity was made");
        await Assert.That(gone.Name).IsEqualTo("gone").Because("the held one keeps its name: the rename is a copy");
    }

    [Test]
    public async Task AnIdentityWithNoKey_EqualsNone()
    {
        var type = _app.type.list[typeof(Identity)];
        var a = new Identity(type);
        var b = new Identity(type);
        await Assert.That(a == b).IsFalse();
        await Assert.That(a.Equals(a)).IsFalse();
        await Assert.That(await a.Compare(b, Ctx)).IsNotEqualTo(global::app.data.Comparison.Equal);
    }
}
