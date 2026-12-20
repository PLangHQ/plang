namespace PLang.Tests.App.CollectionsAreData;

/// A keyed list holds one row under a key. The app's goals hold one goal per .pr: a goal added from a .pr a held goal was
/// read from takes its place, however it is added (a read, a step's list.add); the index follows every change and refuses
/// a second row under a key, rows laid out from a joined value too.
public class ListKeyTests
{
    private static global::app.goal.@this Goal(global::app.actor.context.@this context, string name, string path)
        => global::PLang.Tests.Shared.Make.Goal(context, name, path);

    private static string Names(global::app.@this app)
        => string.Join(",", app.goal.list.Items(app.actor.list.User.Context).Select(d => ((global::app.goal.@this)d.Peek()!).Name));

    // list.add's own door (the list's Add of a value at a position, none given) adds a goal whose .pr is held: it takes the
    // held goal's place, found by its .pr.
    [Test]
    public async Task ListAddsDoor_OfAGoalWhosePrIsHeld_TakesItsPlace()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-key").Testing();
        var context = app.actor.list.User.Context;
        var first = Goal(context, "Show", "/a/Show.goal");
        app.goal.list.Add(first);
        app.goal.list.Add(Goal(context, "Other", "/a/Other.goal"));
        var again = Goal(context, "Show", "/a/Show.goal");

        var result = await app.goal.list.Add(new global::app.data.@this("", again, context: context), -1, context);

        await result.IsSuccess();
        await Assert.That(Names(app)).IsEqualTo("Show,Other");
        await Assert.That(app.goal.list[again.Pr!]).IsSameReferenceAs(again);
        await Assert.That(app.goal.list.Items(context).Any(d => ReferenceEquals(d.Peek(), first))).IsFalse();
    }

    // A step's list.add on %!app.goal.list% adds a goal whose .pr is held: it takes the held goal's place, found by its .pr.
    [Test, Skip("stage 11 step 3: a use never writes the holder — today the step writes its answer back onto app.goal, a node (CannotSetChild)")]
    public async Task AStepsListAdd_OfAGoalWhosePrIsHeld_TakesItsPlace()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-key").Testing();
        var context = app.actor.list.User.Context;
        var first = Goal(context, "Show", "/a/Show.goal");
        app.goal.list.Add(first);
        app.goal.list.Add(Goal(context, "Other", "/a/Other.goal"));
        var again = Goal(context, "Show", "/a/Show.goal");

        var action = new global::app.module.list.Add(context)
        {
            ListName = new global::app.type.item.variable.parser.@this("%!app.goal.list%", context.App.type.list).Whole!,
            Value = new global::app.data.@this("", again, context: context),
        };
        var result = await action.Start();

        await result.IsSuccess();
        await Assert.That(Names(app)).IsEqualTo("Show,Other");
        await Assert.That(app.goal.list[again.Pr!]).IsNotNull();
        await Assert.That(((global::app.goal.@this)app.goal.list.Items(context).First().Peek()!).Path!.ToString())
            .IsEqualTo(again.Path!.ToString());
        await Assert.That(app.goal.list.Items(context).Any(d => ReferenceEquals(d.Peek(), first))).IsFalse();
    }

    // KeyHeld, a 400 naming the key: a step's mistake, answered as one
    private static async Task IsKeyHeld(global::app.error.@this? error)
    {
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.Key).IsEqualTo("KeyHeld");
        await Assert.That(error.Status.Code.ToInt32()).IsEqualTo(400);
    }

    // A step's list.add of a list of goals, one of them from a .pr a held goal was read from, joins rows laid out: the
    // second row under the .pr is the step's KeyHeld, and the goals are as they were.
    [Test]
    public async Task AStepsListAdd_OfGoalsOneHeld_IsKeyHeld()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-key").Testing();
        var context = app.actor.list.User.Context;
        app.goal.list.Add(Goal(context, "Show", "/a/Show.goal"));
        var goals = new global::app.type.item.list.@this(app.type.list["list"])
            .Add(Goal(context, "New", "/a/New.goal")).Add(Goal(context, "Show", "/a/Show.goal"));

        var result = await new global::app.module.list.Add(context)
        {
            ListName = new global::app.type.item.variable.parser.@this("%!app.goal.list%", context.App.type.list).Whole!,
            Value = new global::app.data.@this("", goals, context: context),
        }.Start();

        await IsKeyHeld(result.Error);
        await Assert.That(Names(app)).IsEqualTo("Show");
    }

    // A step's list.set of a goal at one row, from the .pr the goal at another row was read from, is KeyHeld.
    [Test]
    public async Task AStepsListSet_OfAGoalHeldAtAnotherRow_IsKeyHeld()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-key").Testing();
        var context = app.actor.list.User.Context;
        app.goal.list.Add(Goal(context, "Show", "/a/Show.goal"));
        app.goal.list.Add(Goal(context, "Other", "/a/Other.goal"));

        var result = await new global::app.module.list.Set(context)
        {
            ListName = new global::app.type.item.variable.parser.@this("%!app.goal.list%", context.App.type.list).Whole!,
            Index = (global::app.type.item.number.@this)1,
            Value = new global::app.data.@this("", Goal(context, "Show", "/a/Show.goal"), context: context),
        }.Start();

        await IsKeyHeld(result.Error);
        await Assert.That(Names(app)).IsEqualTo("Show,Other");
    }

    // a list keyed by its text rows, born over rows already made
    private sealed class Texts : global::app.type.item.list.structure<global::app.type.item.@this>
    {
        public Texts(List<object?> rows, global::app.type.@this type) : base(rows, type) { }
        private protected override object? Key(object? row) => row as string;
        public object? Named(string key) => Row(key);
    }

    // An index made over rows that already hold two under a key answers KeyHeld, as an edit putting the second in does.
    [Test]
    public async Task TheIndexsBirth_OverTwoRowsUnderAKey_IsKeyHeld()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-key").Testing();
        var texts = new Texts(["a", "b", "a"], app.type.list["list"]);

        var refused = await Assert.That(() => texts.Named("b")).Throws<global::app.error.AppException>();

        await IsKeyHeld(refused!.Error);
    }

    // Every goal is found by its .pr after replaces, appends and a remove before them: the index's rows are renumbered
    // past a remove and kept in place through a replace.
    [Test]
    public async Task EveryGoal_IsFoundByItsPr_ThroughReplacesAndARemove()
    {
        await using var app = global::PLang.Tests.Parent.App("/list-key").Testing();
        var context = app.actor.list.User.Context;
        var goals = Enumerable.Range(0, 20).Select(i => Goal(context, $"G{i}", $"/g/G{i}.goal")).ToList();
        foreach (var goal in goals) app.goal.list.Add(goal);
        var list = (global::app.type.item.list.@this)app.goal.list;

        app.goal.list.RemoveAt(3);
        goals.RemoveAt(3);
        for (var i = 0; i < goals.Count; i += 4)
        {
            goals[i] = Goal(context, goals[i].Name, goals[i].Path!.ToString());
            app.goal.list.Add(goals[i]);
        }

        await Assert.That(list.CountRaw).IsEqualTo(19);
        foreach (var goal in goals)
            await Assert.That(app.goal.list[goal.Pr!]).IsSameReferenceAs(goal);
        await Assert.That(Names(app)).IsEqualTo(string.Join(",", goals.Select(g => g.Name)));
    }
}
