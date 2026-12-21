namespace PLang.Tests.App.CollectionsAreData;

/// A list's count is known from its rows' birth: a list appended to another is a chunk whose count joins with it when
/// it is a value (a value never changes), and is asked at the read when it is a program's structure, which grows where
/// it stands. An edit inside a chunk lays it out as rows, and the count stays right.
public class ListChunkCountTests
{
    // a program's structure: a list's subclass, changed where it stands
    private sealed class Structure : global::app.type.item.list.structure<global::app.type.item.@this>
    {
        public Structure(global::app.type.@this type) : base(new List<object?>(), type) { }
    }

    private static global::app.data.@this Row(global::app.actor.context.@this context, string value)
        => new("", value, context: context);

    [Test]
    public async Task AValueAppended_CountsWithIt_AndItsLastIsTheList()
    {
        await using var app = global::PLang.Tests.Parent.App("/chunk-count").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var inner = new global::app.type.item.list.@this(type).Add(Row(context, "b")).Add(Row(context, "c"));
        var list = new global::app.type.item.list.@this(type).Add(Row(context, "a")).Add(inner);

        await Assert.That(list.CountRaw).IsEqualTo(3);
        await Assert.That((await list.Last(context)!.Value())!.ToString()).IsEqualTo("c");
        await Assert.That((await list.At(1, context)!.Value())!.ToString()).IsEqualTo("b");
    }

    [Test]
    public async Task AStructureAppended_IsCountedAsItGrows()
    {
        await using var app = global::PLang.Tests.Parent.App("/chunk-count").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var structure = new Structure(type);
        var list = new global::app.type.item.list.@this(type).Add(Row(context, "a")).Add(structure);

        structure.Add(Row(context, "x"));
        structure.Add(Row(context, "y"));

        await Assert.That(list.CountRaw).IsEqualTo(3);
        await Assert.That((await list.Last(context)!.Value())!.ToString()).IsEqualTo("y");
    }

    [Test]
    public async Task AnEditInsideAChunk_LaysItOut_AndTheCountStaysRight()
    {
        await using var app = global::PLang.Tests.Parent.App("/chunk-count").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var inner = new global::app.type.item.list.@this(type).Add(Row(context, "b")).Add(Row(context, "c"));
        var structure = new Structure(type);
        structure.Add(Row(context, "x"));
        var list = new global::app.type.item.list.@this(type).Add(Row(context, "a")).Add(inner).Add(structure);

        // a remove inside the value chunk lays it out; the structure chunk stays a chunk and keeps growing in this list
        var removed = list.RemoveAt(1);
        // an insert at the structure chunk's position lays out what it holds now: its later growth isn't this list's
        var inserted = removed.Insert(2, Row(context, "z"));
        structure.Add(Row(context, "y"));

        await Assert.That(string.Join(",", removed.Items(context).Select(d => d.Peek()?.ToString()))).IsEqualTo("a,c,x,y");
        await Assert.That(removed.CountRaw).IsEqualTo(4);
        await Assert.That((await removed.Last(context)!.Value())!.ToString()).IsEqualTo("y");
        await Assert.That(string.Join(",", inserted.Items(context).Select(d => d.Peek()?.ToString()))).IsEqualTo("a,c,z,x");
        await Assert.That(inserted.CountRaw).IsEqualTo(4);
        // the list it read is as it was
        await Assert.That(list.CountRaw).IsEqualTo(5);
        await Assert.That(inner.CountRaw).IsEqualTo(2);
    }

    [Test]
    public async Task AnEditInsideAStructureChunk_LaysOutWhatItHoldsNow_ThenItsGrowthIsntThisLists()
    {
        await using var app = global::PLang.Tests.Parent.App("/chunk-count").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var structure = new Structure(type);
        structure.Add(Row(context, "x"));
        structure.Add(Row(context, "y"));
        var list = new global::app.type.item.list.@this(type).Add(structure);

        var set = list.SetAt(0, Row(context, "w"));
        structure.Add(Row(context, "later"));

        await Assert.That(string.Join(",", set.Items(context).Select(d => d.Peek()?.ToString()))).IsEqualTo("w,y");
        await Assert.That(set.CountRaw).IsEqualTo(2);
        await Assert.That(list.CountRaw).IsEqualTo(3);
    }
}
