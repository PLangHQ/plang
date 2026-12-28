namespace PLang.Tests.App.Modules.variable;

/// <summary>A variable is removed from where a set of it lands: a goal's own parameter is the goal's, so removed there it is
/// gone for the rest of the goal, whatever its caller holds by that name.</summary>
public class RemoveInAGoalTests : NeverSetFixture
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AGoalsOwnParameter_Removed_IsNotSet_AndTheCallersStays(bool callerHoldsOne)
    {
        await Goal("Take", "variable.remove(Name=%order%)", "variable.exists(Name=%order%); variable.set(Name=%there%, Value=%!data%)");
        string[] caller = callerHoldsOne ? ["variable.set(Name=%order%, Value=\"the caller's\")"] : [];

        var result = await Run([.. caller, "goal.call(Name=\"Take\", Parameter=[{order: \"mine\"}])"]);

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(await Held("there")).IsEqualTo("false");
        if (callerHoldsOne) await Assert.That(await Held("order")).IsEqualTo("the caller's");
    }

    [Test]
    public async Task ReadAfterItIsRemoved_StopsAsNeverSet()
    {
        await Goal("Read", "variable.remove(Name=%order%)", "output.write(Data=%order%)");
        Listen();

        await Stops(await Run("variable.set(Name=%order%, Value=\"the caller's\")", "goal.call(Name=\"Read\", Parameter=[{order: \"mine\"}])"), "%order%");

        await Assert.That(Output).DoesNotContain("the caller's").And.DoesNotContain("mine");
    }

    // the run goes on after the save, in an app of its own: a parameter that holds null is still there, one removed isn't,
    // and the caller's doesn't show through
    [Test]
    [Arguments("variable.remove(Name=%order%)", "false")]
    [Arguments("variable.set(Name=%order%, Value=null)", "true")]
    public async Task ARunSavedAfterIt_AndResumed_ReadsTheSame(string first, string there)
    {
        await AsOneTest();
        App.Code.Register(new global::PLang.Tests.Shared.TestIdentity { IsBuiltIn = true });
        App.Code.SetDefault<global::app.module.identity.code.IIdentity>("test-identity");
        await Goal("Take", first, "snapshot.save(); variable.set(Name=%snap%, Value=%!data%)",
            "variable.exists(Name=%order%); variable.set(Name=%there%, Value=%!data%)", "file.save(Path=\"/there.txt\", Value=\"%there%\")");
        var file = System.IO.Path.Combine(Dir, "there.txt");

        var ran = await Run("variable.set(Name=%order%, Value=\"the caller's\")", "goal.call(Name=\"Take\", Parameter=[{order: \"mine\"}])");
        await Assert.That(ran.Success).IsTrue().Because(Why(ran));
        await Assert.That(System.IO.File.ReadAllText(file)).IsEqualTo(there);
        System.IO.File.Delete(file);
        var resumed = await (await Goal("Again", "snapshot.resume(Snapshot=%snap%)")).Start(Ctx);

        await Assert.That(resumed.Success).IsTrue().Because(Why(resumed));
        await Assert.That(System.IO.File.ReadAllText(file)).IsEqualTo(there);
    }

    [Test]
    public async Task SetAfterItIsRemoved_IsTheGoalsAgain_AndTheCallersStays()
    {
        await Goal("Again", "variable.remove(Name=%order%)", "variable.set(Name=%order%, Value=\"new\")", "output.write(Data=%order%)");
        Listen();

        var result = await Run("variable.set(Name=%order%, Value=\"the caller's\")", "goal.call(Name=\"Again\", Parameter=[{order: \"mine\"}])");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That(Output).Contains("new");
        await Assert.That(await Held("order")).IsEqualTo("the caller's");
    }
}
