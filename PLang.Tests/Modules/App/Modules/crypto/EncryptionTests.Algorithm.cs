using binary = global::app.type.item.binary.@this;
using Signature = global::app.type.item.signature.@this;

namespace PLang.Tests.App.Modules.encrypting;

public partial class EncryptionTests
{
    // the math holds and the type says another algorithm: refused for what it says it is, never taken for ed25519
    [Test]
    public async Task ASignatureOfAnotherType_IsRefusedByItsName()
    {
        At(Bob);
        var signed = await (await _app.Identity()).Sign(new global::app.data.@this("x", "x", context: Ctx), null, null, null, Ctx);
        var layer = signed.Signature!.Top;
        var signer = _app.Code.Get<global::app.module.signing.code.ISigning>().Item1!;
        var type = _app.type.list[typeof(binary)];
        var other = new Signature(layer.Type, layer.Data, Ctx.Text("p384"), layer.Nonce, layer.Created, layer.Identity, layer.Hash,
            unsigned => signer.Sign(new binary(unsigned.ToSigningBytes(), type), Ctx.Text(layer.Identity.Secret!.Characters)),
            layer.Expires, layer.Contract);
        var message = await signed.Holding(other).AsSigned();

        At(Anna);
        var read = await _app.type.list.Plang.Decode(message, Ctx, global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureInvalid").Because(read.Error?.Message ?? "it was read");
        await Assert.That(read.Error!.Message).Contains("p384");
    }
}
