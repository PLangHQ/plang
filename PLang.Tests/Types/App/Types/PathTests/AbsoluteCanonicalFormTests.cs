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

    // what a path covers, as a permission on it covers it: a file never covers a url of the same name
    [Test] public async Task APathOnAFile_DoesNotCover_AUrl()
    {
        var (_, context) = MakeApp();
        var path = FilePath.Resolve("/home/data.json", context);

        await Assert.That(path.Covers(context.Url("https://api.example.com/data.json"))).IsFalse();
    }

    [Test] public async Task AGlobOnAHost_CoversAUrlUnderIt()
    {
        var (_, context) = MakeApp();

        await Assert.That(context.Url("https://api.example.com/*").Covers(context.Url("https://api.example.com/users"))).IsTrue();
    }
}
