namespace PLang.Tests.App.Modules.variable;

/// <summary>A variable set from another's member or property (<c>set %n% = %text.length%</c>) stands alone: it keeps nothing
/// of what it was read from, and an error about it names it, not where its value came from.</summary>
public class SetFromAPathTests : NeverSetFixture
{
    [Test]
    [Arguments("%orders[0].id%", "7")]
    [Arguments("%orders.count%", "1")]
    [Arguments("%orders!info.size%", "3")]
    [Arguments("%orders!info%", "{size: 3}")]
    public async Task AVariableSetFromAFilesValue_LeavesThatValueToBeCollected(string from, string value)
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(Dir, "orders.json"), """[{"id": 7}]""");

        var orders = await Taken(from);

        for (var wait = 0; wait < 50 && orders.IsAlive; wait++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(20);
        }
        await Assert.That((await (await Ctx.Variable.Get("taken")).Value())?.ToString()).IsEqualTo(value);
        await Assert.That(orders.IsAlive).IsFalse();
    }

    // the file read, %taken% set from it and %orders% removed; what comes out holds the file's value weakly
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<WeakReference> Taken(string from)
    {
        await (await Run("file.read(Path=\"orders.json\"); variable.set(Name=%orders%, Value=%!data%)",
            "variable.set(Name=%orders!info%, Value={\"size\": 3})", $"variable.set(Name=%taken%, Value={from})")).IsSuccess();
        var orders = new WeakReference(await (await Ctx.Variable.Get("orders")).Value());
        await (await Run("variable.remove(Name=%orders%)", "variable.set(Name=%other%, Value=1)")).IsSuccess();
        return orders;
    }

    [Test]
    public async Task AnErrorAboutAVariable_NamesIt_NotWhereItsValueCameFrom()
    {
        var result = await Run("variable.set(Name=%x%, Value=\"a\")", "variable.set(Name=%x!info%, Value={\"a\": 1})",
            "variable.set(Name=%y%, Value=%x!info%)", "variable.set(Name=%y.b.c%, Value=1)");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("%y.b%");
    }

    // a goal's argument is a variable of the goal it is given to, the name it was read from or not
    [Test]
    public async Task AnErrorAboutAnArgument_NamesIt_UnderTheSameNameToo()
    {
        await Goal("Change", "variable.set(Name=%info.b.c%, Value=1)");

        var result = await Run("variable.set(Name=%x%, Value=\"a\")", "variable.set(Name=%x!info%, Value={\"a\": 1})",
            "goal.call(Name=\"Change\", Parameter=[{info: %x!info%}])");

        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Error!.Message).Contains("%info.b%");
    }
}
