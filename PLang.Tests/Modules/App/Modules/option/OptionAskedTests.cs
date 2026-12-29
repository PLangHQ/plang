using PLang.Tests.App.Modules.permission;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.option;

/// <summary>An option whose read asks the person: the question is no failed read, so it goes out, and the answer lets the
/// step go on.</summary>
public class OptionAskedTests : GateFixture
{
    [Test]
    public async Task AnOptionNamingAFileThePersonIsAskedAbout_GoesOnWithTheAnswer()
    {
        Typed("y");

        var (result, content) = await Reads(_sub, At("app", "secret.txt"));

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(content).IsEqualTo(Held);
        await Assert.That(Shown).IsNotEqualTo("").Because("the person was asked");
    }

    [Test]
    public async Task AnOptionNamingAFileTheAnswerIsntThereFor_Waits()
    {
        var (result, after) = await Waiting(Read(_root, At("outside.txt")));

        await Assert.That(after).IsFalse();
        await Assert.That(result.Exits).IsTrue().Because(result.Error?.Message ?? "it went on");
    }
}
