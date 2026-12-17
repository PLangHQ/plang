using app.actor.context;
using app.type.item.variable;
using app.module.identity;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.identity;

public class MyIdentityResolverTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_myid_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = new global::app.@this(_tempDir, global::PLang.Tests.Parent.Actor).TestSigning();
        (_app).TestIdentity();
    }

    [After(Test)]
    public void Cleanup()
    {
        try
        {
            _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort cleanup */ }
    }

    [Test]
    public async Task MyIdentity_ResolvesOnFirstAccess_AutoCreates()
    {
        // Access %MyIdentity% via Variables — should auto-create default identity
        var data = await _app.actor.list.System.Context.Variable.Get("MyIdentity");
        await Assert.That(data).IsNotNull();

        var identity = (await data!.Value()) as Identity;
        await Assert.That(identity).IsNotNull();
        await Assert.That(identity).IsSameReferenceAs(_app.actor.list.System.Identity);
        // handed over, it loads on its first use through a door
        await Assert.That(await identity!.Load(_app.actor.list.System.Context)).IsNull();
        await Assert.That(identity.Name).IsEqualTo("default");
    }

    [Test]
    public async Task MyIdentity_DotNotation_Name()
    {
        // a member read by name loads it
        var data = await _app.actor.list.System.Context.Variable.Get("MyIdentity");
        var name = await data!.Get("Name");
        await Assert.That((await name!.Value())?.ToString()).IsEqualTo("default");
    }

    [Test]
    public async Task MyIdentity_DotNotation_PublicKey()
    {
        var data = await _app.actor.list.System.Context.Variable.Get("MyIdentity");
        var child = await data!.Get("PublicKey");
        await Assert.That(child).IsNotNull();
        await Assert.That((await child!.Value())?.ToString()).IsNotNull();

        // URL-safe base64
        var bytes = System.Buffers.Text.Base64Url.DecodeFromChars((await child.Value())!.ToString()!);
        await Assert.That(bytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task MyIdentity_StringContext_ReturnsPublicKey()
    {
        var data = await _app.actor.list.System.Context.Variable.Get("MyIdentity");
        var identity = (await data!.Value()) as Identity;
        await Assert.That(await identity!.Load(_app.actor.list.System.Context)).IsNull();

        // ToString() should return the public key
        await Assert.That(identity!.ToString()).IsEqualTo(identity.PublicKey);
    }

    [Test]
    public async Task MyIdentity_UpdatedAfterSetDefault()
    {
        // the real identity provider (TestIdentity answers one fixed identity for every call)
        await using var real = new global::app.@this(System.IO.Path.Combine(_tempDir, "real"), global::PLang.Tests.Parent.Actor).TestSigning().Consenting();
        var _app = real;
        var context = _app.actor.list.System.Context;

        // Create two identities
        var h1 = new Create(context) { Name = (global::app.type.item.text.@this)"first", Default = (global::app.type.item.@bool.@this)true };
        await h1.Attach(null, context);
        await h1.Start();
        var h2 = new Create(context) { Name = (global::app.type.item.text.@this)"second", Default = (global::app.type.item.@bool.@this)false };
        await h2.Attach(null, context);
        await h2.Start();

        // Verify %MyIdentity% is "first"
        var data1 = await _app.actor.list.System.Context.Variable.Get("MyIdentity");
        var id1 = (await data1!.Value()) as Identity;
        await Assert.That(await id1!.Load(context)).IsNull();
        await Assert.That(id1.Name).IsEqualTo("first");

        // Switch default
        var setDefault = new SetDefault(context) { Name = (global::app.type.item.text.@this)"second" };
        await setDefault.Attach(null, context);
        await setDefault.Start();

        // %MyIdentity% is now a new one, loading "second"; the one held before stays "first"
        var data2 = await _app.actor.list.System.Context.Variable.Get("MyIdentity");
        var id2 = (await data2!.Value()) as Identity;
        await Assert.That(await id2!.Load(context)).IsNull();
        await Assert.That(id2.Name).IsEqualTo("second");
        await Assert.That(id1.Name).IsEqualTo("first");
    }
}
