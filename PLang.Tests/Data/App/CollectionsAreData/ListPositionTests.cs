namespace PLang.Tests.App.CollectionsAreData;

/// A list finds an element by its position without walking its rows: a value appended joins as its rows, so a value
/// list's position is its row; a program's structure appended stays one chunk, asked its count at the read, and the rows
/// between chunks are one element each. A change that changes nothing answers the list it was asked of. A keyed list
/// holds one row under a key, and its index follows every change.
public class ListPositionTests
{
    // a program's structure: a list's subclass, changed where it stands
    private sealed class Structure : global::app.type.item.list.structure<global::app.type.item.@this>
    {
        public Structure(global::app.type.@this type) : base(new List<object?>(), type) { }
    }

    private static global::app.data.@this Row(global::app.actor.context.@this context, string value)
        => new("", value, context: context);

    private static string Shown(global::app.type.item.list.@this list, global::app.actor.context.@this context)
        => string.Join(",", list.Items(context).Select(d => d.Peek()?.ToString()));

    // Every position of a list holding rows before, between and after two structure chunks answers what its walk shows,
    // as the chunks grow: the position is worked out from the chunks' counts, never by walking the rows.
    [Test]
    public async Task EveryPosition_AroundTwoGrowingStructures_IsWhatTheWalkShows()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-position").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var first = new Structure(type);
        var second = new Structure(type);
        var list = new global::app.type.item.list.@this(type)
            .Add(Row(context, "a")).Add(first).Add(Row(context, "b")).Add(Row(context, "c")).Add(second).Add(Row(context, "d"));

        foreach (var (grow, value) in new[] { (first, "x"), (second, "y"), (first, "x2"), (second, "y2") })
        {
            grow.Add(Row(context, value));
            var walked = list.Items(context).Select(d => d.Peek()?.ToString()).ToList();
            await Assert.That(list.CountRaw).IsEqualTo(walked.Count);
            for (var i = 0; i < walked.Count; i++)
                await Assert.That((await list.At(i, context)!.Value())!.ToString()).IsEqualTo(walked[i]).Because($"position {i}");
            await Assert.That(list.At(walked.Count, context)).IsNull();
            await Assert.That(list.At(-1, context)).IsNull();
        }
        await Assert.That(Shown(list, context)).IsEqualTo("a,x,x2,b,c,y,y2,d");
    }

    // A value appended joins as its rows: later edits around it read right, and the value it came from is as it was.
    [Test]
    public async Task AValueAppended_JoinsAsItsRows_EveryPositionRight()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-position").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var list = new global::app.type.item.list.@this(type);
        for (var i = 0; i < 50; i++)
            list = list.Add(new global::app.type.item.list.@this(type).Add(Row(context, $"{i}a")).Add(Row(context, $"{i}b")));

        await Assert.That(list.CountRaw).IsEqualTo(100);
        await Assert.That((await list.At(57, context)!.Value())!.ToString()).IsEqualTo("28b");
        var removed = list.RemoveAt(57).Insert(3, Row(context, "new"));
        await Assert.That((await removed.At(3, context)!.Value())!.ToString()).IsEqualTo("new");
        await Assert.That((await removed.At(58, context)!.Value())!.ToString()).IsEqualTo("29a");
        await Assert.That(list.CountRaw).IsEqualTo(100);
    }

    // A value that isn't in the list, removed by value with no position, answers the same list.
    [Test]
    public async Task RemovingAValueNotThere_AnswersTheSameList()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-position").Testing();
        var context = app.actor.list.User.Context;
        var list = new global::app.type.item.list.@this(app.type.list["list"]).Add(Row(context, "a"));

        var answer = await list.Remove(Row(context, "z"), -1, context);

        await answer.IsSuccess();
        await Assert.That(ReferenceEquals(await answer.Value(), list)).IsTrue();
    }

    // The reverse of a list holding a structure chunk is its elements as they stand, turned.
    [Test]
    public async Task Reverse_IsTheElementsTurned()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-position").Testing();
        var context = app.actor.list.User.Context;
        var type = app.type.list["list"];
        var structure = new Structure(type);
        structure.Add(Row(context, "x"));
        var list = new global::app.type.item.list.@this(type).Add(Row(context, "a")).Add(structure).Add(Row(context, "b"));

        await Assert.That(Shown(list.Reverse(), context)).IsEqualTo("b,x,a");
    }

    // The app's goals hold one goal per .pr: an add finds the new one by its .pr at once, through the goals' own add and
    // through a list's add alike, each in the held one's place.
    [Test]
    public async Task TheGoals_HoldOneGoalPerPr_TheIndexFollowsTheReplace()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-position").Testing();
        var context = app.actor.list.User.Context;
        var first = global::PLang.Tests.Shared.Make.Goal(context, "Show");
        var second = global::PLang.Tests.Shared.Make.Goal(context, "Show");
        var third = global::PLang.Tests.Shared.Make.Goal(context, "Show");

        app.goal.list.Add(first);
        await Assert.That(app.goal.list[first.Pr!]).IsSameReferenceAs(first);
        app.goal.list.Add(second);
        await Assert.That(app.goal.list[second.Pr!]).IsSameReferenceAs(second);

        var held = (global::app.type.item.list.@this)app.goal.list;
        var answer = held.Add(third);
        await Assert.That(answer).IsSameReferenceAs(held);
        await Assert.That(app.goal.list[third.Pr!]).IsSameReferenceAs(third);
        await Assert.That(held.CountRaw).IsEqualTo(1);
    }

    // a list's own edits, made as a list makes them
    private sealed class Edits : global::app.type.item.list.@this
    {
        public Edits(global::app.type.@this type) : base(type) { }

        // the rows an edit written with a null literal for its row makes of none
        public static int RowsAfterANullLiteral()
            => new Held(System.Collections.Immutable.ImmutableList<object?>.Empty).Apply(new Edit(0, 0, null)).Items.Count;
    }

    // an edit given a null literal puts one null row in — never a null list of rows
    [Test]
    public async Task AnEditGivenANullLiteral_PutsOneNullRowIn()
    {
        await Assert.That(Edits.RowsAfterANullLiteral()).IsEqualTo(1);
    }

    // a removal takes its row out and puts none in; a null added is a row like any other
    [Test]
    public async Task ARemoval_PutsNothingIn_ANullAdded_IsARow()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-position").Testing();
        var context = app.actor.list.User.Context;
        var list = new global::app.type.item.list.@this(app.type.list["list"]).Add(Row(context, "a")).Add(Row(context, "b"));

        var removed = list.RemoveAt(0);
        var withNull = list.AddRaw(null);

        await Assert.That(removed.CountRaw).IsEqualTo(1);
        await Assert.That(Shown(removed, context)).IsEqualTo("b");
        await Assert.That(withNull.CountRaw).IsEqualTo(3);
    }
}
