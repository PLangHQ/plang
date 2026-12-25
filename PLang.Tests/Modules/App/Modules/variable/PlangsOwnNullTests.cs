namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// A null plang answers for one of its own names (<c>%identity%</c>, for a user) isn't the program's to fill: a write that
/// would start a list or a dict there fails by the name and binds nothing, so it fails the same the next time. A null the
/// program set under that name is its own, and takes the write.
/// </summary>
public class PlangsOwnNullTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/app").Testing().Building();
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    private async Task<global::app.goal.@this> Built(params string[] step)
    {
        var goal = global::app.goal.@this.Parse($"Start\n- {string.Join("\n- ", step)}\n",
            global::app.type.item.path.@this.Resolve("/Start.goal", Ctx), Ctx)!;
        await (await goal.Step.Read("", _app.actor.list.System.Context)).IsSuccess();
        return await RealGoalLoad.ViaChannel(_app, goal);
    }

    // nothing of the program's is held under the name, and it still reads plang's null
    private async Task Unbound()
    {
        await Assert.That(Ctx.Variable.Peek("identity")).IsNull();
        await Assert.That((await Ctx.Variable.Get("identity")).Peek().IsNull).IsTrue();
    }

    [Test, Timeout(30_000)]
    [Arguments("list.add(ListName=%identity%, Value=\"x\")", "'identity' is plang's own and holds nothing here")]
    [Arguments("variable.set(Name=%identity.name%, Value=\"x\")", "'identity' is plang's own and holds nothing here")]
    [Arguments("list.add(ListName=%identity.tags%, Value=\"x\")", "'identity' is plang's own and holds nothing here")]
    [Arguments("list.query(List=%identity%, Query={order: {}})", "%identity% holds nothing")]
    [Arguments("list.remove(ListName=%identity%, Value=\"x\")", "is a null, not a list")]
    public async Task AWriteOnIt_FailsByTheName_EachTime(string step, string says, CancellationToken cancel)
    {
        var goal = await Built(step);

        for (var time = 0; time < 2; time++)
        {
            var ran = await goal.Start(Ctx);
            await Assert.That($"{ran.Error?.Key}: {ran.Error?.Message}").Contains(says);
            await Unbound();
        }
    }

    [Test, Timeout(30_000)]
    [Arguments("list.add(ListName=%identity%, Value=\"x\")")]
    [Arguments("variable.set(Name=%identity.name%, Value=\"x\")")]
    [Arguments("list.add(ListName=%identity.tags%, Value=\"x\")")]
    [Arguments("list.query(List=%identity%, Query={order: {}})")]
    [Arguments("list.remove(ListName=%identity%, Value=\"x\")")]
    public async Task AnOnError_TakesIt_EachTime(string step, CancellationToken cancel)
    {
        var goal = await Built($"{step}; on.error(Ignore=true)", $"{step}; on.error(Ignore=true)", "variable.set(Name=%after%, Value=1)");

        await (await goal.Start(Ctx)).IsSuccess();

        await Assert.That((await (await Ctx.Variable.Get("after")).Value())!.ToString()).IsEqualTo("1");
        // a sort's write-back is a set of its own, which writes what the ignored failure answered
        if (!step.StartsWith("list.query")) await Unbound();
    }

    [Test, Timeout(30_000)]
    public async Task ANullTheProgramSet_TakesAnAdd(CancellationToken cancel)
    {
        await (await (await Built("variable.set(Name=%identity%, Value=null)", "list.add(ListName=%identity%, Value=\"x\")")).Start(Ctx)).IsSuccess();

        var list = (global::app.type.item.list.@this)(await Ctx.Variable.GetValue("identity"))!;
        await Assert.That(string.Join(",", list.Items(Ctx).Select(row => row.Peek().ToString()))).IsEqualTo("x");
    }
}
