using System.Text;
using System.Text.Json;
using HttpTestServer = PLang.Tests.App.Types.PathTests.Http.HttpTestServer;

namespace PLang.Tests.App.Modules.encrypting;

/// <summary>A normal <c>.plang</c> file keeps <c>!</c> under the app's own signature, and only the app that wrote it reads
/// it from there. A message never has it.</summary>
public partial class EncryptionTests
{
    // %order% with a note on it and one on a row inside, saved as %file%
    private async Task SavedWithNotes(string file = "noted.plang")
    {
        await Done(Lines);
        await Done("variable.set(Name=%order!note%, Value=\"note-whole\")");
        await Done("variable.set(Name=%order.lines[0]!note%, Value=\"note-inside\")");
        await Save("order", file);
    }

    private async Task ReadsNoNotes(string name)
    {
        await Assert.That(await Read(name + ".lines[0].a")).IsEqualTo("1");
        await NotThere(name + "!note");
        await NotThere(name + ".lines[0]!note");
    }

    [Test]
    public async Task APlangFile_KeepsWhatIsAboutItsValue_InTheNextRun()
    {
        var anna = await PublicKey(Anna);
        await SavedWithNotes();
        await NextRun();

        await Load("noted.plang", "got");

        await Assert.That(await Read("got!note")).IsEqualTo("note-whole");
        await Assert.That(await Read("got.lines[0]!note")).IsEqualTo("note-inside");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(anna);
    }

    // what Bob signed is in the file as he wrote it, and a note beside it
    [Test]
    public async Task WhatBobSigned_InAPlangFile_IsAsHeWroteIt_WithTheNoteBesideIt()
    {
        var bob = await PublicKey(Bob);
        await Arrives(await Signed(OtherJson));
        await Done("variable.set(Name=%got!note%, Value=\"note-whole\")");

        await Save("got", "noted.plang");

        await Assert.That(System.IO.File.ReadAllText(File("noted.plang"))).Contains(OtherJson);
        await NextRun();
        await Load("noted.plang", "back");
        await Assert.That(await Read("back.total")).IsEqualTo("42");
        await Assert.That(await Read("back!note")).IsEqualTo("note-whole");
        await Assert.That(await Read("back!signature.identity")).IsEqualTo(bob);
    }

    // ---- who reads no `!` ----

    [Test]
    public async Task APlangFile_ReadByAnotherApp_GivesNoNotes()
    {
        await SavedWithNotes();
        At(Bob);
        System.IO.File.Copy(File("noted.plang"), File("noted.plang", Bob));

        await Load("noted.plang", "got");

        await ReadsNoNotes("got");
    }

    // the app's own file, arriving: over a channel, or fetched from a url
    [Test]
    [Arguments(null)]
    [Arguments("https://anna.example/noted.plang")]
    public async Task TheAppsOwnFile_Arriving_GivesNoNotes(string? url)
    {
        await SavedWithNotes();

        await Arrives(System.IO.File.ReadAllBytes(File("noted.plang")), url: url);

        await ReadsNoNotes("got");
    }

    // a `!` with the name of one the value answers itself is not that answer
    [Test]
    [Arguments("signature")]
    [Arguments("sender")]
    [Arguments("encryption")]
    public async Task ANoteNamedAsAnAnswerOfTheValues_AnswersNothing(string name)
    {
        await Done(Order);
        await Run($"variable.set(Name=%order!{name}%, Value=\"eve-says\")");
        await Save("order", "noted.plang");
        await NextRun();
        await Load("noted.plang", "got");
        await Assert.That(await Read("got.total")).IsEqualTo("42");

        var read = await Run($"variable.set(Name=%said%, Value=\"says: %got!{name}%\")");

        if (read.Success) await Assert.That((await (await Ctx.Variable.Get("said")).Value())!.ToString()).DoesNotContain("eve-says");
    }

    [Test]
    public async Task ANoteChangedOnDisk_IsRefused()
    {
        await SavedWithNotes();
        var file = System.IO.File.ReadAllText(File("noted.plang"));
        await Assert.That(file).Contains("note-whole");
        System.IO.File.WriteAllText(File("noted.plang"), file.Replace("note-whole", "note-other"));
        await NextRun();

        // a .plang file's signature is checked when it is read
        var read = await Run("file.read(Path=\"noted.plang\")");

        await Assert.That(read.Success).IsFalse().Because("the changed file was read");
    }

    // a row of `inside` leads to a place in the value
    [Test]
    [Arguments("{\"property\":\"total\"}", true)]
    [Arguments("{\"property\":\"nowhere\"}", false)]
    public async Task ANoteWhosePathLeadsNowhere_IsAReadError(string step, bool leads)
    {
        var bobs = Encoding.UTF8.GetString(await BobsOrder());
        var file = await Signed($"{RecordStart},\"value\":{bobs},\"inside\":[{{\"path\":[{step}],\"properties\":{{\"note\":\"x\"}}}}]}}", Anna);
        System.IO.File.WriteAllBytes(File("noted.plang"), file);

        var read = await Run("file.read(Path=\"noted.plang\")");

        await Assert.That(read.Success).IsEqualTo(leads).Because($"{read.Error?.Key}: {read.Error?.Message}");
        if (!leads) return;
        await Ctx.Variable.Set("got", read);
        await Assert.That(await Read("got.total!note")).IsEqualTo("x");
    }

    // ---- sent on ----

    // read from the file and sent: the message has no `!`, under this app's name, another of its names, or a friend's
    [Test]
    [Arguments("this app", false)]
    [Arguments("this app", true)]
    [Arguments("another identity", false)]
    [Arguments("another identity", true)]
    [Arguments("a friend with the file", false)]
    [Arguments("a friend with the file", true)]
    public async Task ReadFromAFileAndSentOn_TheMessageHoldsNoNotes(string who, bool opened)
    {
        await SavedWithNotes();
        await NextRun();
        if (who == "another identity")
        {
            await Done("identity.create(Name=\"another\")");
            await Done("identity.setDefault(Name=\"another\")");
        }
        if (who == "a friend with the file")
        {
            At(Bob);
            System.IO.File.Copy(File("noted.plang"), File("noted.plang", Bob));
        }
        await Load("noted.plang", "got");
        if (opened) await Assert.That(await Read("got.lines[0].a")).IsEqualTo("1");

        var sent = Encoding.UTF8.GetString(await Wire("got"));

        await Assert.That(sent).Contains("lines");
        await Assert.That(sent).DoesNotContain("note-");
    }

    // ---- what a file never holds ----

    [Test]
    public async Task ASecretOnANote_StopsTheSave_AndIsNamed()
    {
        await Pw();
        await Done(Order);
        await Done("variable.set(Name=%order!zebra%, Value=%pw%)");

        var saved = await Run("file.save(Path=\"noted.plang\", Value=%order%)");

        await Assert.That(saved.Success).IsFalse().Because("it was saved");
        await Assert.That(saved.Error!.Message).Contains("zebra");
    }

    [Test]
    public async Task AJsonFile_HoldsNoNotes()
    {
        await SavedWithNotes("noted.json");

        await Assert.That(System.IO.File.ReadAllText(File("noted.json"))).Contains("lines").And.DoesNotContain("note-");
    }

    // ---- one act (23) ----

    // nobody signed the order: the file has the value's signature and the record's, made as one, and what is read of it
    // is sent as a value nobody signed
    [Test]
    public async Task AValueNobodySigned_SavedWithANote_ReadAndSent_GoesUnderOneSignature()
    {
        var anna = await PublicKey(Anna);
        await SavedWithNotes();
        using var file = JsonDocument.Parse(System.IO.File.ReadAllBytes(File("noted.plang")));
        var layer = file.RootElement.GetProperty("value").GetProperty("value");
        await Assert.That(layer.TryGetProperty("@schema", out _)).IsTrue().Because("the file holds no layer under its record");
        foreach (var same in new[] { "nonce", "created" })
            await Assert.That(layer.GetProperty(same).GetString()).IsEqualTo(file.RootElement.GetProperty(same).GetString());

        await NextRun();
        await Load("noted.plang", "got");
        var sent = await Wire("got");

        await Assert.That(Encoding.UTF8.GetString(sent).Split("\"@schema\":\"signature\"").Length - 1).IsEqualTo(1);
        await Arrives(sent, Carol);
        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(anna);
    }

    // the value's layer, taken out of the file and handed to the one who read the file, is a replay
    [Test]
    public async Task TheLayerTakenOutOfAReadFile_IsAReplay()
    {
        await SavedWithNotes();
        using var file = JsonDocument.Parse(System.IO.File.ReadAllBytes(File("noted.plang")));
        var layer = file.RootElement.GetProperty("value").GetProperty("value").GetRawText();
        await Assert.That(layer).Contains("\"@schema\":\"signature\"").Because("the file holds no layer under its record");
        await Load("noted.plang", "got");
        await Assert.That(await Read("got.lines[0].a")).IsEqualTo("1");

        await ArrivesRefused(Encoding.UTF8.GetBytes(layer), "NonceReplay");
    }

    // one a sign step made is not of that act: it goes along, with its contract and its end
    [Test]
    public async Task ALayerASignStepMade_SavedWithANote_GoesAlong()
    {
        var anna = await PublicKey(Anna);
        await Done(Order);
        await Into("signed", "signing.sign(Data=%order%, Contract=[\"deal-7\"], Expires=\"1h\")");
        await Done("variable.set(Name=%signed!note%, Value=\"note-whole\")");
        await Save("signed", "noted.plang");
        await NextRun();
        await Load("noted.plang", "got");
        await Assert.That(await Read("got!note")).IsEqualTo("note-whole");

        var sent = Encoding.UTF8.GetString(await Wire("got"));

        await Assert.That(sent).Contains("deal-7").And.Contains("\"expires\"").And.DoesNotContain("note-");
        await Arrives(Encoding.UTF8.GetBytes(sent), Carol);
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(anna);
    }

    // an api's unsigned answer: whoever gets it can't tell it was ever saved (security's change A)
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnApisAnswer_SentOn_LooksTheSame_SavedOrNot(bool saved)
    {
        using var server = new HttpTestServer();
        var url = server.MapStoredBody(Encoding.UTF8.GetBytes("{\"a\": 5}"), "application/json");
        var bob = await PublicKey(Bob);
        await _app.Give(Ctx.Url(url));
        await Into("order", $"http.request(Url=\"{url}\")");
        if (saved)
        {
            await Done("variable.set(Name=%order!note%, Value=\"note-whole\")");
            await Save("order", "noted.plang");
            await Load("noted.plang", "order");
            await Assert.That(await Read("order!note")).IsEqualTo("note-whole");
        }

        await Arrives(await Wire("order"));

        await Assert.That(await Read("got.a")).IsEqualTo("5");
        await Assert.That(await Count("got")).IsEqualTo("1");
        await Assert.That(await Read("got!signature.identity")).IsEqualTo(bob);
        await Assert.That(await Read("got!signature.contract")).IsNull();
    }

    // what an llm answer's conversation holds is all in the file: a tool it called, and what the tool said
    [Test]
    public async Task AnLlmAnswersToolCall_IsContinuedOutOfAPlangFile()
    {
        var handler = global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(_app);
        handler.Handler = _ => Task.FromResult(global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse(
            global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse("answer")));
        await Into("answer", "llm.query(Message=[{\"Role\":\"user\", \"Content\":\"find bread\"}, "
            + "{\"Role\":\"assistant\", \"ToolCalls\":[{\"Id\":\"call_77\", \"Name\":\"shelf\", \"Arguments\":\"{}\"}]}, "
            + "{\"Role\":\"tool\", \"ToolCallId\":\"call_77\", \"Content\":\"aisle 9\"}], Cache=skip)");
        await Assert.That(await handler.LastRequest!.Content!.ReadAsStringAsync()).Contains("shelf");
        await Save("answer", "answer.plang");
        await NextRun();
        handler = global::PLang.Tests.App.Modules.llm.LlmTestHelper.SetupMockHttp(_app);
        handler.Handler = _ => Task.FromResult(global::PLang.Tests.App.Modules.llm.LlmTestHelper.JsonResponse(
            global::PLang.Tests.App.Modules.llm.LlmTestHelper.MakeCompletionResponse("again")));
        await Load("answer.plang", "kept");

        await Done("llm.query(Message=[{\"Role\":\"user\", \"Content\":\"where was it\"}], Cache=skip, Conversation=%kept%)");

        await Assert.That(await handler.LastRequest!.Content!.ReadAsStringAsync())
            .Contains("shelf").And.Contains("call_77").And.Contains("aisle 9").And.Contains("find bread");
    }
}
