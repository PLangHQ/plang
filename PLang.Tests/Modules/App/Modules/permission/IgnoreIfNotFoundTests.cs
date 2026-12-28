using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.permission;

/// <summary><c>delete …, ignore if not found</c> takes a file that isn't there and nothing else: a refusal and a name
/// never set still stop the step.</summary>
public class IgnoreIfNotFoundTests : GateFixture
{
    private async Task<global::app.data.@this> Delete(object path)
    {
        var user = User(_sub);
        var goal = await Load(_sub, "Start", Make.Step("delete the file, ignore if not found",
            Make.Action(user, "file", "delete", ("Path", path)),
            Make.Action(user, "on", "error", ("Key", "NotFound"), ("Ignore", true))));
        return await goal.Start(user);
    }

    // the person says no
    [Test]
    public async Task AFileTheAppMayNotTouch_StopsWithPermissionDenied()
    {
        var result = await Delete(Place(_sub, At("app", "secret.txt")));

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied").Because(result.Error?.Message ?? "it went on");
        await Assert.That(System.IO.File.ReadAllText(At("app", "secret.txt"))).IsEqualTo(Held);
    }

    [Test]
    public async Task ANameNeverSet_StopsWithVariableNotFound()
    {
        var result = await Delete("%pth%");

        await Assert.That(result.Error?.Key).IsEqualTo("VariableNotFound").Because(result.Error?.Message ?? "it went on");
        await Assert.That(result.Error!.Message).Contains("%pth%");
    }

    // the control: the same step takes the file that isn't there
    [Test]
    public async Task AFileThatIsNotThere_GoesOn()
    {
        var result = await Delete("gone.txt");

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
    }
}
