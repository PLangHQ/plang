using app.actor.context;
using app;
using app.type.item.variable;
using app.module.list;

namespace PLang.Tests.App.actions.list;

public class ListTests : System.IAsyncDisposable
{
    private readonly global::app.@this app = global::PLang.Tests.Parent.App("/app").Testing();
    public async System.Threading.Tasks.ValueTask DisposeAsync() => await app.DisposeAsync();

    private (global::app.actor.context.@this context, Variables memory) CreateContext()
    {
        var app = global::PLang.Tests.Parent.App("/app").Testing();
        return (app.actor.list.User.Context, app.actor.list.User.Context.Variable);
    }

    // --- Add ---

    // list.add stores the WHOLE Data — lists carry Data objects, not raw values,
    // so each element keeps its name/type/context. Readers (list.Navigate,
    // EnumerateItems) unwrap on access; low-level tests look at the Data wrapper.
    private object? Unwrap(object? slot) =>
        slot is global::app.data.@this d ? (d.Peek()) : slot;

    [Test]
    public async Task Add_CreatesNewList()
    {
        var (context, memory) = CreateContext();

        var action = new Add(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "first", context: context)};
        var result = await action.Start();

        await result.IsSuccess();
        var list = (await memory.GetValue("myList")) as global::app.type.item.list.@this;
        await Assert.That(list).IsNotNull();
        await Assert.That(list!.Count).IsEqualTo(1);
        await Assert.That((await list.At(0, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("first");
    }

    [Test]
    public async Task Add_AppendsToExistingList()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b" });

        var action = new Add(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "c", context: context)};
        var result = await action.Start();

        await result.IsSuccess();
        var list = (await memory.GetValue("myList")) as global::app.type.item.list.@this;
        await Assert.That(list!.Count).IsEqualTo(3);
        await Assert.That((await list.At(2, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("c");
    }

    [Test]
    public async Task Add_InsertsAtIndex()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "c" });

        var action = new Add(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "b", context: context), At = (global::app.type.item.number.@this)1 };
        var result = await action.Start();

        await result.IsSuccess();
        var list = (await memory.GetValue("myList")) as global::app.type.item.list.@this;
        await Assert.That((await list!.At(1, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("b");
    }

    [Test]
    public async Task Add_List_JoinsTheSourcesElements_EachKeepsItsOwn()
    {
        // `add %b% to %a%` points %a% at a list holding b's elements after its own; a list never changes, so a later
        // change to either is that variable's alone.
        var (context, memory) = CreateContext();
        var aList = new global::app.type.item.list.@this(context.App.type.list["list"]);
        aList = aList.Add(new global::app.data.@this("", 10L, context: context)); aList = aList.Add(new global::app.data.@this("", 20L, context: context));
        var bList = new global::app.type.item.list.@this(context.App.type.list["list"]);
        bList = bList.Add(new global::app.data.@this("", 50L, context: context)); bList = bList.Add(new global::app.data.@this("", 60L, context: context));
        await memory.Set("a", aList);
        await memory.Set("b", bList);

        var action = new Add(context) { ListName = new app.type.item.variable.@this("a", context.App.type.list), Value = await memory.Get("b") };
        await (await action.Start()).IsSuccess();

        var a = (await memory.GetValue("a")) as global::app.type.item.list.@this;
        var b = (await memory.GetValue("b")) as global::app.type.item.list.@this;
        await Assert.That(a!.Count).IsEqualTo(4);   // flat [10,20,50,60]
        await Assert.That(aList.Count).IsEqualTo(2);

        a = a.SetAt(2, new global::app.data.@this("", 99L, context: context));
        await Assert.That((await a.At(2, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("99");
        await Assert.That((await b!.At(0, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("50");

        b = b.Add(new global::app.data.@this("", 70L, context: context));
        await Assert.That(a.Count).IsEqualTo(4);
    }

    // --- Remove ---

    [Test]
    public async Task Remove_ByValue()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b", "c" });

        var action = new Remove(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "b", context: context)};
        var result = await action.Start();

        await result.IsSuccess();
        var list = (await memory.GetValue("myList")) as global::app.type.item.list.@this;
        await Assert.That(list!.Count).IsEqualTo(2);
    }

    [Test]
    public async Task Remove_ByIndex()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b", "c" });

        var action = new Remove(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), At = (global::app.type.item.number.@this)0 };
        var result = await action.Start();

        await result.IsSuccess();
        var list = (await memory.GetValue("myList")) as global::app.type.item.list.@this;
        await Assert.That((await list!.At(0, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("b");
    }

    // --- Get ---

    [Test]
    public async Task Get_ReturnsItemAtIndex()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b", "c" });

        var action = new Get(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Index = (global::app.type.item.number.@this)1 };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("b");
    }

    [Test]
    public async Task Get_OutOfRange_Fails()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a" });

        var action = new Get(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Index = (global::app.type.item.number.@this)5 };
        var result = await action.Start();

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IndexOutOfRange");
        await Assert.That(result.Error!.Message).Contains("out of range");
    }

    [Test]
    public async Task Get_WithNoIndex_IsAnError_NotACrash()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a" });

        var action = new Get(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Index = global::app.data.@this<global::app.type.item.number.@this>.Uninitialized("index", context) };
        var result = await action.Start();

        // no index was given
        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("ValueRequired");
    }

    [Test]
    public async Task Count_OfAText_IsNotAList()
    {
        var (context, memory) = CreateContext();
        await memory.Set("word", "abc");

        var result = await new Count(context) { ListName = new app.type.item.variable.@this("word", context.App.type.list) }.Start();

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("NotA");
        await Assert.That(result.Error!.Message).Contains("not a list");
    }

    // --- Count ---

    [Test]
    public async Task Count_ReturnsList()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b" });

        var action = new Count(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list) };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("2");
    }

    // --- Contains ---

    [Test]
    public async Task Contains_ReturnsTrue()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b" });

        var action = new Contains(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "a", context: context)};
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("true");
    }

    [Test]
    public async Task Contains_ReturnsFalse()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b" });

        var action = new Contains(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "z", context: context)};
        var result = await action.Start();

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("false");
    }

    // --- First / Last ---

    [Test]
    public async Task First_ReturnsFirstItem()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "x", "y", "z" });

        var action = new First(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list) };
        var result = await action.Start();

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("x");
    }

    [Test]
    public async Task Last_ReturnsLastItem()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "x", "y", "z" });

        var action = new Last(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list) };
        var result = await action.Start();

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("z");
    }

    // --- IndexOf ---

    [Test]
    public async Task IndexOf_FindsItem()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b", "c" });

        var action = new IndexOf(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Value = new global::app.data.@this("", "b", context: context)};
        var result = await action.Start();

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("1");
    }

    // --- Sort ---

    [Test]
    public async Task Sort_SortsAscending()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "c", "a", "b" });

        // the Sort door (list.sort action replaced by list.query) — it answers a NEW sorted list
        var listValue = (global::app.type.item.list.@this)(await (await context.Variable.Get("myList")).Value())!;
        var result = await listValue.Sort(null, (global::app.type.item.@bool.@this)false, context);

        await result.IsSuccess();
        var list = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That((await list!.At(0, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("a");
        await Assert.That((await list.At(2, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("c");
    }

    // --- Join ---

    [Test]
    public async Task Join_JoinsWithSeparator()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b", "c" });

        var action = new Join(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list), Separator = new global::app.type.item.separator.@this("-", context.App.type.list[typeof(global::app.type.item.separator.@this)]) };
        var result = await action.Start();

        await Assert.That((await result.Value())?.ToString()).IsEqualTo("a-b-c");
    }

    // --- Split ---

    [Test]
    public async Task Split_SplitsString()
    {
        var (context, _) = CreateContext();

        var action = new Split(context) { Value = (global::app.type.item.text.@this)"a,b,c", Separator = new global::app.type.item.separator.@this(",", context.App.type.list[typeof(global::app.type.item.separator.@this)]) };
        var result = await action.Start();

        await result.IsSuccess();
        var list = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That(list!.Count).IsEqualTo(3);
    }

    // --- Reverse ---

    [Test]
    public async Task Reverse_ReversesOrder()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { 1, 2, 3 });

        var action = new Reverse(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list) };
        var result = await action.Start();

        var list = (await memory.GetValue("myList")) as global::app.type.item.list.@this;
        await Assert.That((await list!.At(0, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("3");
        await Assert.That((await list.At(2, app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("1");
    }

    // --- Unique ---

    [Test]
    public async Task Unique_RemovesDuplicates()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a", "b", "a", "c", "b" });

        var listValue = (global::app.type.item.list.@this)(await (await context.Variable.Get("myList")).Value())!;
        var result = await listValue.Unique(context);   // the Unique door (list.unique action replaced by list.query)

        var list = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That(list).IsNotNull();
        await Assert.That(list!.Count).IsEqualTo(3);
        var values = list.Items(app.actor.list.User.Context).Select(d => d.Peek()?.ToString()).ToList();
        await Assert.That(values).Contains("a");
        await Assert.That(values).Contains("b");
        await Assert.That(values).Contains("c");
    }

    // --- Range ---

    [Test]
    public async Task Range_GeneratesSequence()
    {
        var (context, _) = CreateContext();

        var action = new global::app.module.list.Range(context) { From = (global::app.type.item.number.@this)1, To = (global::app.type.item.number.@this)5, Step = (global::app.type.item.number.@this)1 };
        var result = await action.Start();

        var listResult = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That(listResult!.CountRaw).IsEqualTo(5);
    }

    // --- Any ---

    [Test]
    public async Task Any_MatchFound_ReturnsTrue()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?>
        {
            new Dictionary<string, object?> { ["level"] = "low" },
            new Dictionary<string, object?> { ["level"] = "high" }
        });

        var action = new Any(context) { ListName = new app.type.item.variable.@this("items", context.App.type.list),
            Key = (global::app.type.item.text.@this)"level",
            Operator = (global::app.type.item.choice.@this<global::app.data.Operator>)new global::app.data.Operator("=="),
            Value = new global::app.data.@this("", "high", context: context)
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("true");
    }

    // --- Where: the value answers ---

    private global::app.type.item.choice.@this<global::app.data.Operator> Op(string op)
        => (global::app.type.item.choice.@this<global::app.data.Operator>)new global::app.data.Operator(op);

    [Test]
    public async Task Where_OnAList_KeepsTheElementsWhoseFieldHolds()
    {
        var (context, memory) = CreateContext();
        await memory.Set("users", new List<object?>
        {
            new Dictionary<string, object?> { ["name"] = "a", ["age"] = 30L },
            new Dictionary<string, object?> { ["name"] = "b", ["age"] = 10L },
        });

        var result = await WhereOf(context, "users", "age", ">", 20L);

        await result.IsSuccess();
        var kept = (global::app.type.item.list.@this)(await result.Value())!;
        await Assert.That(kept.CountRaw).IsEqualTo(1);
        await Assert.That((await (await kept.First(context)!.Get("name")).Value())?.ToString()).IsEqualTo("a");
    }

    // Only the dict that has the field and holds is kept: a scalar or a nested list has no such field — it
    // doesn't hold, like a dict without the key (never an error, never "kept because it's a list").
    [Test]
    public async Task Where_And_Any_OverAMixedList_OnlyAFieldThatHoldsCounts()
    {
        var (context, memory) = CreateContext();
        await memory.Set("mixed", new List<object?>
        {
            new Dictionary<string, object?> { ["age"] = 30L },
            5L,
            new List<object?> { new Dictionary<string, object?> { ["age"] = 99L } },
        });

        var kept = await WhereOf(context, "mixed", "age", "==", 30L);
        var none = await new Any(context) { ListName = new app.type.item.variable.@this("mixed", context.App.type.list),
            Key = (global::app.type.item.text.@this)"age", Operator = Op("=="),
            Value = new global::app.data.@this("", 99L, context: context) }.Start();

        await kept.IsSuccess();
        await Assert.That(((global::app.type.item.list.@this)(await kept.Value())!).CountRaw).IsEqualTo(1);
        await none.IsSuccess();
        await Assert.That((await none.Value())?.ToString()).IsEqualTo("false");
    }

    // the Where door directly (the list.where action was replaced by list.query; the door is what it drove):
    // resolve the subject variable's value and call its own Where.
    private async Task<global::app.data.@this> WhereOf(global::app.actor.context.@this context, string subject, string field, string op, object? value)
    {
        var listValue = (await (await context.Variable.Get(subject)).Value())!;
        return await listValue.Where((global::app.type.item.text.@this)field, new global::app.data.Operator(op),
            new global::app.data.@this("", value, context: context), context);
    }

    // the Group door directly (list.group action replaced by list.query): resolve the subject, group by key,
    // each bucket kept as-is (the navigable items list).
    private async Task<global::app.data.@this> GroupOf(global::app.actor.context.@this context, string subject, string key)
    {
        var listValue = (global::app.type.item.list.@this)(await (await context.Variable.Get(subject)).Value())!;
        return await listValue.Group((global::app.type.item.text.@this)key,
            b => System.Threading.Tasks.Task.FromResult(new global::app.data.@this("", b, context: context)), context);
    }

    // A field no item has is a misspelling: an error naming it and the fields the items have — for every
    // operator, and for any too.
    [Test]
    public async Task Where_AFieldNoItemHas_IsAnError_NamingItAndTheFieldsThereAre()
    {
        var (context, memory) = CreateContext();
        await memory.Set("users", new List<object?>
        {
            new Dictionary<string, object?> { ["name"] = "a", ["age"] = 30L },
            new Dictionary<string, object?> { ["name"] = "b" },
        });

        foreach (var op in new[] { "==", ">", "contains" })
        {
            var result = await WhereOf(context, "users", "agee", op, 30L);
            await result.IsFailure();
            await Assert.That(result.Error!.Key).IsEqualTo("FieldNotFound");
            await Assert.That(result.Error.Message).Contains("agee");
            await Assert.That(result.Error.Message).Contains("name, age");
        }
        var any = await new Any(context) { ListName = new app.type.item.variable.@this("users", context.App.type.list),
            Key = (global::app.type.item.text.@this)"agee", Operator = Op("=="),
            Value = new global::app.data.@this("", 30L, context: context) }.Start();
        await any.IsFailure();
        await Assert.That(any.Error!.Key).IsEqualTo("FieldNotFound");
    }

    // A field only some items have filters: an item without it doesn't match an order or ==, and matches is null.
    [Test]
    public async Task Where_AFieldSomeItemsHave_FiltersByTheItemsThatHaveIt()
    {
        var (context, memory) = CreateContext();
        await memory.Set("users", new List<object?>
        {
            new Dictionary<string, object?> { ["name"] = "a", ["age"] = 30L },
            new Dictionary<string, object?> { ["name"] = "b" },
        });

        async Task<List<string?>> Names(global::app.data.@this result)
        {
            await result.IsSuccess();
            var names = new List<string?>();
            foreach (var user in ((global::app.type.item.list.@this)(await result.Value())!).Items(context))
                names.Add((await (await user.Get("name")).Value())?.ToString());
            return names;
        }

        await Assert.That(await Names(await WhereOf(context, "users", "age", ">", 20L))).IsEquivalentTo(new[] { "a" });
        await Assert.That(await Names(await WhereOf(context, "users", "age", "<", 99L))).IsEquivalentTo(new[] { "a" });
        await Assert.That(await Names(await WhereOf(context, "users", "age", "==", 30L))).IsEquivalentTo(new[] { "a" });
        await Assert.That(await Names(await WhereOf(context, "users", "age", "==", null))).IsEquivalentTo(new[] { "b" });
    }

    // A one-step goal's .pr as the builder writes it: a list action with these property rows.
    private static string BuiltStep(string text, string action, params string[] rows)
        => $$"""{"name": "G", "step": [{"index": 0, "text": {{System.Text.Json.JsonSerializer.Serialize(text)}}, "line": {"number": 1}, "code": [{"module": "list", "name": "{{action}}", "property": [{{string.Join(", ", rows)}}]}]}]}""";

    // A row whose value is a whole %variable% — a "variable" slot names it; any other type is the builder's
    // template (template: plang), the variable's value when read.
    private static string Reference(string name, string type, string variable)
        => $$"""{"name": "{{name}}", "type": {"name": "{{type}}"{{(type == "variable" ? "" : ", \"template\": \"plang\"")}}}, "value": "%{{variable}}%", "variable": [{"text": "%{{variable}}%", "code": [{"variable": "{{variable}}"}]}]}""";

    // (Where_OrderedByAnUnsetVariable_IsAnError moved to a formal plang test:
    //  test/plan/list-query/module/list/query/WhereUnsetVariable.test.goal — list.where is gone, replaced by list.query.)

    // `contains %unset%`: a variable that holds nothing is the answer, never looked for as its own text.
    [Test]
    public async Task Contains_AnUnsetVariable_IsAnError()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?> { "%needle%", "b" });

        var goal = await RealGoalLoad.Read(context.App, BuiltStep("list.contains %items% %needle%", "contains",
            Reference("ListName", "variable", "items"), Reference("Value", "item", "needle")));
        var result = await goal.Step[0].Start(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("VariableNotFound");
        await Assert.That(result.Error.Message).Contains("needle");
    }

    [Test]
    public async Task Where_OnAnEmptyList_KeepsNothing_AndOnADictWithoutTheField_IsAnError()
    {
        var (context, memory) = CreateContext();
        await memory.Set("nobody", new List<object?>());
        await memory.Set("user", new Dictionary<string, object?> { ["age"] = 30L });

        var empty = await WhereOf(context, "nobody", "agee", "==", 30L);
        await empty.IsSuccess();
        await Assert.That(((global::app.type.item.list.@this)(await empty.Value())!).CountRaw).IsEqualTo(0);

        var typo = await WhereOf(context, "user", "agee", "==", 30L);
        await typo.IsFailure();
        await Assert.That(typo.Error!.Key).IsEqualTo("FieldNotFound");
        await Assert.That(typo.Error.Message).Contains("age");
    }

    [Test]
    public async Task Where_OnADict_KeepsItOrNothing()
    {
        var (context, memory) = CreateContext();
        await memory.Set("user", new Dictionary<string, object?> { ["age"] = 30L });

        var kept = await WhereOf(context, "user", "age", ">", 20L);
        var dropped = await WhereOf(context, "user", "age", "<", 20L);

        await Assert.That(await kept.Value()).IsTypeOf<global::app.type.item.dict.@this>();
        await Assert.That((await dropped.Value()) is null or { IsNull: true }).IsTrue();
    }

    // (Where_OnAScalar_HasNoFields deleted — exact twin of Stage5_ListDictOpsTests.WhereOnApex_Errors
    //  (scalar subject → WhereOnApex), which now calls the Where door directly.)

    [Test]
    public async Task Remove_OutOfRange_IsIndexOutOfRange()
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a" });

        var result = await new Remove(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list),
            Value = new global::app.data.@this("", null, context: context), At = (global::app.type.item.number.@this)5 }.Start();

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IndexOutOfRange");
    }

    [Test]
    [Arguments(1L)]
    [Arguments(-1L)]
    [Arguments(1766577600000L)]
    public async Task Set_OutOfRange_IsIndexOutOfRange(long at)
    {
        var (context, memory) = CreateContext();
        await memory.Set("myList", new List<object?> { "a" });

        var result = await new Set(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list),
            Value = new global::app.data.@this("", "b", context: context), Index = (global::app.type.item.number.@this)at }.Start();

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("IndexOutOfRange");
    }

    // (Sort_ByAFieldThatDidNotResolve dropped: its proof — an unresolved sort key is an error, not a
    //  sort-by-value — does NOT transfer to list.query, whose order by an unresolved %field% is a silent
    //  no-op (returns the list unchanged). list.sort errored; list.query doesn't. Flagged to architect as
    //  part of the query no-op gap, with the no-destination write-back no-op.)

    [Test]
    public async Task Any_NoMatch_ReturnsFalse()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?>
        {
            new Dictionary<string, object?> { ["level"] = "low" },
            new Dictionary<string, object?> { ["level"] = "medium" }
        });

        var action = new Any(context) { ListName = new app.type.item.variable.@this("items", context.App.type.list),
            Key = (global::app.type.item.text.@this)"level",
            Operator = (global::app.type.item.choice.@this<global::app.data.Operator>)new global::app.data.Operator("=="),
            Value = new global::app.data.@this("", "high", context: context)
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("false");
    }

    [Test]
    public async Task Any_EmptyList_ReturnsFalse()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?>());

        var action = new Any(context) { ListName = new app.type.item.variable.@this("items", context.App.type.list),
            Key = (global::app.type.item.text.@this)"level",
            Operator = (global::app.type.item.choice.@this<global::app.data.Operator>)new global::app.data.Operator("=="),
            Value = new global::app.data.@this("", "high", context: context)
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("false");
    }

    [Test]
    public async Task Any_NotEquals_ReturnsTrue()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?>
        {
            new Dictionary<string, object?> { ["status"] = "active" },
            new Dictionary<string, object?> { ["status"] = "inactive" }
        });

        var action = new Any(context) { ListName = new app.type.item.variable.@this("items", context.App.type.list),
            Key = (global::app.type.item.text.@this)"status",
            Operator = (global::app.type.item.choice.@this<global::app.data.Operator>)new global::app.data.Operator("!="),
            Value = new global::app.data.@this("", "active", context: context)
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("true");
    }

    // --- Group ---

    [Test]
    public async Task Group_GroupsByKey()
    {
        var (context, memory) = CreateContext();
        await memory.Set("orders", new List<object?>
        {
            new Dictionary<string, object?> { ["customer"] = "Alice", ["total"] = 50 },
            new Dictionary<string, object?> { ["customer"] = "Bob", ["total"] = 30 },
            new Dictionary<string, object?> { ["customer"] = "Alice", ["total"] = 20 }
        });

        var result = await GroupOf(context, "orders", "customer");

        await result.IsSuccess();
        var groups = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That(groups).IsNotNull();
        await Assert.That(groups!.Count).IsEqualTo(2);

        await Assert.That(BucketCount(groups, "Alice")).IsEqualTo(2);
        await Assert.That(BucketCount(groups, "Bob")).IsEqualTo(1);
    }

    // Helper: find a group bucket by key and return its items list count.
    private int BucketCount(global::app.type.item.list.@this groups, string key)
    {
        foreach (var b in groups.Items(app.actor.list.User.Context))
        {
            var d = (global::app.type.item.dict.@this)(b.Peek())!;
            if (((d.Get("key", app.actor.list.User.Context)).Peek())?.ToString() == key)
                return (int)((global::app.type.item.list.@this)((d.Get("items", app.actor.list.User.Context))!.Peek())!).Count;
        }
        return -1;
    }

    [Test]
    public async Task Group_EmptyList_ReturnsEmpty()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?>());

        var result = await GroupOf(context, "items", "category");

        await result.IsSuccess();
        var groups = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That(groups!.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Group_MissingKey_GroupsUnderEmpty()
    {
        var (context, memory) = CreateContext();
        await memory.Set("items", new List<object?>
        {
            new Dictionary<string, object?> { ["name"] = "Alice" },
            new Dictionary<string, object?> { ["name"] = "Bob" }
        });

        var result = await GroupOf(context, "items", "category");

        await result.IsSuccess();
        var groups = (await result.Value()) as global::app.type.item.list.@this;
        // All items grouped under empty key since "category" doesn't exist
        await Assert.That(groups!.Count).IsEqualTo(1);
        await Assert.That((await ((global::app.type.item.dict.@this)(await groups.At(0, app.actor.list.User.Context)!.Value())!).Get("key", app.actor.list.User.Context)!.Value())?.ToString()).IsEqualTo("");
    }

    // --- Flatten ---

    [Test]
    public async Task Flatten_FlattensNestedLists()
    {
        var (context, memory) = CreateContext();
        var nested = new List<object?> { 1, new List<object?> { 2, 3 }, new List<object?> { 4, new List<object?> { 5 } } };
        await memory.Set("myList", nested);

        var action = new Flatten(context) { ListName = new app.type.item.variable.@this("myList", context.App.type.list) };
        var result = await action.Start();

        var listResult = (await result.Value()) as global::app.type.item.list.@this;
        await Assert.That(listResult!.CountRaw).IsEqualTo(5);
    }
}
