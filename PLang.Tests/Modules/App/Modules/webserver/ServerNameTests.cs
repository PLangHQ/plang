using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>Which names a server answers to; each request is written to a socket.</summary>
public class ServerNameTests : ServerFixture
{
    // a server at `host` with a page and every file of the folder, one of each
    private async Task<Server> ServeNamed(string? host)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"the page\")");
        Put("open.txt", "the file");
        return await ServeAt(host, [Route("/page", "Page"), Static("/file/**"), Static("/open.txt")]);
    }

    // 421, and no goal runs and no file is sent. An HTTP/1.1 request with no Host, with two, or with one that is no name is
    // no request at all: what reads it off the socket answers 400 before the server is asked, and the server says 421 to it
    // all the same, where it comes to it (HTTP/1.0 may leave Host out)
    [Test]
    [Arguments("Host: evil.test")]
    [Arguments("Host: plang.test.evil.test")]
    [Arguments("Host: www.www.plang.test")]
    [Arguments("Host: 127.0.0.1")]
    [Arguments("Host: plang.test@evil.test")]
    [Arguments("Host: plang.test\r\nHost: evil.test")]
    [Arguments("")]
    public async Task AnotherName_Is421(string header)
    {
        var server = await ServeNamed("plang.test");
        var lines = header.Length == 0 ? [] : header.Split("\r\n");
        var isRead = lines.Length == 1 && !header.Contains('@');

        foreach (var target in new[] { "/page", "/open.txt", "/no/route" })
        {
            var raw = await Raw(server, [$"GET {target} HTTP/1.1", .. lines, "Connection: close"]);
            await Assert.That(Status(raw)).IsEqualTo(isRead ? 421 : 400).Because(raw);
            await Assert.That(raw).DoesNotContain("the page").And.DoesNotContain("the file");

            var answer = await Asked(server, "GET", target, header: lines);
            await Assert.That(answer.Status).IsEqualTo(421);
            await Assert.That(answer.Text).IsEmpty();
        }
        if (header.Length == 0) await Assert.That(Status(await Raw(server, "GET /page HTTP/1.0"))).IsEqualTo(421);
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }

    // the target's own host counts as the Host does: GET https://evil.test/x with Host: plang.test sends nothing
    [Test]
    public async Task AnotherNameInTheFirstLine_IsNotAnswered()
    {
        var server = await ServeNamed("plang.test");

        foreach (var target in new[] { "https://evil.test/page", "http://evil.test/page", "http://evil.test/open.txt" })
        {
            var raw = await Raw(server, $"GET {target} HTTP/1.1", "Host: plang.test", "Connection: close");
            await Assert.That(Status(raw)).IsEqualTo(421).Because(raw);
            await Assert.That(raw).DoesNotContain("the page").And.DoesNotContain("the file");
        }
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }

    // plang.test. is answered
    [Test]
    public async Task ItsNameWithADotAtTheEnd_IsAnswered() => await IsAnswered(await ServeNamed("plang.test"), "plang.test.");

    // which port it is asked by isn't judged: what stands before it may listen on another
    [Test]
    public async Task ItsNameWithAnotherPort_IsAnswered() => await IsAnswered(await ServeNamed("plang.test"), "plang.test:1");

    // a server with no host takes localhost and this machine's own numbers, with a port and without; 421 for any other
    [Test]
    [Arguments("localhost", 200)]
    [Arguments("localhost:<port>", 200)]
    [Arguments("127.0.0.1", 200)]
    [Arguments("127.0.0.1:<port>", 200)]
    [Arguments("[::1]", 200)]
    [Arguments("[::1]:<port>", 200)]
    [Arguments("evil.test", 421)]
    public async Task WithNoHost_OnlyThisMachinesNames(string asked, int status)
    {
        var server = await ServeNamed(null);

        var raw = await Raw(server, "GET /page HTTP/1.1", $"Host: {asked.Replace("<port>", $"{server.Port}")}", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(status).Because(raw);
        await Assert.That(raw.Contains("the page")).IsEqualTo(status == 200);
        await Assert.That(IsThere("ran.txt")).IsEqualTo(status == 200);
    }

    // host 0.0.0.0: any name is answered, and none is a www.
    [Test]
    [Arguments("evil.test")]
    [Arguments("www.evil.test")]
    [Arguments("127.0.0.1")]
    public async Task Host0000_AnswersAnyName_AndSendsNoneOn(string asked) => await IsAnswered(await ServeNamed("0.0.0.0"), asked);

    private static async Task IsAnswered(Server server, string asked)
    {
        var raw = await Raw(server, "GET /page HTTP/1.1", $"Host: {asked}", "Connection: close");
        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
        await Assert.That(raw).Contains("the page");
    }
}
