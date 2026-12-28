using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.FileSystem.PermissionTests;

/// The os folder by where the app is: inside the app's own folder (a dev checkout, the app at the repo's root) it is the
/// app's like the rest — the builder writes its .pr files there; anywhere else it is read and run only.
public class OsFolderTests
{
    private static async Task<global::app.data.@this?> Asked(global::app.@this app, string path, Verb verb)
    {
        var context = app.actor.list.User.Context;
        return await context.File(path).Authorize(verb, context);
    }

    // the os folder's built goals, as the builder writes them
    private static string Built(global::app.@this app)
        => System.IO.Path.Combine(app.filesystem.os.Absolute, "system", ".build", "Start.pr");

    [Test]
    public async Task AnAppAtTheCheckoutsRoot_WritesTheOsFoldersBuild()
    {
        var checkout = System.IO.Path.GetDirectoryName(global::PLang.Tests.Parent.Actor.Context.App.filesystem.os.Absolute.TrimEnd('/', '\\'))!;
        await using var app = global::PLang.Tests.Parent.App(checkout).Testing();
        await Assert.That(app.filesystem.os.IsUnder(app.filesystem.root).Value).IsTrue();

        foreach (var verb in new[] { Verb.read, Verb.write, Verb.delete, Verb.execute })
            await (await Asked(app, Built(app), verb)).IsAllowed();
    }

    [Test]
    public async Task AnAppOutsideTheOsFolder_ReadsAndRunsIt_ButWritingIntoItIsRefused()
    {
        var folder = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-os-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            await using var app = global::PLang.Tests.Parent.App(folder).Testing();
            await using var sub = app.actor.list.User.Sub(System.IO.Path.Combine(folder, "sub"));
            foreach (var each in new[] { app, sub })
            {
                await Assert.That(each.filesystem.os.IsUnder(each.filesystem.root).Value).IsFalse();
                await (await Asked(each, Built(each), Verb.read)).IsAllowed();
                await (await Asked(each, Built(each), Verb.execute)).IsAllowed();
                foreach (var verb in new[] { Verb.write, Verb.delete })
                {
                    var refused = await Asked(each, Built(each), verb);
                    await Assert.That(refused?.Error?.Key).IsEqualTo("PermissionDenied");
                    await Assert.That(((global::app.error.PermissionDenied)refused!.Error!).Verb).IsEqualTo(verb);
                }
            }
        }
        finally { System.IO.Directory.Delete(folder, true); }
    }
}
