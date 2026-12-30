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

    // a held goal asks the disk at most once a second, so a change is seen by a call made later than that
    private static Task Later() => Task.Delay(1100);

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
        await Later();

        await Assert.That(Children(await Found(app, name))).Contains("Added");
    }

    [Test]
    public async Task ASubAppMadeAfterTheChange_CallsTheNewOne()
    {
        await using var maker = global::PLang.Tests.Root.App(_dir).Testing();
        await using (var first = maker.actor.list.User.Sub(_dir).Testing())
            await Assert.That(Children(await Found(first))).IsEmpty();
        Changed();
        await Later();

        await using var second = maker.actor.list.User.Sub(_dir).Testing();

        await Assert.That(Children(await Found(second))).Contains("Added");
    }

    // a sub app that lives on (a web server's) holds the goals it was given by its maker, and asks for them again
    [Test]
    public async Task ASubAppThatLivesOn_CallsTheNewOneOnceItChanges()
    {
        await using var maker = global::PLang.Tests.Root.App(_dir).Testing();
        await using var sub = maker.actor.list.User.Sub(_dir).Testing();
        await Assert.That(Children(await InTheSub())).IsEmpty();
        Changed();
        await Later();

        var called = await InTheSub();
        await Assert.That(Children(called)).Contains("Added");
        await Assert.That(sub.goal.list.Items().Count(goal => goal.Name == "Called")).IsEqualTo(1);
        // its maker's own, and not a read of the sub app's
        await Assert.That(maker.goal.list.Items().Single(goal => goal.Name == "Called")).IsSameReferenceAs(called);

        // asked by no goal, so the sub app's own list answers
        async Task<Goal> InTheSub()
        {
            var found = await sub.goal.list.Find("/Called");
            await found.IsSuccess();
            return (await found.Value())!;
        }
    }

    [Test]
    public async Task ACalledGoalThatDidNotChange_IsTheHeldOne()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();

        await Assert.That(await Found(app)).IsSameReferenceAs(await Found(app));
    }

    // the app's own system goal, no longer built: it is refused, and the os's of that name, held too, never runs in
    // its place
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AGoalNoLongerBuilt_IsRefused_TheNextOfItsNameDoesNotRun(bool held)
    {
        const string name = "/system/webserver/RequireSignature";
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();
        await Assert.That((await Found(app, name)).Step.Count).IsEqualTo(1);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "system/webserver/.build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, "system/webserver/RequireSignature.goal"), "RequireSignature\n");
        if (held)
        {
            System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, "system/webserver/.build/requiresignature.pr"),
                """{"name":"RequireSignature","path":"/system/webserver/RequireSignature.goal","step":[]}""");
            await (await app.goal.Load(System.IO.Path.Combine(_dir, "system/webserver/RequireSignature.goal"))).IsSuccess();
            System.IO.File.Delete(System.IO.Path.Combine(_dir, "system/webserver/.build/requiresignature.pr"));
        }
        await Later();

        var found = await app.goal.list.Find(name, await Start(app));

        await Assert.That(found.Error?.Key).IsEqualTo("GoalNotBuilt");
    }

    private void Gone(string goal, string pr)
    {
        System.IO.File.Delete(System.IO.Path.Combine(_dir, goal));
        System.IO.File.Delete(System.IO.Path.Combine(_dir, pr));
    }

    [Test]
    public async Task ACalledGoalMovedToAnotherFile_IsFoundThere()
    {
        Gone("Called.goal", ".build/called.pr");
        System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, "Tools.goal"), "Called\n");
        Built("tools", """{"name":"Called","path":"/Tools.goal","step":[]}""");
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();
        await app.goal.Load(System.IO.Path.Combine(_dir, "Tools.goal"));
        await Assert.That((await Found(app)).Path!.Raw).IsEqualTo("/Tools.goal");
        Gone("Tools.goal", ".build/tools.pr");
        System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, "Called.goal"), "Called\n");
        Built("called", """{"name":"Called","path":"/Called.goal","step":[]}""");
        await Later();

        await Assert.That((await Found(app)).Path!.Raw).IsEqualTo("/Called.goal");
        await Assert.That(app.goal.list.Items().Select(goal => goal.Path!.Raw).ToList()).DoesNotContain("/Tools.goal");
    }

    [Test]
    public async Task TheAppsCopyOfASystemGoalRemoved_TheOssIsFound()
    {
        const string name = "/system/webserver/RequireSignature";
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "system/webserver/.build"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, "system/webserver/RequireSignature.goal"), "RequireSignature\n");
        System.IO.File.WriteAllText(System.IO.Path.Combine(_dir, "system/webserver/.build/requiresignature.pr"),
            """{"name":"RequireSignature","path":"/system/webserver/RequireSignature.goal","step":[]}""");
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();
        await Assert.That((await Found(app, name)).Step.Count).IsEqualTo(0);
        Gone("system/webserver/RequireSignature.goal", "system/webserver/.build/requiresignature.pr");
        await Later();

        await Assert.That((await Found(app, name)).Step.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ACalledGoalNoLongerBuilt_IsRefused_AndFoundAgainOnceItIs()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();
        await Found(app);
        System.IO.File.Delete(System.IO.Path.Combine(_dir, ".build/called.pr"));
        await Later();

        await Assert.That((await app.goal.list.Find("Called", await Start(app))).Error?.Key).IsEqualTo("GoalNotBuilt");

        Changed();
        await Later();
        await Assert.That(Children(await Found(app))).Contains("Added");
    }

    [Test]
    public async Task ACalledGoalWhosePrDoesNotRead_SaysWhy_AndIsNotPassedOver()
    {
        await using var app = global::PLang.Tests.Root.App(_dir).Testing();
        await Found(app);
        Built("called", """{"name":"Called","path":"/Called.goal","step":""");
        await Later();

        var found = await app.goal.list.Find("Called", await Start(app));

        await Assert.That(found.Success).IsFalse();
        await Assert.That(found.Error!.Key).IsNotEqualTo("GoalNotFound");
        await Assert.That(app.goal.list.Items().Select(goal => goal.Name).ToList()).Contains("Called");
    }
}
