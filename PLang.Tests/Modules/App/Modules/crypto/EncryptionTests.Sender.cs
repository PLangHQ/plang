using System.Text;
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>The signature over a file the app keeps says who sent what is read from it. It is over the app's record, with
/// what is about the value in it, so wherever it goes itself, those bytes stay here.</summary>
public partial class EncryptionTests
{
    // %back%, read from a file saved with notes; %who% is who sent it, and %held% a dict with that in it
    private async Task ReadWithNotes()
    {
        await SavedWithNotes();
        await NextRun();
        await Load("noted.plang", "back");
        await Assert.That(await Read("back!note")).IsEqualTo("note-whole");
        await Done("variable.set(Name=%who%, Value=%back!sender%)");
        await Done("variable.set(Name=%held%, Value={\"s\": %back!sender%})");
        await Done("variable.set(Name=%list%, Value=[%back!sender%])");
    }

    private const string Whole = "who", InADict = "held", InAList = "list", TheValue = "back";

    [Test]
    [Arguments(Whole)]
    [Arguments(InADict)]
    [Arguments(InAList)]
    [Arguments(TheValue)]
    public async Task WhoSentAFilesValue_Sent_HoldsNoNotes(string name)
    {
        await ReadWithNotes();

        await Assert.That(Encoding.UTF8.GetString(await Wire(name))).Contains("\"@schema\":\"signature\"").And.DoesNotContain("note-");
    }

    [Test]
    [Arguments(Whole)]
    [Arguments(InADict)]
    [Arguments(InAList)]
    [Arguments(TheValue)]
    public async Task WhoSentAFilesValue_InARequest_HoldsNoNotes(string name)
    {
        await ReadWithNotes();
        using var server = new HttpTestServer();
        var url = server.NewResourceUrl();
        await _app.Give(Ctx.Url(url));

        await Done($"http.request(Url=\"{url}\", Method=\"POST\", Body=%{name}%, Header={{\"Content-Type\": \"application/plang\"}})");

        using var http = new System.Net.Http.HttpClient();
        await Assert.That(await http.GetStringAsync(url)).Contains("\"@schema\":\"signature\"").And.DoesNotContain("note-");
    }

    // kept by the app itself, read back and sent from there
    [Test]
    [Arguments(Whole, Row)]
    [Arguments(Whole, Closed_)]
    [Arguments(InADict, Row)]
    [Arguments(InADict, Closed_)]
    public async Task WhoSentAFilesValue_KeptAndThenSent_HoldsNoNotes(string name, string kept)
    {
        await ReadWithNotes();
        var back = await KeptAs(name, kept);

        await Assert.That(Encoding.UTF8.GetString(await Wire(back))).Contains("\"@schema\":\"signature\"").And.DoesNotContain("note-");
    }

    // kept as a value it still holds for what it was made over
    [Test]
    public async Task WhoSentAFilesValue_Kept_IsVerifiedByTheBytesItIsOver()
    {
        await ReadWithNotes();

        var back = await KeptAs(Whole, Row);

        await Done($"signing.verify(Data=%{back}%)");
    }

    // and altered where it is kept, by whoever can write to the store and signs nothing, it doesn't
    [Test]
    [Arguments("note-whole", null)]
    [Arguments("note-other", "DataHashMismatch")]
    public async Task WhoSentAFilesValue_AlteredWhereItIsKept_IsNotVerified(string note, string? refused)
    {
        await ReadWithNotes();
        await (await _app.store.Set("own", "form", await Ctx.Variable.Get(Whole))).IsSuccess();
        // the row without the app's signature around it, byte for byte
        using var row = System.Text.Json.JsonDocument.Parse(TheRow());
        await Assert.That(row.RootElement.GetProperty("@schema").GetString()).IsEqualTo("signature");
        var record = row.RootElement.GetProperty("value").GetRawText();
        await Assert.That(record).Contains("note-whole");

        var read = await _app.type.list.Plang.Decode(Encoding.UTF8.GetBytes(record.Replace("note-whole", note)), Ctx, global::app.View.Store);
        await Ctx.Variable.Set("back", read);
        var verified = await Run("signing.verify(Data=%back%)");

        await Assert.That(verified.Error?.Key).IsEqualTo(refused).Because(verified.Error?.Message ?? "it was verified");
    }

    // ---- what a record around somebody's signed layer may not be ----

    // what the value is, the layer alone says
    [Test]
    [Arguments("\"type\":{\"name\":\"text\"}", false)]
    [Arguments("\"property\":{\"lang\":{\"@schema\":\"data\",\"type\":{\"name\":\"text\"},\"value\":\"is\"}}", false)]
    [Arguments("\"variable\":[]", true)]
    public async Task BesideASignedLayer_ARecordSaysNothingOfWhatTheValueIs(string beside, bool stored)
    {
        var bobs = Encoding.UTF8.GetString(await BobsOrder());
        var message = await Signed($"{RecordStart},\"value\":{bobs},{beside}}}", Anna);

        var read = await _app.type.list.Plang.Decode(message, Ctx, stored ? global::app.View.Store : global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("SignatureInvalid").Because(read.Error?.Message ?? "it was read");
        await Assert.That(read.Error!.Message).Contains("beside a signed layer");
    }

    // only the record right under the signature that arrived holds one: two signatures over each other, and then a record
    // with a layer, is refused by the read, before anything is hashed
    [Test]
    public async Task ALayerInARecordUnderTwoSignatures_IsRefused()
    {
        var bobs = Encoding.UTF8.GetString(await BobsOrder());
        var eves = Encoding.UTF8.GetString(await Signed($"{RecordStart},\"value\":{bobs}}}", Eve));
        var over = Encoding.UTF8.GetString(await Signed("\"inner\"", Eve)).Replace("\"value\":\"inner\"", $"\"value\":{eves}");
        await Assert.That(over).Contains(eves);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(Encoding.UTF8.GetBytes(over), Ctx, global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("PlangDeserializeError").Because(read.Error?.Message ?? "it was read");
    }

    // given on in a file of its own, the friend who reads it finds none
    [Test]
    [Arguments(Whole)]
    [Arguments(InADict)]
    [Arguments(InAList)]
    public async Task WhoSentAFilesValue_InAFile_HoldsNoNotes(string name)
    {
        await ReadWithNotes();

        await Save(name, "who.plang");

        await Assert.That(System.IO.File.ReadAllText(File("who.plang"))).DoesNotContain("note-");
        // and it reads back, saying who
        var me = await Me();
        await NextRun();
        await Load("who.plang", "again");
        await Assert.That(await Read(name == InADict ? "again.s.identity" : name == InAList ? "again[0].identity" : "again.identity")).IsEqualTo(me);
    }

    // what a friend can open holds none, nor does the file around it
    [Test]
    [Arguments(Whole)]
    [Arguments(InADict)]
    [Arguments(InAList)]
    [Arguments(TheValue)]
    public async Task WhoSentAFilesValue_InAFileEncryptedForAFriend_HoldsNoNotes(string name)
    {
        await Friend(Bob, Anna);
        await ReadWithNotes();
        await Load(Bob + ".plang", "key");

        await Done($"file.save(Path=\"closed.plang\", Value=%{name}%, Encryption={{key: %key%}})");

        await Assert.That(System.IO.File.ReadAllText(File("closed.plang"))).DoesNotContain("note-");
        At(Bob);
        System.IO.File.Copy(File("closed.plang"), File("closed.plang", Bob));
        await Load("closed.plang", "got");
        await Into("opened", "crypto.decrypt(Value=%got%)");
        await Assert.That(await Written("opened", global::app.View.Store)).DoesNotContain("note-");
        await Assert.That(await Written("opened", global::app.View.Debug)).DoesNotContain("note-");
    }
}
