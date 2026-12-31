namespace PLang.Tests.Runtime.App.Data;

/// A failure is not a value to keep: a variable whose use fails is read again at its next use.
public class AFailedUseTests : System.IAsyncDisposable
{
    private readonly string root;
    private readonly global::app.@this app;

    public AFailedUseTests()
    {
        root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-late-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(root);
        app = global::PLang.Tests.Root.App(root).Testing();
    }

    public async System.Threading.Tasks.ValueTask DisposeAsync()
    {
        await app.DisposeAsync();
        System.IO.Directory.Delete(root, recursive: true);
    }

    private global::app.actor.context.@this User => app.actor.list.User.Context;

    private async Task<global::app.data.@this> Run(string formal) => await (await User.Action(formal)).Start(User);

    // `read late.txt into %doc%`, the file gone: `write out %doc%` fails; the file made again, `write out %doc%` writes it
    [Test]
    public async Task AVariableWhoseUseFails_IsReadAgainAtItsNextUse()
    {
        var late = System.IO.Path.Combine(root, "late.txt");
        System.IO.File.WriteAllText(late, "the late text");
        var output = new global::PLang.Tests.Shared.CapturedOutput(app);
        var read = await Run("file.read(Path=\"late.txt\")");
        await read.IsSuccess();
        await User.Variable.Set("doc", read);
        System.IO.File.Delete(late);

        var gone = await Run("output.write(Data=%doc%)");
        await Assert.That(gone.Success).IsFalse();

        System.IO.File.WriteAllText(late, "the late text");
        var again = await Run("output.write(Data=%doc%)");
        await again.IsSuccess();
        await Assert.That(output.Text).Contains("the late text");
        await Assert.That((await User.Variable.Get("doc")).Success).IsTrue().Because("a read that succeeds clears the last failure");
    }

    // the same, used in a dict or a list as it is written
    [Test]
    [Arguments("{\"text\": %doc%}")]
    [Arguments("[%doc%]")]
    public async Task AVariableInALiteralThatFails_IsReadAgainAtItsNextUse(string literal)
    {
        var late = System.IO.Path.Combine(root, "late.txt");
        System.IO.File.WriteAllText(late, "the late text");
        var read = await Run("file.read(Path=\"late.txt\")");
        await read.IsSuccess();
        await User.Variable.Set("doc", read);
        System.IO.File.Delete(late);

        var gone = await Run($"variable.set(Name=%held%, Value={literal})");
        await Assert.That(gone.Success).IsFalse();
        await Assert.That((await User.Variable.Get("doc")).Success).IsTrue().Because("the literal's failure is not the variable's");

        System.IO.File.WriteAllText(late, "the late text");
        await (await Run($"variable.set(Name=%held%, Value={literal})")).IsSuccess();
    }

    // a file first read in a dict or a list is what it holds from then on, as after any other use
    [Test]
    [Arguments("{\"order\": %doc%}")]
    [Arguments("[%doc%]")]
    public async Task AFileFirstReadInALiteral_IsWhatItHolds(string literal)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "order.json"), "{\"total\": 42}");
        var read = await Run("file.read(Path=\"order.json\")");
        await read.IsSuccess();
        await User.Variable.Set("doc", read);

        await (await Run($"variable.set(Name=%held%, Value={literal})")).IsSuccess();

        await Assert.That((await User.Variable.Get("doc")).Peek()).IsNotTypeOf<global::app.type.item.file.@this>();
    }

    // a variable holding a template (a file read as one) renders at each use: the use's read keeps nothing a template renders (Carry keeps a
    // read's value by the rule a binding's own open does), so a name changed between two uses shows
    [Test]
    public async Task AVariableHoldingATemplate_RendersFreshAtEachUse()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "greet.txt"), "hi %name%");
        var greet = await Run("file.read(Path=\"greet.txt\", Template=\"plang\")");
        await greet.IsSuccess();
        await User.Variable.Set("greet", greet);
        global::app.data.@this Use() => new("greet", new global::app.type.item.variable.parser.@this("%greet%", app.type.list).Whole!, context: User);

        await User.Variable.Set("name", "Anna");
        await Assert.That((await Use().Value())?.ToString()).IsEqualTo("hi Anna");
        await User.Variable.Set("name", "Bjorn");
        await Assert.That((await Use().Value())?.ToString()).IsEqualTo("hi Bjorn");
    }

    // the same, opened through a value that holds the variable (an action's slot over %doc%): the read of the variable
    // hands the use a Data of its own, so the use's failure is never the binding's
    [Test]
    public async Task AVariableOpenedThroughAValueHoldingIt_IsReadAgainAtItsNextUse()
    {
        var late = System.IO.Path.Combine(root, "late.txt");
        System.IO.File.WriteAllText(late, "the late text");
        var read = await Run("file.read(Path=\"late.txt\")");
        await read.IsSuccess();
        await User.Variable.Set("doc", read);
        System.IO.File.Delete(late);
        global::app.data.@this Slot() => new("data", new global::app.type.item.variable.parser.@this("%doc%", app.type.list).Whole!, context: User);

        var gone = Slot();
        await gone.Value();
        await Assert.That(gone.Success).IsFalse();
        await Assert.That((await User.Variable.Get("doc")).Success).IsTrue().Because("the use failed, never the binding");

        System.IO.File.WriteAllText(late, "the late text");
        var again = Slot();
        await Assert.That((await again.Value())?.ToString()).IsEqualTo("the late text");
    }

    // the same, used through an action that opens the value: a required slot (crypto.hash's Data), a save that sends it.
    // A use never writes the holder: the required slot's check opens the binding itself, so its failure sticks on it.
    [Test]
    [Arguments("crypto.hash(Data=%doc%)")]
    [Arguments("file.save(Path=\"copy.txt\", Value=%doc%)")]
    public async Task AVariableWhoseUseFails_IsReadAgainAtItsNextUse_ThroughAnActionThatOpensIt(string use)
    {
        var late = System.IO.Path.Combine(root, "late.txt");
        System.IO.File.WriteAllText(late, "the late text");
        var read = await Run("file.read(Path=\"late.txt\")");
        await read.IsSuccess();
        await User.Variable.Set("doc", read);
        System.IO.File.Delete(late);

        var gone = await Run(use);
        await Assert.That(gone.Success).IsFalse();

        System.IO.File.WriteAllText(late, "the late text");
        var again = await Run(use);
        await again.IsSuccess();
        await Assert.That((await User.Variable.Get("doc")).Success).IsTrue();
    }
}
