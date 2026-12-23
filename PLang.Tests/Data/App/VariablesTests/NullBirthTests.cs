namespace PLang.Tests.App.VariablesTests;

/// <summary>
/// A variable that holds null takes an <c>add</c> or a write on a member as one never set does: <c>add</c> starts a list,
/// a member a dict. The birth lands where the name is kept, and runs what is bound on the set. An empty text is a text.
/// </summary>
public class NullBirthTests : System.IAsyncDisposable
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/tmp/null-" + System.Guid.NewGuid().ToString("N")[..6]).Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await _app.DisposeAsync();

    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    private global::app.type.item.variable.@this Variable(string name)
        => new global::app.type.item.variable.parser.@this(name, _app.type.list).Whole!;

    private async Task<global::app.data.@this> Set(string name, object? value) => await Variable(name).Set(Ctx.Ok(value), Ctx);

    private async Task<global::app.data.@this> Add(string name, string value)
        => await new global::app.module.list.Add(Ctx) { ListName = Variable(name), Value = Ctx.Ok(Ctx.Text(value)) }.Start();

    private async Task<global::app.type.item.@this> Held(string name) => await (await Variable(name).Start(Ctx)).Value();

    // the rows a list variable holds, as text
    private async Task<List<string?>> Rows(string name)
        => ((global::app.type.item.list.@this)await Held(name)).Items(Ctx).Select(row => row.Peek().ToString()).ToList();

    // what is bound on the set of any variable, before or after it
    private async Task Bind(global::app.@event.When when, System.Func<string, global::app.data.@this, global::app.data.@this> answer)
        => await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(_app.variable.type, "set", when,
            (item, value, _) => Task.FromResult(answer(((global::app.type.item.variable.@this)item).Name, value)),
            _app.actor.list.User, global::app.@event.code.@this.Always));

    [Test]
    public async Task AnAddToANull_StartsAList()
    {
        await Set("cart", null);

        await (await Add("cart", "apple")).IsSuccess();

        await Assert.That(await Rows("cart")).IsEquivalentTo(new[] { "apple" });
    }

    [Test]
    public async Task AnAddToANullMember_StartsAListThere()
    {
        await Set("user", new Dictionary<string, object?> { ["name"] = "Ingi", ["cart"] = null });

        await (await Add("user.cart", "apple")).IsSuccess();

        await Assert.That(await Rows("user.cart")).IsEquivalentTo(new[] { "apple" });
        await Assert.That((await Held("user.name")).ToString()).IsEqualTo("Ingi");
    }

    [Test]
    public async Task AMemberWrittenOnANull_StartsADict()
    {
        await Set("stock", null);

        await (await Set("stock.apple", 2)).IsSuccess();

        var stock = await Held("stock") as global::app.type.item.dict.@this;
        await Assert.That(stock).IsNotNull();
        await Assert.That(stock!.KeyNames).IsEquivalentTo(new[] { "apple" });
        await Assert.That((await Held("stock.apple")).ToString()).IsEqualTo("2");
    }

    // a member kept beside a text goes with the text: after a null, the dict's own is the only one
    [Test]
    public async Task AMemberKeptBesideTheValueBeforeTheNull_IsGone()
    {
        await Set("name", "Ingi");
        await Set("name.lang", "is");
        await Set("name", null);
        await Assert.That((await Variable("name.lang").Start(Ctx)).IsInitialized).IsFalse();

        await Set("name.city", "Reykjavik");

        await Assert.That((await Variable("name.lang").Start(Ctx)).IsInitialized).IsFalse();
        await Assert.That((await Ctx.Variable.Get("name")).HasProperty).IsFalse();
    }

    // the variable's `!` properties are the variable's: the birth keeps them
    [Test]
    public async Task TheVariablesOwnProperties_AreKept()
    {
        await Set("cart", null);
        await Set("cart!cost", 5);

        await Add("cart", "apple");

        await Assert.That((await Held("cart!cost")).ToString()).IsEqualTo("5");
    }

    [Test]
    public async Task AnEmptyText_IsStillRefused()
    {
        await Set("cart", "");

        await (await Add("cart", "apple")).IsFailure();

        await Assert.That((await Held("cart")).ToString()).IsEqualTo("");
    }

    [Test]
    [Arguments("cart")]
    [Arguments("user.cart")]
    public async Task ManyAddsAtOnceOnANull_KeepEveryRow(string name)
    {
        for (var round = 0; round < 20; round++)
        {
            await Set("cart", null);
            await Set("user", new Dictionary<string, object?> { ["cart"] = null });

            var added = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(() => Add(name, $"row{i}"))));

            foreach (var one in added) await one.IsSuccess();
            await Assert.That((await Rows(name)).Count).IsEqualTo(20);
        }
    }

    // another add lands while this one's list is being made: its row is what the variable holds, never written over
    [Test]
    [Arguments("cart")]
    [Arguments("user.cart")]
    public async Task ARowAddedWhileTheListIsBorn_IsKept(string name)
    {
        await Set("cart", null);
        await Set("user", new Dictionary<string, object?> { ["cart"] = null });

        var held = await Variable(name).Ensure(async () =>
        {
            await (await Add(name, "first")).IsSuccess();
            return await _app.type.list["list"].Create(System.Array.Empty<object?>(), Ctx);
        }, Ctx);

        await Assert.That(((global::app.type.item.list.@this)held.Peek()).Count).IsEqualTo(1);
        await Assert.That(await Rows(name)).IsEquivalentTo(new[] { "first" });
    }

    // another member is written between a path's read and its write (from what is bound on the set, once): the birth is
    // made again over the newer value, and both are there
    [Test]
    public async Task AnotherMemberWrittenWhileTheBirthIsWritten_IsKept_AndTheListIsBorn()
    {
        await Set("user", new Dictionary<string, object?> { ["name"] = "Ingi", ["cart"] = null });
        var written = false;
        await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(_app.variable.type, "set", global::app.@event.When.before,
            async (_, value, _) =>
            {
                if (written) return value;
                written = true;
                await (await Set("user.name", "Anna")).IsSuccess();
                return value;
            }, _app.actor.list.User, global::app.@event.code.@this.Always));

        await (await Add("user.cart", "apple")).IsSuccess();

        await Assert.That(await Rows("user.cart")).IsEquivalentTo(new[] { "apple" });
        await Assert.That((await Held("user.name")).ToString()).IsEqualTo("Anna");
    }

    // a `!` name takes the birth where it stands: its binding stays the one it is, and no variable's set runs
    [Test, Timeout(20_000)]
    public async Task ANullInAnAppsName_IsBornWhereItStands(CancellationToken cancellationToken)
    {
        await Ctx.Variable.Set("!data", Ctx.Ok(Make.Dict(new Dictionary<string, object?> { ["cart"] = null }, Ctx)));
        var binding = await Ctx.Variable.Get("!data");
        var ran = new List<string>();
        await Bind(global::app.@event.When.after, (name, value) => { ran.Add(name); return value; });

        await (await Task.Run(() => Add("!data.cart", "apple"), cancellationToken).WaitAsync(cancellationToken)).IsSuccess();

        await Assert.That(await Rows("!data.cart")).IsEquivalentTo(new[] { "apple" });
        await Assert.That(ReferenceEquals(await Ctx.Variable.Get("!data"), binding)).IsTrue();
        await Assert.That(ran).IsEmpty();
    }

    // an add to a list an app's name holds lands once
    [Test, Timeout(20_000)]
    [Arguments("!data.cart")]
    [Arguments("!app.basket")]
    public async Task AnAddToAListAnAppsNameHolds_LandsOnce(string name, CancellationToken cancellationToken)
    {
        await Ctx.Variable.Set("!data", Ctx.Ok(Make.Dict(new Dictionary<string, object?> { ["other"] = 1 }, Ctx)));
        await (await Set(name, new List<object?> { "apple" })).IsSuccess();

        await (await Task.Run(() => Add(name, "pear"), cancellationToken).WaitAsync(cancellationToken)).IsSuccess();

        await Assert.That(await Rows(name)).IsEquivalentTo(new[] { "apple", "pear" });
    }

    // a list's row is reached by a path as a member is
    [Test]
    public async Task AnAddToANullRow_StartsAListThere()
    {
        await Set("l", new List<object?> { null, "b" });

        await (await Add("l[0]", "x")).IsSuccess();

        await Assert.That(await Rows("l[0]")).IsEquivalentTo(new[] { "x" });
        await Assert.That((await Held("l[1]")).ToString()).IsEqualTo("b");
    }

    // a call's parameter or a loop's item: the list is born in the frame that keeps the name
    [Test]
    public async Task ANullACallKeeps_IsBornInTheCall_TheCallersStaysNull()
    {
        await Set("cart", null);
        await using (Ctx.call.Push(new[] { new global::app.data.@this("cart", null, context: Ctx) }, await Ctx.call.Setting()))
        {
            await (await Add("cart", "apple")).IsSuccess();
            await Assert.That(await Rows("cart")).IsEquivalentTo(new[] { "apple" });
        }

        await Assert.That((await Held("cart")).IsNull).IsTrue();
    }

    // a loop over nulls: each item's list is born on the item, the rows stay null
    [Test]
    public async Task ANullALoopIsAt_IsBornOnTheItem_TheRowsStayNull()
    {
        await Set("rows", new List<object?> { null, null });
        await Set("seen", 0);
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_app, Make.Goal(Ctx, "Fill",
            Make.Step("foreach %rows%, add x to %item%, set %seen% = %item.count%",
                Make.Action(Ctx, "loop", "foreach", ("Collection", "%rows%"), Make.Param(Ctx, "Item", "%item%", "variable")),
                Make.Action(Ctx, "list", "add", Make.Param(Ctx, "ListName", "item", "variable"), ("Value", "x")),
                Make.Action(Ctx, "variable", "set", Make.Param(Ctx, "Name", "seen", "variable"), ("Value", "%item.count%")))));

        await (await goal.Start(Ctx)).IsSuccess();

        await Assert.That((await Held("seen")).ToString()).IsEqualTo("1");
        await Assert.That((await Held("rows[0]")).IsNull).IsTrue();
        await Assert.That((await Held("rows[1]")).IsNull).IsTrue();
    }

    [Test]
    public async Task WhatIsBoundOnTheSet_RunsOnceForTheBirth_AndOnceForTheRow()
    {
        await Set("cart", null);
        var ran = new List<string>();
        await Bind(global::app.@event.When.after, (name, value) => { ran.Add($"{name} {((global::app.type.item.list.@this)value.Peek()).Count}"); return value; });

        await Add("cart", "apple");

        await Assert.That(ran).IsEquivalentTo(new[] { "cart 0", "cart 1" });
    }

    [Test]
    public async Task WhatIsBoundOnTheSetRefusingTheBirth_LeavesTheNull()
    {
        await Set("cart", null);
        await Bind(global::app.@event.When.before, (_, _) => Ctx.Error(new global::app.error.@this("not today", "Refused", 403)));

        var add = await Add("cart", "apple");
        var set = await Set("cart.apple", 2);

        await Assert.That(add.Error?.Key).IsEqualTo("Refused");
        await Assert.That(set.Error?.Key).IsEqualTo("Refused");
        await Assert.That((await Held("cart")).IsNull).IsTrue();
    }

    // an event that answers the birth itself ends the write there
    [Test, Timeout(20_000)]
    public async Task WhatIsBoundOnTheSetHandlingTheBirth_IsTheAnswer_TheNullLeft(CancellationToken cancellationToken)
    {
        await Set("cart", null);
        await Bind(global::app.@event.When.before, (_, _) => { var instead = Ctx.Ok(Ctx.Text("instead")); instead.Handled = true; return instead; });

        var set = await Task.Run(() => Set("cart.apple", 2), cancellationToken).WaitAsync(cancellationToken);

        await Assert.That(set.Handled).IsTrue();
        await Assert.That((await Held("cart")).IsNull).IsTrue();
    }

    // so does one that answers a value the write could go two levels into
    [Test, Timeout(20_000)]
    public async Task ADictAnsweredForTheBirth_EndsAWriteTwoLevelsDown(CancellationToken cancellationToken)
    {
        await Set("cart", null);
        var ran = 0;
        await Bind(global::app.@event.When.before, (_, _) =>
        {
            // a write that goes round runs the event each time: the test's end stops it
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref ran);
            var instead = Ctx.Ok(Make.Dict(new Dictionary<string, object?> { ["a"] = new Dictionary<string, object?>() }, Ctx));
            instead.Handled = true;
            return instead;
        });

        var set = await Task.Run(() => Set("cart.a.b", 2), cancellationToken).WaitAsync(cancellationToken);

        await Assert.That(set.Handled).IsTrue();
        await Assert.That(ran).IsEqualTo(1);
        await Assert.That((await Held("cart")).IsNull).IsTrue();
    }

    // the null is set again, or removed, while the list is being made: the list is born all the same
    [Test]
    [Arguments("cart", false)]
    [Arguments("user.cart", false)]
    [Arguments("cart", true)]
    public async Task ANullReplacedWhileTheListIsBorn_IsBornToo(string name, bool removed)
    {
        await Set("user", new Dictionary<string, object?> { ["cart"] = null });
        await Set(name, null);

        var held = await Variable(name).Ensure(async () =>
        {
            if (removed) await Ctx.Variable.Remove(name);
            else await Set(name, null);
            return await _app.type.list["list"].Create(System.Array.Empty<object?>(), Ctx);
        }, Ctx);

        await Assert.That(held.Peek().IsNull).IsFalse();
        await Assert.That((await Rows(name)).Count).IsEqualTo(0);
    }

    // what is bound before the set of `name` and answers nothing: `change` runs each time the write is about to land, its
    // own sets not among them
    private async Task Before(string name, System.Func<Task> change)
    {
        var changing = new AsyncLocal<bool>();
        await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(_app.variable.type, "set", global::app.@event.When.before,
            async (item, value, _) =>
            {
                if (changing.Value || ((global::app.type.item.variable.@this)item).Name != name) return value;
                changing.Value = true;
                await change();
                changing.Value = false;
                return value;
            },
            _app.actor.list.User, global::app.@event.code.@this.Always));
    }

    // an event that changes the variable each time it is about to be written undoes the write: asking again has an end
    [Test, Timeout(20_000)]
    [Arguments("add", "cart", false)]
    [Arguments("add", "cart", true)]
    [Arguments("add", "cart.apple", false)]
    [Arguments("add", "cart.apple", true)]
    [Arguments("set", "cart.total", false)]
    [Arguments("set", "cart.total", true)]
    public async Task AnEventThatUndoesTheWriteEachTime_EndsIt(string write, string name, bool isNull, CancellationToken cancellationToken)
    {
        object? Value() => isNull ? null : name == "cart" ? new List<object?> { "pear" } : new Dictionary<string, object?> { ["a"] = 1 };
        await Set("cart", Value());
        await Before("cart", async () =>
        {
            // a write asked again without end stops when the test does
            cancellationToken.ThrowIfCancellationRequested();
            await Set("cart", Value());
        });

        var written = await Task.Run(() => write == "add" ? Add(name, "x") : Set(name, 2), cancellationToken).WaitAsync(cancellationToken);

        await Assert.That(written.Error?.Key).IsEqualTo("WriteUndone");
        await Assert.That(written.Error!.Message).Contains("'cart'");
    }

    // writers that each lose to the others' are no event undoing them: every write lands
    [Test, Timeout(60_000)]
    [Arguments("add")]
    [Arguments("set")]
    public async Task ManyWritersAtOnce_WithAnEventBound_AllLand(string write, CancellationToken cancellationToken)
    {
        await Set("cart", write == "add" ? new List<object?>() : new Dictionary<string, object?>());
        await Before("cart", () => Task.Delay(1, cancellationToken));

        var written = await Task.WhenAll(Enumerable.Range(0, 300).Select(i => Task.Run(() => write == "add" ? Add("cart", $"{i}") : Set($"cart.k{i}", i))));

        await Assert.That(string.Join(",", written.Where(w => !w.Success).Select(w => w.Error!.Key).Distinct())).IsEqualTo("");
        await Assert.That((await Held("cart.count")).ToString()).IsEqualTo("300");
    }

    // a write two levels down has no member to land in, on a null as on a variable never set
    [Test]
    public async Task AWriteTwoLevelsDown_IsRefused()
    {
        await Set("stock", null);

        await Assert.That((await Set("stock.apple.count", 2)).Error?.Key).IsEqualTo("VariableNotFound");
        await Assert.That((await Set("never.apple.count", 2)).Error?.Key).IsEqualTo("VariableNotFound");
    }
}
