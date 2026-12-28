using app.type.item.variable;
using app.module.crypto;
using app.module.crypto.code;
using hash = global::app.module.crypto.type.hash.@this;

namespace PLang.Tests.App.Modules.crypto;

public class DefaultCryptoProviderTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private readonly global::app.module.crypto.code.Default _provider = new();

    // crypto.hash's Algorithm as a step gives it: the kind's name, made the choice
    private global::app.data.@this<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>> Kind(string name)
        => new global::app.data.@this("Algorithm", name, context: app.actor.list.User.Context)
            .As<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>>();

    private Hash HashAction(object data, string algorithm = "keccak256")
        => new(app.actor.list.User.Context) {  Data = app.actor.list.User.Context.Ok(data), Algorithm = Kind(algorithm) };

    private Verify VerifyAction(object data, string expectedHash, string algorithm = "keccak256")
        => new(app.actor.list.User.Context) {  Data = app.actor.list.User.Context.Ok(data), Hash = app.actor.list.User.Context.Ok(expectedHash),
            Algorithm = new global::app.data.@this("Algorithm", algorithm, context: app.actor.list.User.Context)
                .As<global::app.type.item.choice.@this<global::app.module.crypto.type.hash.kind.@this>>() };

    // --- Hash ---

    [Test]
    public async Task Hash_Keccak256_ProducesCorrectHash()
    {
        var result = await _provider.Hash(HashAction(new byte[] { 116, 101, 115, 116 })); // "test" as raw bytes
        var hex = Convert.ToHexString(((hash)(await result.Value())!).Bytes).ToLowerInvariant();

        await result.IsSuccess();
        await Assert.That(hex).IsEqualTo("9c22ff5f21f0b81b113e63f7db6da94fedef11b2119b4088b89664fb9a3cb658");
    }

    [Test]
    public async Task Hash_SHA256_ProducesCorrectHash()
    {
        var result = await _provider.Hash(HashAction(new byte[] { 116, 101, 115, 116 }, "sha256"));
        var hex = Convert.ToHexString(((hash)(await result.Value())!).Bytes).ToLowerInvariant();

        await result.IsSuccess();
        await Assert.That(hex).IsEqualTo("9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08");
    }

    [Test]
    public async Task Hash_UnknownAlgorithm_ReturnsError()
    {
        var result = await _provider.Hash(HashAction("test", "md5"));

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ChoiceInvalid");
    }

    [Test]
    public async Task Hash_EmptyInput_DoesNotFail()
    {
        var result = await _provider.Hash(HashAction(Array.Empty<byte>()));

        await result.IsSuccess();
        await Assert.That(((hash)(await result.Value())!).Bytes.Length).IsGreaterThan(0);
    }

    [Test]
    public async Task Hash_Keccak256_OutputIs32Bytes()
    {
        var result = await _provider.Hash(HashAction("any data"));
        await Assert.That(((hash)(await result.Value())!).Bytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task Hash_SHA256_OutputIs32Bytes()
    {
        var result = await _provider.Hash(HashAction("any data", "sha256"));
        await Assert.That(((hash)(await result.Value())!).Bytes.Length).IsEqualTo(32);
    }

    [Test]
    public async Task Hash_ReturnsTypeMatchingAlgorithm()
    {
        var keccak = await _provider.Hash(HashAction("test"));
        var sha = await _provider.Hash(HashAction("test", "sha256"));

        // Stage 7: name is "hash"; the algorithm is the value's KIND.
        await Assert.That(keccak.Type!.Name).IsEqualTo("hash");
        await Assert.That(keccak.Type!.kind.Name).IsEqualTo("keccak256");
        await Assert.That(sha.Type!.Name).IsEqualTo("hash");
        await Assert.That(sha.Type!.kind.Name).IsEqualTo("sha256");
    }

    // --- Verify ---

    [Test]
    public async Task Verify_Keccak256_RoundTrip_ReturnsTrue()
    {
        var hashResult = await _provider.Hash(HashAction(new byte[] { 104, 101, 108, 108, 111 })); // "hello"
        var base64 = ((hash)(await hashResult.Value())!).ToBase64();
        var result = await _provider.Verify(VerifyAction(new byte[] { 104, 101, 108, 108, 111 }, base64));

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsTrue();
    }

    [Test]
    public async Task Verify_Keccak256_WrongData_ReturnsFalse()
    {
        var hashResult = await _provider.Hash(HashAction(new byte[] { 104, 101, 108, 108, 111 }));
        var base64 = ((hash)(await hashResult.Value())!).ToBase64();
        var result = await _provider.Verify(VerifyAction(new byte[] { 119, 114, 111, 110, 103 }, base64)); // "wrong"

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsFalse();
    }

    [Test]
    public async Task Verify_SHA256_RoundTrip_ReturnsTrue()
    {
        var hashResult = await _provider.Hash(HashAction(new byte[] { 104, 101, 108, 108, 111 }, "sha256"));
        var base64 = ((hash)(await hashResult.Value())!).ToBase64();
        var result = await _provider.Verify(VerifyAction(new byte[] { 104, 101, 108, 108, 111 }, base64, "sha256"));

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsTrue();
    }

    [Test]
    public async Task Verify_SHA256_WrongHash_ReturnsFalse()
    {
        var hashResult = await _provider.Hash(HashAction(new byte[] { 104, 101, 108, 108, 111 }, "sha256"));
        var hashBytes = ((hash)(await hashResult.Value())!).Bytes.ToArray();
        hashBytes[0] ^= 0xFF;
        var result = await _provider.Verify(VerifyAction(new byte[] { 104, 101, 108, 108, 111 }, Convert.ToBase64String(hashBytes), "sha256"));

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsFalse();
    }

    // sha256 of "abc", as each other tool writes it; one that names its algorithm is checked by it, whatever the step's is
    [Test]
    [Arguments("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "sha256", true)]
    [Arguments("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", "sha256", true)]
    [Arguments("sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "keccak256", true)]
    [Arguments("ungWv48Bz+pBQUDeXa4iI7ADYaOWF3qctBD/YfIAFa0=", "sha256", true)]
    [Arguments("ca7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "sha256", false)]
    public async Task Verify_ReadsEachFormADigestIsWrittenIn(string digest, string algorithm, bool isRight)
    {
        var result = await _provider.Verify(VerifyAction("abc", digest, algorithm));

        await result.IsSuccess();
        await Assert.That((await result.Value())!.Value).IsEqualTo(isRight);
    }

    [Test]
    public async Task Verify_UnknownAlgorithm_ReturnsError()
    {
        var result = await _provider.Verify(VerifyAction("test", Convert.ToBase64String(new byte[32]), "md5"));

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ChoiceInvalid");
    }
}
