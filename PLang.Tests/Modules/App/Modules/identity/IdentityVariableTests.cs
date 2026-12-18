using app.actor.context;
using app.type.item.variable;
using app.module.identity;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.identity;

public class IdentityDataTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_idvar_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = new global::app.@this(_tempDir, global::PLang.Tests.Parent.Actor).Testing();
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

    // an identity holding its private key in memory, as one just made does
    private Identity CreateTestIdentity() => new("test", _app.actor.list.System.Context.Text("dGVzdHByaXZhdGVrZXk="),
        _app.type.list[typeof(global::app.module.identity.Identity)])
    {
        PublicKey = "dGVzdHB1YmxpY2tleQ",
        Created = new global::app.type.item.datetime.@this(new DateTimeOffset(2026, 1, 15, 10, 30, 0, TimeSpan.Zero), _app.type.list[typeof(global::app.type.item.datetime.@this)])
    };

    [Test]
    public async Task ToString_ReturnsPublicKey()
    {
        var identity = CreateTestIdentity();
        await Assert.That(identity.ToString()).IsEqualTo("dGVzdHB1YmxpY2tleQ");
    }

    [Test]
    public async Task Name_ReturnsName()
    {
        var identity = CreateTestIdentity();
        await Assert.That(identity.Name).IsEqualTo("test");
    }

    [Test]
    public async Task DotNavigation_PublicKey_ReturnsPublicKey()
    {
        var identity = CreateTestIdentity();
        var data = new Data("test", identity, context: _app.actor.list.System.Context);
        var child = await data.Get("PublicKey");
        await Assert.That(child).IsNotNull();
        await Assert.That((await child!.Value())?.ToString()).IsEqualTo("dGVzdHB1YmxpY2tleQ");
    }

    [Test]
    public async Task Created_ReturnsCreated()
    {
        var identity = CreateTestIdentity();
        await Assert.That(identity.Created).IsTypeOf<global::app.type.item.datetime.@this>();
    }

    // a private key is no member a program reads: navigating to it finds nothing
    [Test]
    public async Task DotNavigation_PrivateKey_IsNotNavigable()
    {
        var identity = CreateTestIdentity();
        var data = new Data("test", identity, context: _app.actor.list.System.Context);
        await Assert.That((await data.Get("PrivateKey")).IsInitialized).IsFalse();
        await Assert.That((await data.Get("Key")).IsInitialized).IsFalse();
    }
}
