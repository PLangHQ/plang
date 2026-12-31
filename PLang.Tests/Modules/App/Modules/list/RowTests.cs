using System.Net;
using System.Net.Http;
using app.module.http.code;
using dict = global::app.type.item.dict.@this;
using List = global::app.type.item.list.@this;
using row = global::app.type.table.row.@this;
using table = global::app.type.table.@this;
using type = global::app.type.@this;

namespace PLang.Tests.App.actions.list;

/// <summary>
/// A row of a table: a dict everywhere one is taken, whose dot is always a column. A name that is no column is an error
/// when it is read, and a column more when it is set: in the row alone when a row is changed, in the table when a table is.
/// </summary>
public class RowTests
{
    private const string Csv = "name,count,key\nLamp,5,k1\nMug,7,k2\n";

    private readonly global::app.@this _app = global::PLang.Tests.Parent.App("/test").Testing().Compact();
    private global::app.actor.context.@this Ctx => _app.actor.list.User.Context;

    [After(Test)]
    public async Task Dispose() => await _app.DisposeAsync();

    // Runs the steps with %product% the table `csv` is read to; the last one's answer.
    private async Task<Data> Run(string csv, params string[] step)
    {
        await Ctx.Variable.Set("product", global::PLang.Tests.Shared.Make.FromRaw(csv, _app.type.list[new type("table", "csv"), Ctx], Ctx, "product"));
        return await Then(step);
    }

    private async Task<Data> Then(params string[] step)
    {
        var answer = Ctx.Ok();
        foreach (var each in step)
        {
            await answer.IsSuccess();
            answer = await (await Ctx.Action(each)).Start(Ctx);
        }
        return answer;
    }

    private async Task<Data> Read(string variable)
        => await new global::app.type.item.variable.parser.@this(variable, _app.type.list).Whole!.Start(Ctx);

    private async Task<global::app.type.item.@this> Value(string variable)
    {
        var read = await Read(variable);
        await read.IsSuccess();
        return (await read.Value())!;
    }

    // its characters; "-" when it is empty
    private async Task<string> Text(string variable) => await Value(variable) is { IsNull: false } value ? value.ToString()! : "-";

    private async Task<string> Json(string variable)
    {
        using var stream = new System.IO.MemoryStream();
        await (await Ctx.Format("application/json").Encode(stream, await Read(variable), Ctx)).IsSuccess();
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    private static string Columns(table table) => string.Join(",", table.Column.Select(column => column.Name));

    private async Task<string> Columns(string variable) => Columns((table)await Value(variable));

    // ---- a dot is a column

    // also one named as something a dict has of its own, which is read with !
    [Test]
    [Arguments("%row.count%", "5")]
    [Arguments("%row.key%", "k1")]
    [Arguments("%row.NAME%", "Lamp")]
    [Arguments("%row!count%", "3")]
    [Arguments("%product[1].count%", "7")]
    [Arguments("%product!last.key%", "k2")]
    public async Task ADotIsAColumn_AndBangIsTheRowsOwn(string variable, string expected)
    {
        await (await Run(Csv, "variable.set(Name=%row%, Value=%product[0]%)")).IsSuccess();

        await Assert.That(await Text(variable)).IsEqualTo(expected);
    }

    // never how many entries it has: a column called count, added later, would change what a program does
    [Test]
    [Arguments("%row.count%", "!count")]
    [Arguments("%row.key%", "!key")]
    [Arguments("%row.totl%", "name, price")]
    [Arguments("%product[1].totl%", "name, price")]
    [Arguments("%product!first.totl%", "name, price")]
    public async Task ReadingAColumnThatIsntThere_IsAnError_ThatNamesTheColumns(string variable, string hint)
    {
        await (await Run("name,price\nLamp,20\nMug,8\n", "variable.set(Name=%row%, Value=%product[0]%)")).IsSuccess();

        var read = await Read(variable);

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("VariableNotFound");
        await Assert.That(read.Error!.Message).Contains("(a row)").And.Contains("name, price").And.Contains(hint);
    }

    [Test]
    [Arguments("dict", false)]
    [Arguments("row", true)]
    [Arguments("table", false)]
    public async Task ItIsARow_NotADict(string name, bool expected)
    {
        await (await Run(Csv, "variable.set(Name=%row%, Value=%product[0]%)")).IsSuccess();

        var answer = await Then($"condition.compare(Left=%row%, Operator=\"is\", Right=\"{name}\")");

        await answer.IsSuccess();
        await Assert.That((await answer.Value())!.IsTruthy()).IsEqualTo(expected);
    }

    // ---- a new column in a row

    [Test] public async Task SettingAColumn_IsInThatRowAlone()
    {
        await (await Run(Csv, "variable.set(Name=%row%, Value=%product[0]%)", "variable.set(Name=%other%, Value=%row%)",
            "variable.set(Name=%row.total%, Value=5)", "variable.set(Name=%row.name%, Value=\"Lantern\")")).IsSuccess();

        await Assert.That(await Value("%row%")).IsTypeOf<row>();
        await Assert.That(await Json("%row%")).IsEqualTo("{\"name\":\"Lantern\",\"count\":\"5\",\"key\":\"k1\",\"total\":5}");
        await Assert.That(await Text("%row.total%")).IsEqualTo("5");
        await (await Read("%other.total%")).IsFailure();
        await Assert.That(await Text("%other.name%")).IsEqualTo("Lamp");
        await Assert.That(await Columns("%product%")).IsEqualTo("name,count,key");
        await Assert.That(await Text("%product[0].name%")).IsEqualTo("Lamp");
        // and what an error names is what it has
        await Assert.That((await Read("%row.totl%")).Error!.Message).Contains("name, count, key, total");
    }

    // ---- a new column in a table

    [Test] public async Task SettingAColumnOfATablesRow_IsAColumnOfTheTable_EmptyInTheOthers()
    {
        await (await Run(Csv, "variable.set(Name=%y%, Value=%product%)", "variable.set(Name=%product[0].total%, Value=5)")).IsSuccess();

        await Assert.That(await Columns("%product%")).IsEqualTo("name,count,key,total");
        await Assert.That(await Text("%product[0].total%")).IsEqualTo("5");
        await Assert.That(await Text("%product[1].total%")).IsEqualTo("-");
        // no other row's value has moved
        await Assert.That(await Json("%product[1]%")).IsEqualTo("{\"name\":\"Mug\",\"count\":\"7\",\"key\":\"k2\",\"total\":null}");
        await Assert.That(await Text("%product!column.list[3].type%")).IsEqualTo("number");
        // who had the table has it as it was
        await Assert.That(await Columns("%y%")).IsEqualTo("name,count,key");
        await (await Read("%y[0].total%")).IsFailure();
        await Assert.That(await Text("%y!count%")).IsEqualTo("2");
    }

    [Test]
    [Arguments("name,count\nMug,7\n", "{name: \"Lamp\", weight: 3}", "name,count,weight", "[{\"name\":\"Mug\",\"count\":\"7\",\"weight\":null},{\"name\":\"Lamp\",\"count\":null,\"weight\":3}]")]
    // the names stand where the table has them, however the row is written, and capitals aside
    [Arguments("name,count\nMug,7\n", "{weight: 3, COUNT: 2, name: \"Lamp\"}", "name,count,weight", "[{\"name\":\"Mug\",\"count\":\"7\",\"weight\":null},{\"name\":\"Lamp\",\"count\":2,\"weight\":3}]")]
    // each of a list's rows with names of its own
    [Arguments("name\nMug\n", "[{a: 1}, {name: \"Lamp\", b: 2}, {b: 3, a: 4}]", "name,a,b", "[{\"name\":\"Mug\",\"a\":null,\"b\":null},{\"name\":null,\"a\":1,\"b\":null},{\"name\":\"Lamp\",\"a\":null,\"b\":2},{\"name\":null,\"a\":4,\"b\":3}]")]
    // no rows, and no columns either
    [Arguments("name,count\n", "{name: \"Lamp\", weight: 3}", "name,count,weight", "[{\"name\":\"Lamp\",\"count\":null,\"weight\":3}]")]
    [Arguments("", "{name: \"Lamp\", weight: 3}", "name,weight", "[{\"name\":\"Lamp\",\"weight\":3}]")]
    public async Task ARowWithNewNames_GivesTheTableTheColumns(string csv, string added, string columns, string rows)
    {
        await (await Run(csv, "variable.set(Name=%y%, Value=%product%)")).IsSuccess();
        var before = await Columns("%y%");

        await (await Then($"list.add(ListName=%product%, Value={added})")).IsSuccess();

        await Assert.That(await Columns("%product%")).IsEqualTo(columns);
        await Assert.That(await Json("%product%")).IsEqualTo(rows);
        await Assert.That(await Columns("%y%")).IsEqualTo(before);
    }

    // what is said beside a value stays with it
    [Test] public async Task AValueWithAPropertyOfItsOwn_KeepsIt()
    {
        await (await Run(Csv)).IsSuccess();
        var name = new Data("name", global::app.type.item.@this.Create("Lampi", Ctx), context: Ctx);
        name.Property.Add("lang", new Data("lang", "is", context: Ctx));

        var changed = await ((table)await Value("%product%")).Add(new Data("", Ctx.Dict().Set("name", name).Set("count", 3L), context: Ctx), -1, Ctx);

        await changed.IsSuccess();
        var added = ((table)changed.Peek()).At(2, Ctx)!;
        await Assert.That((await added.Get("name")).Property["lang"]?.Peek().ToString()).IsEqualTo("is");
        await Assert.That((await (await added.Get("name")).Value())!.ToString()).IsEqualTo("Lampi");
    }

    // a row changed alone, put back in the table it came from
    [Test] public async Task ARowWithAColumnMore_PutInTheTable_BringsIt()
    {
        await (await Run(Csv, "variable.set(Name=%row%, Value=%product[1]%)", "variable.set(Name=%row.total%, Value=5)",
            "variable.set(Name=%product[1]%, Value=%row%)")).IsSuccess();

        await Assert.That(await Columns("%product%")).IsEqualTo("name,count,key,total");
        await Assert.That(await Text("%product[1].total%")).IsEqualTo("5");
        await Assert.That(await Text("%product[0].total%")).IsEqualTo("-");
    }

    [Test]
    [Arguments("variable.set(Name=%product[0]%, Value=5)", "RowRefused")]
    [Arguments("variable.set(Name=%product.total%, Value=5)", "CannotSetChild")]
    public async Task WhatIsNoRow_AndAColumnOfNoRow_AreRefused(string step, string key)
    {
        var answer = await Run(Csv, step);

        await answer.IsFailure();
        await Assert.That(answer.Error!.Key).IsEqualTo(key);
        await Assert.That(await Columns("%product%")).IsEqualTo("name,count,key");
        await Assert.That(await Text("%product[0].name%")).IsEqualTo("Lamp");
    }

    // ---- a dict everywhere one is taken

    [Test] public async Task AForeach_AWhereAndASort_ReadANewColumn()
    {
        await (await Run(Csv, "variable.set(Name=%product[1].total%, Value=5)")).IsSuccess();

        await Assert.That(await Names("{where: {field: \"total\", op: \"==\", value: 5}}")).IsEqualTo("Mug");
        await Assert.That(await Names("{order: \"total\"}")).IsEqualTo("Mug,Lamp");

        async Task<string> Names(string query)
        {
            var answer = await Then($"list.query(List=%product%, Query={query})");
            await answer.IsSuccess();
            var rows = (table)(await answer.Value())!;
            await Assert.That(Columns(rows)).IsEqualTo("name,count,key,total");
            return string.Join(",", rows.Items(Ctx).Select(row => ((dict)row.Peek()).Stored("name")));
        }
    }

    // the same names and values: equal either way round, as two dicts are
    [Test]
    [Arguments("{name: \"Lamp\", count: \"5\", key: \"k1\"}", true)]
    [Arguments("{name: \"Lamp\", count: \"6\", key: \"k1\"}", false)]
    [Arguments("{name: \"Lamp\", count: \"5\"}", false)]
    public async Task ItEqualsADictOfTheSame(string other, bool expected)
    {
        await (await Run(Csv, $"variable.set(Name=%other%, Value={other})")).IsSuccess();
        Data one = new("one", await Value("%product[0]%"), context: Ctx), two = new("two", await Value("%other%"), context: Ctx);

        await Assert.That(await one.Compare(two) == global::app.data.Comparison.Equal).IsEqualTo(expected);
        await Assert.That(await two.Compare(one) == global::app.data.Comparison.Equal).IsEqualTo(expected);
    }

    [Test] public async Task AText_WritesItAsItsNamesAndValues()
    {
        await (await Run(Csv, "variable.set(Name=%row%, Value=%product[0]%)",
            "variable.set(Name=%same%, Value={name: \"Lamp\", count: \"5\", key: \"k1\"})")).IsSuccess();

        await Assert.That(await Ctx.Rendered("a %row%, %row.count% of them")).IsEqualTo((await Ctx.Rendered("a %same%")) + ", 5 of them");
    }

    [Test]
    [Arguments("application/x-www-form-urlencoded", "name=Lamp&count=5&key=k1")]
    [Arguments("application/json", "{\"name\":\"Lamp\",\"count\":\"5\",\"key\":\"k1\"}")]
    public async Task ABody_IsItsNamesAndValues(string mime, string body)
    {
        var wire = new Wire();
        _app.Code.Register<IHttp>(new Default(wire) { Name = "wire" });
        _app.Code.SetDefault<IHttp>("wire");

        await (await Run(Csv, $"http.request(Url=\"http://api.test/x\", Method=\"POST\", Body=%product[0]%, Content={{\"mime\": \"{mime}\"}}, Unsigned=true)")).IsSuccess();

        await Assert.That(wire.Body).IsEqualTo(body);
    }

    private sealed class Wire : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        }
    }

    // ---- no array leaves the table

    // a plain list holds rows, whether the table joins it, is flattened into it or is made one of dicts
    [Test]
    [Arguments("variable.set(Name=%l%, Value=[])", "list.add(ListName=%l%, Value=%product%)")]
    [Arguments("variable.set(Name=%l%, Value=[])", "list.add(ListName=%l%, Value=%product%, At=0)")]
    [Arguments("variable.set(Name=%l%, Value=[])", "list.add(ListName=%l%, Value=%product[1]%)")]
    [Arguments("variable.set(Name=%m%, Value=[%product%, [%product%]])", "list.flatten(ListName=%m%)")]
    public async Task ItsRowsInAPlainList_AreRows(string first, string second)
    {
        var answer = await Run(Csv, "variable.set(Name=%product[1].total%, Value=5)", first, second);
        await answer.IsSuccess();
        if (second.StartsWith("list.flatten")) await Ctx.Variable.Set("l", answer);

        var list = (List)await Value("%l%");

        await Assert.That(list).IsNotTypeOf<table>();
        await Assert.That(list.CountRaw).IsGreaterThan(0);
        foreach (var slot in list.Slots()) await Assert.That(slot is dict or Data).IsTrue().Because($"{slot?.GetType()}");
        await Assert.That(await Text("%l[-1].total%".Replace("-1", $"{list.CountRaw - 1}"))).IsEqualTo("5");
    }

    // what .NET is handed is its rows too
    [Test] public async Task ItsRowsAsDotNetHasThem_AreDictionaries()
    {
        await (await Run(Csv)).IsSuccess();
        var table = (table)await Value("%product%");

        await Assert.That(((List<object?>)table.Clr(typeof(List<object?>))!).All(each => each is not object?[])).IsTrue();
        await Assert.That(((object?[])table.Clr(typeof(object[]))!).All(each => each is not object?[])).IsTrue();
        await Assert.That(table.Slots().All(slot => slot is row)).IsTrue();
        await Assert.That(table.At(1, Ctx)!.Peek()).IsTypeOf<row>();
    }

    // ---- copied, written and read back

    [Test] public async Task ItsCopyAndItsClone_AreRowsWithItsColumns()
    {
        await (await Run(Csv, "variable.set(Name=%y%, Value=%product%)", "variable.set(Name=%product[1].total%, Value=[1, 2])")).IsSuccess();
        global::app.type.item.@this row = await Value("%product[1]%"), read = await Value("%y[1]%"),
            table = await Value("%product%"), y = await Value("%y%");

        foreach (var (other, of, last) in new[] { (row.Copy(), row, "total"), (read.Copy(), read, "key"), (read.Clone(), read, "key") })
        {
            await Assert.That(other).IsTypeOf<row>();
            await Assert.That(other.Type.Name).IsEqualTo("row");
            await Assert.That(ReferenceEquals(other, of)).IsFalse();
            await Assert.That(await Same(other, of)).IsTrue();
            await Assert.That((await new Data("copy", other, context: Ctx).Get("totl")).Error!.Message).Contains($"key{(last == "key" ? "." : ", total.")}");
        }
        foreach (var (other, of) in new[] { (table.Copy(), table), (y.Copy(), y), (y.Clone(), y) })
        {
            await Assert.That(Columns((table)other)).IsEqualTo(Columns((table)of));
            await Assert.That(await Same(other, of)).IsTrue();
        }

        async Task<bool> Same(global::app.type.item.@this one, global::app.type.item.@this two)
            => await new Data("one", one, context: Ctx).Compare(new Data("two", two, context: Ctx)) == global::app.data.Comparison.Equal;
    }

    // in plang's own format, for whoever is outside and for plang to keep
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WrittenAndReadBack_ItIsARowWithItsColumns(bool isKept)
    {
        await (await Run(Csv, "variable.set(Name=%product[1].total%, Value=5)", "variable.set(Name=%row%, Value=%product[0]%)")).IsSuccess();

        var row = await Back("%row%");
        await Assert.That(await row.Value()).IsTypeOf<row>();
        await Assert.That((await (await row.Get("count")).Value())!.ToString()).IsEqualTo("5");
        await Assert.That((await row.Get("total")).Success).IsTrue();
        await Assert.That((await row.Get("totl")).Error!.Message).Contains("name, count, key, total");

        // and a table whose rows are shorter than its columns
        var table = (table)(await (await Back("%product%")).Value())!;
        await Assert.That(Columns(table)).IsEqualTo("name,count,key,total");
        await Assert.That((await (await table.At(1, Ctx)!.Get("total")).Value())!.ToString()).IsEqualTo("5");
        await Assert.That((await (await table.At(0, Ctx)!.Get("name")).Value())!.ToString()).IsEqualTo("Lamp");

        async Task<Data> Back(string variable)
        {
            var view = isKept ? global::app.View.Store : global::app.View.Out;
            var plang = Ctx.Format("application/plang");
            using var stream = new System.IO.MemoryStream();
            await (await plang.Encode(stream, await Read(variable), Ctx, view)).IsSuccess();
            var back = await plang.Decode(stream.ToArray(), Ctx, view: view);
            await back.IsSuccess();
            return back;
        }
    }

    // nothing but a table's row is one
    [Test] public async Task ADictIsNotMadeARow()
    {
        var answer = await Run(Csv, "variable.set(Name=%row%, Value={name: \"Lamp\"}, Type=\"row\")");

        if (answer.Success) await (answer = await Read("%row%")).Value();
        await answer.IsFailure();
        await Assert.That(answer.Error!.Message).Contains("'row' from a dict");
    }
}
