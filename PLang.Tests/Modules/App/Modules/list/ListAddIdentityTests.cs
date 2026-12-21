using app.actor.context;
using app;
using app.type.item.variable;
using app.module.list;

namespace PLang.Tests.App.actions.list;

// list.add makes a new list from the one the variable holds now and points the variable at it: a list never changes,
// so whoever holds the old one still sees it. list.remove / list.set / list.reverse follow the same shape, so list.add
// covers the family.

public class ListAddIdentityTests
{
    private global::app.@this _app = null!;

    [Before(Test)]
    public void Setup() => _app = global::PLang.Tests.Parent.App("/app").Testing();

    [After(Test)]
    public async Task TearDown() { await _app.DisposeAsync(); }

    private (global::app.actor.context.@this context, Variables vars) Ctx() => (_app.actor.list.User.Context, _app.actor.list.User.Context.Variable);

    [Test]
    public async Task ListAdd_PointsTheVariableAtANewList_TheOldOneAsItWas()
    {
        var (context, vars) = Ctx();
        var existing = new global::app.type.item.list.@this(_app.type.list["list"]);
        existing = existing.Add(new Data("", "a", context: context));
        existing = existing.Add(new Data("", "b", context: context));
        await vars.Set("products", existing);

        var action = new Add(context) { ListName = new app.type.item.variable.@this("products", context.App.type.list),
            Value = new Data("", "c", context: context)
        };
        var result = await action.Start();

        await result.IsSuccess();
        // a list never changes: %products% points at a new list holding the three; whoever holds the old one sees two
        var live = (await (await vars.Get("products")).Value()) as global::app.type.item.list.@this;
        await Assert.That(live).IsNotNull();
        await Assert.That(ReferenceEquals(live, existing)).IsFalse();
        await Assert.That(live!.Count).IsEqualTo(3);
        await Assert.That(existing.Count).IsEqualTo(2);
    }

    [Test]
    public async Task ListAdd_Answers_TheListTheVariableNowHolds()
    {
        var (context, vars) = Ctx();
        var live = new global::app.type.item.list.@this(_app.type.list["list"]);
        live = live.Add(new Data("", 1, context: context));
        live = live.Add(new Data("", 2, context: context));
        await vars.Set("products", live);

        var action = new Add(context) { ListName = new app.type.item.variable.@this("products", context.App.type.list),
            Value = new Data("", 3, context: context)
        };
        var result = await action.Start();

        // the answer is the list %products% points at now, the one chained reads see
        var held = await (await vars.Get("products")).Value();
        await Assert.That(ReferenceEquals(await result.Value(), held)).IsTrue();
    }

    // The Item parameter is plain Data; value="%item%" follows to the LIVE %item% Data on a
    // full match, so list.add appends the *current*
    // value of %item% — not the value at the time the action was constructed.
    [Test]
    public async Task ListAdd_ItemAsLiveVarRef_AppendsCurrentValue()
    {
        var (context, vars) = Ctx();
        await vars.Set("products", new global::app.type.item.list.@this(_app.type.list["list"]));

        // C# direct-composition path bypasses the .pr resolver, so we wrap "hello"
        // explicitly the same way the variable %item% follows to its Data.
        await vars.Set("item", "hello");
        var liveItem = await vars.Get("item");

        var action = new Add(context) { ListName = new app.type.item.variable.@this("products", context.App.type.list),
            Value = liveItem
        };
        var result = await action.Start();

        await result.IsSuccess();
        var live = (await (await vars.Get("products")).Value()) as global::app.type.item.list.@this;
        await Assert.That(live!.Count).IsEqualTo(1);
        // list.add stores the element Data by reference now (Stage 2 rebind makes it safe).
        await Assert.That((await live!.At(0, _app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("hello");
    }

    // After the variable is reassigned, list.add reads what it holds at the call: the add is made from the new list,
    // never the orphaned one.
    [Test]
    public async Task ListAdd_AfterReplacement_HandlerSeesNewValue()
    {
        var (context, vars) = Ctx();
        var orphan = new global::app.type.item.list.@this(_app.type.list["list"]);
        orphan = orphan.Add(new Data("", "x", context: context));
        await vars.Set("products", orphan);

        // Replace under the same name — variable.set's Variables.Set replaces the binding.
        var fresh = new global::app.type.item.list.@this(_app.type.list["list"]);
        fresh = fresh.Add(new Data("", "y", context: context));
        await vars.Set("products", fresh);

        var action = new Add(context) { ListName = new app.type.item.variable.@this("products", context.App.type.list),
            Value = new Data("", "z", context: context)
        };
        var result = await action.Start();

        await result.IsSuccess();
        // the add is made from what %products% holds now (y), never the orphan; each list it read is as it was
        var held = (await (await vars.Get("products")).Value()) as global::app.type.item.list.@this;
        await Assert.That(string.Join(",", held!.Items(context).Select(d => d.Peek()?.ToString()))).IsEqualTo("y,z");
        await Assert.That(fresh.Count).IsEqualTo(1);
        await Assert.That(orphan.Count).IsEqualTo(1);
    }
}
