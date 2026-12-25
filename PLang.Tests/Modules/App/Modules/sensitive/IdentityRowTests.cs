using Identity = global::app.module.identity.Identity;
using sensitive = global::app.type.item.sensitive.@this;

namespace PLang.Tests.App.Modules.sensitive_;

// An identity's private key in its row is its characters, a plain string, with nothing saying it is a secret: the bytes a
// row's signature covers are the same whether the key was a text or a secret when it was saved. The row read is a secret.
public class IdentityRowTests
{
    private const string Key = "dGhlLXByaXZhdGUta2V5LW1hZGUtdXA=";

    [Test]
    public async Task TheRow_HoldsTheKeyAsAPlainString_AndReadsItAsASecret()
    {
        await using var app = global::PLang.Tests.Parent.App("/identity-row").Testing().TestIdentity();
        var context = app.actor.list.User.Context;
        var type = app.type.list[typeof(Identity)];
        var identity = new Identity("work", context.Secret(Key), type) { PublicKey = "pub-abc" };

        using var stream = new System.IO.MemoryStream();
        await (await app.type.list.Plang.Encode(stream, new global::app.data.@this("work", identity, context: context), context, global::app.View.Store)).IsSuccess();
        var row = System.Text.Json.Nodes.JsonNode.Parse(stream.ToArray())!;
        while (row["@schema"]?.GetValue<string>() == "signature") row = row["value"]!;

        await Assert.That(row["value"]!["secret"]!.ToJsonString()).IsEqualTo($"\"{Key}\"");

        var read = await app.type.list.Plang.Decode(stream.ToArray(), context, view: global::app.View.Store);
        await read.IsSuccess();
        var saved = (Identity)(await read.Value())!;
        await Assert.That(saved.Secret).IsTypeOf<sensitive>();
        await Assert.That(saved.Secret!.Characters).IsEqualTo(Key);
    }
}
