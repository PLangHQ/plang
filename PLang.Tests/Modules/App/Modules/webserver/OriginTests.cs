using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>A page of another website: what it may send here, and what it may read.</summary>
public class OriginTests : ServerFixture
{
    private const string App1 = "https://app.plang.test";

    // a server that lets the websites `named` in, with a page to read, one to post to, one that takes any method, one that
    // fails, and a file
    private async Task<Server> ServeFrom(string? named, params string[] configure)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"the page\")");
        await Saved("Fails", "goal.call(Name=\"NotThere\")");
        Put("open.txt", "the file");
        return await Serve([.. named == null ? [] : new[] { Setting("origin", named) }, Route("/page", "Page"),
            Route("/post", "Page", ", Method=POST, Unsigned=true"), Route("/put", "Page", ", Method=PUT, Unsigned=true"),
            Route("/delete", "Page", ", Method=DELETE, Unsigned=true"), Route("/fails", "Fails"), Static("/open.txt"), .. configure]);
    }

    private static async Task CantBeRead(HttpResponseMessage answer)
    {
        var said = answer.Headers.Concat(answer.Content.Headers).Select(each => each.Key).ToList();
        await Assert.That(said.Any(name => name.StartsWith("Access-Control-", System.StringComparison.OrdinalIgnoreCase))).IsFalse().Because(string.Join(", ", said));
    }

    // no Origin, or the server's own: the goal runs
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task APostFromNowhereElse_RunsTheGoal(bool ownOrigin)
    {
        var server = await ServeFrom(null);

        var answer = await Send(server, "POST", "/post", null, ownOrigin ? ["Origin: " + Url(server, "")] : []);

        await Assert.That(answer).IsEqualTo((200, "the page"));
        await Assert.That(IsThere("ran.txt")).IsTrue();
    }

    // its own website, with what answers https standing before it: asked by the server's name, whoever that is, and by
    // another when the app has named it
    [Test]
    [Arguments("plang.test", false)]
    [Arguments("backend.internal:9000", true)]
    public async Task APostFromItsOwnWebsite_BehindAProxy_RunsTheGoal(string host, bool named)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"the page\")");
        var server = await ServeAt("plang.test", [.. named ? new[] { Setting("proxy", "\"127.0.0.1\"") } : [], Route("/post", "Page", ", Method=POST, Unsigned=true")]);

        var raw = await Raw(server, "POST /post HTTP/1.1", $"Host: {host}", "Origin: https://plang.test", "Content-Length: 0", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
        await Assert.That(IsThere("ran.txt")).IsTrue();
    }

    // the same for a server whose host is a number of version 6, which an address has in [ ]
    [Test]
    public async Task APostFromItsOwnWebsite_AtAVersion6Number_RunsTheGoal()
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"the page\")");
        var server = await ServeAt("::1", [Setting("proxy", "\"127.0.0.1\""), Route("/post", "Page", ", Method=POST, Unsigned=true")]);

        var answer = await Asked(server, "POST", "/post", header: ["Host: backend.internal:9000", "Origin: https://[::1]"]);

        await Assert.That((answer.Status, answer.Text)).IsEqualTo((200, "the page"));
        await Assert.That(IsThere("ran.txt")).IsTrue();
        answer = await Asked(server, "POST", "/post", header: ["Host: backend.internal:9000", "Origin: https://[::2]"]);
        await Assert.That(answer.Status).IsEqualTo(403);
    }

    // 403, the goal doesn't run, and the error channel says which website asked
    [Test]
    [Arguments("POST", "https://evil.test")]
    [Arguments("PUT", "https://evil.test")]
    [Arguments("DELETE", "https://evil.test")]
    [Arguments("POST", "null")]
    [Arguments("POST", "the right host, another port")]
    public async Task AnotherWebsitesWrite_Is403_AndSaid(string method, string origin)
    {
        var reported = Reported();
        var server = await ServeFrom($"\"{App1}\"");
        if (origin.StartsWith("the right host")) origin = $"http://127.0.0.1:{server.Port.ToInt32() + 1}";

        using var answer = await Ask(server, "/" + method.ToLowerInvariant(), method, "Origin: " + origin);

        await Assert.That((int)answer.StatusCode).IsEqualTo(403);
        await CantBeRead(answer);
        await Until(() => reported().Contains(origin), "the website on the error channel");
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }

    // the goal runs, and nothing in the answer lets that page read it
    [Test]
    public async Task AnotherWebsitesGet_Runs_AndCantBeRead()
    {
        var server = await ServeFrom($"\"{App1}\"");

        using var answer = await Ask(server, "/page", "GET", "Origin: https://evil.test");

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("the page");
        await Assert.That(IsThere("ran.txt")).IsTrue();
        await CantBeRead(answer);
        // whoever keeps it on the way keeps it for that website alone
        await Assert.That(Header(answer, "Vary")!).Contains("Origin");
    }

    // Allow-Origin says that website and never *, Allow-Credentials true, Vary has Origin
    [Test]
    [Arguments("a GET", 200)]
    [Arguments("a POST", 200)]
    [Arguments("a file", 200)]
    [Arguments("no route", 404)]
    [Arguments("too big", 413)]
    [Arguments("a goal that fails", 500)]
    public async Task ANamedWebsite_MayReadEveryAnswer(string asked, int status)
    {
        var server = await ServeFrom($"[\"https://other.plang.test\", \"{App1}\"]", Setting("request.size", "\"1 kb\""));

        using var request = new HttpRequestMessage(asked is "a POST" or "too big" ? HttpMethod.Post : HttpMethod.Get, Url(server, asked switch
        {
            "a GET" => "/page",
            "a file" => "/open.txt",
            "no route" => "/no/route",
            "a goal that fails" => "/fails",
            _ => "/post",
        }));
        if (request.Method == HttpMethod.Post) request.Content = new ByteArrayContent(new byte[asked == "too big" ? 2000 : 0]);
        request.Headers.TryAddWithoutValidation("Origin", App1);
        using var answer = await Client.SendAsync(request);

        await Assert.That((int)answer.StatusCode).IsEqualTo(status);
        await Assert.That(Header(answer, "Access-Control-Allow-Origin")).IsEqualTo(App1);
        await Assert.That(Header(answer, "Access-Control-Allow-Credentials")).IsEqualTo("true");
        await Assert.That(Header(answer, "Vary")!.Split(", ")).Contains("Origin");
    }

    // OPTIONS before a POST from a named website: 204 with the address's methods and the headers asked for, no goal, no
    // event and no app
    [Test]
    public async Task AnOptionsFromANamedWebsite_Is204_AndRunsNothing()
    {
        await Saved("Seen", "file.save(Path=\"seen.txt\", Value=\"seen\")");
        var server = await ServeFrom($"\"{App1}\"", Route("/post", "Page"), On("before", "Seen"), On("before", "Seen", "/**"), On("after", "Seen"));

        using var answer = await Ask(server, "/post", "OPTIONS", "Origin: " + App1, "Access-Control-Request-Method: POST", "Access-Control-Request-Headers: content-type,x-made-up");

        await Assert.That((int)answer.StatusCode).IsEqualTo(204);
        await Assert.That(Header(answer, "Access-Control-Allow-Origin")).IsEqualTo(App1);
        await Assert.That(Header(answer, "Access-Control-Allow-Credentials")).IsEqualTo("true");
        await Assert.That(Header(answer, "Access-Control-Allow-Methods")!.Split(", ")).IsEquivalentTo(new[] { "GET", "HEAD", "POST" });
        await Assert.That(Header(answer, "Access-Control-Allow-Headers")!.Split(", ")).IsEquivalentTo(new[] { "content-type", "x-made-up" });
        await Assert.That(await MakesAnApp(server, "OPTIONS", "/post", "Host: localhost", "Origin: " + App1, "Access-Control-Request-Method: POST")).IsFalse();
        await Assert.That(IsThere("ran.txt") || IsThere("seen.txt")).IsFalse();
    }

    // from another website: as an OPTIONS is answered today, and nothing lets it through
    [Test]
    public async Task AnOptionsFromAnotherWebsite_LetsNothingThrough()
    {
        var server = await ServeFrom($"\"{App1}\"");

        using var plain = await Ask(server, "/post", "OPTIONS");
        using var answer = await Ask(server, "/post", "OPTIONS", "Origin: https://evil.test", "Access-Control-Request-Method: POST", "Access-Control-Request-Headers: content-type");

        await Assert.That((int)answer.StatusCode).IsEqualTo(405).And.IsEqualTo((int)plain.StatusCode);
        await Assert.That(Header(answer, "Allow")).IsEqualTo("POST").And.IsEqualTo(Header(plain, "Allow"));
        await CantBeRead(answer);
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }

    // an address with no route: 404
    [Test]
    public async Task AnOptionsForNoRoute_Is404()
    {
        var server = await ServeFrom($"\"{App1}\"");

        foreach (var origin in new[] { App1, "https://evil.test" })
        {
            using var answer = await Ask(server, "/no/route", "OPTIONS", "Origin: " + origin, "Access-Control-Request-Method: POST");
            await Assert.That((int)answer.StatusCode).IsEqualTo(404);
            await Assert.That(Header(answer, "Access-Control-Allow-Methods")).IsNull();
        }
    }

    // the setting's way of writing a website doesn't matter; another host or scheme is another website
    [Test]
    [Arguments("HTTPS://App.Plang.Test/", "https://app.plang.test", true)]
    [Arguments("https://app.plang.test:443", "https://app.plang.test", true)]
    [Arguments("https://app.plang.test", "https://app.plang.test.evil.test", false)]
    [Arguments("https://app.plang.test", "http://app.plang.test", false)]
    public async Task AWebsiteIsNamedByItsSchemeHostAndPort(string named, string asking, bool same)
    {
        var server = await ServeFrom($"\"{named}\"");

        using var answer = await Ask(server, "/post", "POST", "Origin: " + asking);

        await Assert.That((int)answer.StatusCode).IsEqualTo(same ? 200 : 403);
        await Assert.That(Header(answer, "Access-Control-Allow-Origin")).IsEqualTo(same ? asking : null);
        await Assert.That(IsThere("ran.txt")).IsEqualTo(same);
    }

    // set to a variable's list, with another variable in it: each website of it, and read back as it is held
    [Test]
    public async Task AWebsiteInAVariablesList_IsNamed()
    {
        await Saved("Say", "output.write(Data=\"%!webserver.setting.origin%\")");
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await Serve("variable.set(Name=%app%, Value=\"HTTPS://App.Plang.Test/\")", "variable.set(Name=%all%, Value=[\"https://other.plang.test\", \"%app%\"])",
            Setting("origin", "%all%"), Route("/say", "Say"), Route("/post", "Page", ", Method=POST, Unsigned=true"));

        await Assert.That((await Send(server, "POST", "/post", null, "Origin: " + App1)).Status).IsEqualTo(200);
        await Assert.That((await Get(server, "/say")).Body).Contains(App1).And.Contains("https://other.plang.test");
    }

    // the step that sets it fails, and says what to write
    [Test]
    [Arguments("*")]
    [Arguments("app.plang.test")]
    public async Task AnOriginSettingThatIsNoAddress_FailsTheStep(string written)
    {
        foreach (var value in new[] { $"\"{written}\"", $"[\"{App1}\", \"{written}\"]" })
        {
            var set = await Run(Setting("origin", value));

            await Assert.That(set.Success).IsFalse().Because(value);
            await Assert.That(set.Error!.Message).Contains(written).And.Contains("https://app.plang.is");
        }
    }
}
