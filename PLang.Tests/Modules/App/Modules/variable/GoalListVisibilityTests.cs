namespace PLang.Tests.App.Modules.variable;

/// <summary>
/// The goal listing's <c>visibility</c>, a list of a choice, set by a program (166): it is read back as the choice it
/// names, a word that is none is refused naming the words it may be, and the goals listed are those it asks for.
/// </summary>
public class GoalListVisibilityTests : schema.SchemaFixture
{
    private const string Setting = "!app.goal.list.setting";

    private static string Set(string word) => $"variable.set(Name=%{Setting}.visibility%, Value=[\"{word}\"])";

    private static string Written(string path) => $"variable.set(Name=%written%, Value=\"<%{path}%>\")";

    // the setting written out, its first row, and the whole setting
    private static readonly string[] Reads = [Setting + ".visibility", Setting + ".visibility[0]", Setting];

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetToPrivate_ReadsAsPrivate(bool inASubApp)
    {
        if (inASubApp) Another();
        await Succeeds(Set("private"));

        foreach (var path in Reads)
        {
            await Succeeds(Written(path));
            await Assert.That(await Text("written")).Contains("Private").Because(path);
        }
        await Assert.That(await Text(Setting + ".visibility[0]")).IsEqualTo("Private");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetToAWordThatIsNoVisibility_IsRefused_NamingTheWordsItMayBe(bool inASubApp)
    {
        if (inASubApp) Another();

        var set = await Run(Set("secret"));

        // at the set, or at each read of it
        var refused = set.Success ? new List<global::app.data.@this>() : [set];
        if (set.Success)
            foreach (var path in Reads) refused.Add(await Run(Written(path)));
        foreach (var result in refused)
        {
            await Assert.That(result.Success).IsFalse().Because("\"secret\" is no visibility");
            await Assert.That(result.Error!.Key).IsNotEqualTo("ServiceError").Because(result.Error.Message);
            await Assert.That(result.Error.Message.ToLowerInvariant()).Contains("public");
            await Assert.That(result.Error.Message.ToLowerInvariant()).Contains("private");
        }
    }

    [Test]
    public async Task TheGoalsListed_WithItSet_AreThoseItAsksFor()
    {
        var file = global::PLang.Tests.Shared.Make.Goal(Ctx, "Front", "/front.goal");
        file.Child.Add(global::PLang.Tests.Shared.Make.Goal(Ctx, "Hidden", "/front.goal"));
        App.goal.list.Add(await RealGoalLoad.ViaChannel(App, file));

        // os off: only this app's goals
        await Succeeds(Set("private"), $"variable.set(Name=%{Setting}.os%, Value=false)",
            "variable.set(Name=%goals%, Value=%!app.goal.list.all%)");

        await Assert.That(await Text("goals.count")).IsEqualTo("1");
        await Assert.That(await Text("goals[0].name")).IsEqualTo("Hidden");
    }
}
