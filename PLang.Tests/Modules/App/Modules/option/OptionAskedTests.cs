using PLang.Tests.App.Modules.permission;
using Make = global::PLang.Tests.Shared.Make;

namespace PLang.Tests.App.Modules.option;

/// <summary>An option whose read asks the person: the question is no failed read, so it goes out, and the answer lets the
/// step go on.</summary>
public class OptionAskedTests : GateFixture
{
    [Test]
    public async Task AnOptionNamingAFileThePersonIsAskedAbout_GoesOnWithTheAnswer()
    {
        Typed("y");

        var (result, content) = await Reads(_sub, At("app", "secret.txt"));

        await Assert.That(result.Success).IsTrue().Because(result.Error?.Message ?? "");
        await Assert.That(content).IsEqualTo(Held);
        await Assert.That(Shown).IsNotEqualTo("").Because("the person was asked");
    }

    // the arguments are in a file outside the app, read as the step starts: the file is asked about, then the program
    [Test]
    [Arguments("y", "y", true)]
    [Arguments("y", "n", false)]
    [Arguments("n", "y", false)]
    public async Task AProgramsArgumentsInAFileThePersonIsAskedAbout_GoOnWithTheAnswer(string file, string program, bool runs)
    {
        Typed(file, program);
        var ran = At("app", "sub", "ran.txt");
        System.IO.File.WriteAllText(At("app", "arguments.json"), System.Text.Json.JsonSerializer.Serialize(new[] { "-c", $"echo ran > {ran}" }));
        await User(_sub).Variable.Set("arguments", new global::app.type.item.file.@this(Place(_sub, At("app", "arguments.json")), User(_sub)));

        var result = await Does(_sub, Make.Action(User(_sub), "terminal", "start", ("App", "//bin/sh"), ("Parameter", "%arguments%")));

        await Assert.That(System.IO.File.Exists(ran)).IsEqualTo(runs).Because(result.Error?.Message ?? Shown);
        await Assert.That(result.Error?.Key).IsEqualTo(runs ? null : "PermissionDenied");
        await Assert.That(Shown).Contains("arguments.json");
        await Assert.That(Shown.Contains("execute")).IsEqualTo(file == "y").Because("arguments nobody may read are no reason to ask about the program");
    }

    // A clean start takes no environment setting, whatever the step's own Environment holds: one an os goal writes as null
    // starts unasked, one in a variable is the caller's and is asked about
    [Test]
    [Arguments(null, false)]
    [Arguments("%n%", true)]
    public async Task AnOsGoalsCleanStart_WithAnEmptyEnvironment_TakesNoneFromTheSetting(string? environment, bool isAsked)
    {
        Typed("y");
        var user = User(_sub);
        await user.Variable.Set("n", null);
        var start = _sub.Module("terminal")["start"]!;
        user.Setting.Set($"{start.Address}.environment", new Dictionary<string, object?> { ["FROM"] = "setting" });
        var ran = At("app", "sub", "ran.txt");
        object given = environment ?? (object)new global::app.data.@this("Environment", null, start.Property["Environment"]!.Type, context: user);
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_sub, Make.Goal(user, "Run", "/system/permission/Run.goal",
            Make.Step("run it", Make.Action(user, "terminal", "start", ("App", "//bin/sh"),
                ("Parameter", new List<object?> { "-c", $"echo \"from=[$FROM]\" > {ran}" }), ("Clean", true), ("Environment", given)))));

        var result = await goal.Start(user);

        await Assert.That(result.Error?.Key).IsNull().Because(result.Error?.Message ?? "");
        await Assert.That(System.IO.File.ReadAllText(ran).Trim()).IsEqualTo("from=[]");
        await Assert.That(Shown.Contains("execute")).IsEqualTo(isAsked);
    }

    // An os goal's start is unasked when it writes what runs itself; its empty Input then takes none of the actor's setting
    [Test]
    public async Task AnOsGoalsStart_WithAnEmptyInput_TakesNoneFromTheSetting()
    {
        Typed("n");
        var user = User(_sub);
        await user.Variable.Set("n", null);
        user.Setting.Set($"{_sub.Module("terminal")["start"]!.Address}.input", "from-setting");
        var ran = At("app", "sub", "ran.txt");
        var goal = await global::PLang.Tests.Shared.RealGoalLoad.ViaChannel(_sub, Make.Goal(user, "Run", "/system/permission/Run.goal",
            Make.Step("run it", Make.Action(user, "terminal", "start", ("App", "//bin/sh"),
                ("Parameter", new List<object?> { "-c", $"echo \"read=[$(cat)]\" > {ran}" }), ("Input", "%n%")))));

        var result = await goal.Start(user);

        await Assert.That(result.Error?.Key).IsNull().Because(result.Error?.Message ?? "");
        await Assert.That(System.IO.File.ReadAllText(ran).Trim()).IsEqualTo("read=[]");
        await Assert.That(Shown).DoesNotContain("execute");
    }

    [Test]
    public async Task AnOptionNamingAFileTheAnswerIsntThereFor_Waits()
    {
        var (result, after) = await Waiting(Read(_root, At("outside.txt")));

        await Assert.That(after).IsFalse();
        await Assert.That(result.Exits).IsTrue().Because(result.Error?.Message ?? "it went on");
    }
}
