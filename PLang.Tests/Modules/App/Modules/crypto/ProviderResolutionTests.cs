using app.actor.context;
using app.error;
using app.type.item.variable;
using app.module.crypto;
using app.module.crypto.code;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Modules.crypto;

public class ProviderResolutionTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_crypto_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir);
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

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    [Test]
    public async Task Hash_UsesProviderFromSettings_NotDefault()
    {
        var mock = new MockCryptoProvider();
        _app.Code.Register<ICrypto>(mock);
        _app.Code.SetDefault<ICrypto>("mock");

        var action = new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = new global::app.data.@this("Algorithm", "keccak256", context: Ctx).As<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>>() };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var hash = ((global::app.module.crypto.type.hash.@this)(await result.Value())!).Bytes;
        // Mock returns all-zero bytes
        await Assert.That(hash).IsEquivalentTo(new byte[32]);
    }

    [Test]
    public async Task Hash_NoProviderConfigured_FallsToBuiltInDefault()
    {
        // Fresh engine, no crypto settings — should use global::app.module.crypto.code.Default
        var action = new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = new global::app.data.@this("Algorithm", "keccak256", context: Ctx).As<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>>() };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        var hash = ((global::app.module.crypto.type.hash.@this)(await result.Value())!).Bytes;
        // Should not be all zeros (global::app.module.crypto.code.Default produces real keccak256)
        await Assert.That(hash).IsNotEquivalentTo(new byte[32]);
        await Assert.That(hash.Length).IsEqualTo(32);
    }

    [Test]
    public async Task Verify_UsesProviderFromSettings()
    {
        var mock = new AlwaysTrueVerifier();
        _app.Code.Register<ICrypto>(mock);
        _app.Code.SetDefault<ICrypto>("always-true");

        // Even with garbage hash, mock returns true
        var action = new Verify(Ctx) { Data = Ctx.Ok("hello"), Hash = Ctx.Ok(Convert.ToBase64String(new byte[32])), Algorithm = Ctx.Choice<global::app.module.crypto.type.hash.kind.@this>("keccak256") };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsTrue();
    }

    private class MockCryptoProvider : ICrypto
    {
        public string Name => "mock";

        public bool IsBuiltIn { get; set; }

        public string? Source { get; set; }
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.crypto.type.encryption.@this>> Encrypt(Encrypt action) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this> Decrypt(Decrypt action) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this> Save(global::app.data.@this value, global::app.data.@this<global::app.module.crypto.setting.encryption.@this>? encryption, global::app.type.item.path.@this path) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.crypto.type.hash.@this>> Hash(Hash action) => System.Threading.Tasks.Task.FromResult(action.Context.Ok<global::app.module.crypto.type.hash.@this>(new global::app.module.crypto.type.hash.@this(new byte[32], (global::app.module.crypto.type.hash.kind.keccak256.@this)action.Context.App.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind["keccak256"]!), new global::app.type.@this("hash", "keccak256"))); // all zeros
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Verify(Verify action) => System.Threading.Tasks.Task.FromResult(action.Context.Ok<global::app.type.item.@bool.@this>(false));     }

    private class AlwaysTrueVerifier : ICrypto
    {
        public string Name => "always-true";

        public bool IsBuiltIn { get; set; }

        public string? Source { get; set; }
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.crypto.type.encryption.@this>> Encrypt(Encrypt action) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this> Decrypt(Decrypt action) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this> Save(global::app.data.@this value, global::app.data.@this<global::app.module.crypto.setting.encryption.@this>? encryption, global::app.type.item.path.@this path) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.crypto.type.hash.@this>> Hash(Hash action) => System.Threading.Tasks.Task.FromResult(action.Context.Ok<global::app.module.crypto.type.hash.@this>(new global::app.module.crypto.type.hash.@this(new byte[32], (global::app.module.crypto.type.hash.kind.keccak256.@this)action.Context.App.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind["keccak256"]!), new global::app.type.@this("hash", "keccak256")));         public System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Verify(Verify action) => System.Threading.Tasks.Task.FromResult(action.Context.Ok<global::app.type.item.@bool.@this>(true));     }
}
