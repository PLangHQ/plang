using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.FileSystem.PermissionTests;

/// The stores' folder (.data) is plang's stores', not the app's own: a step's file verb there, with no access held, is
/// PermissionDenied, however the path names it (exactly, through .., in another case, through a link). plang's own
/// stores still open their files there.
public class StoresTests
{
    private string _root = null!;

    [Before(Test)]
    public void Setup()
        => _root = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-stores-" + System.Guid.NewGuid().ToString("N")[..8])).FullName;

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_root, true); } catch (System.IO.IOException) { }
    }

    private static async Task<global::app.data.@this?> Asked(global::app.@this app, string path, Verb verb)
    {
        var context = app.actor.list.User.Context;
        return await context.File(path).Authorize(verb, context);
    }

    private static async Task Refused(global::app.data.@this? asked)
        => await Assert.That(asked?.Error?.Key).IsEqualTo("PermissionDenied");

    [Test]
    public async Task AStoresPlace_WithNoAccess_IsRefused_HoweverItIsNamed()
    {
        await using var app = global::PLang.Tests.Root.App(_root);
        // plang's own store opens its file in the stores' folder
        await (await app.store.Set("t", "k", new global::app.data.@this("k", "v", context: app.actor.list.System.Context))).IsSuccess();
        await Assert.That(System.IO.File.Exists(System.IO.Path.Combine(_root, ".data", "data.sqlite"))).IsTrue();
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_root, "x"));

        foreach (var verb in new[] { Verb.read, Verb.write, Verb.delete })
        {
            await Refused(await Asked(app, "/.data/data.sqlite", verb));
            await Refused(await Asked(app, "/x/../.data/data.sqlite", verb));
            await Refused(await Asked(app, "/.DATA/data.sqlite", verb));
        }
        await Refused(await Asked(app, "/.data", Verb.read));
    }

    [Test]
    public async Task AStoresPlace_ThroughALink_IsRefused()
    {
        await using var app = global::PLang.Tests.Root.App(_root);
        await (await app.store.Set("t", "k", new global::app.data.@this("k", "v", context: app.actor.list.System.Context))).IsSuccess();
        System.IO.Directory.CreateSymbolicLink(System.IO.Path.Combine(_root, "into"), System.IO.Path.Combine(_root, ".data"));

        await Refused(await Asked(app, "/into/data.sqlite", Verb.read));
        await Refused(await Asked(app, "/into/data.sqlite", Verb.write));
    }
}
