using System.Text.Json.Nodes;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// What is about a value, <c>%x!note%</c>, stays in the app: it is neither signed nor sent. What is on it,
/// <c>%x.note%</c>, is both (decision 60).
/// </summary>
public partial class EncryptionTests
{
    private const string About = "kept-here", On = "goes-along";

    // %order% with something about it and something on it
    private async Task Noted(string name = "order")
    {
        await Done($"variable.set(Name=%{name}%, Value={{\"total\": 42, \"buyer\": \"{Content}\"}})");
        await Done($"variable.set(Name=%{name}.note%, Value=\"{On}\")");
        await Done($"variable.set(Name=%{name}!note%, Value=\"{About}\")");
        await Assert.That(await Read(name + "!note")).IsEqualTo(About);
    }

    // %name% holds the noted value: what is on it, and nothing of what is about it
    private async Task CameWithoutTheNote(string name)
    {
        await Assert.That(await Read(name + ".note")).IsEqualTo(On);
        await NotThere(name + "!note");
    }

    // a step reaching for what isn't there is told so, or reads nothing
    private async Task NotThere(string path)
    {
        var read = await Run($"variable.set(Name=%missing%, Value=%{path}%)");
        if (!read.Success) await Assert.That(read.Error!.Key).IsEqualTo("VariableNotFound").Because(read.Error.Message);
        else await Assert.That((await (await Ctx.Variable.Get("missing")).Value())?.IsNull ?? true).IsTrue().Because($"%{path}% is there");
    }

    private async Task CameWithTheNote(string name)
    {
        await Assert.That(await Read(name + ".note")).IsEqualTo(On);
        await Assert.That(await Read(name + "!note")).IsEqualTo(About);
    }

    // ---- sent ----

    [Test]
    public async Task ASentValue_ArrivesWithoutWhatIsAboutIt()
    {
        At(Bob);
        await Noted();
        var bytes = await Wire("order");
        await Arrives(bytes);

        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).DoesNotContain(About).And.Contains(On);
        await CameWithoutTheNote("got");
    }

    [Test]
    [Arguments("a friend")]
    [Arguments("a password")]
    public async Task AValueSentClosed_OpensWithoutWhatIsAboutIt(string how)
    {
        byte[] bytes;
        if (how == "a friend")
        {
            await Friend(Anna, Bob);
            await Noted();
            await Into("secret", "crypto.encrypt(Value=%order%, Encryption={key: %key%})");
            bytes = await Wire("secret");
            await Arrives(bytes);
            await CameWithoutTheNote("got");
            return;
        }
        At(Bob);
        await Noted();
        await Pw();
        await Encrypt("order", options: "password: %pw%");
        bytes = await Wire("secret");
        await Arrives(bytes);
        await Pw();
        await Into("back", "crypto.decrypt(Value=%got%, Password=%pw%)");

        await CameWithoutTheNote("back");
    }

    [Test]
    // put in by a step each: a literal holding %order% takes its value without what is about it
    [Arguments("variable.set(Name=%box%, Value=[])", "list.add(ListName=%box%, Value=%order%)", "[0]")]
    [Arguments("variable.set(Name=%box%, Value={})", "variable.set(Name=%box.form%, Value=%order%)", ".form")]
    public async Task AValueInsideAListOrADict_ArrivesWithoutWhatIsAboutIt(string empty, string put, string path)
    {
        At(Bob);
        await Noted();
        await Done(empty);
        await Done(put);
        await Assert.That(await Read($"box{path}!note")).IsEqualTo(About);
        var bytes = await Wire("box");
        await Arrives(bytes);

        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).DoesNotContain(About);
        await CameWithoutTheNote("got" + path);
    }

    // ---- kept ----

    [Test]
    public async Task APlangFile_KeepsWhatIsAboutItsValue()
    {
        await Noted();
        await Save("order", "order.plang");

        await NextRun();
        await Load("order.plang", "got");

        await CameWithTheNote("got");
    }

    [Test]
    public async Task AFileSavedWithTheAppsOwnKey_BringsItBackInTheNextRun()
    {
        await Noted();
        await Done("file.save(Path=\"closed.plang\", Value=%order%, Encryption={})");
        await NextRun();
        await Load("closed.plang", "got");

        await CameWithTheNote("got");
    }

    [Test]
    public async Task AStoreRow_KeepsIt()
    {
        await Noted();

        await CameWithTheNote(await Through("order", "a store row"));
    }

    // ---- a `properties` field somebody put into a message ----

    // every record under the signatures, the outermost first
    private static List<JsonObject> Records(JsonNode? node, List<JsonObject>? found = null)
    {
        found ??= new();
        if (node is JsonObject record)
        {
            var schema = record["@schema"]?.GetValue<string>();
            if (schema == "signature") return Records(record["value"], found);
            if (record.ContainsKey("type") && record.ContainsKey("value")) found.Add(record);
            foreach (var field in record.ToList())
                if (field.Key != "type") Records(field.Value, found);
        }
        else if (node is JsonArray array)
            foreach (var entry in array) Records(entry, found);
        return found;
    }

    // Bob's signed list of one order, with a `properties` field put into the record at the top, or the one under it,
    // after it was signed
    private async Task<byte[]> WithAPropertiesFieldPutIn(bool top)
    {
        At(Bob);
        await Done(Order);
        await Done("variable.set(Name=%box%, Value=[%order%])");
        var root = JsonNode.Parse(await Wire("box"))!;
        var records = Records(root);
        if (records.Count < 2) throw new System.InvalidOperationException($"no record inside another: {root}");
        records[top ? 0 : 1]["properties"] = new JsonObject { ["note"] = "eve-says" };
        return System.Text.Encoding.UTF8.GetBytes(root.ToJsonString());
    }

    [Test]
    public async Task AnAboutFieldItsSignerWroteAtTheTopOfAMessage_IsSkipped_AndTheSignatureHolds()
    {
        var bob = await PublicKey(Bob);
        var bytes = await Signed(PLang.Tests.Shared.SignatureExtensions.Record(await WithAPropertiesFieldPutIn(top: true)));

        await Arrives(bytes);

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await NotThere("got!note");
        await Assert.That(await Read("got[0].buyer")).IsEqualTo(Content);
        // it goes on in the bytes its signer wrote, and is read by nobody further on either
        var sent = await Wire("got");
        await Assert.That(System.Text.Encoding.UTF8.GetString(sent)).Contains("eve-says");
        await Arrives(sent, Carol);
        await NotThere("got!note");
    }

    // under the top it would be read as the value's, so it is a change to what was signed
    [Test]
    public async Task AnAboutFieldPutIntoAPartOfASignedMessage_IsRefused()
    {
        var bytes = await WithAPropertiesFieldPutIn(top: false);
        At(Anna);

        var read = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out);

        await Assert.That(read.Error?.Key).IsEqualTo("DataHashMismatch").Because(read.Error?.Message ?? "it was taken");
    }

    // ---- what writing it does to the signatures ----

    [Test]
    public async Task WritingWhatIsAboutAMessage_LeavesItsSignatureAndSender()
    {
        var bytes = await FromBobSignedWithAnEnd();
        await Arrives(await SentOnBy(Carol, bytes));
        var signer = await Read("got!signature.identity");
        var sender = await Sender("got");

        await Done("variable.set(Name=%got!note%, Value=1)");

        await Assert.That(await Read("got!signature.identity")).IsEqualTo(signer);
        await Assert.That(await Sender("got")).IsEqualTo(sender);
        await Assert.That(sender).IsNotNull();
    }

    [Test]
    public async Task WritingOnAMessage_DropsItsSignatureAndSender()
    {
        var bytes = await FromBobSignedWithAnEnd();
        await Arrives(await SentOnBy(Carol, bytes));

        await Done("variable.set(Name=%got.note%, Value=1)");

        await NobodySigned("got");
        await Assert.That(await Read("got!sender")).IsNull();
    }

    // a run is signed over a form that holds what is about its values
    [Test]
    public async Task WritingWhatIsAboutARun_DropsItsSignatures()
    {
        await SavedRun();

        await Done("variable.set(Name=%run!note%, Value=\"mine\")");

        await NobodySigned("run");
    }

    // ---- an llm answer: its conversation is about it ----

    private async Task<(global::app.data.@this next, global::PLang.Tests.App.Modules.llm.MockHttpMessageHandler handler)> ContinuedFromAFile(string encryption, string file = "answer.plang")
    {
        var handler = global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(_app);
        handler.Handler = _ => Task.FromResult(global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse(
            global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse("answer")));
        await Into("answer", "llm.query(Message=[{\"Role\":\"user\", \"Content\":\"remember 7\"}], Cache=skip)");
        await Done($"file.save(Path=\"{file}\", Value=%answer%{encryption})");
        await Load(file, "kept");
        var opened = await Run("crypto.decrypt(Value=%kept%)");
        await Assert.That(await Read("kept")).IsEqualTo("answer").Because($"{opened.Error?.Key}: {opened.Error?.Message}");
        return (await Run("llm.query(Message=[{\"Role\":\"user\", \"Content\":\"what was it\"}], Cache=skip, Conversation=%kept%)"), handler);
    }

    // in the run: the answer as it is, continued
    [Test]
    public async Task AnLlmAnswer_IsContinuedInTheRun()
    {
        var handler = global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(_app);
        handler.Handler = _ => Task.FromResult(global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse(
            global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse("answer")));
        await Into("answer", "llm.query(Message=[{\"Role\":\"user\", \"Content\":\"remember 7\"}], Cache=skip)");

        await Done("llm.query(Message=[{\"Role\":\"user\", \"Content\":\"what was it\"}], Cache=skip, Conversation=%answer%)");

        await Assert.That(await handler.LastRequest!.Content!.ReadAsStringAsync()).Contains("remember 7");
    }

    [Test]
    public async Task AnLlmAnswer_IsContinuedOutOfAFileSavedWithTheAppsOwnKey()
    {
        var (next, handler) = await ContinuedFromAFile(", Encryption={}");

        await Assert.That(next.Success).IsTrue().Because($"{next.Error?.Key}: {next.Error?.Message}");
        await Assert.That(await handler.LastRequest!.Content!.ReadAsStringAsync()).Contains("remember 7");
    }

    [Test]
    public async Task AnLlmAnswer_IsContinuedOutOfAPlangFile()
    {
        var (next, handler) = await ContinuedFromAFile("");

        await Assert.That(next.Success).IsTrue().Because($"{next.Error?.Key}: {next.Error?.Message}");
        await Assert.That(await handler.LastRequest!.Content!.ReadAsStringAsync()).Contains("remember 7");
    }

    [Test]
    public async Task AnLlmAnswer_OutOfAJsonFile_IsNotContinued_AndTheErrorSaysHowToSaveIt()
    {
        var (next, _) = await ContinuedFromAFile("", "answer.json");

        // the answer itself is right there; only its conversation isn't
        await Assert.That(await Read("kept")).IsEqualTo("answer");
        await NotThere("kept!Messages");
        await Assert.That(next.Success).IsFalse();
        await Assert.That(next.Error!.Message).Contains("%kept%").And.Contains(".plang");
    }

    // ---- a closed value ----

    [Test]
    public async Task AClosedValueWithSomethingAboutIt_IsSentAsTheClosedValueItIs()
    {
        await Friend(Anna, Bob);
        await Done(Order);
        await Into("secret", "crypto.encrypt(Value=%order%, Encryption={key: %key%})");
        await Done($"variable.set(Name=%secret!note%, Value=\"{About}\")");
        var bytes = await Wire("secret");

        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).DoesNotContain(About).And.DoesNotContain(Content);
        await Assert.That(LayerIn(bytes)["@schema"]!.GetValue<string>()).IsEqualTo("encryption");
        await Arrives(bytes);
        await Opens("got");
    }
}
