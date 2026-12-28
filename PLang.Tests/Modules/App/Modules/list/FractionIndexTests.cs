namespace PLang.Tests.App.Modules;

/// <summary>A place in a list is a whole number: a fraction is an error that says so, and the list is as it was.</summary>
public class FractionIndexTests : variable.NeverSetFixture
{
    [Test]
    [Arguments("list.set(ListName=%list%, Index=1.5, Value=\"x\")")]
    [Arguments("variable.set(Name=%list[1.5]%, Value=\"x\")")]
    [Arguments("variable.set(Name=%list[at]%, Value=\"x\")")]
    [Arguments("list.add(ListName=%list%, Value=\"x\", At=1.5)")]
    [Arguments("list.remove(ListName=%list%, At=1.5)")]
    public async Task AFraction_IsAnError_ThatSaysAWholeNumberIsNeeded(string step)
    {
        var result = await Run("variable.set(Name=%list%, Value=[\"a\", \"b\", \"c\"])", "variable.set(Name=%at%, Value=1.5)", step);

        await Assert.That(result.Success).IsFalse().Because(step);
        await Assert.That(result.Error!.Message).Contains("1.5").And.Contains("whole number");
        var list = (global::app.type.item.list.@this)await (await Ctx.Variable.Get("list")).Value();
        await Assert.That(string.Join(",", list.Items(Ctx).Select(row => row.Peek().ToString()))).IsEqualTo("a,b,c");
    }
}
