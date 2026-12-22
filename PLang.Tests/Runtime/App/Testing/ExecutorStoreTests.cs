namespace PLang.Tests.App.Tester;

/// <summary>
/// Where the command line's root keeps its stores: <c>plang/.data/root/.data</c> in the user's app data folder, there yet or not;
/// with no such folder the run is refused, and nothing is written. Each test sets the process's environment, so it runs
/// alone.
/// </summary>
[NotInParallel, RunOn(TUnit.Core.Enums.OS.Linux)]
public class ExecutorStoreTests
{
    private string _dir = null!;
    private string? _home, _data;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_executor_store_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(Start);
        (_home, _data) = (Environment.GetEnvironmentVariable("HOME"), Environment.GetEnvironmentVariable("XDG_DATA_HOME"));
    }

    [After(Test)]
    public void Cleanup()
    {
        Environment.SetEnvironmentVariable("HOME", _home);
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", _data);
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // the folder the line starts in
    private string Start => System.IO.Path.Combine(_dir, "start");

    // what a relative path would have made: a folder of this name where the process runs
    private static string Relative(string name) => System.IO.Path.Combine(Environment.CurrentDirectory, name);

    [Test]
    public async Task AnAppDataFolderNotThereYet_HoldsTheRootsStores()
    {
        var data = System.IO.Path.Combine(_dir, "home", ".local", "share");
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", data);

        await new global::PLang.Executor(Start).Start([]);

        var stores = System.IO.Path.Combine(data, "plang", ".data", "root", ".data", "setting");
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(stores, "data.sqlite"))).IsTrue();
        await Assert.That(System.IO.File.GetUnixFileMode(stores)).IsEqualTo(
            System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute);
        await Assert.That(System.IO.Directory.Exists(System.IO.Path.Combine(Start, "plang"))).IsFalse();
        await Assert.That(System.IO.Directory.Exists(Relative("plang"))).IsFalse();
    }

    // a line started in a project under a folder of the stores' name: refused, naming what to rename
    [Test]
    public async Task ALineStartedUnderAFolderNamedData_IsRefused_NamingIt()
    {
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", System.IO.Path.Combine(_dir, "data"));
        var project = System.IO.Path.Combine(Start, ".data", "project");
        System.IO.Directory.CreateDirectory(project);

        var result = await new global::PLang.Executor(project).Start([]);

        await Assert.That(result.Error?.Key).IsEqualTo("OutsideItsMaker");
        await Assert.That(result.Error!.Message).Contains("a folder named .data");
        await Assert.That(System.IO.Directory.EnumerateFileSystemEntries(project).Any()).IsFalse();
    }

    [Test]
    public async Task NoWholePathForTheAppDataFolder_RefusesTheRun_AndWritesNothing()
    {
        var home = "nowhere_" + Guid.NewGuid().ToString("N")[..8];
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", null);
        Environment.SetEnvironmentVariable("HOME", home);

        var refused = await Assert.That(async () => { await new global::PLang.Executor(Start).Start([]); })
            .Throws<global::app.error.AppException>();

        await Assert.That(refused!.Error.Key).IsEqualTo("NoAppDataFolder");
        await Assert.That(System.IO.Directory.EnumerateFileSystemEntries(Start).Any()).IsFalse();
        await Assert.That(System.IO.Directory.Exists(Relative(home))).IsFalse();
    }
}
