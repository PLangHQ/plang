using PLang.Tests.App.Modules.variable;

namespace PLang.Tests.App.Modules.file;

/// <summary>What a question about a folder answers: what is in it by its listing, a compare as a folder.</summary>
public class FolderIsItsPathTests : NeverSetFixture
{
    private const string Read = "file.read(Path=\"box\"); variable.set(Name=%dir%, Value=%!data%)";

    private void Box()
    {
        var box = System.IO.Path.Combine(Dir, "box");
        System.IO.Directory.CreateDirectory(box);
        System.IO.File.WriteAllText(System.IO.Path.Combine(box, "in.txt"), "x");
    }

    // a question about what is in it can't be answered: the folder's own error stops the step
    [Test]
    [Arguments("condition.if(Left=%dir%, Operator=\"contains\", Right=\"in.txt\") { variable.set(Name=%seen%, Value=1) }")]
    [Arguments("condition.if(Left=%dir%, Operator=\"isempty\") { variable.set(Name=%seen%, Value=1) }")]
    [Arguments("assert.compare(Left=%dir%, Operator=\"isempty\")")]
    [Arguments("assert.compare(Left=%dir%, Operator=\"isnotempty\")")]
    public async Task AFolderThatIsGone_AskedWhatIsInIt_IsItsOwnError(string step)
    {
        Box();

        var result = await Run(Read, "file.delete(Path=\"box\", Recursive=true)", step);

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("/box");
        await Assert.That(result.Error.Key).IsEqualTo("NotFound");
    }

    // the failure is the question's: the folder back, its variable works
    [Test]
    [Arguments("condition.if(Left=%dir%, Operator=\"isempty\") { variable.set(Name=%seen%, Value=1) }")]
    [Arguments("assert.compare(Left=%dir%, Operator=\"isempty\")")]
    public async Task AFolderThatCameBack_WorksAfterAQuestionThatFailed(string step)
    {
        Box();
        var asked = await Run(Read, "file.delete(Path=\"box\", Recursive=true)", step);
        await Assert.That(asked.Error?.Key).IsEqualTo("NotFound").Because(Why(asked));

        Box();
        var result = await Run("assert.compare(Left=%dir%, Operator=\"contains\", Right=\"in.txt\")", "variable.set(Name=%t%, Value=\"at %dir%\")");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("t")).IsEqualTo("at /box");
    }

    [Test]
    public async Task AFolder_ComparedWithAText_IsAnError()
    {
        Box();

        var result = await Run(Read, "condition.if(Left=%dir%, Operator=\"==\", Right=\"/box\") { variable.set(Name=%seen%, Value=1) }");

        await Assert.That(result.Error?.Key).IsEqualTo("EvaluationError").Because(Why(result));
    }

    // a folder and the path to it are two values, though an option that takes a path takes both
    [Test]
    [Arguments("%dir%", true)]
    [Arguments("%path%", false)]
    public async Task AFolder_Compared_IsAFolder(string other, bool equal)
    {
        Box();
        await Ctx.Variable.Set("path", global::app.type.item.path.@this.Resolve("/box", Ctx));

        var result = await Run(Read, $"condition.if(Left=%dir%, Operator=\"==\", Right={other}) {{ variable.set(Name=%seen%, Value=1) }}");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await IsSet("seen")).IsEqualTo(equal);
    }
}
