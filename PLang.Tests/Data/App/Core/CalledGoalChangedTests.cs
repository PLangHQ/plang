namespace PLang.Tests.App.Core;

/// <summary>A goal another goal calls is the one its .pr holds now: changed on disk, the next call finds the new one, in the
/// app that read it and in a sub app made after, whose calls from its maker's goals are answered by its maker. A held goal
/// that didn't change is found as itself.</summary>
public class CalledGoalChangedTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-calledgoal-" + System.Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, ".build"));
        foreach (var name in new[] { "Start", "Called" })
            System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, name + ".goal"), name + "\n");
        Built("start", """{"name":"Start","path":"/Start.goal","step":[]}""");
        Built("called", """{"name":"Called","path":"/Called.goal","step":[]}""");
    }

    [After(Test)]
    public void Cleanup() => System.IO.Directory.Delete(_dir, true);

    // a goal's .pr as the builder would write it
    private void Built(string name, string pr) => System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, ".build", name + ".pr"), pr);

    private void Changed()
        => Built("called", """{"name":"Called","path":"/Called.goal","step":[],"child":[{"name":"Added","path":"/Called.goal","step":[]}]}""");

    private async Task<Goal> Start(global::app.@this app)
    {
        var loaded = await app.goal.Load(System.IO.Path.Combine(_dir, "Start.goal"));
        await loaded.IsSuccess();
        return (Goal)(await loaded.Value())!;
    }

    // the goal `name` finds when Start calls it in `app`
    private async Task<Goal> Found(global::app.@this app, string name = "Called")
    {
        var found = await app.goal.list.Find(name, await Start(app));
        await found.IsSuccess();
        return (await found.Value())!;
    }

    private static List<string> Children(Goal goal) => goal.Child.Items().Select(child => child.Name).ToList();

    [Test]
    [Arguments("Called")]
    [Arguments("/Called")]
    public async Task ACalledGoalChangedOnDisk_IsReadAgain(string name)
    {
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();
        var before = await Found(app, name);
        await Assert.That(Children(before)).IsEmpty();
        Changed();

        await Assert.That(Children(await Found(app, name))).Contains("Added");
    }

    [Test]
    public async Task ASubAppMadeAfterTheChange_CallsTheNewOne()
    {
        await using var maker = global::PLang.Tests.Root.App(_dir).Testing();
        await using (var first = maker.actor.list.User.Sub(_dir).Testing())
            await Assert.That(Children(await Found(first))).IsEmpty();
        Changed();

        await using var second = maker.actor.list.User.Sub(_dir).Testing();

        await Assert.That(Children(await Found(second))).Contains("Added");
    }

    [Test]
    public async Task ACalledGoalThatDidNotChange_IsTheHeldOne()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();

        await Assert.That(await Found(app)).IsSameReferenceAs(await Found(app));
    }
}
