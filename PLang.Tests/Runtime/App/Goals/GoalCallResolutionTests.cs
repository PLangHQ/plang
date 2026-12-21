using PLangGoal = app.goal.@this;
using PLangEngine = global::app.@this;

namespace PLang.Tests.App.Goals;

/// <summary>
/// Guards how the goal collection selects the goal a call names, as seen from the calling goal
/// (<see cref="app.goal.list.@this.GetAsync"/>).
///
/// Slash-qualified names (Folder/Leaf) resolve as <c>{folder}/.build/{leaf}.pr</c> — NOT
/// <c>.build/{folder/leaf}.pr</c>. The lookup walks the caller's ancestor folders, then the root.
/// A bare name looks in the caller's own folder, then the root.
///
/// Each case is a real .pr on disk — written by the goal itself — and a caller goal whose Path
/// anchors the walk.
/// </summary>
public class GoalCallResolutionTests
{
    private string _tempDir = null!;
    private PLangEngine _app = null!;

    [Before(Test)]
    public void Setup()
    {
        _tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang_test_goalcall_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_tempDir);
        _app = global::PLang.Tests.Parent.App(_tempDir).Testing();
    }

    [After(Test)]
    public async Task Teardown()
    {
        try
        {
            await _app.DisposeAsync();
            if (System.IO.Directory.Exists(_tempDir))
                System.IO.Directory.Delete(_tempDir, true);
        }
        catch { /* best effort */ }
    }

    /// <summary>Writes a `.pr` for a goal named <paramref name="goalName"/> at the given path, through
    /// the goal's own writer (the shape the reader reads back), and its `.goal` beside the `.build` folder.</summary>
    private async Task WritePr(string relativePrPath, string goalName)
    {
        var ctx = _app.actor.list.User.Context;
        var abs = System.IO.Path.Combine(_tempDir, relativePrPath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        var source = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(abs)!)!, goalName + ".goal");
        var relative = "/" + System.IO.Path.GetRelativePath(_tempDir, source).Replace('\\', '/');
        var goal = new PLangGoal(_app.type.list) { Name = goalName, Path = global::app.type.item.path.@this.Resolve(relative, ctx) };
        var pr = await ctx.Pr(goal);

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(abs)!);
        await System.IO.File.WriteAllTextAsync(abs, pr);
        await System.IO.File.WriteAllTextAsync(source, goalName + "\n");
    }

    /// <summary>A caller goal whose Path anchors the folder walk.</summary>
    private PLangGoal CallerAt(string callerGoalPath)
        => new(_app.type.list) { Name = "Caller", Path = global::app.type.item.path.@this.Resolve(callerGoalPath, _app.actor.list.User.Context) };

    // A goal's name in a goal slot (a call's Name) selects the goal that exists — here one only on disk, loaded by
    // the selection — and selecting is no birth: nothing bound on goal create fires. %!app.goal["…"]% selects the
    // same goal the same way. A goal read from its .pr is a birth.
    [Test]
    public async Task AGoalSlot_SelectsTheGoalOnDisk_FiresNoCreate_AndTheAppSelectsTheSame()
    {
        await WritePr(".build/target.pr", "Target");
        var ctx = _app.actor.list.User.Context;
        var births = new List<string>();
        await _app.actor.list.User.@event.Add(new global::app.@event.code.@this(_app.type.list["goal"], "create", global::app.@event.When.after, (_, data, c) => { births.Add(data.Type.Name); return Task.FromResult(data); }, _app.actor.list.User, global::app.@event.code.@this.Always));

        var slot = new global::app.data.@this("", ctx.Text("Target"), context: ctx).As<PLangGoal>();
        var selected = await slot.Value();
        var byApp = await new global::app.type.item.variable.@this("!app.goal[\"Target\"]", _app.type.list).Start(ctx);

        await Assert.That(selected?.Name).IsEqualTo("Target");
        await Assert.That(births).IsEmpty();
        await Assert.That(byApp.Peek()).IsSameReferenceAs(selected);

        // the binding is live: a goal born from its .pr fires it
        var pr = await ctx.Pr(new PLangGoal(_app.type.list) { Name = "Born", Path = global::app.type.item.path.@this.Resolve("/Born.goal", ctx) });
        await _app.type.list["goal"].Create(System.Text.Encoding.UTF8.GetBytes(pr), ctx);
        await Assert.That(births.Count).IsEqualTo(1);
    }

    // A folder in a name is under the calling goal's folder, never an ancestor's: BuildStep beside the caller's folder is
    // not BuildStep/Start from inside it; its address is.
    [Test]
    public async Task AFolderInAName_IsUnderTheCallersFolder_NeverAnAncestors()
    {
        await WritePr("system/builder/BuildStep/.build/start.pr", "Start");
        var caller = CallerAt("/system/builder/BuildGoal/Start.goal");

        var none = await _app.goal.list.Find("BuildStep/Start", caller);
        var addressed = await _app.goal.list.Find("/system/builder/BuildStep/Start", caller).Found();

        await Assert.That(none.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(none.Error!.Message).Contains("/system/builder/BuildGoal/BuildStep/");
        await Assert.That(addressed?.Name).IsEqualTo("Start");
    }

    // A goal read already, in an ancestor's folder, is no more found than one on disk: read through its address first,
    // a name from a subfolder still misses it — what was read never answers a name.
    [Test]
    public async Task AGoalReadInAnAncestorsFolder_IsNotFoundByANameFromASubfolder()
    {
        await WritePr("system/builder/BuildStep/.build/start.pr", "Start");
        await WritePr("system/.build/foo.pr", "Foo");
        var caller = CallerAt("/system/builder/BuildGoal/Start.goal");
        await Assert.That((await _app.goal.list.Find("/system/builder/BuildStep/Start", caller).Found())?.Name).IsEqualTo("Start");
        await Assert.That((await _app.goal.list.Find("/system/Foo", caller).Found())?.Name).IsEqualTo("Foo");

        var folder = await _app.goal.list.Find("BuildStep/Start", caller);
        var bare = await _app.goal.list.Find("Foo", caller);

        await Assert.That(folder.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(bare.Error?.Key).IsEqualTo("GoalNotFound");
    }

    // orders/Foo is the orders folder under the caller's: one at the app root is not it, and /orders/Foo is.
    [Test]
    public async Task AFolderAtTheRoot_IsNotNamedFromASubfolder_ItsAddressIs()
    {
        await WritePr("orders/.build/foo.pr", "Foo");
        var caller = CallerAt("/elsewhere/Caller.goal");

        var none = await _app.goal.list.Find("orders/Foo", caller);
        var addressed = await _app.goal.list.Find("/orders/Foo", caller).Found();

        await Assert.That(none.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(none.Error!.Message).Contains("'/orders/Foo' is the app root's");
        await Assert.That(addressed?.Name).IsEqualTo("Foo");
    }

    // A goal only at the app root is not found by its bare name from a goal in a subfolder; /Foo finds it.
    [Test]
    public async Task ARootGoal_IsNotFoundByItsBareName_FromASubfolder_ItsAddressFindsIt()
    {
        await WritePr(".build/foo.pr", "Foo");
        var caller = CallerAt("/sub/Caller.goal");

        var none = await _app.goal.list.Find("Foo", caller);
        var addressed = await _app.goal.list.Find("/Foo", caller).Found();

        await Assert.That(none.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(none.Error!.Message).Contains("/sub/");
        await Assert.That(addressed?.Name).IsEqualTo("Foo");
    }

    // What was read before never changes the answer: /Foo read first, a bare Foo from a subfolder is still not it.
    [Test]
    public async Task AName_AnswersTheSame_WhateverWasReadBefore()
    {
        await WritePr(".build/foo.pr", "Foo");
        var caller = CallerAt("/sub/Caller.goal");

        var before = await _app.goal.list.Find("Foo", caller);
        await Assert.That(await _app.goal.list.Find("/Foo", caller).Found()).IsNotNull();
        var after = await _app.goal.list.Find("Foo", caller);

        await Assert.That(before.Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That(after.Error?.Key).IsEqualTo("GoalNotFound");
    }

    // A goal no goal called (the CLI's start) names from the app root, its folder.
    [Test]
    public async Task AName_WithNoCaller_IsTheAppRoots()
    {
        await WritePr(".build/foo.pr", "Foo");
        await WritePr("sub/.build/bar.pr", "Bar");

        await Assert.That((await _app.goal.list.Find("Foo").Found())?.Name).IsEqualTo("Foo");
        await Assert.That((await _app.goal.list.Find("Bar")).Error?.Key).IsEqualTo("GoalNotFound");
        await Assert.That((await _app.goal.list.Find("sub/Bar").Found())?.Name).IsEqualTo("Bar");
    }

    [Test]
    public async Task SlashName_IsTheFolderAndTheName_NeverAnyGoalOfThatName()
    {
        // BuildGoal calls BuildGoal/Start: a Start elsewhere is not it, and neither is BuildGoal itself
        var ctx = _app.actor.list.User.Context;
        var caller = new PLangGoal(_app.type.list) { Name = "BuildGoal", Path = global::app.type.item.path.@this.Resolve("/builder/BuildGoal.goal", ctx) };
        _app.goal.list.Add(caller);
        _app.goal.list.Add(new PLangGoal(_app.type.list) { Name = "Start", Path = global::app.type.item.path.@this.Resolve("/other/Start.goal", ctx) });

        var none = await _app.goal.list.Find("BuildGoal/Start", caller).Found();

        await Assert.That(none).IsNull();

        var start = new PLangGoal(_app.type.list) { Name = "Start", Path = global::app.type.item.path.@this.Resolve("/builder/BuildGoal/Start.goal", ctx) };
        _app.goal.list.Add(start);
        await Assert.That(await _app.goal.list.Find("BuildGoal/Start", caller).Found()).IsSameReferenceAs(start);
    }

    [Test]
    public async Task BareName_Resolved_AgainstCallersOwnBuildFolder()
    {
        // .pr at /foo/.build/other.pr — sibling of the caller in /foo/Caller.
        await WritePr("foo/.build/other.pr", "Other");

        var goal = await _app.goal.list.Find("Other", CallerAt("/foo/Caller.goal")).Found();

        await Assert.That(goal).IsNotNull();
        await Assert.That(goal!.Name).IsEqualTo("Other");
    }

    // an app's own /system/ goal is found before the os's of the same name
    [Test]
    public async Task TheAppsSystemGoal_BeatsTheOs()
    {
        await WritePr("system/error/.build/show.pr", "show");

        var goal = await _app.goal.list.Find("/system/error/show").Found();

        await Assert.That(goal?.Path?.ToString()).IsEqualTo("/system/error/show.goal");
        await Assert.That(goal!.Step.Count).IsEqualTo(0);
    }

    // an os goal calling a goal beside it finds the app's own copy first: the os's builder, calling BuildGoal,
    // gets the app's /system/builder/BuildGoal.goal
    [Test]
    public async Task AnOsGoal_CallingAGoalBesideIt_FindsTheAppsCopy()
    {
        await WritePr("system/builder/.build/buildgoal.pr", "BuildGoal");
        var caller = CallerAt(_app.filesystem.os.Absolute + "/system/builder/Build.goal");

        var goal = await _app.goal.list.Find("BuildGoal", caller).Found();

        await Assert.That(goal?.Path?.ToString()).IsEqualTo("/system/builder/BuildGoal.goal");
        await Assert.That(goal!.Step.Count).IsEqualTo(0);
    }

    // a goal in a subfolder is read from the .build beside it
    [Test]
    public async Task ASubfolderGoal_ReadsTheBuildBesideIt()
    {
        await WritePr("sub/.build/inner.pr", "Inner");

        var loaded = await _app.goal.Load("/sub/Inner.goal");

        await loaded.IsSuccess();
        await Assert.That((await loaded.Value() as PLangGoal)?.Name).IsEqualTo("Inner");
        await Assert.That(global::app.type.item.path.file.@this.Resolve("/sub/Inner.goal", _app.actor.list.User.Context).Pr.ToString())
            .IsEqualTo("/sub/.build/inner.pr");
    }

    // a goal's name is a plang name: `call other` is Other.goal, on a case-sensitive disk too
    [Test]
    public async Task ACallNamingAGoalInAnotherCase_FindsIt()
    {
        await WritePr("foo/.build/other.pr", "Other");

        var goal = await _app.goal.list.Find("other", CallerAt("/foo/Caller.goal")).Found();

        await Assert.That(goal?.Name).IsEqualTo("Other");
    }

    // the os's /system/error/Show.goal answers to /system/error/show, the app having none of its own
    [Test]
    public async Task AnOsGoal_NamedInAnotherCase_IsFound()
    {
        var goal = await _app.goal.list.Find("/system/error/show").Found();

        await Assert.That(goal).IsNotNull();
        await Assert.That(goal!.Step.Count).IsEqualTo(3);
    }

    // a .goal with no .pr: the call says it isn't built, not that it isn't there
    [Test]
    public async Task AGoalNotBuilt_AnswersGoalNotBuilt()
    {
        System.IO.File.WriteAllText(System.IO.Path.Combine(_tempDir, "Fresh.goal"), "Fresh\n- write out 1\n");

        var found = await _app.goal.list.Find("Fresh");
        var slot = new global::app.data.@this("", _app.actor.list.User.Context.Text("Fresh"), context: _app.actor.list.User.Context)
            .As<PLangGoal>();
        var selected = await slot.Value();

        await found.IsFailure();
        await Assert.That(found.Error!.Key).IsEqualTo("GoalNotBuilt");
        await Assert.That(found.Error.Message).Contains("run plang build");
        await Assert.That(selected).IsNull();
        await Assert.That(slot.Error?.Key).IsEqualTo("GoalNotBuilt");
    }

    [Test]
    public async Task ChildOfTheCaller_WinsBeforeAnyFile()
    {
        var caller = CallerAt("/foo/Caller.goal");
        var child = new PLangGoal(_app.type.list) { Name = "Helper", Path = caller.Path, Parent = caller };
        caller.Child.Add(child);

        var goal = await _app.goal.list.Find("Helper", caller).Found();

        await Assert.That(goal).IsSameReferenceAs(child);
    }
}
