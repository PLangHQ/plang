namespace PLang.Tests.Runtime.App.Data;

/// A change through a variable's path (`add x to %trace.subGoals%`) is written once: the write lands, the list holds the
/// one row it added, and the step ends.
public class APathChangeTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/pathchange").Testing();

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private global::app.actor.context.@this User => app.actor.list.User.Context;

    private async Task<global::app.data.@this> Run(string formal) => await (await User.Action(formal)).Start(User);

    [Test]
    public async Task AnAddThroughAPath_IsWrittenOnce_AndTheStepEnds()
    {
        await (await Run("variable.set(Name=%trace%, Value={\"subGoals\": []})")).IsSuccess();

        // on a thread of its own: a change that never lands loops without yielding
        var add = Task.Run(() => Run("list.add(ListName=%trace.subGoals%, Value={\"goal\": \"Other\"})"));
        var ended = await Task.WhenAny(add, Task.Delay(System.TimeSpan.FromSeconds(10)));

        await Assert.That(ended == add).IsTrue().Because("the add through a path never ended: its write was judged not to land, and made again");
        await (await add).IsSuccess();
        await (await Run("variable.set(Name=%count%, Value=%trace.subGoals.Count%)")).IsSuccess();
        await Assert.That((await (await User.Variable.Get("count")).Value())?.ToString()).IsEqualTo("1");
    }
}
