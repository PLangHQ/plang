using System.Text.Json;
using HttpPath = global::app.type.item.path.http.@this;
using AppEngine = global::app.@this;
using Ctx = global::app.actor.context.@this;
using PermVerb = global::app.type.item.path.verb;
using PLang.Tests.App.Types.PathTests.Contract;

namespace PLang.Tests.App.Types.PathTests.Http;

/// <summary>
/// <c>HttpPath</c> handles 3xx manually: each hop builds a fresh
/// <see cref="HttpPath"/>, runs it through <c>path.Authorize</c>
/// (own consent prompt for the new URL), and signs with the destination's
/// URL. These tests pin:
///   – a 302 to an unauthorized host is gated, not auto-followed;
///   – a 302 to an authorized host is followed and returns that host's body;
///   – a redirect to an unsupported scheme is rejected;
///   – the hop cap fires on a redirect loop;
///   – the X-Signature on the redirect hop is fresh for the destination URL
///     (not the original signed-for-origin one).
/// </summary>
public class HttpPathRedirectTests
{
    private static (AppEngine app, Ctx context) MakeApp()
    {
        var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
            "plang-http-redirect-" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(dir);
        var app = global::PLang.Tests.Parent.App(dir);
        (app).TestSigning();
        return (app, app.actor.list.User.Context);
    }

    private static async Task Grant(Ctx context, string url)
    {
        await context.App.Give(context.Url(url));
    }

    [Test]
    public async Task Redirect_ToUnauthorizedHost_DeniedByGate_NotFollowed()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();

        // Seed the "IMDS secret" directly into the server store — bypasses
        // the PLang gate, so the actor never holds a grant for this URL.
        var secret = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes("imds-secret"));

        // Origin 302s to the secret. Only the origin is granted; the
        // redirect target must hit the gate and get denied by the canned 'n'.
        var origin = server.MapRedirect(302, secret);
        await Grant(context, origin);
        context.Actor!.Channel.Register(new CannedAnswerChannel(context.Actor!.Channel, "n"));

        var result = await context.Url(origin).Touch(context);

        await result.IsFailure();
        // The deny comes from PermissionDenied on the redirect target —
        // not from the origin (which was granted).
        await Assert.That(result.Error!.Key).IsEqualTo("PermissionDenied");
        // Bonus: the secret bytes never came back.
        await Assert.That((await result.Value())?.ToString()).IsNotEqualTo("imds-secret");
    }

    [Test]
    public async Task Redirect_ToAuthorizedHost_FollowsAndReturnsTargetBody()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();

        var target = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes("target-body"));

        var origin = server.MapRedirect(302, target);
        await Grant(context, origin);
        await Grant(context, target);

        var result = await context.Url(origin).Touch(context);

        await result.IsSuccess();
        await Assert.That((await result.Value())?.ToString()).IsEqualTo("target-body");
    }

    // whether something is there, and what, is asked where the address leads, as a read is, and with a HEAD all the way
    [Test]
    [Arguments(302)]
    [Arguments(303)]
    public async Task Redirect_IsFollowed_WhenAskedWhatIsThere(int status)
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();
        var target = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes("target-body"));
        var origin = server.MapRedirect(status, target);
        var nowhere = server.MapRedirect(status, server.NewResourceUrl());
        await context.App.Give(context.Url(server.BaseAddress + "**"));

        var there = await context.Url(origin).Exists(context);
        await there.IsSuccess();
        await Assert.That((await there.Value())!.Value).IsTrue();
        await Assert.That((await (await context.Url(nowhere).Exists(context)).Value())!.Value).IsFalse();

        var stat = (await (await context.Url(origin).Stat(context)).Value())!;
        await Assert.That(stat.Exists).IsTrue();
        await Assert.That(stat.Size!.Value).IsEqualTo(11);
        await Assert.That((await (await context.Url(nowhere).Stat(context)).Value())!.Exists).IsFalse();
        await Assert.That(server.Requests.All(request => request.Method == "HEAD")).IsTrue();
    }

    // an address it leads to that isn't allowed is the answer, never a no
    [Test]
    public async Task Redirect_WhereItMayNotGo_IsRefused_WhenAskedWhatIsThere()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();
        var origin = server.MapRedirect(302, server.MapStoredBody([1]));
        await Grant(context, origin);
        context.Actor!.Channel.Register(new CannedAnswerChannel(context.Actor!.Channel, "n"));

        var exists = await context.Url(origin).Exists(context);
        await exists.IsFailure();
        await Assert.That(exists.Error!.Key).IsEqualTo("PermissionDenied");
    }

    [Test]
    public async Task Redirect_ToUnsupportedScheme_RejectedTypedError()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();

        var origin = server.MapRedirect(302, "ftp://example.invalid/etc/passwd");
        await Grant(context, origin);

        var result = await context.Url(origin).Touch(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("UnsupportedRedirectScheme");
    }

    // A server that redirects to an IPv6 address with a scope: the address judged is the one the next request goes to,
    // with no scope, and nothing the server wrote there is shown.
    [Test]
    public async Task Redirect_ToAnIPv6AddressWithAScope_IsJudgedWithoutIt()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();
        var origin = server.MapRedirect(302, "https://[2001:db8::1%25trusted.com]/x");
        await Grant(context, origin);
        context.Actor!.Channel.Register(new CannedAnswerChannel(context.Actor!.Channel, "n"));

        var result = await context.Url(origin).Touch(context);

        await Assert.That(result.Error?.Key).IsEqualTo("PermissionDenied");
        await Assert.That(result.Error!.Message).Contains("https://[2001:db8::1]/x");
        await Assert.That(result.Error!.Message).DoesNotContain("trusted.com");
    }

    [Test]
    public async Task Redirect_Loop_ExhaustsHopCap_ReturnsTooManyRedirects()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();

        // A chain of 7 redirects, each pre-granted. Cap is 5 hops; the 6th
        // FollowRedirect call has hopsLeft=0 and returns TooManyRedirects.
        var dead = "http://127.0.0.1:1/never-arrives";
        var chain = new string[8];
        chain[7] = dead;
        for (int i = 6; i >= 0; i--)
        {
            chain[i] = server.MapRedirect(302, chain[i + 1]);
        }

        for (int i = 0; i < 7; i++)
            await Grant(context, chain[i]);

        var result = await context.Url(chain[0]).Touch(context);

        await result.IsFailure();
        await Assert.That(result.Error!.Key).IsEqualTo("TooManyRedirects");
    }

    [Test]
    public async Task Redirect_307_PreservesPostBody_AcrossHops()
    {
        // HttpContent is single-send: .NET disposes the underlying stream after
        // the first SendAsync, so the original implementation passed a
        // disposed-content instance to the next hop. v10 re-buffers the body
        // into a fresh ByteArrayContent per hop. This test fails red with the
        // old shape because the second POST silently sends no body — target
        // store ends up with an empty entry instead of "preserved-body".
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();

        // Target — an unwritten URL the server's POST handler will populate.
        var target = server.NewResourceUrl();
        var origin = server.MapRedirect(307, target);

        await Grant(context, origin);
        await Grant(context, target);

        var writeResult = await context.Url(origin).WriteText("preserved-body", context);
        await writeResult.IsSuccess();

        // Round-trip: the target should now hold the body that 307 carried.
        var readResult = await context.Url(target).Touch(context);
        await readResult.IsSuccess();
        await Assert.That((await readResult.Value())?.ToString()).IsEqualTo("preserved-body");
    }

    [Test]
    public async Task Redirect_Signature_IsFreshForDestination_NotOriginalUrl()
    {
        using var server = new HttpTestServer();
        var (_, context) = MakeApp();

        var target = server.MapStoredBody(System.Text.Encoding.UTF8.GetBytes("payload"));

        var origin = server.MapRedirect(302, target);
        await Grant(context, origin);
        await Grant(context, target);

        var result = await context.Url(origin).Touch(context);
        await result.IsSuccess();

        // The second non-write request is the GET that followed the redirect.
        // Find the captured GET on the target's path and decode its X-Signature
        // envelope — the signed `url` claim must match the destination, not the
        // origin. (the original signature never reaches
        // a host the user didn't directly consent to.)
        var targetPath = new System.Uri(target).AbsolutePath;
        var targetGet = server.Requests
            .Where(r => r.Method == "GET" && r.Path == targetPath)
            .ToList();
        await Assert.That(targetGet.Count).IsGreaterThanOrEqualTo(1);

        var headers = targetGet[^1].Headers;
        await Assert.That(headers.ContainsKey("X-Signature")).IsTrue();
        var envelope = JsonDocument.Parse(headers["X-Signature"]).RootElement;
        // The signed value is the canonical request line ("<method>\n<path>\n<body>")
        // — method + path are bound into the signature itself, not a side claim. It
        // must bind the DESTINATION path, and definitely not the origin's.
        var signedValue = envelope.GetProperty("value").GetProperty("value").GetString();
        await Assert.That(signedValue).Contains(new System.Uri(target).AbsolutePath);
        await Assert.That(signedValue).DoesNotContain(new System.Uri(origin).AbsolutePath);
    }
}
