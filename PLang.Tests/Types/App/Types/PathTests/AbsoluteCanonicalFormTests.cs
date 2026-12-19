using TUnit.Core;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using FilePath = global::app.type.item.path.file.@this;
using HttpPath = global::app.type.item.path.http.@this;
using Verb = global::app.type.item.path.verb;

namespace PLang.Tests.App.Types.PathTests;

/// <summary>
/// <C>Path.Absolute</c> canonical form. One test per HttpPath rule.
/// </summary>
public class AbsoluteCanonicalFormTests
{
    private static (global::app.@this app, global::app.actor.context.@this context) MakeApp()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-abs-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        var app = global::PLang.Tests.Parent.App(dir).Testing();
        return (app, app.actor.list.User.Context);
    }

    [Test] public async Task FilePath_Absolute_Unchanged_OsNormalized()
    {
        var (_, context) = MakeApp();
        var p = FilePath.Resolve("/home/x/../y/z.txt", context);
        // OS-normalized: the .. segment is collapsed.
        await Assert.That(p.Absolute).DoesNotContain("..");
        await Assert.That(p.Absolute).Contains("z.txt");
    }

    [Test] public async Task HttpPath_Absolute_LowercasesSchemeAndHost()
    {
        var (_, context) = MakeApp();
        var p = context.Url("HTTP://Example.COM/Foo");
        await Assert.That(p.Absolute).IsEqualTo("http://example.com/Foo");
    }

    [Test] public async Task HttpPath_Absolute_StripsDefaultHttpsPort()
    {
        var (_, context) = MakeApp();
        var p = context.Url("https://example.com:443/foo");
        await Assert.That(p.Absolute).IsEqualTo("https://example.com/foo");
    }

    [Test] public async Task HttpPath_Absolute_StripsDefaultHttpPort()
    {
        var (_, context) = MakeApp();
        var p = context.Url("http://example.com:80/foo");
        await Assert.That(p.Absolute).IsEqualTo("http://example.com/foo");
    }

    [Test] public async Task HttpPath_Absolute_KeepsNonDefaultPort()
    {
        var (_, context) = MakeApp();
        var p = context.Url("https://example.com:8443/foo");
        await Assert.That(p.Absolute).IsEqualTo("https://example.com:8443/foo");
    }

    [Test] public async Task HttpPath_Absolute_NormalizesPathSegments()
    {
        var (_, context) = MakeApp();
        var p = context.Url("https://example.com/a/../b");
        await Assert.That(p.Absolute).IsEqualTo("https://example.com/b");
    }

    [Test] public async Task HttpPath_Absolute_RootWithAndWithoutTrailingSlash_AreEqual()
    {
        var (_, context) = MakeApp();
        var withSlash = context.Url("https://example.com/");
        var withoutSlash = context.Url("https://example.com");
        await Assert.That(withSlash.Absolute).IsEqualTo(withoutSlash.Absolute);
        await Assert.That(withSlash.Absolute).IsEqualTo("https://example.com/");
    }

    [Test] public async Task HttpPath_Absolute_SortsQueryParameters_ByKey()
    {
        var (_, context) = MakeApp();
        var p = context.Url("https://example.com/?b=2&a=1");
        await Assert.That(p.Absolute).IsEqualTo("https://example.com/?a=1&b=2");
    }

    [Test] public async Task HttpPath_Absolute_StripsFragment()
    {
        var (_, context) = MakeApp();
        var p = context.Url("https://example.com/foo#bar");
        await Assert.That(p.Absolute).IsEqualTo("https://example.com/foo");
    }

    // an access for the app's own identity on path, every verb
    private static async Task<(global::app.module.access.type.access.@this access, global::app.module.identity.Identity identity)> Access(
        global::app.actor.context.@this context, global::app.type.item.path.@this path)
    {
        var identity = (global::app.module.identity.Identity)(await (await context.App.actor.list.System.Identity(context)).Value())!;
        var verbs = new System.Collections.Generic.HashSet<global::app.type.item.path.verb>(System.Enum.GetValues<global::app.type.item.path.verb>());
        return (global::app.module.access.type.access.@this.Of(identity, path, verbs, false, context), identity);
    }

    [Test] public async Task Access_OnAFile_DoesNotCover_AUrl()
    {
        var (_, context) = MakeApp();
        var (access, identity) = await Access(context, FilePath.Resolve("/home/data.json", context));

        await Assert.That(await access.Allows(identity, context.Url("https://api.example.com/data.json"), global::app.type.item.path.verb.read, context)).IsFalse();
    }

    [Test] public async Task Access_GlobOnAHost_CoversAUrlUnderIt()
    {
        var (_, context) = MakeApp();
        var (access, identity) = await Access(context, context.Url("https://api.example.com/*"));

        await Assert.That(await access.Allows(identity, context.Url("https://api.example.com/users"), global::app.type.item.path.verb.read, context)).IsTrue();
    }
}
