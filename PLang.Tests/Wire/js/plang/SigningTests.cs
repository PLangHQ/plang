using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PLang.Tests.Js;

/// <summary>
/// A Data the browser signs: its signature's hash is over the bytes of the record as written, and plang accepts it.
/// </summary>
[ParallelLimiter<Browsers>]
public class SigningTests
{
    private const string SignText = """
        const user = plang.app.actor.user;
        return await plang.write(await plang.sign(user.context.ok(a0)));
        """;

    private const string Characters = "þæö 😀 + < > & ' \" \\ \n";

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheHash_IsOverTheRecordsBytes_AsWritten(bool withoutEd25519)
    {
        await using var page = await Page.Open(withoutEd25519);
        var wire = await page.Text(SignText, Characters);

        using var layer = JsonDocument.Parse(wire);
        var root = layer.RootElement;
        await Assert.That(root.GetProperty("@schema").GetString()).IsEqualTo("signature");
        await Assert.That(root.GetProperty("signature").GetString()).IsNotEmpty();
        var record = root.GetProperty("value");
        await Assert.That(record.GetProperty("value").GetString()).IsEqualTo(Characters);

        var hash = root.GetProperty("hash");
        var bytes = Encoding.UTF8.GetBytes(record.GetRawText());
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var kind = (global::app.module.crypto.type.hash.kind.@this)
            app.type.list[typeof(global::app.module.crypto.type.hash.@this)].kind[hash.GetProperty("type").GetString()!];
        var expected = kind.Name == "sha256" ? Convert.ToBase64String(SHA256.HashData(bytes)) : null;
        await Assert.That(expected).IsNotNull().Because("the browser has no keccak, and no library: its hash is sha256");
        await Assert.That(hash.GetProperty("value").GetString()).IsEqualTo(expected);
    }

    // each signing is its own: a nonce and a time, as plang's
    [Test]
    public async Task TwoSigningsOfOneValue_HaveTheirOwnNonce()
    {
        await using var page = await Page.Open();
        var first = JsonDocument.Parse(await page.Text(SignText, "hello")).RootElement;
        var second = JsonDocument.Parse(await page.Text(SignText, "hello")).RootElement;

        await Assert.That(first.GetProperty("nonce").GetString()).IsNotEmpty();
        await Assert.That(second.GetProperty("nonce").GetString()).IsNotEqualTo(first.GetProperty("nonce").GetString());
        await Assert.That(DateTimeOffset.UtcNow - first.GetProperty("created").GetDateTimeOffset()).IsLessThan(TimeSpan.FromMinutes(1));
    }

    // the math holds: the key the layer names signed the bytes plang signs a layer over
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TheSignature_IsItsKeys_OverTheLayersSigningBytes(bool withoutEd25519)
    {
        await using var page = await Page.Open(withoutEd25519);
        const string contract = "plang request GET http://a.is/?q=1+2&to='b' <þ😀> ` \" \\ \n \u001f \u007f";
        var wire = await page.Text("""
            const user = plang.app.actor.user;
            return await plang.write(await user.identity.sign(user.context.ok(a0), [a1]));
            """, Characters, contract);
        await using var app = global::PLang.Tests.Parent.App("/app").Testing();
        var context = app.actor.list.User.Context;

        var signature = new global::app.data.Wire(global::app.View.Out, context: context).ReadBuffered(Encoding.UTF8.GetBytes(wire))!.Signature!.Top;
        await Assert.That(signature.Contract?.ToString()).IsEqualTo(contract);
        var bytes = signature.ToSigningBytes();
        var key = signature.Identity.PublicKey;

        bool Holds(byte[] signed)
        {
            if (!withoutEd25519)
                return new global::app.module.signing.code.Ed25519().Verify(new(signed, signature.Signature.Type), signature.Signature,
                    (global::app.type.item.text.@this)key);
            var point = System.Buffers.Text.Base64Url.DecodeFromChars(key);
            using var ecdsa = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP384,
                Q = new ECPoint { X = point[1..49], Y = point[49..97] },
            });
            return ecdsa.VerifyData(signed, signature.Signature.Value, HashAlgorithmName.SHA384);
        }
        await Assert.That(Holds(bytes)).IsTrue();
        bytes[^3] ^= 1;
        await Assert.That(Holds(bytes)).IsFalse();
    }

    private const string Waits = "plang has no P-384, which a browser without Ed25519 signs with";

    [Test]
    [Arguments(false)]
    [Arguments(true, Skip = Waits)]
    public async Task Plang_AcceptsTheBrowsersSignature(bool withoutEd25519)
    {
        await using var page = await Page.Open(withoutEd25519);
        var wire = await page.Text(SignText, Characters);
        await using var app = global::PLang.Tests.Parent.App("/app").Testing().RealSigning();
        var context = app.actor.list.User.Context;

        var read = await app.type.list.Plang.Decode(Encoding.UTF8.GetBytes(wire), context, global::app.View.Out);

        await read.IsSuccess();
        await Assert.That((await read.Value())!.ToString()).IsEqualTo(Characters);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true, Skip = Waits)]
    public async Task Plang_RefusesIt_WhenAByteChanged(bool withoutEd25519)
    {
        await using var page = await Page.Open(withoutEd25519);
        var wire = await page.Text(SignText, "pay 100");
        await using var app = global::PLang.Tests.Parent.App("/app").Testing().RealSigning();
        var context = app.actor.list.User.Context;

        var read = await app.type.list.Plang.Decode(Encoding.UTF8.GetBytes(wire.Replace("pay 100", "pay 900")), context, global::app.View.Out);

        await Assert.That(read.Success).IsFalse();
    }

    // the signature is a level of its own around what it signs: what can be signed can be read back
    [Test]
    public async Task TheDeepestDataThatSigns_IsReadBack()
    {
        await using var page = await Page.Open();
        var said = await page.Text("""
            const user = plang.app.actor.user;
            const nested = levels => levels === 0 ? 1 : [nested(levels - 1)];
            const answers = [];
            for (let levels = 28; levels < 36; levels++) {
                const signed = await user.identity.sign(user.context.ok(nested(levels)));
                if (!signed.success) { answers.push(signed.error.key); continue; }
                const back = plang.read(await plang.write(signed));
                answers.push(back.success ? 'read' : back.error.message);
            }
            return [...new Set(answers)].join('|');
            """);
        await Assert.That(said).IsEqualTo("read|ValueTooDeep");
    }

    // a signature is written with the record it covers, so on another Data it would send that record as this one
    [Test]
    public async Task ADatasSignature_IsNoOtherDatas()
    {
        await using var page = await Page.Open();
        var said = await page.Text("""
            const user = plang.app.actor.user;
            const signed = await plang.sign(user.context.ok('mine'));
            const other = user.context.ok('other');
            try { other.signature = signed.signature; } catch (thrown) { return thrown.error.key + '|' + (other.signature === null); }
            return 'taken';
            """);
        await Assert.That(said).IsEqualTo("SignatureOfAnother|true");
    }
}
