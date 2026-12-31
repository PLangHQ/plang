using System.Net;
using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a proxy's headers say of who asks: believed only from one the app named.</summary>
public class ProxyTests : ServerFixture
{
    // a page that says who asks and which proxy connected, on a server that takes the word of `proxy`
    private async Task<Server> ServeWho(string? proxy, string? host = null)
    {
        await Saved("Who", "output.write(Data=\"[%!user.ip%](%!user.ip.proxy%)\")");
        return await ServeAt(host, [.. proxy == null ? [] : new[] { Setting("proxy", proxy) }, Route("/who", "Who")]);
    }

    private static async Task<string> Who(Server server, params string[] header)
    {
        var raw = await Raw(server, ["GET /who HTTP/1.1", .. header.Any(line => line.StartsWith("Host:")) ? [] : new[] { "Host: localhost" }, .. header, "Connection: close"]);
        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
        return raw;
    }

    // believed in nothing: %!user.ip% is who connected, .proxy is empty
    [Test]
    public async Task FromAnAddressNobodyNamed_TheHeadersSayNothing()
    {
        foreach (var server in new[] { await ServeWho(null), await ServeWho("\"10.0.0.1\"") })
        {
            var raw = await Who(server, "X-Forwarded-For: 2.2.2.2", "X-Forwarded-Proto: https", "X-Forwarded-Host: evil.test", "Forwarded: for=2.2.2.2;proto=https", "X-Real-IP: 2.2.2.2");

            await Assert.That(raw).Contains("[127.0.0.1]()").And.DoesNotContain("2.2.2.2");
            await Assert.That(Header(raw, "Strict-Transport-Security")).IsNull();
        }
    }

    // the last address that isn't a named proxy; the proxy's own when none reads; .proxy is who connected
    [Test]
    [Arguments("2.2.2.2", "2.2.2.2")]
    [Arguments("1.1.1.1, 2.2.2.2", "2.2.2.2")]
    [Arguments("2.2.2.2, 10.0.0.2", "2.2.2.2")]
    [Arguments("1.1.1.1|2.2.2.2", "2.2.2.2")]
    [Arguments("2001:db8::1", "2001:db8::1")]
    [Arguments("2.2.2.2:5000", "2.2.2.2")]
    [Arguments("[2001:db8::1]:5000", "2001:db8::1")]
    [Arguments("nonsense", "127.0.0.1")]
    [Arguments("", "127.0.0.1")]
    public async Task FromANamedProxy_WhoAskedIsTheLastThatIsNoProxy(string forwarded, string ip)
    {
        var server = await ServeWho("[\"127.0.0.1\", \"10.0.0.2\"]");

        var raw = await Who(server, forwarded.Split('|').Where(each => each.Length > 0).Select(each => "X-Forwarded-For: " + each).ToArray());

        await Assert.That(raw).Contains($"[{ip}](127.0.0.1)");
    }

    // one address, a list, a network: each holds. 127.0.0.1 also names a visitor that arrives as ::ffff:127.0.0.1
    [Test]
    [Arguments("one address")]
    [Arguments("a list")]
    [Arguments("a network")]
    [Arguments("an address that arrives mapped into v6")]
    public async Task TheProxySetting_TakesAnAddressAListOrANetwork(string written)
    {
        var server = await ServeWho(written switch
        {
            "a list" => "[\"10.0.0.9\", \"127.0.0.1\", \"10.0.0.0/8\"]",
            "a network" => "\"127.0.0.0/8\"",
            _ => "\"127.0.0.1\"",
        });

        if (written != "an address that arrives mapped into v6")
        {
            await Assert.That(await Who(server, "X-Forwarded-For: 2.2.2.2")).Contains("[2.2.2.2](127.0.0.1)");
            return;
        }
        var answer = await Asked(server, "GET", "/who", header: ["Host: localhost", "X-Forwarded-For: 2.2.2.2"], ip: IPAddress.Parse("::ffff:127.0.0.1"));
        await Assert.That(answer.Text).IsEqualTo("[2.2.2.2](127.0.0.1)");
        // and one that is no proxy's, mapped too
        answer = await Asked(server, "GET", "/who", header: ["Host: localhost", "X-Forwarded-For: 2.2.2.2"], ip: IPAddress.Parse("::ffff:10.0.0.9"));
        await Assert.That(answer.Text).IsEqualTo("[10.0.0.9]()");
    }

    // written as a version 4 address stands in version 6: it is the version 4 one, and holds
    [Test]
    [Arguments("::ffff:127.0.0.1")]
    [Arguments("::ffff:127.0.0.0/104")]
    [Arguments("::FFFF:7f00:1")]
    public async Task AVersion4ProxyWrittenAsVersion6_IsBelieved(string written)
        => await Assert.That(await Who(await ServeWho($"\"{written}\""), "X-Forwarded-For: ::ffff:2.2.2.2")).Contains("[2.2.2.2](127.0.0.1)");

    // abc: the step that sets it fails
    [Test]
    public async Task AProxySettingThatIsNoAddress_FailsTheStep()
    {
        foreach (var written in new[] { "\"abc\"", "\"10\"", "\"10.0.0.0/99\"", "\"10.0.0.1:80\"", "\"[10.0.0.1]\"", "\"::ffff:10.0.0.0/8\"", "[\"127.0.0.1\", \"abc\"]" })
        {
            var set = await Run(Setting("proxy", written));

            await Assert.That(set.Success).IsFalse().Because(written);
            await Assert.That(set.Error!.Message).Contains("10.0.0.1").And.Contains(written.Trim('"').Contains("abc") ? "abc" : "10");
        }
    }

    // X-Forwarded-Proto: https to a server with no certificate: from a named proxy a cookie is Secure and
    // Strict-Transport-Security is there; from one nobody named, neither
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ForwardedHttps_IsBelievedOnlyFromANamedProxy(bool named)
    {
        await Saved("Page", "response.cookie(Name=\"a\", Value=\"b\")", "output.write(Data=\"the page\")");
        var server = await Serve(Setting("proxy", named ? "\"127.0.0.1\"" : "\"10.0.0.1\""), Route("/page", "Page"));

        var raw = await Raw(server, "GET /page HTTP/1.1", "Host: localhost", "X-Forwarded-Proto: https", "Connection: close");

        await Assert.That(Header(raw, "Set-Cookie")!.Contains("Secure", System.StringComparison.OrdinalIgnoreCase)).IsEqualTo(named).Because(raw);
        await Assert.That(Header(raw, "Strict-Transport-Security")).IsEqualTo(named ? "max-age=2592000" : null);
        // one that says the visitor came over http is believed too
        raw = await Raw(server, "GET /page HTTP/1.1", "Host: localhost", "X-Forwarded-Proto: http", "Connection: close");
        await Assert.That(Header(raw, "Strict-Transport-Security")).IsNull();
    }

    // any Host from a named proxy is answered
    [Test]
    public async Task FromANamedProxy_AnyHostIsAnswered()
    {
        var server = await ServeWho("\"127.0.0.1\"", "plang.test");
        foreach (var host in new[] { "plang.test", "backend.internal:9000", "127.0.0.1", "www.plang.test" })
            await Assert.That(await Who(server, $"Host: {host}", "X-Forwarded-For: 2.2.2.2")).Contains("[2.2.2.2](127.0.0.1)");
    }
}
