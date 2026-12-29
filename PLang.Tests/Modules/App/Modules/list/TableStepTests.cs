using List = global::app.type.item.list.@this;
using table = global::app.type.table.@this;
using type = global::app.type.@this;

namespace PLang.Tests.App.actions.list;

/// <summary>
/// A table is a list, so every list step takes it as it is: its rows, never the whole table as one. A step that answers
/// some of its rows, or the same ones in another order, answers a table with its columns.
/// </summary>
public class TableStepTests
{
    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/test").Testing();
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    [After(Test)]
    public async Task Dispose() => await _app.DisposeAsync();

    // Runs a step with %t% the table it is read to.
    private async Task<global::app.data.@this> Run(string formal, string csv = "name,count\nGrace,40\nAda,36\nBob,40\nAda,36\n")
    {
        await Ctx.Variable.Set("t", global::PLang.Tests.Shared.Make.FromRaw(csv, _app.type.list[new type("table", "csv"), Ctx], Ctx, "t"));
        return await (await Ctx.Action(formal)).Start(Ctx);
    }

    private async Task<string> Names(List rows)
    {
        var names = new List<string>();
        foreach (var row in rows.Items(Ctx)) names.Add((await (await row.Get("name")).Value())!.ToString()!);
        return string.Join(",", names);
    }

    [Test]
    [Arguments("list.query(List=%t%, Query={order: \"name\"})", "Ada,Ada,Bob,Grace")]
    [Arguments("list.query(List=%t%, Query={distinct: true})", "Grace,Ada,Bob")]
    [Arguments("list.query(List=%t%, Query={where: {field: \"count\", op: \"==\", value: \"40\"}})", "Grace,Bob")]
    [Arguments("list.query(List=%t%, Query={where: {or: [{field: \"name\", op: \"==\", value: \"Bob\"}, {field: \"name\", op: \"==\", value: \"Grace\"}]}})", "Grace,Bob")]
    [Arguments("list.query(List=%t%, Query={where: {field: \"name\", op: \"==\", value: \"Nobody\"}})", "")]
    [Arguments("list.query(List=%t%, Query={where: {or: [{field: \"name\", op: \"==\", value: \"Nobody\"}]}})", "")]
    [Arguments("list.query(List=%t%, Query={where: {or: [{or: [{field: \"name\", op: \"==\", value: \"Bob\"}, {field: \"name\", op: \"==\", value: \"Grace\"}]}]}})", "Grace,Bob")]
    [Arguments("list.query(List=%t%, Query={where: {or: [{and: [{or: [{field: \"name\", op: \"==\", value: \"Ada\"}]}, {field: \"count\", op: \"==\", value: \"36\"}]}, {field: \"name\", op: \"==\", value: \"Bob\"}]}})", "Ada,Bob,Ada")]
    [Arguments("list.query(List=%t%, Query={where: {or: [{field: \"count\", op: \"==\", value: \"40\"}, {field: \"count\", op: \"==\", value: \"36\"}]}})", "Grace,Ada,Bob,Ada")]
    [Arguments("list.reverse(ListName=%t%)", "Ada,Bob,Ada,Grace")]
    [Arguments("list.flatten(ListName=%t%)", "Grace,Ada,Bob,Ada")]
    public async Task SomeOfItsRows_OrAnotherOrder_IsATableWithItsColumns(string formal, string names)
    {
        var answer = await Run(formal);

        await answer.IsSuccess();
        var rows = await answer.Value();
        await Assert.That(rows).IsTypeOf<table>();
        await Assert.That(await Names((table)rows!)).IsEqualTo(names);
        await Assert.That(string.Join(",", ((table)rows!).Column.Select(column => column.Name))).IsEqualTo("name,count");
        // a query leaves the table it was asked of as it was; reverse and flatten write their variable
        if (!formal.StartsWith("list.query")) return;
        await Assert.That(await Names((List)(await (await Ctx.Variable.Get("t")).Value())!)).IsEqualTo("Grace,Ada,Bob,Ada");
    }

    // some of a list's rows are a plain list, whatever joins the conditions and whatever the list says its rows are
    [Test]
    [Arguments("{field: \"name\", op: \"==\", value: \"b\"}")]
    [Arguments("{and: [{field: \"name\", op: \"==\", value: \"b\"}]}")]
    [Arguments("{or: [{field: \"name\", op: \"==\", value: \"b\"}]}")]
    public async Task OneRowOfAListOfDict_IsAPlainList_WhateverTheConditionIs(string where)
    {
        var typed = _app.type.list[new type("list", "dict"), Ctx];
        await Ctx.Variable.Set("l", global::PLang.Tests.Shared.Make.FromRaw(new List<object?> {
            new Dictionary<string, object?> { ["name"] = "a" }, new Dictionary<string, object?> { ["name"] = "b" } }, typed, Ctx, "l"));
        await Assert.That((await (await Ctx.Variable.Get("l")).Value())!.Type.ToString()).IsEqualTo("list<dict>");

        var answer = await (await Ctx.Action($"list.query(List=%l%, Query={{where: {where}}})")).Start(Ctx);

        await answer.IsSuccess();
        var rows = (List)(await answer.Value())!;
        await Assert.That(await Names(rows)).IsEqualTo("b");
        await Assert.That(rows.Type.ToString()).IsEqualTo("list");
        await Assert.That(answer.Type.ToString()).IsEqualTo("list");
    }

    // what a program is made of changes where it stands, so an `or` over it answers a plain list and takes nothing from it
    [Test]
    [Arguments("b", "b")]
    [Arguments("a,b", "a,b")]
    public async Task AnOrOverAProgramsStructure_AnswersAPlainList_AndLeavesIt(string wanted, string names)
    {
        var rows = new program(new[] { "a", "b" }.Select(name => global::app.type.item.@this.Create(
            new Dictionary<string, object?> { ["name"] = name }, Ctx)), _app.type.list["list"]);
        var condition = new List<object?>(wanted.Split(',').Select(name => (object?)new Dictionary<string, object?> { ["field"] = "name", ["value"] = name }));
        var data = new global::app.data.@this("q", null, context: Ctx);
        var query = global::app.module.list.type.query.@this.Create(global::app.type.item.@this.Create(
            new Dictionary<string, object?> { ["where"] = new Dictionary<string, object?> { ["or"] = condition } }, Ctx), null, data);
        await data.IsSuccess();

        var answer = await query!.Run(rows, global::app.module.list.type.query.execution.sql, Ctx);

        await answer.IsSuccess();
        var kept = await answer.Value();
        await Assert.That(kept).IsTypeOf<List>();
        await Assert.That(await Names((List)kept!)).IsEqualTo(names);
        await Assert.That(await Names(rows)).IsEqualTo("a,b");
    }

    private sealed class program : global::app.type.item.list.structure<global::app.type.item.dict.@this>
    {
        public program(IEnumerable<global::app.type.item.@this> values, type type) : base(values, type) { }
    }

    // a column is read with a dot, and written in a row
    [Test]
    [Arguments("%t.name%", "name")]
    [Arguments("%t.nmae%", "nmae")]
    public async Task AWriteToAColumn_IsRefused_InTheTablesWords(string variable, string column)
    {
        var answer = await Run($"variable.set(Name={variable}, Value=\"x\")");

        await answer.IsFailure();
        await Assert.That(answer.Error!.Key).IsEqualTo("CannotSetChild");
        await Assert.That(answer.Error!.Message).Contains($"'{column}'").And.Contains("table").And.DoesNotContain("index");
        await Assert.That(await Names((List)(await (await Ctx.Variable.Get("t")).Value())!)).IsEqualTo("Grace,Ada,Bob,Ada");
    }

    // the row it is in takes it
    [Test]
    public async Task AWriteToARowsColumn_IsTaken()
    {
        await (await Run("variable.set(Name=%t[1].name%, Value=\"Eve\")")).IsSuccess();

        var t = (await (await Ctx.Variable.Get("t")).Value())!;
        await Assert.That(t).IsTypeOf<table>();
        await Assert.That(await Names((List)t)).IsEqualTo("Grace,Eve,Bob,Ada");
    }

    [Test]
    public async Task EachGroupsItems_AreATable()
    {
        var answer = await Run("list.query(List=%t%, Query={group: \"name\"})");

        await answer.IsSuccess();
        var groups = (List)(await answer.Value())!;
        await Assert.That(groups).IsNotTypeOf<table>();
        await Assert.That(groups.CountRaw).IsEqualTo(3);
        var items = await (await groups.At(1, Ctx)!.Get("items")).Value();
        await Assert.That(items).IsTypeOf<table>();
        await Assert.That(await Names((table)items!)).IsEqualTo("Ada,Ada");
    }

    [Test]
    public async Task First_IsTheFirstRow_NotTheTable()
    {
        var answer = await Run("list.first(ListName=%t%)");

        await answer.IsSuccess();
        await Assert.That((await (await answer.Get("name")).Value())!.ToString()).IsEqualTo("Grace");
    }

    // a table's rows have its columns: a dict with fewer joins, anything else would leave a table that can't say what it holds
    [Test]
    [Arguments("{name: \"Eve\"}", null)]
    [Arguments("{name: \"Eve\", age: 3}", "age")]
    [Arguments("5", "dict")]
    public async Task ARowThatIsntOne_IsRefused(string row, string? why)
    {
        var answer = await Run($"list.add(ListName=%t%, Value={row})");

        var t = (table)(await (await Ctx.Variable.Get("t")).Value())!;
        if (why == null)
        {
            await answer.IsSuccess();
            await Assert.That(await Names(t)).IsEqualTo("Grace,Ada,Bob,Ada,Eve");
            return;
        }
        await answer.IsFailure();
        await Assert.That(answer.Error!.Key).IsEqualTo("RowRefused");
        await Assert.That(answer.Error!.Message).Contains(why).And.Contains("name, count");
        await Assert.That(t.CountRaw).IsEqualTo(4);
    }

    // another list joins as its rows, at the end or at a position
    [Test]
    [Arguments("", "Grace,Ada,Bob,Ada,Eve,Fay")]
    [Arguments(", At=1", "Grace,Eve,Fay,Ada,Bob,Ada")]
    public async Task AListOfRows_Joins(string at, string names)
    {
        await (await Run($"list.add(ListName=%t%, Value=[{{name: \"Eve\"}}, {{name: \"Fay\", count: 3}}]{at})")).IsSuccess();

        var t = (await (await Ctx.Variable.Get("t")).Value())!;
        await Assert.That(t).IsTypeOf<table>();
        await Assert.That(await Names((List)t)).IsEqualTo(names);
    }

    // one of its rows that isn't one, and none of them joins
    [Test]
    [Arguments("[{name: \"Eve\"}, {name: \"Fay\", age: 3}]", "", "age")]
    [Arguments("[{name: \"Eve\"}, {name: \"Fay\", age: 3}]", ", At=1", "age")]
    [Arguments("[{name: \"Eve\"}, 5]", "", "dict")]
    public async Task AListWithARowThatIsntOne_IsRefused_AndNoneJoins(string rows, string at, string why)
    {
        var answer = await Run($"list.add(ListName=%t%, Value={rows}{at})");

        await answer.IsFailure();
        await Assert.That(answer.Error!.Key).IsEqualTo("RowRefused");
        await Assert.That(answer.Error!.Message).Contains(why).And.Contains("name, count");
        await Assert.That(await Names((List)(await (await Ctx.Variable.Get("t")).Value())!)).IsEqualTo("Grace,Ada,Bob,Ada");
    }

    // a column may be named by a number: with a dot it is the column, in brackets a row
    [Test]
    public async Task AColumnNamedByANumber_IsTheColumn()
    {
        await Run("list.count(ListName=%t%)", "0,1\na,b\nc,d\n");
        var text = async (string name) => (await (await new global::app.type.item.variable.parser.@this(name, _app.type.list).Whole!.Start(Ctx)).Value())!.ToString();

        await Assert.That(await text("%t.1%")).IsEqualTo("b");
        await Assert.That(await text("%t[1].0%")).IsEqualTo("c");
    }
}
