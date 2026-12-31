using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// What is taken out of an encrypted value isn't encrypted: developers are told so, and encrypt it themselves where it
/// is to be.
/// </summary>
public partial class EncryptionTests
{
    // what the file holds under its signatures
    private string SchemaIn(string file)
        => Unsigned(JsonNode.Parse(System.IO.File.ReadAllText(File(file)))!)["@schema"]!.GetValue<string>();

    [Test]
    public async Task WhatIsTakenOutOfAnEncryptedOrder_IsSavedOpen_UnlessTheStepSaysUseEncryption()
    {
        await Done("variable.set(Name=%order%, Value={\"total\": 42})");
        await Done("file.save(Path=\"order.plang\", Value=%order%, Encryption={})");
        await Assert.That(SchemaIn("order.plang")).IsEqualTo("encryption");
        await NextRun();
        await Load("order.plang", "order");

        await Done("variable.set(Name=%total%, Value=%order.total%)");
        await Save("total", "total.plang");
        await Done("file.save(Path=\"closed.plang\", Value=%total%, Encryption={})");

        await NotThere("total!encryption");
        await Assert.That(SchemaIn("total.plang")).IsNotEqualTo("encryption");
        await Assert.That(System.IO.File.ReadAllText(File("total.plang"))).Contains("42");
        await Assert.That(SchemaIn("closed.plang")).IsEqualTo("encryption");
    }
}
