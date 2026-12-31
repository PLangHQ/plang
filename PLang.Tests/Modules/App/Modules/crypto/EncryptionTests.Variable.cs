namespace PLang.Tests.App.Modules.encrypting;

/// <summary>
/// A <c>variable</c> names a variable of whoever reads it. One that came from outside is never read: a stranger's
/// message can't make this program hold, send or show a variable of its own.
/// </summary>
public partial class EncryptionTests
{
    private const string Ours = "annas-made-up-word";

    // {"type": {"name": "variable"}, "value": "%password%"}, as an entry or a row
    private const string AVariable = """{"type":{"name":"variable"},"value":"%password%"}""";

    // what Eve signs for real: a value as bytes nobody has opened, so her own app resolves nothing of it
    private global::app.data.@this Unopened(string type, string written) => new("hers",
        new global::app.type.item.wire.@this(written, _app.type.list[type], _app.type.list.Plang, global::app.View.Out),
        context: Ctx);

    private async Task<byte[]> FromEve(string type, string written)
    {
        At(Eve);
        await Ctx.Variable.Set("hers", Unopened(type, written));
        return await Sent("hers");
    }

    private async Task<byte[]> Sent(string name)
    {
        var bytes = await Wire(name);
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).Contains("\"value\":\"%password%\"");
        return bytes;
    }

    private async Task AnnaHasAPassword()
    {
        At(Anna);
        await Done($"variable.set(Name=%password%, Value=\"{Ours}\")");
    }

    // Uses the value at `path` as a program passes a received value on: into a variable, and on into another. Answers
    // what it holds then, and the key it stopped with.
    private async Task<(string held, string? stopped)> Used(string path)
    {
        var first = await Run($"variable.set(Name=%answer%, Value=%{path}%)");
        var then = await Run("variable.set(Name=%passed%, Value=%answer%)");
        var passed = await Ctx.Variable.Get("passed");
        var value = passed.IsInitialized ? await passed.Value() : null;
        return (value?.ToString() ?? "", first.Error?.Key ?? then.Error?.Key ?? passed.Error?.Key);
    }

    private async Task NeverOurs(string path)
    {
        var (held, stopped) = await Used(path);
        await Assert.That(held).DoesNotContain(Ours).Because($"stopped: {stopped ?? "no"}");
        await Assert.That(stopped).IsEqualTo("CreateItemDeclined");
    }

    // 1
    [Test]
    public async Task AVariableFromOutside_AtTheTopOfAMessage_IsNeverOurs()
    {
        var bytes = await FromEve("variable", "\"%password%\"");
        await AnnaHasAPassword();
        await Arrives(bytes);

        await NeverOurs("got");
    }

    // 2: the step that uses it stops, and the rest of the message works
    [Test]
    public async Task AVariableFromOutside_AnEntryOfADict_IsNeverOurs()
    {
        At(Eve);
        await Ctx.Variable.Set("theirs", Unopened("variable", "\"%password%\""));
        await Done("variable.set(Name=%box%, Value={})");
        await Done("variable.set(Name=%box.token%, Value=%theirs%)");
        await Done("variable.set(Name=%box.text%, Value=\"hello\")");
        var bytes = await Sent("box");
        await AnnaHasAPassword();
        await Arrives(bytes);

        await NeverOurs("got.token");
        await Assert.That(await Read("got.text")).IsEqualTo("hello");
    }

    // 2
    [Test]
    public async Task AVariableFromOutside_ARowOfAList_IsNeverOurs()
    {
        At(Eve);
        await Ctx.Variable.Set("theirs", Unopened("variable", "\"%password%\""));
        await Done("variable.set(Name=%box%, Value=[\"first\", \"hello\"])");
        await Done("variable.set(Name=%box[0]%, Value=%theirs%)");
        var bytes = await Sent("box");
        await AnnaHasAPassword();
        await Arrives(bytes);

        await NeverOurs("got[0]");
        await Assert.That(await Read("got[1]")).IsEqualTo("hello");
    }

    // 3
    [Test]
    public async Task AVariableFromOutside_InAProperty_IsNeverOurs()
    {
        At(Eve);
        await Ctx.Variable.Set("theirs", Unopened("variable", "\"%password%\""));
        await Done("variable.set(Name=%order%, Value=\"hello\")");
        await Done("variable.set(Name=%order.token%, Value=%theirs%)");
        var bytes = await Sent("order");
        await AnnaHasAPassword();

        // the hash may refuse the whole before the variable is ever read
        var read = await _app.type.list.Plang.Decode(bytes, Ctx, global::app.View.Out);
        if (!read.Success)
        {
            await Assert.That(read.Error!.Key).IsEqualTo("DataHashMismatch");
            return;
        }
        await Ctx.Variable.Set("got", read);
        await NeverOurs("got!token");
        await NeverOurs("got.token");
    }

    // 4: Eve's run, one of its values a variable
    [Test]
    public async Task AVariableFromOutside_InTheBodyOfARun_IsNeverOurs()
    {
        var bytes = await FromEve("snapshot", "{\"app\":{\"token\":" + AVariable + "}}");
        await AnnaHasAPassword();
        await Arrives(bytes);

        await NeverOurs("got.app.token");
    }

    // 5
    [Test]
    public async Task AVariableFromOutside_InAFileSomebodyElseMade_IsNeverOurs()
    {
        var bytes = await FromEve("variable", "\"%password%\"");
        await AnnaHasAPassword();
        System.IO.File.WriteAllBytes(File("theirs.plang"), bytes);
        await Load("theirs.plang", "got");

        await NeverOurs("got");
    }

    // 6: what is the program's own still reads the program's own
    [Test]
    public async Task AStepsOwnRow_ReadsOurVariable()
    {
        await AnnaHasAPassword();

        var (held, stopped) = await Used("password");

        await Assert.That(stopped).IsNull();
        await Assert.That(held).IsEqualTo(Ours);
    }

    // 6: a row of a built goal
    [Test]
    public async Task AVariableReadFromABuiltRow_ReadsOurVariable()
    {
        await AnnaHasAPassword();
        await Ctx.Variable.Set("got", new global::app.data.@this("got", new global::app.type.item.source(
            "%password%", _app.type.list["variable"], null, null, true), context: Ctx));

        var (held, stopped) = await Used("got");

        await Assert.That(stopped).IsNull();
        await Assert.That(held).IsEqualTo(Ours);
    }

    // 6
    [Test]
    public async Task AVariableTheProgramMakesItself_ReadsOurVariable()
    {
        await AnnaHasAPassword();
        await Ctx.Variable.Set("got", new global::app.data.@this("got",
            global::app.type.item.variable.@this.Resolve("%password%", Ctx), context: Ctx));

        var (held, stopped) = await Used("got");

        await Assert.That(stopped).IsNull();
        await Assert.That(held).IsEqualTo(Ours);
    }

    // 6: our own run, a variable among what it holds, saved and going on in the next run
    [Test]
    public async Task OurOwnRunHoldingAVariable_IsSavedAndGoesOn()
    {
        await AnnaHasAPassword();
        await Ctx.Variable.Set("kept_variable", new global::app.data.@this("kept_variable",
            global::app.type.item.variable.@this.Resolve("%password%", Ctx), context: Ctx));
        await SavedRun();
        // the run does hold it, so what goes on holds it too
        await Assert.That(await Written("run", global::app.View.Snapshot)).Contains("kept_variable");
        await Save("run", "run.plang");
        await NextRun();
        await Load("run.plang", "kept");

        await Resumes("kept", goesOn: true);
    }
}
