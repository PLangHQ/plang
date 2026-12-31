using static PLang.Tests.App.CallStackTests.CallStackTestHelpers;

namespace PLang.Tests.Runtime.App.Data;

/// A write through a variable's path (`add x to %trace.subGoals%`, `set %trace.name% = "x"`) makes the root's next value
/// on a binding of its own and sets it only if the root still holds what it was made from, made again when it lost: so
/// writes at once through one root all land, a Data the root's binding shares with another name is never written, and
/// the root's set is one set — bound events and history once per landed write.
public class APathChangeTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/pathchange").Testing();

    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private global::app.actor.context.@this User => app.actor.list.User.Context;

    private async Task<global::app.data.@this> Run(string formal) => await (await User.Action(formal)).Start(User);

    private async Task<global::app.data.@this> Path(string path) => await new global::app.type.item.variable.parser.@this(path, app.type.list).Whole!.Start(User);

    private async Task<int?> Rows(string path) => (await (await Path(path)).Value() as global::app.type.item.list.@this)?.CountRaw;

    private Task<global::app.data.@this> Trace() => Run("variable.set(Name=%trace%, Value={\"name\": \"\", \"subGoals\": []})");

    // counts the moment `when` of %trace%'s set, for a value `kept` keeps
    private async Task Count(global::app.@event.When when, Func<global::app.data.@this, Task<bool>> kept, Action counted)
        => await app.actor.list.User.@event.Add(new global::app.@event.code.@this(app.variable.type, "set", when, async (item, value, ctx) =>
        {
            if (((global::app.type.item.variable.@this)item).Name == "trace" && await kept(value)) counted();
            return ctx.Ok();
        }, app.actor.list.User, global::app.@event.code.@this.Always));

    private static async Task<bool> Named(global::app.data.@this value, string name)
        => (await value.Value()) is global::app.type.item.dict.@this dict
           && (await (dict.Get("name", value.Context!)?.Value() ?? default))?.ToString() == name;

    [Test]
    public async Task AnAddThroughAPath_IsWrittenOnce_AndTheStepEnds()
    {
        await (await Trace()).IsSuccess();

        // on a thread of its own: a change that never lands loops without yielding
        var add = Task.Run(() => Run("list.add(ListName=%trace.subGoals%, Value={\"goal\": \"Other\"})"));
        var ended = await Task.WhenAny(add, Task.Delay(System.TimeSpan.FromSeconds(10)));

        await Assert.That(ended == add).IsTrue().Because("the add through a path never ended: its write was judged not to land, and made again");
        await (await add).IsSuccess();
        await Assert.That(await Rows("%trace.subGoals%")).IsEqualTo(1);
    }

    [Test]
    public async Task AddsAtOnce_ThroughOnePath_AllLand()
    {
        await (await Trace()).IsSuccess();

        var adds = await Task.WhenAll(Enumerable.Range(0, 32).Select(i =>
            Task.Run(() => Run($"list.add(ListName=%trace.subGoals%, Value={{\"goal\": \"G{i}\"}})"))));

        foreach (var add in adds) await add.IsSuccess();
        await Assert.That(await Rows("%trace.subGoals%")).IsEqualTo(32);
    }

    [Test]
    public async Task ASetAndAnAdd_AtOnceThroughOneRoot_BothLand()
    {
        for (var round = 0; round < 40; round++)
        {
            await (await Trace()).IsSuccess();

            var both = await Task.WhenAll(
                Task.Run(() => Run($"variable.set(Name=%trace.name%, Value=\"x{round}\")")),
                Task.Run(() => Run("list.add(ListName=%trace.subGoals%, Value={\"goal\": \"Other\"})")));

            foreach (var one in both) await one.IsSuccess();
            await Assert.That((await (await Path("%trace.name%")).Value())?.ToString()).IsEqualTo($"x{round}");
            await Assert.That(await Rows("%trace.subGoals%")).IsEqualTo(1);
        }
    }

    // the bytes of one path set on a root whose list holds `rows` rows, measured at the ask (the second of two)
    private async Task<long> PathSetBytes(int rows)
    {
        var big = new global::app.type.item.dict.@this(app.type.list[typeof(global::app.type.item.dict.@this)])
            .Set("rows", global::app.type.item.@this.Create(Enumerable.Range(0, rows).Select(i => (object)(long)i).ToList(), User))
            .Set("name", global::app.type.item.@this.Create("", User));
        await User.Variable.Set("big", big);
        var set = await User.Action("variable.set(Name=%big.name%, Value=\"x\")");
        long bytes = 0;
        for (var i = 0; i < 2; i++)
        {
            var start = System.GC.GetAllocatedBytesForCurrentThread();
            await (await set.Start(User)).IsSuccess();
            bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
        }
        return bytes;
    }

    [Test]
    public async Task APathSet_CostsTheSame_HoweverManyRowsTheRootHolds()
    {
        var few = await PathSetBytes(10);
        var many = await PathSetBytes(10_000);

        // 13,656 B measured at 10,000 rows (13,744 at 10): the binding copied, the levels on the path made new; a copy that
        // walked the value took 574,400 B there
        await Assert.That(many).IsLessThan(290_000).Because($"10 rows: {few} B, 10,000 rows: {many} B");
    }

    [Test]
    public async Task AWriteThroughAPath_NeverReachesAnotherNameHoldingTheSameData()
    {
        var shared = new global::app.data.@this("r", new Dictionary<string, object?> { ["x"] = 0L }, context: User);
        await User.Variable.Set("r", shared);
        await User.Variable.Set("s", shared);

        await (await Run("variable.set(Name=%r.x%, Value=1)")).IsSuccess();

        await Assert.That((await (await Path("%r.x%")).Value())?.ToString()).IsEqualTo("1");
        await Assert.That((await (await Path("%s.x%")).Value())?.ToString()).IsEqualTo("0");
    }

    [Test]
    public async Task AWriteDeeperIn_NeverReachesAnotherNameHoldingTheSameData()
    {
        await (await Run("variable.set(Name=%r%, Value={\"a\": {\"x\": 0}})")).IsSuccess();
        await (await Run("variable.set(Name=%r.a.x%, Value=1)")).IsSuccess();
        await User.Variable.Set("s", await User.Variable.Get("r"));

        await (await Run("variable.set(Name=%r.a.x%, Value=2)")).IsSuccess();

        await Assert.That((await (await Path("%r.a.x%")).Value())?.ToString()).IsEqualTo("2");
        await Assert.That((await (await Path("%s.a.x%")).Value())?.ToString()).IsEqualTo("1");
    }

    // A value written where it stands (a domain object's member): the write runs once — through the root, and through
    // a row deeper in — and lands
    [Test]
    public async Task AWriteWhereTheValueStands_RunsOnce_ThroughTheRoot()
    {
        var person = new Person(app.type.list[typeof(Person)]);
        await User.Variable.Set("p", person);

        await (await Run("variable.set(Name=%p.name%, Value=\"x\")")).IsSuccess();

        await Assert.That(person.Sets).IsEqualTo(1);
        await Assert.That(person.Name).Contains("x");
        await Assert.That((await (await Path("%p.name%")).Value())?.ToString()).IsEqualTo(person.Name);
    }

    [Test]
    public async Task AWriteWhereTheValueStands_RunsOnce_ThroughARow()
    {
        var person = new Person(app.type.list[typeof(Person)]);
        await (await Run("variable.set(Name=%d%, Value={\"p\": 0})")).IsSuccess();
        await User.Variable.Set("held", person);
        await (await Run("variable.set(Name=%d.p%, Value=%held%)")).IsSuccess();
        person.Sets = 0;

        await (await Run("variable.set(Name=%d.p.name%, Value=\"x\")")).IsSuccess();

        await Assert.That(person.Sets).IsEqualTo(1);
        await Assert.That(person.Name).Contains("x");
        await Assert.That((await (await Path("%d.p.name%")).Value())?.ToString()).IsEqualTo(person.Name);
    }

    // a domain object that writes its member where it stands, counting each write
    public sealed class Person : global::app.type.item.@this
    {
        public Person(global::app.type.@this type) : base(type) { }

        [global::app.LlmBuilder] public string? Name { get; set; }

        public int Sets { get; set; }

        public override System.Threading.Tasks.ValueTask<global::app.data.@this> Set(string key, bool isIndex, object? value, global::app.actor.context.@this context)
        {
            if (!string.Equals(key, "Name", System.StringComparison.OrdinalIgnoreCase))
                return new(context.Error(new global::app.error.@this($"Person has no child '{key}'", "NoAddedMember", 404)));
            Sets++;
            Name = value?.ToString();
            return new(context.Ok(this));
        }
    }

    [Test]
    public async Task ASetThroughAPath_IsASetOfTheRoot_FiredOnce()
    {
        await (await Trace()).IsSuccess();
        var after = 0;
        await Count(global::app.@event.When.after, value => Named(value, "x"), () => after++);

        await (await Run("variable.set(Name=%trace.name%, Value=\"x\")")).IsSuccess();

        await Assert.That(after).IsEqualTo(1);
    }

    [Test]
    public async Task AWriteThatLost_AndIsMadeAgain_FiresAfterOnce()
    {
        await (await Trace()).IsSuccess();
        var after = 0;
        var cut = 0;
        // the first time the write is about to land, another write lands on the root before it: the write lost
        await app.actor.list.User.@event.Add(new global::app.@event.code.@this(app.variable.type, "set", global::app.@event.When.before, async (item, value, ctx) =>
        {
            if (((global::app.type.item.variable.@this)item).Name == "trace" && await Named(value, "x") && Interlocked.Exchange(ref cut, 1) == 0)
                await Run("variable.set(Name=%trace%, Value={\"name\": \"\", \"subGoals\": [], \"cut\": true})");
            return ctx.Ok();
        }, app.actor.list.User, global::app.@event.code.@this.Always));
        await Count(global::app.@event.When.after, value => Named(value, "x"), () => after++);

        await (await Run("variable.set(Name=%trace.name%, Value=\"x\")")).IsSuccess();

        await Assert.That(after).IsEqualTo(1);
        await Assert.That((await (await Path("%trace.cut%")).Value())?.ToString()).IsEqualTo("true");
        await Assert.That((await (await Path("%trace.name%")).Value())?.ToString()).IsEqualTo("x");
    }

    [Test]
    public async Task AChangeThroughAPath_KeepsTheRootsProperties()
    {
        await (await Run("variable.set(Name=%x%, Value={\"items\": []})")).IsSuccess();
        await (await Run("variable.set(Name=%x!lang%, Value=\"is\")")).IsSuccess();

        await (await Run("list.add(ListName=%x.items%, Value=1)")).IsSuccess();

        await Assert.That((await (await Path("%x!lang%")).Value())?.ToString()).IsEqualTo("is");
    }

    [Test]
    public async Task AChangeThroughAPath_DropsTheRootsSignature()
    {
        await (await Run("variable.set(Name=%x%, Value={\"items\": []})")).IsSuccess();
        var signed = await (await User.Action("signing.sign(Data=%x%)")).Start(User);
        await signed.IsSuccess();
        await User.Variable.Set("x", signed);
        await Assert.That((await User.Variable.Get("x")).Signature).IsNotNull();

        await (await Run("list.add(ListName=%x.items%, Value=1)")).IsSuccess();

        await Assert.That((await User.Variable.Get("x")).Signature).IsNull();
    }

    // a binding's property is written where it stands: one on the value takes the signature with it, one about the value
    // is under no signature, and the signature stays
    [Test]
    [Arguments(".", false)]
    [Arguments("!", true)]
    public async Task APropertyWrittenOnASignedBinding_DropsItsSignature_UnlessItIsAboutIt(string on, bool stays)
    {
        await (await Run("variable.set(Name=%x%, Value={\"items\": []})")).IsSuccess();
        var signed = await (await User.Action("signing.sign(Data=%x%)")).Start(User);
        await signed.IsSuccess();
        await User.Variable.Set("x", signed);
        await Assert.That((await User.Variable.Get("x")).Signature).IsNotNull();

        await (await Run($"variable.set(Name=%x{on}lang%, Value=\"is\")")).IsSuccess();

        await Assert.That((await User.Variable.Get("x")).Signature != null).IsEqualTo(stays);
        await Assert.That((await (await Path($"%x{on}lang%")).Value())?.ToString()).IsEqualTo("is");
    }

    [Test]
    [Arguments("%l%")]
    [Arguments("%trace.subGoals%")]
    public async Task AChange_IsOneEntryInTheHistory(string list)
    {
        await (await Trace()).IsSuccess();
        await (await Run("variable.set(Name=%l%, Value=[])")).IsSuccess();
        var setting = User.Setting;
        setting.Set(setting.Address(typeof(global::app.call.setting.@this), "diff.enabled"), true);
        var stack = User.call;

        await using var call = stack.Push(MakeAction(User, "A"), await stack.Setting(), User.Variable);
        await (await Run($"list.add(ListName={list}, Value=1)")).IsSuccess();

        var root = list.Trim('%').Split('.')[0];
        await Assert.That(Enumerable.Range(0, call.Diffs!.Count).Count(i => call.Diffs[i].Name == root)).IsEqualTo(1);
    }
}
