using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;

namespace PLang.Tests.App.Modules.db;

/// <summary>A whole list, or a form, written by one step: each row's fields go where the step says, all rows are saved or
/// none, and the answer is theirs in their order.</summary>
public class ListAndFormTests
{
    private const string Product = "create table product(id integer primary key, name text not null unique, price number, store integer)";
    private const string Add = "insert into product(id, name, price, store) values (@id, @name, @price, @store)";
    private const string Named = "insert into product(id, name) values (@id, @name)";
    private const string Upsert = Named + " on conflict do update set name=excluded.name returning id";
    private const string Rename = "update product set price = @price where name = @name";

    private static async Task<Program> Shop(object? rows = null)
    {
        var program = await Program.With(Create(Product));
        if (rows != null) await program.User.Variable.Set("rows", rows);
        return program;
    }

    private static async Task<string> Stopped(Program program, Func<Program, Make.StepDef> step, string key)
    {
        var stopped = await program.Run(step);
        await Assert.That(stopped.Error?.Key).IsEqualTo(key);
        return stopped.Error!.Message;
    }

    // ---- what goes in

    [Test] public async Task AList_IsSavedInItsOrder_FieldsByName_AndWhatIsTheSameForAll()
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { title = "Mouse", price = 10, secret = "no" }, new { title = "Desk", price = 20, secret = "no" }));

        await (await program.Run(Each("insert", "ids", Add, "%rows%", "name=title, price", ("store", 7L)))).IsSuccess();

        await Assert.That(program.Ask("select name, price, store from product order by id")).IsEqualTo("Mouse 10 7,Desk 20 7");
        await Assert.That(await program.Has("ids")).IsEqualTo(program.Ask("select id from product order by id"));
    }

    // one row in a list is a list; one that is a form is one row
    [Test] public async Task AListOfOne_AnswersAList_AndAForm_OneId()
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { name = "Mouse" }));
        await program.User.Variable.Set("form", new Dictionary<string, object?> { ["name"] = "Desk", ["admin"] = true });

        await (await program.Run(Each("insert", "ids", Named, "%rows%", "name"), Each("insert", "id", Named, "%form%", "name"))).IsSuccess();

        await Assert.That((await program.User.Variable.Get("ids")).Peek()).IsTypeOf<global::app.type.item.list.@this>();
        await Assert.That(await program.Has("ids")).IsEqualTo(program.Ask("select id from product where name = 'Mouse'"));
        await Assert.That($"{await program.Has("id")}").IsEqualTo(program.Ask("select id from product where name = 'Desk'"));
    }

    [Test] public async Task AFieldIsAPath_AndOneTheRowLacks_IsEmpty()
    {
        await using var program = await Shop(DatabaseRunTests.Rows(
            new { name = "Mouse", cost = new Dictionary<string, object?> { ["now"] = 5L } }, new { name = "Desk" }));

        await (await program.Run(Each("insert", null, Add, "%rows%", "name, price=cost.now", ("store", null)))).IsSuccess();

        await Assert.That(program.Ask("select name, coalesce(price, 'none') from product order by id")).IsEqualTo("Mouse 5,Desk none");
    }

    // a row that says its id keeps it, and the others get plang's
    [Test]
    [Arguments("insert", Named)]
    [Arguments("upsert", Upsert)]
    public async Task ARowsId_IsItsOwn_WhenTheStepNamesIt(string action, string sql)
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { name = "Mouse", nr = 5L }, new { name = "Desk" }, new { name = "Lamp", nr = 7L }));

        await (await program.Run(Each(action, "ids", sql, "%rows%", "id=nr, name"))).IsSuccess();

        var desk = program.Ask("select id from product where name = 'Desk'");
        await Assert.That(await program.Has("ids")).IsEqualTo($"5,{desk},7");
        await Assert.That(long.Parse(desk)).IsGreaterThan(1L << 40);
    }

    // a field's name is what a stranger may have written: it never comes into the SQL
    [Test] public async Task AFieldTheStepDoesntName_GoesNowhere_WhateverItsName()
    {
        await using var program = await Shop();
        await program.User.Variable.Set("form", new Dictionary<string, object?>
            { ["name"] = "Mouse", ["store"] = 1L, ["price) values (1, 'x', 1); drop table product; --"] = 1L });

        await (await program.Run(Each("insert", null, Named, "%form%", "name"))).IsSuccess();

        await Assert.That(program.Ask("select name, coalesce(store, 'none') from product")).IsEqualTo("Mouse none");
    }

    [Test]
    [Arguments("insert", Named, "")]
    [Arguments("upsert", Upsert, "")]
    [Arguments("update", Rename, "0")]
    public async Task AnEmptyList_WritesNothing(string action, string sql, string answer)
    {
        await using var program = await Shop(new List<object?>());

        await (await program.Run(Each(action, "answer", sql, "%rows%", action == "update" ? "name, price" : "name"))).IsSuccess();

        await Assert.That($"{await program.Has("answer")}").IsEqualTo(answer);
        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("0");
    }

    // 1 to 300: what a list held for one row isn't left for the next
    [Test] public async Task ARowAfterOneWithMore_HasOnlyItsOwn()
    {
        await using var program = await Shop(Enumerable.Range(1, 300).Select(i => (object?)new Dictionary<string, object?>
            { ["name"] = $"p{i}", ["price"] = i % 3 == 0 ? new List<object?> { 1L, 2L } : i % 3 == 1 ? null : (object)(long)i }).ToList());

        await (await program.Run(Each("insert", null, Add, "%rows%", "name, price", ("store", 1L)))).IsSuccess();

        await Assert.That(program.Ask("select count(*) filter (where price is null), count(*) filter (where price = '[1,2]'), count(*) filter (where price = cast(substr(name, 2) as integer)) from product"))
            .IsEqualTo("100 100 100");
    }

    // ---- where the list is

    [Test] public async Task ATablesRows_AreWritten_AndAColumnItLacks_IsAnError()
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { name = "Mouse" }, new { name = "Desk" }));
        await (await program.Run(Each("insert", null, Named, "%rows%", "name"))).IsSuccess();

        await (await program.Run(Select("table", "select name || '!' as label from product order by id"), Each("insert", "ids", Named, "%table%", "name=label"))).IsSuccess();
        await Assert.That(program.Ask("select name from product order by id")).IsEqualTo("Mouse,Desk,Mouse!,Desk!");

        var stopped = await program.Run(Select("table", "select name || '?' as label from product"), Each("insert", null, Named, "%table%", "name=title"));
        await Assert.That(stopped.Error!.Message).Contains("title");
        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("4");
    }

    [Test]
    [Arguments("rows.csv", "title,cost\nMouse,1\nDesk,2\n")]
    [Arguments("rows.json", """[{"title": "Mouse", "cost": 1}, {"title": "Desk", "cost": 2}]""")]
    public async Task AFilesRows_AreWritten(string file, string content)
    {
        await using var program = await Shop();
        await System.IO.File.WriteAllTextAsync(program.At(file), content);

        await (await program.Run(Says("read it", Do("file", "read", ("Path", file)),
            each => Make.Action(each.Writer, "variable", "set", Make.Param(each.Writer, "Name", "%rows%", "variable"), ("Value", "%!data%"))),
            Each("insert", "ids", Add, "%rows%", "name=title, price=cost", ("store", 1L)))).IsSuccess();

        await Assert.That(program.Ask("select name, price from product order by id")).IsEqualTo("Mouse 1,Desk 2");
    }

    // ---- what stops it

    [Test] public async Task ANameInBothFieldAndValue_Stops()
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { name = "Mouse" }));

        var stopped = await Stopped(program, Each("insert", null, Named, "%rows%", "name", ("Name", "Desk")), "FieldTwice");

        await Assert.That(stopped).Contains("@name");
    }

    // left unsaid, every row would be saved without it
    [Test]
    [Arguments("insert", Named)]
    [Arguments("upsert", Upsert)]
    [Arguments("update", "update product set name = @name")]
    public async Task AFieldTheSqlDoesntName_Stops(string action, string sql)
    {
        await using var program = await Shop();
        await (await program.Run(Insert(Named, ("name", "Mouse")))).IsSuccess();
        var row = new Dictionary<string, object?> { ["name"] = "Desk", ["cost"] = 5L };

        foreach (var rows in new object[] { row, new List<object?> { row }, new List<object?>() })
        {
            await program.User.Variable.Set("rows", rows);
            var stopped = await Stopped(program, Each(action, null, sql, "%rows%", "name, price=cost"), "FieldUnread");
            await Assert.That(stopped).Contains("@price");
        }

        await Assert.That(program.Ask("select name from product")).IsEqualTo("Mouse");
    }

    [Test]
    [Arguments("a text")]
    [Arguments(5L)]
    [Arguments(null)]
    public async Task WhatIsNoRow_Stops(object? row)
    {
        await using var program = await Shop();
        await program.User.Variable.Set("rows", row);

        await Stopped(program, Each("insert", null, Named, "%rows%", "name"), "RowRefused");
    }

    [Test] public async Task ARowWithNoFields_Stops_AndSaysWhich()
    {
        await using var program = await Shop(new List<object?> { new Dictionary<string, object?> { ["name"] = "Mouse" }, "Desk" });

        var stopped = await Stopped(program, Each("insert", null, Named, "%rows%", "name"), "RowRefused");

        await Assert.That(stopped).Contains("Row 2");
        await Assert.That(stopped).DoesNotContain("Desk");
        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("0");
    }

    // what is asked of the row itself, and not of a field
    [Test]
    [Arguments("name=")]
    [Arguments("name=a b")]
    [Arguments("name=!type")]
    public async Task AFieldThatCantBeOne_Stops(string field)
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { name = "Mouse" }));

        await (await program.Run(Each("insert", null, Named, "%rows%", field))).IsFailure();

        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("0");
    }

    // the third of five is one the table doesn't take: none of the five is there after, and the error says which it was
    [Test]
    [Arguments("insert", Named, "ValueExists")]
    [Arguments("upsert", Upsert, "ValueMissing")]
    [Arguments("update", "update product set name = @name where id = @id", "ValueExists")]
    public async Task TheThirdOfFiveFails_NoneIsSaved(string action, string sql, string key)
    {
        await using var program = await Shop(Enumerable.Range(1, 5).Select(i => (object?)new Dictionary<string, object?>
            { ["name"] = i == 3 ? action == "upsert" ? null : "Taken" : $"new{i}", ["nr"] = (long)i }).ToList());
        await (await program.Run(Insert(Named, ("name", "Taken"), ("id", 100L)))).IsSuccess();
        if (action == "update")
            foreach (var i in Enumerable.Range(1, 5)) await (await program.Run(Insert(Named, ("name", $"old{i}"), ("id", (long)i)))).IsSuccess();
        var before = program.Ask("select id, name from product order by id");

        var stopped = await Stopped(program, Each(action, null, sql, "%rows%", "name, id=nr"), key);

        await Assert.That(stopped).Contains("Row 3");
        await Assert.That(stopped).DoesNotContain("Taken");
        await Assert.That(program.Ask("select id, name from product order by id")).IsEqualTo(before);
        // the place to write is free again, and the statement as it was
        await (await program.Run(Insert(Named, ("name", "after")))).IsSuccess();
    }

    // of an update's list the third changes nothing: nobody would hear of it, so nothing is saved, unless that is fine
    [Test] public async Task AnUpdateWhereOneRowChangesNothing_SavesNone_UnlessThatIsFine()
    {
        await using var program = await Shop(DatabaseRunTests.Rows(new { name = "a", price = 1L }, new { name = "b", price = 2L },
            new { name = "nobody", price = 3L }, new { name = "c", price = 4L }));
        foreach (var name in new[] { "a", "b", "c" }) await (await program.Run(Insert(Named, ("name", name)))).IsSuccess();

        var stopped = await Stopped(program, Each("update", null, Rename, "%rows%", "name, price"), "NoRowsAffected");
        await Assert.That(stopped).Contains("Row 3");
        await Assert.That(program.Ask("select count(*) from product where price is not null")).IsEqualTo("0");

        await (await program.Run(Says("it is fine", each => Make.Step("it is fine", Make.Action(each.Writer, "db", "update", ("Sql", Rename), ("Row", "%rows%"),
                ("Field", new Dictionary<string, object?> { ["name"] = "name", ["price"] = "price" }), ("Optional", true))),
            each => Make.Action(each.Writer, "variable", "set", Make.Param(each.Writer, "Name", "%changed%", "variable"), ("Value", "%!data%"))))).IsSuccess();
        await Assert.That(await program.Has("changed")).IsEqualTo(3L);
        await Assert.That(program.Ask("select price from product order by name")).IsEqualTo("1,2,4");
    }

    // stopped between two rows: the ones before are undone, and the next step works
    [Test, Timeout(30_000)] public async Task ACancelInTheMiddle_UndoesThemAll(CancellationToken stop)
    {
        await using var program = await Shop();
        using var limit = new CancellationTokenSource();
        using var run = program.User.Child(program.App.actor.list.User, limit.Token);
        var rows = Enumerable.Range(1, 5).Select(i => (object?)new Dictionary<string, object?> { ["name"] = $"p{i}" }).ToList();
        await program.User.Variable.Set("rows", rows);
        var database = DatabaseRunTests.Database(program);
        using (var connection = await database.connection.Take(run))
        {
            var list = (await program.User.Variable.Get("rows")).Peek();
            var field = new global::app.type.item.dict.@this(program.App.type.list["dict"]).Set("name", "name");
            var source = new global::app.module.db.row.list.@this(list, field, null, run);
            var stopping = new Stopping(limit, 3);
            var answer = await connection.Write(() => connection.Run(Text(program, Named), source, stopping, run), run);
            await Assert.That(answer.Error!.Key).IsEqualTo("Cancelled");
            await Assert.That(stopping.Done).IsEqualTo(3);
        }

        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("0");
        await (await program.Run(Each("insert", null, Named, "%rows%", "name"))).IsSuccess();
        await Assert.That(program.Ask("select count(*) from product")).IsEqualTo("5");
    }

    private static global::app.type.item.text.@this Text(Program program, string sql) => new(sql, program.App.type.list["text"]);

    // an insert whose run ends as row `at` is written
    private sealed class Stopping(CancellationTokenSource limit, int at) : global::app.module.db.code.sqlite.write.insert
    {
        internal int Done { get; private set; }

        internal override object? Row(global::app.module.db.code.sqlite.statement.@this statement, global::app.data.@this? id, int changed,
            global::app.module.db.code.sqlite.statement.answer.@this? answer)
        {
            if (++Done == at) limit.Cancel();
            return base.Row(statement, id, changed, answer);
        }
    }

    // the list is read before the place to write is taken, and before there is a database: one that can't be read makes none
    [Test] public async Task AListThatCantBeRead_Stops_AndNothingIsBegun()
    {
        await using var program = await Program.With();
        await System.IO.File.WriteAllTextAsync(program.At("rows.json"), "[{");
        await program.User.Variable.Set("rows", new global::app.type.item.file.@this(
            (global::app.type.item.path.file.@this)global::app.type.item.path.@this.Resolve(program.At("rows.json"), program.User), program.User));

        await (await program.Run(Each("insert", null, Named, "%rows%", "name"))).IsFailure();
        await Stopped(program, Each("insert", null, Named, "%nothing%", "name"), "VariableNotFound");

        await Assert.That(System.IO.Directory.Exists(program.At(".data/.db"))).IsFalse();
    }

    // one of Setup's own steps: its rows and its mark are saved together, once
    [Test] public async Task AListInSetup_IsAddedOnce()
    {
        await using var program = new Program();
        await System.IO.File.WriteAllTextAsync(program.At("rows.csv"), "name\nMouse\nDesk\n");
        await program.Goal("/Setup.goal", Create(Product), Says("add the rows",
            each => Make.Step("add the rows", Make.Action(each.Writer, "file", "read", ("Path", "rows.csv")), Make.Action(each.Writer, "db", "insert",
                ("Sql", Named), ("Row", "%!data%"), ("Field", new Dictionary<string, object?> { ["name"] = "name" })))));
        await program.Goal("/Start.goal");

        for (var i = 0; i < 2; i++)
        {
            await (await program.Start()).IsSuccess();
            await Assert.That(program.Ask("select name from product order by id")).IsEqualTo("Mouse,Desk");
            await Assert.That(program.Ask("select count(*) from plang_setup")).IsEqualTo("2");
        }
    }

    // a secret the row has by itself is saved whole; one inside a field stops the step, which says where
    [Test] public async Task ASecretInARow_IsSavedByItself_AndStopsInsideAnother()
    {
        await using var program = await Shop();
        var secret = new global::app.type.item.sensitive.@this("made-up-for-this-test", program.App.type.list["sensitive"]);
        await program.User.Variable.Set("form", new Dictionary<string, object?> { ["name"] = secret, ["price"] = new Dictionary<string, object?> { ["key"] = secret } });

        await (await program.Run(Each("insert", null, Named, "%form%", "name"))).IsSuccess();
        await Assert.That(program.Ask("select name from product")).IsEqualTo("made-up-for-this-test");

        var stopped = await Stopped(program, Each("insert", null, Add, "%form%", "name=other, price", ("store", 1L)), "SecretInside");
        await Assert.That(stopped).DoesNotContain("made-up");
    }
}
