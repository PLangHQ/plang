using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.file;

/// <summary>A folder given where a path is asked for is its path, and what it writes reads back as the folder.</summary>
public class FolderIsItsPathTests : NeverSetFixture
{
    private const string Read = "file.read(Path=\"box\"); variable.set(Name=%dir%, Value=%!data%)";
    private const string Inside = "condition.if(Left=%dir%, Operator=\"contains\", Right=\"in.txt\") { variable.set(Name=%listed%, Value=1) }";

    private string On(string name) => System.IO.Path.Combine(Dir, name);

    private void Box()
    {
        System.IO.Directory.CreateDirectory(On("box"));
        System.IO.File.WriteAllText(On("box/in.txt"), "x");
    }

    private async Task Done(params string[] steps)
    {
        var result = await Run(steps);
        await Assert.That(result.Success).IsTrue().Because(Why(result));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolder_GivenToAPathOption_IsItsPath(bool listedFirst)
    {
        Box();

        await Done(Read, listedFirst ? Inside : "variable.set(Name=%x%, Value=1)",
            "file.list(Path=%dir%); variable.set(Name=%files%, Value=%!data%)", "variable.set(Name=%t%, Value=\"%files% \")",
            "file.copy(Source=%dir%, Destination=\"other\")", "file.delete(Path=%dir%, Recursive=true)");

        await Assert.That(await Held("t")).IsEqualTo("[\"/box/in.txt\"] ");
        await Assert.That(System.IO.File.Exists(On("other/in.txt"))).IsTrue();
        await Assert.That(System.IO.Directory.Exists(On("box"))).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolder_SavedAsPlang_ReadsBackAsTheFolder(bool listedFirst)
    {
        Box();

        await Done(Read, listedFirst ? Inside : "variable.set(Name=%x%, Value=1)", "file.save(Path=\"kept.plang\", Value=%dir%)",
            "file.read(Path=\"kept.plang\"); variable.set(Name=%back%, Value=%!data%)", "variable.set(Name=%t%, Value=\"%back%\")",
            "condition.if(Left=%back%, Operator=\"contains\", Right=\"in.txt\") { variable.set(Name=%same%, Value=1) }",
            "variable.set(Name=%shown%, Value=\"at %back%\")");

        await Assert.That(await IsSet("same")).IsTrue();
        await Assert.That(await Held("shown")).IsEqualTo("at /box");
    }

    // a question about what is in it can't be answered: the folder's own error stops the step
    [Test]
    [Arguments("condition.if(Left=%dir%, Operator=\"contains\", Right=\"in.txt\") { variable.set(Name=%seen%, Value=1) }")]
    [Arguments("condition.if(Left=%dir%, Operator=\"isempty\") { variable.set(Name=%seen%, Value=1) }")]
    [Arguments("assert.compare(Left=%dir%, Operator=\"isnotempty\")")]
    public async Task AFolderThatIsGone_AskedWhatIsInIt_IsItsOwnError(string step)
    {
        Box();

        var result = await Run(Read, "file.delete(Path=\"box\", Recursive=true)", step);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("/box");
        await Assert.That(result.Error.Key).IsEqualTo("NotFound");
    }

    [Test]
    public async Task AFolder_ComparedWithAText_IsAnError()
    {
        Box();

        var result = await Run(Read, "condition.if(Left=%dir%, Operator=\"==\", Right=\"/box\") { variable.set(Name=%seen%, Value=1) }");

        await Assert.That(result.Error?.Key).IsEqualTo("EvaluationError").Because(Why(result));
    }

    // compared with a text or another value it answers as a folder, never as its path
    [Test]
    [Arguments("%dir%", true)]
    [Arguments("%path%", false)]
    public async Task AFolder_Compared_IsAFolder(string other, bool equal)
    {
        Box();
        await Ctx.Variable.Set("path", global::app.type.item.path.@this.Resolve("/box", Ctx));

        await Done(Read, $"condition.if(Left=%dir%, Operator=\"==\", Right={other}) {{ variable.set(Name=%seen%, Value=1) }}");

        await Assert.That(await IsSet("seen")).IsEqualTo(equal);
    }

    // as a path that is gone: a no, never an error
    [Test]
    [Arguments(false, false)]
    [Arguments(true, true)]
    public async Task IfAFolder_AsksWhetherItIsThere(bool there, bool yes)
    {
        Box();

        await Done(Read, there ? "variable.set(Name=%x%, Value=1)" : "file.delete(Path=\"box\", Recursive=true)",
            "condition.if(Left=%dir%) { variable.set(Name=%seen%, Value=1) }");

        await Assert.That(await IsSet("seen")).IsEqualTo(yes);
    }
}
