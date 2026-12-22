using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using FilePath = global::app.type.item.path.file.@this;

namespace PLang.Tests.App.Types.PathTests;

/// <summary>
/// A file path written in plang's form: "//" is the root of the filesystem, "/" the root of the app. A place outside
/// the app is written //x — never the OS's bare string, which plang reads as under the app's root — and a place in
/// the app /x; either reads back as the same place.
/// </summary>
public class RelativeFormTests
{
    private static (global::app.@this app, global::app.actor.context.@this context) MakeApp()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-rel-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        var app = global::PLang.Tests.Parent.App(dir).Testing();
        return (app, app.actor.list.User.Context);
    }

    [Test] public async Task AnOutsidePlace_IsWrittenFromTheFilesystemsRoot()
    {
        var (app, context) = MakeApp();
        // an OS place handed in as its bare string, and one typed in plang's own form
        var bare = new FilePath("/etc/hostname", app.type.list["path"].Kinded("file"));
        await Assert.That(bare.Relative(context).ToString()).IsEqualTo("//etc/hostname");
        await Assert.That(FilePath.Resolve("//etc/hostname", context).Relative(context).ToString()).IsEqualTo("//etc/hostname");
    }

    [Test] public async Task APlaceInTheApp_IsWrittenFromTheAppsRoot()
    {
        var (app, context) = MakeApp();
        var inside = new FilePath(System.IO.Path.Combine(app.filesystem.root.Absolute, "own", "x.txt"), app.type.list["path"].Kinded("file"));
        await Assert.That(inside.Relative(context).ToString()).IsEqualTo("/own/x.txt");
        await Assert.That(new FilePath(app.filesystem.root.Absolute, app.type.list["path"].Kinded("file")).Relative(context).ToString()).IsEqualTo("/");
    }

    // a path typed from its goal's folder is born from the app's root (decision 124): its text is fixed there, and is
    // what it writes wherever it goes
    [Test] public async Task APathTypedInAGoalsFolder_IsBornFromTheAppsRoot()
    {
        var (app, context) = MakeApp();
        var goal = new global::app.goal.@this(app.type.list)
        {
            Name = "Probe",
            Path = FilePath.Resolve(System.IO.Path.Combine(app.filesystem.root.Absolute, "goals", "probe.goal"), context),
        };
        await using (var inGoal = context.call.Push(goal, await context.call.Setting()))
        {
            var typed = FilePath.Resolve("own/x.txt", context);
            await Assert.That(typed.ToString()).IsEqualTo("/goals/own/x.txt");
            await Assert.That(typed.Absolute).IsEqualTo(System.IO.Path.Combine(app.filesystem.root.Absolute, "goals", "own", "x.txt"));
        }
        // read back outside the goal, its text still names the same place
        await Assert.That(FilePath.Resolve("/goals/own/x.txt", context).Absolute)
            .IsEqualTo(System.IO.Path.Combine(app.filesystem.root.Absolute, "goals", "own", "x.txt"));
    }

    // "//" is the filesystem's root (decision 123): a typed //x is the OS place /x, written //x
    [Test, ExcludeOn(TUnit.Core.Enums.OS.Windows)] public async Task ATypedOsPlace_IsThePlace_WrittenAsTyped()
    {
        var (_, context) = MakeApp();
        var typed = FilePath.Resolve("//etc/hostname", context);
        await Assert.That(typed.Absolute).IsEqualTo("/etc/hostname");
        await Assert.That(typed.ToString()).IsEqualTo("//etc/hostname");
    }

    // where the gate finds a path is written in plang's form, and reads back as the same place
    [Test] public async Task ALanding_WritesItsPlangForm_AndReadsBackAsTheSamePlace()
    {
        var (app, context) = MakeApp();
        foreach (var typed in new[] { "//etc/hostname", "/own/x.txt", "own/x.txt", "/.data/data.sqlite" })
        {
            var landing = FilePath.Resolve(typed, context).Location(context.Filesystem)!;
            var back = FilePath.Resolve(landing.ToString(), context);
            await Assert.That(landing.ToString()).StartsWith("/");
            await Assert.That(back.Equals(landing)).IsTrue();
        }
    }
}
