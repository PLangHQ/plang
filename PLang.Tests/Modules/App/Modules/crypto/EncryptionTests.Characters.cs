using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// The characters of a layer's bytes: base64url as it is written, with one form for each run of bytes. The last character
/// of a run holds bits no byte has, and those are zero.
/// </summary>
public partial class EncryptionTests
{
    // 32 bytes of zero are 43 characters 'A'
    private static readonly string Zero = new('A', 43);

    [Test]
    [Arguments("salt", "A", true)]
    [Arguments("salt", "E", true)]
    [Arguments("salt", "8", true)]
    [Arguments("salt", "B", false)]
    [Arguments("salt", "D", false)]
    [Arguments("salt", "_", false)]
    [Arguments("salt", "=", false)]
    [Arguments("value", "A", true)]
    [Arguments("value", "B", false)]
    public async Task TheLastCharacterOfARun_HoldsOnlyTheBitsItsBytesHave(string field, string last, bool reads)
    {
        var layer = await LayerOfSecret();
        layer[field] = Zero[..^1] + last;

        var read = await Bare(layer.ToJsonString());

        await Assert.That(read.Error?.Key).IsEqualTo(reads ? null : "EncryptionInvalid").Because(read.Error?.Message ?? "it was read");
    }

    [Test]
    [Arguments("AA", true)]
    [Arguments("Aw", true)]
    [Arguments("AB", false)]
    [Arguments("A", false)]
    [Arguments("AAAAA", false)]
    [Arguments("", false)]
    public async Task ARunOfAnyLength_IsReadOnlyInItsOneForm(string closed, bool reads)
    {
        var layer = await LayerOfSecret();
        layer["value"] = closed;

        var read = await Bare(layer.ToJsonString());

        await Assert.That(read.Error?.Key).IsEqualTo(reads ? null : "EncryptionInvalid").Because(read.Error?.Message ?? "it was read");
    }
}
