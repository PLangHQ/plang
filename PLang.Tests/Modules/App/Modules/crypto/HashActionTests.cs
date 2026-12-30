using app.actor.context;
using app.error;
using app.type.item.variable;
using app.module.crypto;
using app.module.crypto.code;
using PLangEngine = global::app.@this;
using hash = global::app.module.crypto.type.hash.@this;

namespace PLang.Tests.App.Modules.crypto;

public class HashActionTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_test_crypto_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir);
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

    private global::app.actor.context.@this Ctx => _app.actor.list.System.Context;

    // crypto.hash's Algorithm as a step gives it: the kind's name, made the choice
    private global::app.data.@this<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>> Kind(string name)
        => new global::app.data.@this("Algorithm", name, context: Ctx).As<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>>();

    // --- Hash action ---

    // A text hashes its own UTF-8, so the digest is the one every other tool gives (the published test vectors).
    private async Task<hash> Hashed(object value, string algorithm)
    {
        var action = new Hash(Ctx) { Data = Ctx.Ok(value), Algorithm = Kind(algorithm) };
        await action.Attach(null, Ctx);
        var result = await action.Start();
        await result.IsSuccess();
        return (hash)(await result.Value())!;
    }

    [Test]
    public async Task Sha256_OfAbc_IsThePublishedDigest()
    {
        var digest = await Hashed("abc", "sha256");
        await Assert.That(System.Convert.ToHexString(digest.Bytes).ToLowerInvariant())
            .IsEqualTo("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        await Assert.That(digest.ToBase64()).IsEqualTo("ungWv48Bz+pBQUDeXa4iI7ADYaOWF3qctBD/YfIAFa0=");
    }

    [Test]
    public async Task Keccak256_OfAbc_IsThePublishedDigest()
    {
        var digest = await Hashed("abc", "keccak256");
        await Assert.That(System.Convert.ToHexString(digest.Bytes).ToLowerInvariant())
            .IsEqualTo("4e03657aea45a94fc7d47ba826c8d667c0d1e6e33a64a036ec44f58fa12d6c45");
        await Assert.That(digest.ToBase64()).IsEqualTo("TgNleupFqU/H1HuoJsjWZ8DR5uM6ZKA27ET1j6EtbEU=");
    }

    [Test]
    public async Task Keccak256_OfNothing_IsThePublishedDigest()
    {
        var digest = await Hashed("", "keccak256");
        await Assert.That(System.Convert.ToHexString(digest.Bytes).ToLowerInvariant())
            .IsEqualTo("c5d2460186f7233c927e7db2dcc703c0e500b653ca82273b7bfad8045d85a470");
    }

    // ---- each value pours its own bytes into the digest ----

    // a dict hashes its json text in its own key order, as before the value poured itself
    [Test]
    public async Task ADict_HashesItsJsonText_AsBefore()
    {
        var dict = global::PLang.Tests.Shared.Make.Dict(new Dictionary<string, object?> { ["b"] = 2, ["a"] = "x" }, Ctx);
        var digest = await Hashed(dict, "sha256");
        var json = System.Text.Encoding.UTF8.GetBytes("{\"b\":2,\"a\":\"x\"}");
        await Assert.That(digest.Bytes).IsEquivalentTo(System.Security.Cryptography.SHA256.HashData(json));
    }

    // a path hashes its file's contents — read by stream, gated as a read; a text naming a file is its letters
    [Test]
    public async Task APath_HashesItsFile_ATextItsLetters()
    {
        var bytes = new byte[3 * 1024 * 1024];
        new Random(3).NextBytes(bytes);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(_tempDir, "x.bin"), bytes);

        var ofPath = await Hashed(global::app.type.item.path.@this.Resolve("/x.bin", Ctx), "sha256");
        var ofText = await Hashed("x.bin", "sha256");
        System.IO.File.WriteAllText(System.IO.Path.Combine(_tempDir, "abc.txt"), "abc");
        var ofKeccak = await Hashed(global::app.type.item.path.@this.Resolve("/abc.txt", Ctx), "keccak256");

        await Assert.That(ofPath.Bytes).IsEquivalentTo(System.Security.Cryptography.SHA256.HashData(bytes));
        await Assert.That(ofText.Bytes).IsEquivalentTo(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("x.bin")));
        // a file's keccak, read by stream, is the published digest of what it holds
        await Assert.That(System.Convert.ToHexString(ofKeccak.Bytes).ToLowerInvariant())
            .IsEqualTo("4e03657aea45a94fc7d47ba826c8d667c0d1e6e33a64a036ec44f58fa12d6c45");
    }

    // a path the actor may not read is refused as a read, never hashed
    [Test]
    public async Task APathOutsideTheGrant_IsRefusedAsARead()
    {
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_hash_out_" + Guid.NewGuid().ToString("N")[..8] + ".bin");
        System.IO.File.WriteAllBytes(outside, new byte[] { 1, 2, 3 });
        try
        {
            var user = _app.actor.list.User.Context;
            var action = new Hash(user)
            {
                Data = user.Ok(global::app.type.item.path.@this.Resolve("//" + outside.TrimStart('/'), user)),
                Algorithm = new global::app.data.@this("Algorithm", "sha256", context: user).As<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>>(),
            };
            await action.Attach(null, user);
            var result = await action.Start();
            await Assert.That(result.Success).IsFalse();
        }
        finally { System.IO.File.Delete(outside); }
    }

    // a hash written <algorithm>:<digest> reads with its algorithm; a prefix that names no kind is refused
    [Test]
    public async Task AHashWrittenWithItsAlgorithm_Reads_AnUnknownOneIsRefused()
    {
        var hex = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        var read = global::app.data.@this<hash>.From(new global::app.data.@this("h", "sha256:" + hex, context: Ctx));
        var value = await read.Value();
        await Assert.That(value!.Algorithm?.Name).IsEqualTo("sha256");
        await Assert.That(value.Written).IsEqualTo("sha256:" + hex);

        var unknown = global::app.data.@this<hash>.From(new global::app.data.@this("h", "md5:" + hex, context: Ctx));
        await unknown.Value();
        await Assert.That(unknown.Error?.Key).IsEqualTo("HashInvalid");
        await Assert.That(unknown.Error!.Message).Contains("sha256");
    }

    [Test]
    public async Task Bytes_HashAsThemselves()
    {
        var digest = await Hashed(new byte[] { 0x61, 0x62, 0x63 }, "sha256");
        await Assert.That(digest.ToBase64()).IsEqualTo("ungWv48Bz+pBQUDeXa4iI7ADYaOWF3qctBD/YfIAFa0=");
    }

    [Test]
    public async Task Hash_StringInput_ReturnsBytesWithType()
    {
        var action = new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = Kind("keccak256") };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value()) is hash).IsTrue();
        // Stage 7: the algorithm is the value's KIND, name is "hash".
        await Assert.That(result.Type!.Name).IsEqualTo("hash");
        await Assert.That(result.Type!.kind.Name).IsEqualTo("keccak256");
        await Assert.That(((hash)(await result.Value())!).Bytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task Hash_ObjectInput_ProducesDeterministicHash()
    {
        var refHash = await new global::app.module.crypto.code.Default().Hash(new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = Kind("keccak256") });

        var action = new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = Kind("keccak256") };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(((hash)(await result.Value())!).Bytes).IsEquivalentTo(((hash)(await refHash.Value())!).Bytes);
    }

    [Test]
    public async Task Hash_ByteArrayInput_HashesRawBytes()
    {
        var action = new Hash(Ctx) { Data = Ctx.Ok(new byte[] { 1, 2, 3 }), Algorithm = Kind("keccak256") };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value()) is hash).IsTrue();
        await Assert.That(result.Type!.Name).IsEqualTo("hash");
        await Assert.That(result.Type!.kind.Name).IsEqualTo("keccak256");
    }

    [Test]
    public async Task Hash_ExplicitAlgorithm_OverridesDefault()
    {
        var keccakAction = new Hash(Ctx) { Data = Ctx.Ok("test"), Algorithm = Kind("keccak256") };
        var sha256Action = new Hash(Ctx) { Data = Ctx.Ok("test"), Algorithm = Kind("sha256") };
        await keccakAction.Attach(null, Ctx);
        await sha256Action.Attach(null, Ctx);

        var keccakResult = await keccakAction.Start();
        var sha256Result = await sha256Action.Start();

        await keccakResult.IsSuccess();
        await sha256Result.IsSuccess();
        await Assert.That(sha256Result.Type!.Name).IsEqualTo("hash");
        await Assert.That(sha256Result.Type!.kind.Name).IsEqualTo("sha256");
        await Assert.That(keccakResult.Type!.Name).IsEqualTo("hash");
        await Assert.That(keccakResult.Type!.kind.Name).IsEqualTo("keccak256");
        await Assert.That(((hash)(await sha256Result.Value())!).Bytes).IsNotEquivalentTo(((hash)(await keccakResult.Value())!).Bytes);
    }

    [Test]
    public async Task Hash_NullInput_ReturnsError()
    {
        var action = new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("crypto"), Name = "hash",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<Data> { new Data("data", null, context: Ctx), new Data("algorithm", "keccak256", context: Ctx) })
        };
        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("ValueRequired");
        await Assert.That(result.Error.Status.Code.ToInt32()).IsEqualTo(400);
    }

    [Test]
    public async Task Hash_UnsupportedAlgorithm_ReturnsError()
    {
        var action = new Hash(Ctx) { Data = Ctx.Ok("test"), Algorithm = Kind("md5") };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("ChoiceInvalid");
        await Assert.That(result.Error.Message).Contains("keccak256").And.Contains("sha256");
    }

    // the Algorithm a step leaves out is its default, keccak256 the kind; one written is that kind
    [Test]
    public async Task Algorithm_IsAKindOfHash_KeccakByDefault()
    {
        var left = new Hash(Ctx) { Data = Ctx.Ok("test") };
        var written = Kind("sha256");

        var byDefault = (await left.Algorithm.Value())!.Value;
        var chosen = (await written.Value())!.Value;

        await Assert.That(byDefault).IsTypeOf<global::app.module.crypto.type.hash.kind.keccak256.@this>();
        await Assert.That(chosen).IsTypeOf<global::app.module.crypto.type.hash.kind.sha256.@this>();
    }

    [Test]
    public async Task Hash_ProviderReturnsError_RelaysError()
    {
        _app.Code.Register<ICrypto>(new FailingCryptoProvider());
        _app.Code.SetDefault<ICrypto>("failing");

        var action = new Hash(Ctx) { Data = Ctx.Ok("test"), Algorithm = Kind("keccak256") };
        await action.Attach(null, Ctx);
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("ProviderError");
    }

    // --- Verify action ---

    [Test]
    public async Task Verify_RoundTrip_ReturnsTrue()
    {
        var hashAction = new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = Kind("keccak256") };
        await hashAction.Attach(null, Ctx);
        var hashResult = await hashAction.Start();
        var base64 = ((hash)(await hashResult.Value())!).ToBase64();

        var verifyAction = new Verify(Ctx) { Data = Ctx.Ok("hello"), Hash = Ctx.Ok(base64), Algorithm = Ctx.Choice<global::app.module.crypto.type.hash.kind.@this>("keccak256") };
        await verifyAction.Attach(null, Ctx);
        var result = await verifyAction.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsTrue();
    }

    [Test]
    public async Task Verify_WrongHash_ReturnsFalse()
    {
        var hashAction = new Hash(Ctx) { Data = Ctx.Ok("hello"), Algorithm = Kind("keccak256") };
        await hashAction.Attach(null, Ctx);
        var hashResult = await hashAction.Start();
        var hashBytes = ((hash)(await hashResult.Value())!).Bytes.ToArray();
        hashBytes[0] ^= 0xFF; // flip first byte
        var wrongHash = Convert.ToBase64String(hashBytes);
        var verifyAction = new Verify(Ctx) { Data = Ctx.Ok("hello"), Hash = Ctx.Ok(wrongHash), Algorithm = Ctx.Choice<global::app.module.crypto.type.hash.kind.@this>("keccak256") };
        await verifyAction.Attach(null, Ctx);
        var result = await verifyAction.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsFalse();
    }

    [Test]
    public async Task Verify_CorruptedHashString_ReturnsError()
    {
        var verifyAction = new Verify(Ctx) { Data = Ctx.Ok("hello"), Hash = Ctx.Ok("not-a-valid-base64!!!"), Algorithm = Ctx.Choice<global::app.module.crypto.type.hash.kind.@this>("keccak256") };
        await verifyAction.Attach(null, Ctx);
        var result = await verifyAction.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("InvalidHash");
    }

    [Test]
    public async Task Verify_NullHash_ReturnsError()
    {
        var action = new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("crypto"), Name = "verify",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<Data> { new Data("data", "hello", context: Ctx), new Data("hash", null, context: Ctx), new Data("algorithm", "keccak256", context: Ctx) })
        };
        var (h, err) = await new Verify(Ctx).Resolve(action, Ctx);
        var result = err != null ? Ctx.Error(err) : await h!.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        // [IsNotNull] validation catches the null Hash
        await Assert.That(result.Error!.Key).IsEqualTo("ValueRequired");
    }

    [Test]
    public async Task Verify_NullInput_ReturnsError()
    {
        var action = new PrAction(_app.type.list)
        {
            Module = _app.actor.list.User.Context.App.Module("crypto"), Name = "verify",
            Property = global::PLang.Tests.Shared.Make.Properties(new List<Data> { new Data("data", null, context: Ctx), new Data("hash", "abc123", context: Ctx), new Data("algorithm", "keccak256", context: Ctx) })
        };
        var result = await action.Start(Ctx);

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("ValueRequired");
        await Assert.That(result.Error.Status.Code.ToInt32()).IsEqualTo(400);
    }

    [Test]
    public async Task Verify_ProviderReturnsError_RelaysError()
    {
        _app.Code.Register<ICrypto>(new FailingCryptoProvider());
        _app.Code.SetDefault<ICrypto>("failing");

        var verifyAction = new Verify(Ctx) { Data = Ctx.Ok("test"), Hash = Ctx.Ok(Convert.ToBase64String(new byte[32])), Algorithm = Ctx.Choice<global::app.module.crypto.type.hash.kind.@this>("keccak256") };
        await verifyAction.Attach(null, Ctx);
        var result = await verifyAction.Start();

        await result.IsFailure();
        await Assert.That(result.Error).IsNotNull();
        await Assert.That(result.Error!.Key).IsEqualTo("ProviderError");
    }

    private class FailingCryptoProvider : ICrypto
    {
        public string Name => "failing";

        public bool IsBuiltIn { get; set; }

        public string? Source { get; set; }
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.crypto.type.encryption.@this>> Encrypt(Encrypt action) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this> Decrypt(Decrypt action) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this> Save(global::app.data.@this value, global::app.data.@this<global::app.module.crypto.setting.encryption.@this>? encryption, global::app.type.item.path.@this path) => throw new System.NotImplementedException();
        public System.Threading.Tasks.Task<global::app.data.@this<global::app.module.crypto.type.hash.@this>> Hash(Hash action) => System.Threading.Tasks.Task.FromResult(global::app.data.@this<global::app.module.crypto.type.hash.@this>.FromError(new ActionError("Provider failure", "ProviderError", 500), action.Context));         public System.Threading.Tasks.Task<global::app.data.@this<global::app.type.item.@bool.@this>> Verify(Verify action) => System.Threading.Tasks.Task.FromResult(global::app.data.@this<global::app.type.item.@bool.@this>.FromError(new ActionError("Provider failure", "ProviderError", 500), action.Context));     }
}
