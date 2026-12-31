namespace PLang.Tests.App.Modules.webserver;

/// <summary>A <c>before request</c> that ends with a status of 400 or more ends the request.</summary>
public class GuardStatusTests : ServerFixture
{
    private static string Status(int status) => $"response.set(Status={status})";

    // the step that keeps that it ran, in a file
    private static string Mark(string name) => $"file.save(Path=\"{name}.txt\", Value=\"x\")";

    private async Task Page() => await Saved("Page", Mark("page"), "output.write(Data=\"the page\")");

    // 400 and over: the request ends there with that status; 200, 302 set by hand, 399: the page runs
    [Test]
    [Arguments(400, false)]
    [Arguments(403, false)]
    [Arguments(500, false)]
    [Arguments(200, true)]
    [Arguments(302, true)]
    [Arguments(399, true)]
    public async Task AGuardsStatusFrom400_EndsTheRequest(int status, bool pageRuns)
    {
        await Page();
        // the guard runs to its end: it is what it ends with that counts
        await Saved("Guard", Status(status), Mark("guard"));
        var server = await Serve(Route("/page", "Page"), On("before", "Guard"));

        var (answered, body) = await Get(server, "/page");

        await Assert.That(answered).IsEqualTo(status);
        await Assert.That(body).IsEqualTo(pageRuns ? "the page" : "");
        await Assert.That(IsThere("guard.txt")).IsTrue();
        await Assert.That(IsThere("page.txt")).IsEqualTo(pageRuns);
    }

    // what it wrote is what the visitor gets; wrote nothing: the status and its words, as when the server refuses
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TheVisitorGets_WhatTheGuardWrote_OrTheStatusesWords(bool wrote)
    {
        await Page();
        await Saved("Guard", ["response.set(Status=403, Header={\"X-Why\": \"no ticket\"})", .. wrote ? ["output.write(Data=\"no ticket\")"] : System.Array.Empty<string>()]);
        var server = await Serve(Route("/page", "Page"), On("before", "Guard"));

        var raw = await RawGet(server, "/page");

        await Assert.That(raw).StartsWith("HTTP/1.1 403 Forbidden\r\n");
        await Assert.That(raw.Contains("no ticket", System.StringComparison.Ordinal)).IsTrue();
        await Assert.That(await Get(server, "/page")).IsEqualTo((403, wrote ? "no ticket" : ""));
        // what the guard said of the answer goes with it
        await Assert.That(Header(raw, "X-Why")).IsEqualTo("no ticket");
        // its first line is what the server says when it refuses by itself
        var refused = await Raw(server, "POST /page HTTP/1.1", "Host: localhost", "Origin: https://else.test", "Content-Length: 0", "Connection: close");
        await Assert.That(refused.Split("\r\n")[0]).IsEqualTo("HTTP/1.1 405 Method Not Allowed");
        await Assert.That(IsThere("page.txt")).IsFalse();
    }

    // before a file: it isn't sent
    [Test]
    public async Task AGuardsStatus_KeepsAFileFromBeingSent()
    {
        Put("video/film.mp4", "the film");
        await Saved("Guard", Status(403));
        var server = await Serve(Static("/video/*"), On("before", "Guard", "/video/**"));

        using var answer = await Ask(server, "/video/film.mp4");

        await Assert.That((int)answer.StatusCode).IsEqualTo(403);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("");
        // nothing of the file is in an answer that isn't it
        await Assert.That(Header(answer, "ETag")).IsNull();
    }

    // two guards, the first 403 and the second 200: 403, and the second doesn't start
    [Test]
    public async Task TheFirstGuardThatRefuses_IsTheAnswer()
    {
        await Page();
        await Saved("First", Status(403));
        await Saved("Second", Mark("second"), Status(200));
        var server = await Serve(Route("/page", "Page"), On("before", "First"), On("before", "Second"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((403, ""));
        await Assert.That(IsThere("second.txt") || IsThere("page.txt")).IsFalse();
    }

    // set response status 403 and then cancel it: 403, and the page doesn't run
    [Test]
    public async Task AStatusThenCancel_IsThatStatus()
    {
        await Page();
        await Saved("Guard", Status(403), "on.cancel()", Mark("guard"));
        var server = await Serve(Route("/page", "Page"), On("before", "Guard"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((403, ""));
        await Assert.That(IsThere("guard.txt") || IsThere("page.txt")).IsFalse();
    }

    // only before request ends on a status: a before goal or before action guard that says 403 lets the page run
    [Test]
    [Arguments("before goal")]
    [Arguments("before action")]
    public async Task AnotherGuardsStatus_DoesntEndTheRequest(string guard)
    {
        await Page();
        await Saved("Guard", Status(403), Mark("guard"));
        var path = guard == "before goal" ? "app.goal[\"Page\"].on.start" : "app.module.output.write.on.start";
        var server = await Serve(Route("/page", "Page"), $"on.event(Event=%!{path}%, When=before, Action=goal.call(Name=\"Guard\"))");

        await Assert.That(await Get(server, "/page")).IsEqualTo((403, "the page"));
        await Assert.That(IsThere("guard.txt") && IsThere("page.txt")).IsTrue();
    }

    // every guard that lets it by runs, in the order they were bound
    [Test]
    public async Task GuardsThatRefuseNothing_AllRun_BeforeThePage()
    {
        await Page();
        await Saved("First", "output.write(Data=\"first, \")");
        await Saved("Second", "output.write(Data=\"second, \")");
        var server = await Serve(Route("/page", "Page"), On("before", "First"), On("before", "Second"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "first, second, the page"));
    }

    // after request runs when a guard ended it, and sees the status
    [Test]
    [Arguments("by a status")]
    [Arguments("by cancel it")]
    public async Task AfterRequest_RunsWhenAGuardEndedIt(string how)
    {
        await Page();
        await Saved("Guard", how == "by a status" ? [Status(403)] : [Status(403), "on.cancel()", Mark("guard")]);
        await Saved("Log", "file.save(Path=\"log.txt\", Value=%!event!item.status%)");
        var server = await Serve(Route("/page", "Page"), On("before", "Guard"), On("after", "Log"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((403, ""));

        await Until(() => IsThere("log.txt") && new System.IO.FileInfo(System.IO.Path.Combine(Dir, "log.txt")).Length == 3, "what runs after the request");
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "log.txt"))).IsEqualTo("403");
        await Assert.That(IsThere("page.txt") || IsThere("guard.txt")).IsFalse();
    }
}
