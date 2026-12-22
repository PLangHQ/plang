using Verb = global::app.type.item.path.verb;
using Path = global::app.type.item.path.@this;
using Default = global::app.module.permission.code.Default;

namespace PLang.Tests.App.Modules.permission;

/// <summary>
/// What a person is asked about is what is judged, signed and kept: a URL is asked for in its one form, the address a
/// request goes to, however the app typed it. A place in an app's stores is asked for by no check.
/// </summary>
public class UrlRequestTests
{
    private string _dir = null!;

    [Before(Test)]
    public void Setup()
    {
        _dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_urlrequest_" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_dir, "app", "sub"));
    }

    [After(Test)]
    public void Cleanup()
    {
        try { System.IO.Directory.Delete(_dir, true); } catch { /* best effort */ }
    }

    // the root's user, who answers "a" (always) to the first question; what they are shown comes back
    private static MemoryStream Always(global::app.@this root)
    {
        var channels = root.actor.list.System.Channel;
        channels.Register(new global::app.channel.type.stream.@this(channels, "input",
            new MemoryStream(System.Text.Encoding.UTF8.GetBytes("a\n")),
            global::app.channel.ChannelDirection.Input, ownsStream: true) { Mime = "text/plain" });
        var shown = new MemoryStream();
        channels.Register(new global::app.channel.type.stream.@this(channels, global::app.channel.list.@this.Output, shown,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
        return shown;
    }

    private static string Text(MemoryStream shown) => System.Text.Encoding.UTF8.GetString(shown.ToArray());

    // a check of place for read, as the gate and a step's own `check permission` both run it, with no action around it, so
    // no event requests on its refusal
    private static async Task<global::app.data.@this> Checked(Path place, global::app.actor.context.@this context)
        => await new Default().Check(new global::app.module.permission.check(context)
        {
            Path = context.Ok(place),
            Verb = context.Ok(new global::app.type.item.choice.@this<Verb>(Verb.read, context.App.type.list[typeof(global::app.type.item.choice.@this<Verb>)])),
        });

    // `request permission for %!error%`, the refusal as the check answered it
    private static async Task<global::app.data.@this> Requested(global::app.data.@this refused, global::app.actor.context.@this context)
    {
        var request = new global::app.module.permission.request(context)
        {
            Error = new global::app.data.@this<global::app.error.@this>("error", refused.Error!, context: context),
        };
        return await new global::app.goal.step.action.composed.@this(request, context).Start(context);
    }

    // The question, the refusal's path and the kept row all say the address a request goes to: nothing before an @, a
    // look-alike host as it is, the path with its .. worked out.
    [Test]
    [Arguments("https://trusted.com@evil.com/x", "https://evil.com/x", "trusted.com")]
    [Arguments("https://me:secret@evil.com/x", "https://evil.com/x", "secret")]
    [Arguments("https://\u0430pple.com/x", "https://xn--pple-43d.com/x", "\u0430pple")]
    [Arguments("https://good.com/docs/../a", "https://good.com/a", "docs")]
    [Arguments("https://[::1]/x", "https://[::1]/x", "//::1")]
    public async Task AUrl_IsAskedForAndKept_AsTheAddressARequestGoesTo(string typed, string address, string hidden)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var shown = Always(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        var refused = await Checked(Path.Resolve(typed, run), run);
        await Assert.That(((global::app.error.PermissionDenied)refused.Error!).Path!.ToString()).IsEqualTo(address);
        await (await Requested(refused, run)).IsSuccess();

        await Assert.That(Text(shown)).Contains(address);
        await Assert.That(Text(shown)).DoesNotContain(hidden);
        var row = (await (await sub.store.GetAll<Path>(Default.Exact)).Value())!.Items(run).Single();
        await Assert.That((await row.Value())!.ToString()).IsEqualTo(address);
        // the gate, handed the URL as typed, finds it
        await (await Path.Resolve(typed, run).Authorize(Verb.read, run)).IsSuccess();
    }

    // One address typed two ways is one place: an "always" for one holds for the other.
    [Test]
    [Arguments("https://A.com/x", "https://a.com/x")]
    [Arguments("https://a.com/x?b=2&a=1#part", "https://a.com/x?b=2&a=1#part")]
    [Arguments("https://a.com/x?b=2&a=1#part", "https://a.com:443/x?a=1&b=2")]
    public async Task AnAlways_HoldsForTheSameAddress_HoweverItIsTyped(string typed, string again)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        Always(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);

        await (await Requested(await Checked(Path.Resolve(typed, run), run), run)).IsSuccess();

        await (await Checked(Path.Resolve(again, run), run)).IsSuccess();
        await Assert.That(Path.Resolve(typed, run).ToString()).IsEqualTo(typed).Because("a URL prints as it was written");
    }

    // The address read back as a URL is the same address: the app that gives it reads it again.
    [Test]
    [Arguments("https://a.com/x?b=2&a=1&b=1")]
    [Arguments("http://a.com:8080/x")]
    [Arguments("https://\u0430pple.com/x")]
    [Arguments("https://a.com/%2A/x%3Fy")]
    [Arguments("https://a.com/x/")]
    [Arguments("https://A.com")]
    [Arguments("https://[::1]/x")]
    [Arguments("https://[0:0:0:0:0:0:0:1]/x")]
    [Arguments("http://[::1]:8080/x")]
    [Arguments("https://[fe80::1%25eth0]/x")]
    public async Task AUrlsAddress_ReadAgain_IsTheSame(string typed)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = root.actor.list.System.Context;
        var address = Path.Resolve(typed, context).Absolute;

        await Assert.That(Path.Resolve(address, context).Absolute).IsEqualTo(address);
    }

    // Two URLs are two places when they differ in case, or in the interface an IPv6 address is reached through. (The case
    // of the path is told apart on Linux whichever comparison is read: only on Windows do files compare in any case.)
    [Test]
    [Arguments("https://a.com/Secret", "https://a.com/secret")]
    [Arguments("https://[fe80::1%25eth0]/x", "https://[fe80::1%25eth1]/x")]
    [Arguments("https://[fe80::1%25eth0]/x", "https://[fe80::1%25ETH0]/x")]
    [Arguments("https://[fe80::1%25eth0]/x", "https://[fe80::1]/x")]
    public async Task TwoUrls_ThatDifferInCaseOrInterface_AreTwoPlaces(string one, string other)
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        var context = root.actor.list.System.Context;

        await Assert.That(Path.Resolve(one, context).Equals(Path.Resolve(other, context))).IsFalse();
        await Assert.That(Path.Resolve(one, context).Covers(Path.Resolve(other, context))).IsFalse();
    }

    // A step's own check on a place in an app's stores is refused as the gate refuses it, and nobody is asked for it.
    [Test]
    public async Task ACheckOfAStore_IsStoreDenied_AndAsksNobody()
    {
        await using var root = global::PLang.Tests.Root.App(System.IO.Path.Combine(_dir, "app"));
        await using var sub = root.actor.list.User.Sub(System.IO.Path.Combine(_dir, "app", "sub"));
        var shown = Always(root);
        using var run = new global::app.actor.context.@this(sub, sub.actor.list.System);
        var store = new global::app.type.item.path.file.@this(
            System.IO.Path.Combine(_dir, "app", "sub", ".data", "setting", "data.sqlite"), sub.type.list["path"].Kinded("file")).Relative(run);

        var refused = await Checked(store, run);
        await Assert.That(refused.Error).IsTypeOf<global::app.error.StoreDenied>();
        await Assert.That((await Requested(refused, run)).Error?.Key).IsEqualTo("PermissionDenied");

        await Assert.That(Text(shown)).IsEmpty();
        await Assert.That(run.Given.Items).IsEmpty();
    }
}
