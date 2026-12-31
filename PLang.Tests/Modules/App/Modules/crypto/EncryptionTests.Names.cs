using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// The two names a layer holds, written by whoever sent it: its algorithm, which is only characters when the app has none
/// of that name, and the id of a key.
/// </summary>
public partial class EncryptionTests
{
    // how many full types the list that makes encryption's holds: each kind it was ever asked for by a name is one
    private int TypesMade()
    {
        var types = _app.type.list[typeof(global::app.module.crypto.type.encryption.@this)].Types!;
        var full = types.GetType().GetField("_full", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        return ((System.Collections.ICollection)full.GetValue(types)!).Count;
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AMadeUpAlgorithm_LeavesNothingInTheApp(bool inAValue)
    {
        var layer = await LayerOfSecret();
        async Task Read(string algorithm)
        {
            layer["type"] = algorithm;
            var json = !inAValue ? layer.ToJsonString() : new JsonObject
            {
                ["@schema"] = "data", ["name"] = "", ["type"] = new JsonObject { ["name"] = "encryption" }, ["value"] = layer.DeepClone(),
            }.ToJsonString();
            var read = await Bare(json);
            await Assert.That(read.Success).IsTrue().Because($"{algorithm}: {read.Error?.Message}");
            await Assert.That(await Written("got", global::app.View.Out)).Contains($"\"type\":\"{algorithm}\"");
        }
        // what one read makes for itself is there before the count
        await Read("made-up");
        var before = TypesMade();

        for (var i = 0; i < 50; i++) await Read($"made-up-{i}");

        await Assert.That(TypesMade()).IsEqualTo(before);
        await Fails("crypto.decrypt(Value=%got%)");
    }

    [Test]
    [Arguments("type", "a-name-of-32-characters-is-taken", true)]
    [Arguments("type", "a-name-of-33-characters-is-refuse", false)]
    [Arguments("type", "ROT13", false)]
    [Arguments("type", "rot 13", false)]
    [Arguments("type", "rot_13", false)]
    [Arguments("type", "röt13", false)]
    [Arguments("type", "", false)]
    [Arguments("key", "AAAAAAAAAAAAAAAAAAAAAA", true)]
    [Arguments("key", "AAAAAAAAAAAAAAAAAAAAAB", false)]
    [Arguments("key", "AAAAAAAAAAAAAAAAAAAA", false)]
    [Arguments("key", "AAAAAAAAAAAAAAAAAAAAAAAA", false)]
    [Arguments("key", "work", false)]
    public async Task ANameInTheLayer_IsWrittenAsTheAppWritesOne(string field, string name, bool reads)
    {
        var layer = await LayerOfSecret();
        layer[field] = name;

        var read = await Bare(layer.ToJsonString());

        await Assert.That(read.Error?.Key).IsEqualTo(reads ? null : "EncryptionInvalid").Because(read.Error?.Message ?? "it was read");
    }

    // how a value was encrypted is read off it, by name
    [Test]
    public async Task HowItWasEncrypted_IsReadThroughAVariable()
    {
        var layer = await LayerOfSecret();
        await Assert.That(await Read("secret!encryption.algorithm")).IsEqualTo(layer["type"]!.GetValue<string>());
        await Assert.That(await Read("secret!encryption.key")).IsEqualTo(layer["key"]!.GetValue<string>());

        await FromBob();
        await Assert.That(await Read("secret!encryption.identity.publicKey")).IsEqualTo(await PublicKey(Bob));
    }
}
