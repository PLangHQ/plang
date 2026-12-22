using global::PLang;

namespace PLang.Tests.App.Tester;

/// <summary>
/// A command line plang can't read is refused, the argument named — never answered quietly with what it may have
/// meant: a second goal, a setting written as a goal, a mode word given a value it would drop, a mode turned off
/// while its settings turn it on, one property written twice, in any case.
/// </summary>
public class StartRefusalTests
{
    private string _root = null!;

    [Before(Test)]
    public void Setup()
    {
        _root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-startrefusal-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(_root);
    }

    [After(Test)]
    public void Teardown()
    {
        if (System.IO.Directory.Exists(_root)) System.IO.Directory.Delete(_root, true);
    }

    private async Task Refused(string[] line, string names)
    {
        var (app, error) = await global::PLang.Tests.Line.App(_root, line);
        if (app != null) await app.DisposeAsync();
        await Assert.That(error).IsNotNull().Because($"plang {string.Join(" ", line)} was read without a word");
        await Assert.That(error!.Error!.Message).Contains(names);
    }

    [Test] public async Task ASecondGoal_IsRefused()
        => await Refused(["Start", "Other"], "Other");

    [Test] public async Task ASettingWrittenAsAGoal_IsRefused()
        => await Refused(["test.setting.timeout"], "--test.setting.timeout");

    [Test] public async Task AModeWordGivenAValue_IsRefused()
        => await Refused(["--test=module/x"], "--test=module/x");

    // a path that holds settings takes no value of its own: the refusal names where its settings are, and which it has
    [Test]
    [Arguments("--debug=Start", "'--debug=Start' can't be written: debug holds settings, write one of them: --debug.setting.<option>=… (")]
    [Arguments("--app.debug=5", "'--app.debug=5' can't be written: debug holds settings, write one of them: --debug.setting.<option>=… (")]
    public async Task AValueOnAPathThatHoldsSettings_NamesItsSettings(string word, string names)
    {
        await Refused([word], names);
        await Refused([word], "goal");
    }

    // one property written twice is refused, in any case: neither write is dropped quietly
    [Test]
    [Arguments("--test.list=a", "--test.list=b", "'--test.list' is written twice: write it once")]
    [Arguments("--test.setting.timeout=5s", "--Test.Setting.Timeout=6s", "'--Test.Setting.Timeout' is written twice")]
    [Arguments("name=a", "name=b", "'name' is written twice")]
    [Arguments("name=a", "Name=b", "'Name' is written twice")]
    public async Task OnePropertyWrittenTwice_IsRefused(string first, string second, string names)
        => await Refused([first, second], names);

    // what reads still reads: a goal and a folder to test, a path that starts with a dot
    [Test]
    [Arguments("Start name=a")]
    [Arguments("--test.list=./module")]
    [Arguments("sub/Run.goal")]
    [Arguments("--debug=false")]
    public async Task ALineItReads_IsNotRefused(string line)
    {
        var (app, error) = await global::PLang.Tests.Line.App(_root, line.Split(' '));
        await Assert.That(error).IsNull().Because(error?.Error?.Message ?? "");
        if (app != null) await app.DisposeAsync();
    }

}
