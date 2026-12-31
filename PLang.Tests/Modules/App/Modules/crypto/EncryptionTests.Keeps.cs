using System.Text;
using System.Text.Json.Nodes;
using static PLang.Tests.Shared.SignatureExtensions;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>What plang keeps (a row of its store, a value closed with its own key) is the app's own record under the app's
/// signature, and in it the layer somebody else signed, as they wrote it.</summary>
public partial class EncryptionTests
{
    private const string Row = "a store row", Closed_ = "a closed file";

    // %name%, kept as said and had back in the next run
    private async Task<string> KeptAs(string name, string kept)
    {
        if (kept == Row) return await Through(name, Row);
        await Done($"file.save(Path=\"kept.plang\", Value=%{name}%, Encryption={{}})");
        await NextRun();
        await Load("kept.plang", "back");
        return "back";
    }

    private string Database => System.IO.Path.Combine(_dir, "first", ".data", "data.sqlite");

    // the store's one row under "own", as it lies there; changed, it is written back
    private string TheRow(Action<JsonNode>? change = null)
    {
        using var database = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Database};Pooling=False");
        database.Open();
        var read = database.CreateCommand();
        read.CommandText = "SELECT data FROM \"own\"";
        var row = (string)read.ExecuteScalar()!;
        if (change == null) return row;
        var node = JsonNode.Parse(row)!;
        change(node);
        var write = database.CreateCommand();
        write.CommandText = "UPDATE \"own\" SET data = @data";
        write.Parameters.AddWithValue("@data", node.ToJsonString());
        if (write.ExecuteNonQuery() != 1) throw new System.InvalidOperationException("no row to change");
        return row;
    }

    private async Task TheRowIsRefused()
    {
        await NextRun();
        var rows = await _app.store.GetAll<global::app.type.item.@this>("own");
        if (!rows.Success) return;
        foreach (var row in (await rows.Value())!.Items(Ctx))
        {
            await row.Value();
            await Assert.That(row.Success).IsFalse().Because("the changed row was read");
        }
    }

    // the app's signature is over its whole record: today the name and what the value came encrypted with are under none
    [Test]
    [Arguments("name")]
    [Arguments("encryption")]
    public async Task ARowSomebodyChangedInTheDatabase_IsRefused(string field)
    {
        // out of an encrypted file, a value says in its row how it came
        await CameEncrypted();
        await Holds("got");
        await (await _app.store.Set("own", "form", await Ctx.Variable.Get("got"))).IsSuccess();

        TheRow(row =>
        {
            var record = Unsigned(row).AsObject();
            if (record[field] is null) throw new System.InvalidOperationException($"the row has no {field}: {row.ToJsonString()}");
            if (field == "name") record["name"] = "another";
            else record.Remove(field);
        });

        await TheRowIsRefused();
    }

    // Bob signed it, with json no plang writer would write. Anna keeps it: it comes back, Bob's still, sent on as he wrote
    // it, with what she said about it and about something in it, neither of which goes along
    [Test]
    [Arguments(Row, false)]
    [Arguments(Closed_, false)]
    [Arguments(Row, true)]
    [Arguments(Closed_, true)]
    public async Task WhatBobSigned_Kept_ComesBackAsHeSignedIt(string kept, bool noted)
    {
        var message = await Signed(OtherJson);
        var bob = await PublicKey(Bob);
        await Arrives(message);
        if (noted)
        {
            await Done("variable.set(Name=%got!note%, Value=\"mine-whole\")");
            await Done("variable.set(Name=%got.total!note%, Value=\"mine-inside\")");
        }

        var back = await KeptAs("got", kept);

        await Assert.That(await Read(back + ".total")).IsEqualTo("42");
        await Assert.That(await Read(back + "!signature.identity")).IsEqualTo(bob);
        if (noted)
        {
            await Assert.That(await Read(back + "!note")).IsEqualTo("mine-whole");
            await Assert.That(await Read(back + ".total!note")).IsEqualTo("mine-inside");
        }
        var sent = Encoding.UTF8.GetString(await Wire(back));
        await Assert.That(sent).Contains(OtherJson);
        await Assert.That(sent).DoesNotContain("mine-");
        await SentOnToCarol(Encoding.UTF8.GetBytes(sent), bob);
    }

    // one copy: in the row the value is there once, as Bob signed it
    [Test]
    public async Task ARow_HoldsWhatBobSigned_AsHeWroteIt()
    {
        await Arrives(await Signed(OtherJson));
        await (await _app.store.Set("own", "form", await Ctx.Variable.Get("got"))).IsSuccess();

        var row = TheRow();

        await Assert.That(row).Contains(OtherJson);
        await Assert.That(row.Split("\"total\"").Length - 1).IsEqualTo(1);
    }

    // a value nobody signed keeps a note inside it in its place
    [Test]
    [Arguments(Row)]
    [Arguments(Closed_)]
    public async Task ANoteInsideAValueNobodySigned_IsKept(string kept)
    {
        await Done(Lines);
        await Done("variable.set(Name=%order.lines[0]!note%, Value=\"sold out\")");

        var back = await KeptAs("order", kept);

        await Assert.That(await Read(back + ".lines[0]!note")).IsEqualTo("sold out");
    }

    // what the app keeps is signed for keeping: sent, it is signed anew, also when the app signs as somebody else by then
    [Test]
    [Arguments(Row, false)]
    [Arguments(Closed_, false)]
    [Arguments(Row, true)]
    [Arguments(Closed_, true)]
    public async Task TheSignatureOverWhatTheAppKeeps_IsNeverSent(string kept, bool another)
    {
        await Done(Order);
        var saver = await PublicKey(Anna);
        var back = await KeptAs("order", kept);
        if (another)
        {
            await Done("identity.create(Name=\"another\")");
            await Done("identity.setDefault(Name=\"another\")");
        }

        var sent = Encoding.UTF8.GetString(await Wire(back));

        await Assert.That(sent.Split("\"@schema\":\"signature\"").Length - 1).IsEqualTo(1);
        if (another) await Assert.That(sent).DoesNotContain(saver);
    }

    // a record holding somebody's signed layer is taken right under the outermost signature: a file of ours may be given
    // to somebody
    [Test]
    public async Task ARecordHoldingASignedLayer_RightUnderTheOutermostSignature_IsRead()
    {
        var bobs = await BobsOrder();
        var bob = await PublicKey(Bob);
        var eves = await Signed($"{RecordStart},\"value\":{Encoding.UTF8.GetString(bobs)}}}", Eve);

        await Arrives(eves);

        await Assert.That(await Read("got.total")).IsEqualTo("42");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
    }

    // and nowhere deeper
    [Test]
    public async Task ASignedLayerDeeperDown_IsRefused()
    {
        var bobs = Encoding.UTF8.GetString(await BobsOrder());
        var eves = Encoding.UTF8.GetString(await Signed($"{RecordStart},\"value\":{bobs}}}", Eve));
        var deeper = await Signed($"{RecordStart},\"value\":{eves}}}", Eve);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(deeper, Ctx, global::app.View.Out);

        await Assert.That(read.Success).IsFalse().Because("it was read");
    }

    [Test]
    [Arguments(Row)]
    [Arguments(Closed_)]
    public async Task AsManySignaturesAsTheLimit_WithAValueSixtyDeep_AreKept(string kept)
    {
        await Deep(30);
        await SignedBy(Limit);

        var back = await KeptAs("order", kept);

        await Assert.That(await Count(back)).IsEqualTo(Limit.ToString());
    }

    // ---- what is not kept of a value the app signed: what is read back is what was signed (21) ----

    [Test]
    public async Task AnIdentityInsideASignedValue_ComesBackAsItsKeyAlone()
    {
        await Done("variable.set(Name=%box%, Value={\"me\": %MyIdentity%})");
        var key = await Read("box.me.publicKey");
        await Into("signed", "signing.sign(Data=%box%)");

        var back = await KeptAs("signed", Row);

        await Assert.That(await Read(back + ".me.publicKey")).IsEqualTo(key);
        await Assert.That(await Read(back + ".me.name") ?? "").IsEqualTo("");
        await NotThere(back + ".me.created");
    }

    [Test]
    public async Task AnEncryptionKeyInsideASignedValue_ComesBackAsItsPublicHalf()
    {
        await Into("mine", "key.get()");
        await Done("variable.set(Name=%box%, Value={\"key\": %mine%})");
        var name = await Read("box.key.name");
        await Assert.That(name).IsNotNull();
        await Into("signed", "signing.sign(Data=%box%)");

        var back = await KeptAs("signed", Row);

        await Assert.That(await Read(back + ".key.name") ?? "").IsEqualTo("");
        await Assert.That(await Read(back + ".key.id") ?? "").IsEqualTo("");
        await NotThere(back + ".key.created");
    }

    [Test]
    public async Task TheSchemaAValueWasMadeBy_IsNotKeptInsideASignedOne()
    {
        await Done("variable.set(Name=%order%, Value={\"total\": 5}, Type={name:\"dict\", schema:{total:\"number\"}})");
        await Assert.That((await Run("variable.set(Name=%order.total%, Value=\"many\")")).Success).IsFalse();
        await Into("signed", "signing.sign(Data=%order%)");

        var back = await KeptAs("signed", Row);

        await Done($"variable.set(Name=%{back}.total%, Value=\"many\")");
    }
}
