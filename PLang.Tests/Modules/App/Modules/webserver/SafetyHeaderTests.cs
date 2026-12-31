namespace PLang.Tests.App.Modules.webserver;

/// <summary>The headers every answer carries so a browser stays careful.</summary>
public class SafetyHeaderTests : ServerFixture
{
    // nosniff and SAMEORIGIN on each
    [Test]
    [Arguments("a page", 200)]
    [Arguments("a file", 200)]
    [Arguments("a redirect", 302)]
    [Arguments("no route", 404)]
    [Arguments("too big", 413)]
    [Arguments("a goal that fails", 500)]
    [Arguments("a goal past its time", 503)]
    public async Task EveryAnswer_HasTheSafetyHeaders(string asked, int status)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Moved", "response.redirect(Url=\"/page\")");
        await Saved("Fails", "goal.call(Name=\"NotThere\")");
        await Saved("Slow", "timer.sleep(Duration=\"30s\")");
        Put("open.txt", "the file");
        var server = await Serve(Setting("request.size", "\"1 kb\""), Route("/page", "Page"), Route("/moved", "Moved"), Route("/fails", "Fails"),
            Route("/slow", "Slow", ", Timeout=\"300ms\""), Route("/post", "Page", ", Method=POST, Unsigned=true"), Static("/open.txt"));

        using var request = new HttpRequestMessage(asked == "too big" ? HttpMethod.Post : HttpMethod.Get, Url(server, asked switch
        {
            "a page" => "/page",
            "a file" => "/open.txt",
            "a redirect" => "/moved",
            "no route" => "/no/route",
            "too big" => "/post",
            "a goal that fails" => "/fails",
            _ => "/slow",
        }));
        if (asked == "too big") request.Content = new ByteArrayContent(new byte[2000]);
        using var answer = await Client.SendAsync(request);

        await Assert.That((int)answer.StatusCode).IsEqualTo(status);
        await Assert.That(Header(answer, "X-Content-Type-Options")).IsEqualTo("nosniff");
        await Assert.That(Header(answer, "X-Frame-Options")).IsEqualTo("SAMEORIGIN");
    }

    // Strict-Transport-Security max-age=2592000 over https; not over http, not on the plain port's 308
    [Test]
    [Arguments("https", true)]
    [Arguments("http", false)]
    [Arguments("the plain port", false)]
    public async Task StrictTransportSecurity_IsSaidOverHttpsOnly(string over, bool there)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        string[] configure = [Setting("http.port", "0"), Route("/page", "Page")];
        var server = over == "http" ? await ServeAt("plang.test", configure) : await ServeSecure(configure);
        string[] head = ["GET /page HTTP/1.1", "Host: plang.test", "Connection: close"];

        var raw = over switch
        {
            "https" => await RawSecure(server, head),
            "http" => await Raw(server, head),
            _ => await RawHead(server.Http!.Port.ToInt32(), head),
        };

        await Assert.That(Status(raw)).IsEqualTo(over == "the plain port" ? 308 : 200).Because(raw);
        await Assert.That(Header(raw, "Strict-Transport-Security")).IsEqualTo(there ? "max-age=2592000" : null);
        await Assert.That(Header(raw, "X-Content-Type-Options")).IsEqualTo("nosniff");
        await Assert.That(Header(raw, "X-Frame-Options")).IsEqualTo("SAMEORIGIN");
        if (!there) return;
        // an error's too
        raw = await RawSecure(server, "GET /no/route HTTP/1.1", "Host: plang.test", "Connection: close");
        await Assert.That((Status(raw), Header(raw, "Strict-Transport-Security"))).IsEqualTo((404, "max-age=2592000"));
    }

    // set in a goal, and in a file's guard: that one, once, and the others as they were
    [Test]
    [Arguments("a goal")]
    [Arguments("a file's guard")]
    public async Task ASafetyHeaderTheProgramSets_IsSaidOnce(string where)
    {
        await Saved("Page", "response.set(Header={\"x-frame-options\": \"DENY\"})", "output.write(Data=\"the page\")");
        await Saved("Guard", "response.set(Header={\"X-Frame-Options\": \"DENY\"})");
        Put("open.txt", "the file");
        var server = await Serve(Route("/page", "Page"), Static("/open.txt"), On("before", "Guard", "/open.txt"));

        var raw = await RawGet(server, where == "a goal" ? "/page" : "/open.txt");

        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
        await Assert.That(Header(raw, "X-Frame-Options")).IsEqualTo("DENY");
        await Assert.That(Header(raw, "X-Content-Type-Options")).IsEqualTo("nosniff");
    }
}
