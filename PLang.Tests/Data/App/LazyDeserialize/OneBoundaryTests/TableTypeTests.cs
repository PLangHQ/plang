using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using data = global::app.data.@this;
using type = global::app.type.@this;
using table = global::app.type.table.@this;

namespace PLang.Tests.App.LazyDeserialize.OneBoundaryTests;

// The new `table` type family (architect's 829785fbe revision). csv/xlsx
// → `{table, kind}`. A table is a grid (rows/columns/headers) — same
// shape, different encoding. The `(table, csv)` reader lands in-branch;
// `(table, xlsx)` is a follow-on. Until xlsx exists, a .xlsx still
// stamps `{table, xlsx}` and rides as raw bytes.
public class TableTypeTests
{
    private static global::app.@this NewApp()
        => global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-table-" + System.Guid.NewGuid().ToString("N")[..8]));

    private const string Csv = "name,age\nAda,36\nGrace,40\n";

    // app/type/table/this.cs exists.
    [Test] public async Task TableType_Exists_AtAppTypeTable()
        => await Assert.That(typeof(table)).IsNotNull();

    // app/type/table/serializer/Reader.cs is the token reader discovery indexes at `(table, csv)`; a csv kind is
    // table's. No wildcard reader: an unknown kind (xlsx) has none.
    [Test] public async Task TableReader_Discovered_ForCsvKind()
    {
        var r = global::PLang.Tests.Root.Code(global::app.Wiring.none).type.Reader;
        await Assert.That(r.TypeOf("csv")).IsEqualTo("table");
        await Assert.That(r.TypeOf("xlsx")).IsNull();
    }

    // A `table` of a kind that has no reader of its own (xlsx) is read as a record (decision
    // 789): the Record fallback reads the stored bytes through value.Reader (a `TokenKind.String`
    // for byte[]), hands the resulting text item to `table.Made(record)`, and `table`'s own
    // `ICreate.Create` declines — a text isn't a table. The decline rides the carrier as
    // `CreateItemDeclined`, which is the read's answer. (The day a table/xlsx reader is added,
    // this test moves to asserting the parsed grid instead.)
    [Test] public async Task TableXlsx_HasNoReader_ReadsAsRecord_AndTheItemDeclines()
    {
        await using var app = NewApp();
        var ctx = app.actor.list.User.Context;
        byte[] bytes = { 0x50, 0x4B, 0x03, 0x04 }; // PK.. zip header (xlsx is a zip)
        var d = global::PLang.Tests.Shared.Make.FromRaw(bytes, ctx.App.type.list[new type("table", "xlsx"), ctx], ctx, "sheet");
        await d.Value();
        await d.IsFailure();
        await Assert.That(d.Error!.Key).IsEqualTo("CreateItemDeclined");
    }

    // A csv read and touched (counted, navigated) is a table, and `write out %content%` then writes it: the
    // table writes itself — an array of rows, each an object keyed by header — and the json writer shows it
    // as json. (It was refused: NoWireContract.) Untouched, the read is still its raw text and relays that.
    [Test] public async Task TableCsv_WrittenThroughJsonWriter_IsTheRows()
    {
        await using var app = NewApp().Compact();
        var ctx = app.actor.list.User.Context;
        var d = global::PLang.Tests.Shared.Make.FromRaw(Csv, ctx.App.type.list[new type("table", "csv"), ctx], ctx, "t");
        await Assert.That(await d.Value()).IsTypeOf<table>();

        using var ms = new System.IO.MemoryStream();
        var written = await ctx.Format("application/json").Encode(ms, d, ctx);

        await written.IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(ms.ToArray()))
            .IsEqualTo("[{\"name\":\"Ada\",\"age\":\"36\"},{\"name\":\"Grace\",\"age\":\"40\"}]");
    }

    // Lazy: stamping `type=table` is not parsing. `_raw` is the csv text
    // until something navigates into it.
    [Test] public async Task TableCsv_StampingDoesNotParse_RawStaysCsvString()
    {
        await using var app = NewApp();
        var ctx = app.actor.list.User.Context;
        var d = global::PLang.Tests.Shared.Make.FromRaw(Csv, ctx.App.type.list[new type("table", "csv"), ctx], ctx, "t");
        await Assert.That(d.MaterializeCount()).IsEqualTo(0);
        await Assert.That(d.Raw).IsEqualTo((object)Csv);
    }

    // A dot is always a column and `!` is always the table's own.

    /// <summary>Reads <paramref name="reference"/> with %t% a table read from <paramref name="csv"/>.</summary>
    private static async Task<data> Read(global::app.@this app, string csv, string reference)
    {
        var ctx = app.actor.list.User.Context;
        await ctx.Variable.Set("t", global::PLang.Tests.Shared.Make.FromRaw(csv, ctx.App.type.list[new type("table", "csv"), ctx], ctx, "t"));
        return await new global::app.type.item.variable.parser.@this(reference, app.type.list).Whole!.Start(ctx);
    }

    private static async Task<string?> Text(global::app.@this app, string csv, string reference)
    {
        var read = await Read(app, csv, reference);
        await read.IsSuccess();
        var value = await read.Value();
        await read.IsSuccess();
        return value?.ToString();
    }

    [Test]
    [Arguments("%t.name%", "Ada")]
    [Arguments("%t[0].name%", "Ada")]
    [Arguments("%t[1].name%", "Grace")]
    [Arguments("%t!count%", "2")]
    [Arguments("%t!first.name%", "Ada")]
    [Arguments("%t!last.name%", "Grace")]
    [Arguments("%t!all!count%", "2")]
    [Arguments("%t!column.list[0].name%", "name")]
    [Arguments("%t!column.list[1].name%", "age")]
    [Arguments("%t!column.list[0].type%", "text")]
    [Arguments("%t!column.name%", "name")]
    [Arguments("%t!column.type%", "text")]
    public async Task ADotIsAColumn_AndBangIsTheTablesOwn(string reference, string expected)
    {
        await using var app = NewApp();

        await Assert.That(await Text(app, Csv, reference)).IsEqualTo(expected);
    }

    // one of its rows, and never another thing
    [Test] public async Task Random_IsARow()
    {
        await using var app = NewApp();

        await Assert.That(await Text(app, Csv, "%t!random.name%")).IsEqualTo("Ada").Or.IsEqualTo("Grace");
        await Assert.That(await Text(app, "name,age\nAda,36\n", "%t!random.age%")).IsEqualTo("36");
    }

    // read alone it is the first column, and so it is written: its name and its type
    [Test] public async Task ColumnAlone_IsWrittenAsTheFirstColumn()
    {
        await using var app = NewApp().Compact();
        var ctx = app.actor.list.User.Context;
        var column = await Read(app, Csv, "%t!column%");
        await column.IsSuccess();

        using var stream = new System.IO.MemoryStream();
        await (await ctx.Format("application/json").Encode(stream, column, ctx)).IsSuccess();
        await Assert.That(System.Text.Encoding.UTF8.GetString(stream.ToArray())).IsEqualTo("{\"name\":\"name\",\"type\":{\"name\":\"text\"}}");

        // its value is that column too, a dict as each in the list is
        var value = await column.Value();
        await Assert.That(value).IsTypeOf<global::app.type.item.dict.@this>();
        await Assert.That(string.Join(",", ((global::app.type.item.dict.@this)value!).KeyNames)).IsEqualTo("name,type");
    }

    // the column is there and no row is: not found, which is no error and no value
    [Test] public async Task AColumnOfATableWithNoRows_IsNotFound()
    {
        await using var app = NewApp();

        var read = await Read(app, "name,age\n", "%t.name%");

        await read.IsSuccess();
        await Assert.That(read.IsInitialized).IsFalse();
        await Assert.That(read.Peek().IsNull).IsTrue();
    }

    // a column named as one of the table's own is still the column
    [Test]
    [Arguments("%t.count%", "5")]
    [Arguments("%t[1].count%", "7")]
    [Arguments("%t!count%", "2")]
    public async Task AColumnCalledCount_IsTheColumn(string reference, string expected)
    {
        await using var app = NewApp();

        await Assert.That(await Text(app, "count\n5\n7\n", reference)).IsEqualTo(expected);
    }

    // never the number of rows in its place: a column called count, added later, would change what a program does
    [Test]
    [Arguments("count")]
    [Arguments("first")]
    [Arguments("last")]
    [Arguments("all")]
    [Arguments("random")]
    public async Task ADotThatIsNoColumn_NamedAsTheTablesOwn_SaysToWriteBang(string name)
    {
        await using var app = NewApp();

        var read = await Read(app, Csv, $"%t.{name}%");

        await read.IsFailure();
        await Assert.That(read.Error!.Message).Contains($"!{name}");
    }

    // a table knows its columns, with rows or without
    [Test]
    [Arguments("name,age\nAda,36\n")]
    [Arguments("name,age\n")]
    public async Task ANameThatIsNoColumn_IsAnError_NamingTheColumns(string csv)
    {
        await using var app = NewApp();

        var read = await Read(app, csv, "%t.nmae%");

        await read.IsFailure();
        // "age" and "name" are in neither what was asked for nor the table's variable
        await Assert.That(read.Error!.Message).Contains("name");
        await Assert.That(read.Error!.Message).Contains("age");
    }

    [Test] public async Task ATableWithNoRows_CountsNone()
    {
        await using var app = NewApp();

        await Assert.That(await Text(app, "name,age\n", "%t!count%")).IsEqualTo("0");
    }

    // a record that is short has nothing in the columns it doesn't reach; half a line break after the last is no record
    [Test]
    [Arguments("a,b\n1,2\n3\n4,5\n", "1,2 | 3,- | 4,5")]
    [Arguments("a,b\n1,2,9\n3,4", "1,2 | 3,4")]
    [Arguments("a,b\r\n1,2\r\n\r", "1,2")]
    [Arguments("a,b\r\n1,2\r\n", "1,2")]
    [Arguments("a,b\n\"1,\"\"x\",2\n", "1,\"x,2")]
    public async Task TheRowsOfACsv_AreItsRecords(string csv, string rows)
    {
        await using var app = NewApp();
        var read = (table)global::app.type.table.serializer.csv.Read(csv, "csv", app.actor.list.User.Context)!;

        var said = read.Items(app.actor.list.User.Context).Select(row => (global::app.type.item.dict.@this)row.Peek())
            .Select(row => $"{row.Stored("a") ?? "-"},{row.Stored("b") ?? "-"}");

        await Assert.That(string.Join(" | ", said)).IsEqualTo(rows);
    }

    // two headers of one name are one column, where the first stands, and the last one's field is in it
    [Test] public async Task TwoHeadersOfOneName_AreOneColumn_WithTheLastField()
    {
        await using var app = NewApp();

        await Assert.That($"{await Text(app, "a,A,b\n1,2,3\n", "%t.a%")} {await Text(app, "a,A,b\n1,2,3\n", "%t.b%")}").IsEqualTo("2 3");
    }

    // a name a row can't have where it is written: said when the columns are made, not when a row is saved
    [Test]
    [Arguments("@schema,b\n1,2\n")]
    [Arguments("a,@Schema\n1,2\n")]
    public async Task AHeaderPlangKeepsForItself_IsRefused(string csv)
    {
        await using var app = NewApp();

        var read = await Read(app, csv, "%t%");
        await read.Value();

        await read.IsFailure();
        await Assert.That(read.Error!.Key).IsEqualTo("ReservedKey");
        await Assert.That(read.Error.Message).Contains("@schema");
    }

    // what the builder reads of them: a dot is a column, so neither offers a count of its own there
    [Test]
    [Arguments("table")]
    [Arguments("row")]
    public async Task CountIsNoListedMember(string type)
    {
        await using var app = NewApp();
        var clr = type == "table" ? typeof(table) : typeof(global::app.type.table.row.@this);

        await Assert.That(app.type.list.Member(clr).Any(member => string.Equals(member.Name, "count", StringComparison.OrdinalIgnoreCase))).IsFalse();
        await Assert.That(app.type.list.Member(typeof(global::app.type.item.dict.@this)).Any(member => string.Equals(member.Name, "count", StringComparison.OrdinalIgnoreCase))).IsTrue();
    }

    // and a table none of what a list answers of itself
    [Test]
    public async Task WhatAListAnswers_IsNoListedMemberOfATable()
    {
        await using var app = NewApp();
        var list = app.type.list.Member(typeof(global::app.type.item.list.@this)).Select(member => member.Name).ToList();

        await Assert.That(list).Contains("first").And.Contains("last").And.Contains("random").And.Contains("all");
        await Assert.That(app.type.list.Member(typeof(table)).Select(member => member.Name).Intersect(list)).IsEmpty();
    }

    // the rows are the table, and the columns are `!column`
    [Test]
    [Arguments("rows")]
    [Arguments("headers")]
    public async Task RowsAndHeaders_AreNoMembers(string name)
    {
        await using var app = NewApp();

        var read = await Read(app, Csv, $"%t.{name}%");

        await read.IsFailure();
    }
}
