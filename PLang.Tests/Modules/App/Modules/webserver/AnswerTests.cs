namespace PLang.Tests.App.Modules.webserver;

/// <summary>What goes out: what is written, the status, headers and cookies, and what is never sent.</summary>
public class AnswerTests : ServerFixture
{
    // each says utf-8 where it is text; nothing written is a 200 with no body
    [Test]
    [Arguments("dict", "application/json")]
    [Arguments("list", "application/json")]
    [Arguments("text", "text/plain")]
    [Arguments("rendered page", "text/html")]
    [Arguments("number", "text/plain")]
    [Arguments("nothing", "")]
    public async Task WhatIsWritten_IsSentAsWhatItIs(string written, string mime)
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "page.html"), "<b>{{ name }}</b>");
        var (step, body) = written switch
        {
            "dict" => ("output.write(Data={\"a\": 1})", "{\"a\":1}"),
            "list" => ("output.write(Data=[1, 2])", "[1,2]"),
            "text" => ("output.write(Data=\"café\")", "café"),
            "rendered page" => ("ui.render(Template=\"page.html\", Parameter=[{name: \"a<b\"}]); output.write(Data=%!data%)", "<b>a&lt;b</b>"),
            "number" => ("output.write(Data=5)", "5"),
            _ => ("variable.set(Name=%x%, Value=1)", ""),
        };
        await Saved("Page", step);
        var server = await Serve(Route("/page", "Page"));

        using var answer = await Client.GetAsync(Url(server, "/page"));

        await Assert.That((int)answer.StatusCode).IsEqualTo(200);
        await Assert.That((await answer.Content.ReadAsStringAsync()).Replace(" ", "").Replace("\n", "")).IsEqualTo(body);
        await Assert.That(answer.Content.Headers.ContentType?.ToString() ?? "").IsEqualTo(mime == "" ? "" : mime + "; charset=utf-8");
    }

    [Test]
    [Arguments("set response status 201")]
    [Arguments("set response header \"X\" to \"y\"")]
    [Arguments("set cookie \"a\" to \"b\"")]
    [Arguments("redirect to \"/login\"")]
    public async Task AfterTheFirstWriteOut_TheHeadOfTheAnswerIsRefused(string step)
    {
        await Saved("Page", "output.write(Data=\"begun\")", step switch
        {
            "set response status 201" => "response.set(Status=201)",
            "set response header \"X\" to \"y\"" => "response.set(Header={\"X\": \"y\"})",
            "set cookie \"a\" to \"b\"" => "response.cookie(Name=\"a\", Value=\"b\")",
            _ => "response.redirect(Url=\"/login\")",
        });
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"));

        var raw = await RawGet(server, "/page");

        await Assert.That(Status(raw)).IsEqualTo(200);
        await Assert.That(raw).Contains("begun").And.DoesNotContain("X: y").And.DoesNotContain("Set-Cookie").And.DoesNotContain("Location");
        await Until(() => reported().Contains("say them before it"), "the refusal on the error channel");
    }

    // a CR or LF in any of these is refused, and no such header leaves
    [Test]
    [Arguments("header name")]
    [Arguments("header value")]
    [Arguments("cookie name")]
    [Arguments("cookie value")]
    [Arguments("redirect address")]
    public async Task ALineBreak_IsRefused(string where)
    {
        // as a visitor sends it, in a form
        const string broken = "a\r\nX-Evil: 1";
        await Saved("Page", where switch
        {
            "header name" or "header value" => "response.set(Header=%!user.data%)",
            "cookie name" => "response.cookie(Name=%!user.data.v%, Value=\"b\")",
            "cookie value" => "response.cookie(Name=\"a\", Value=%!user.data.v%)",
            _ => "response.redirect(Url=%!user.data.v%)",
        }, "output.write(Data=\"page\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        using var form = new FormUrlEncodedContent(where == "header name"
            ? new Dictionary<string, string> { [broken] = "b" } : new Dictionary<string, string> { ["v"] = broken });
        using var answer = await Client.PostAsync(Url(server, "/page"), form);

        await Assert.That((int)answer.StatusCode).IsEqualTo(500);
        await Assert.That(IsNumber(await answer.Content.ReadAsStringAsync())).IsTrue();
        foreach (var name in new[] { "X-Evil", "v", "a", "Set-Cookie", "Location" }) await Assert.That(answer.Headers.Contains(name)).IsFalse();
        await Until(() => reported().Contains("line break"), "the refusal on the error channel");
    }

    // its time is up as it ends: what was sent whole isn't cut off
    [Test]
    public async Task AnEndedAnswer_IsNotCutOff()
    {
        var answer = new Answer();
        await answer.Write(Ctx.App.type.list["text"].kind, (_, stream) => { stream.Write("page"u8); return Task.FromResult(Ctx.Ok()); }, Ctx, default);
        await answer.End();

        await answer.Cut(503, "late");

        await Assert.That((answer.IsCut, answer.Status, answer.Text)).IsEqualTo((false, 200, "page"));
    }

    // an end nobody takes stands still, and is let go when its time is up
    [Test]
    public async Task AnEndThatStandsStill_IsLetGo()
    {
        var still = new TaskCompletionSource();
        var answer = new Answer(() => still.Task, () => still.TrySetResult());
        var ending = answer.End(500, "number");

        await answer.Cut(503, "late").WaitAsync(System.TimeSpan.FromSeconds(10));
        await ending.WaitAsync(System.TimeSpan.FromSeconds(10));

        await Assert.That((answer.IsCut, answer.Status)).IsEqualTo((true, 500));
    }

    // HttpOnly and SameSite=Lax; over https Secure as well (asked of the cookie itself, no certificate needed)
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ACookieIsSafeUnlessTheStepSaysOtherwise(bool https)
    {
        if (https)
        {
            await Assert.That(new global::app.module.response.type.cookie.@this("a", "b", null, global::app.module.response.type.cookie.Site.lax, false, false).Header(true))
                .IsEqualTo("a=b; Path=/; HttpOnly; Secure; SameSite=Lax");
            await Assert.That(new global::app.module.response.type.cookie.@this("a", "b", null, global::app.module.response.type.cookie.Site.lax, false, true).Header(true))
                .IsEqualTo("a=b; Path=/; HttpOnly; SameSite=Lax");
            return;
        }
        await Saved("Page", "response.cookie(Name=\"theme\", Value=\"dark blå; x\", Expires=\"30d\")",
            "response.cookie(Name=\"seen\", Value=1, Site=strict, Readable=true)");
        await Saved("Reads", "output.write(Data=\"%!user.cookie.theme% %!user.cookie.seen%\")");
        var server = await Serve(Route("/page", "Page"), Route("/reads", "Reads"));

        using var answer = await Client.GetAsync(Url(server, "/page"));

        var cookies = answer.Headers.GetValues("Set-Cookie").ToList();
        await Assert.That(cookies).IsEquivalentTo(new[]
        {
            "theme=dark%20bl%C3%A5%3B%20x; Path=/; Max-Age=2592000; HttpOnly; SameSite=Lax",
            "seen=1; Path=/; SameSite=Strict",
        });
        // what was given comes back as it was
        await Assert.That(await Send(server, "GET", "/reads", null, "Cookie: " + string.Join("; ", cookies.Select(cookie => cookie.Split(';')[0]))))
            .IsEqualTo((200, "dark blå; x 1"));
    }

    // a secret written out leaves as ****
    [Test]
    public async Task ASecretWrittenOut_IsMasked()
    {
        await Saved("Page", "variable.set(Name=%key%, Value=\"made-up-key\", Type={\"name\": \"sensitive\"})", "output.write(Data=%key%)", "output.write(Data={\"key\": %key%})");
        var server = await Serve(Route("/page", "Page"));

        var (status, body) = await Get(server, "/page");

        await Assert.That(status).IsEqualTo(200).Because(body);
        await Assert.That(body).StartsWith("****").And.DoesNotContain("made-up-key");
    }

    // nobody is asked; the visitor gets the 500 with its number
    [Test]
    [Arguments("a file outside the app")]
    [Arguments("a step that would ask a person")]
    public async Task WhatNeedsAPersonsYes_IsRefused_NobodyIsAsked(string step)
    {
        await Rooted();
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N") + ".txt");
        await System.IO.File.WriteAllTextAsync(outside, "not yours");
        await Saved("Page", step == "a file outside the app" ? $"file.read(Path=\"/{outside}\"); output.write(Data=%!data%)"
            : $"file.read(Path=\"/{outside}\"); on.error(Recovery=[permission.request(Error=%!error%)]); output.write(Data=\"given\")");
        Listen();
        var server = await Serve(Route("/page", "Page"));

        try
        {
            var (status, body) = await Get(server, "/page").WaitAsync(System.TimeSpan.FromSeconds(15));

            await Assert.That((status, IsNumber(body))).IsEqualTo((500, true)).Because(body);
            await Assert.That(Output).IsEmpty().Because("nobody is asked");
        }
        finally { System.IO.File.Delete(outside); }
    }

    // `ask` in a page's goal: an error that says it isn't there yet, and the answer holds no snapshot
    [Test]
    public async Task AskInAPage_IsRefused_NoSnapshotLeaves()
    {
        await Saved("Page", "output.ask(Question=\"made-up question?\"); variable.set(Name=%answer%, Value=%!data%)", "output.write(Data=%answer%)");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"));

        var (status, body) = await Get(server, "/page");

        await Assert.That((status, IsNumber(body))).IsEqualTo((500, true)).Because(body);
        await Until(() => reported().Contains("NotBuiltYet"), "the refusal on the error channel");
    }

    // the head goes with the first write: the status, a header said twice as it was said last, and the step's own content type
    [Test]
    public async Task TheHead_GoesWithTheAnswer()
    {
        await Saved("Page", "response.set(Status=201, Header={\"X-Shop\": \"one\", \"Content-Type\": \"text/csv\"})", "response.set(Header={\"X-Shop\": \"two\"})",
            "output.write(Data=\"a;b\")");
        await Saved("Moved", "response.redirect(Url=\"/síða?a=b c\")", "file.save(Path=\"after.txt\", Value=\"x\")");
        await Saved("None", "response.set(Status=204)", "output.write(Data=\"x\")");
        var server = await Serve(Route("/page", "Page"), Route("/moved", "Moved"), Route("/none", "None"));

        var raw = await RawGet(server, "/page");
        await Assert.That(raw).StartsWith("HTTP/1.1 201 ").And.Contains("X-Shop: two\r\n").And.DoesNotContain("one")
            .And.Contains("Content-Type: text/csv\r\n").And.Contains("a;b");

        raw = await RawGet(server, "/moved");
        await Assert.That(raw).StartsWith("HTTP/1.1 302 ").And.Contains("Location: /s%C3%AD%C3%B0a?a=b%20c\r\n");
        await Assert.That(IsThere("after.txt")).IsFalse();

        // a status that has no body takes no write
        await Assert.That((await Get(server, "/none")).Status).IsEqualTo(500);
    }

    // a redirect ends the request's goal, wherever it is said: no step after it runs, the page's goal never starts after a
    // guard's, and the answer is the 302 alone, with the cookie said before it. What runs after the request reads the 302
    [Test]
    [Arguments("in the page's goal")]
    [Arguments("in a goal it calls")]
    [Arguments("in a loop")]
    [Arguments("in a recovery")]
    [Arguments("in a recovery with a retry after it")]
    [Arguments("in an event before one of its steps")]
    [Arguments("in an event after one of its steps")]
    [Arguments("in an event after a step that fails")]
    [Arguments("in an event after a variable's set")]
    [Arguments("in an event after a goal it calls")]
    [Arguments("before the request")]
    [Arguments("in a goal the guard calls")]
    [Arguments("in an event before one of the guard's steps")]
    [Arguments("in an event after one of the guard's steps")]
    [Arguments("in a goal the guard calls with a cache")]
    public async Task ARedirect_EndsTheRequestsGoal(string where)
    {
        await Saved("Moves", "file.save(Path=\"made.txt\", Value=\"made\")", "response.cookie(Name=\"a\", Value=\"b\")", "response.redirect(Url=\"/login\")",
            "file.save(Path=\"after.txt\", Value=\"x\")");
        await Saved("Fine", "variable.set(Name=%fine%, Value=true)");
        const string moves = "goal.call(Name=\"Moves\")";
        const string sleep = "timer.sleep(Duration=\"1ms\")";
        await Saved("Page", where switch
        {
            "in the page's goal" => "response.redirect(Url=\"/login\")",
            "in a goal it calls" => moves,
            "in a loop" => "loop.foreach(Collection=[1, 2]); " + moves,
            "in a recovery" => $"error.throw(Message=\"no\"); on.error(Recovery=[{moves}])",
            "in a recovery with a retry after it" => $"file.read(Path=\"made.txt\"); on.error(RetryCount=1, Order=\"GoalFirst\", Recovery=[{moves}])",
            "in an event before one of its steps" or "in an event after one of its steps" => sleep,
            "in an event after a step that fails" => "file.read(Path=\"nothing.txt\")",
            "in an event after a variable's set" => "variable.set(Name=%x%, Value=1)",
            "in an event after a goal it calls" => "goal.call(Name=\"Fine\")",
            _ => "output.write(Data=\"page\")",
        }, "file.save(Path=\"after.txt\", Value=\"x\")", "output.write(Data=\"page\")");
        await Saved("Guard", where switch
        {
            "in a goal the guard calls" => moves,
            "in an event before one of the guard's steps" or "in an event after one of the guard's steps" => sleep,
            "in a goal the guard calls with a cache" => moves + "; on.cache(Duration=\"10m\", Key=\"guard\")",
            _ => "variable.set(Name=%guarded%, Value=true)",
        }, where.Contains("the guard") ? "file.save(Path=\"after.txt\", Value=\"x\")" : "variable.set(Name=%passed%, Value=true)");
        await Saved("Log", "file.save(Path=\"log.txt\", Value=\"%!event!item.status%\")");
        var moment = where switch
        {
            "in an event after a step that fails" => "%!app.module.file.read.on.start%",
            "in an event after a variable's set" => "%!app.variable[\"x\"].on.set%",
            "in an event after a goal it calls" => "%!app.goal[\"Fine\"].on.start%",
            _ => "%!app.module.timer.sleep.on.start%",
        };
        var reported = Reported();
        var server = await Serve(Route("/page", "Page"), On("before", where == "before the request" ? "Moves" : "Guard"), On("after", "Log"),
            where.Contains("event") ? $"on.event(Event={moment}, When={(where.Contains("before") ? "before" : "after")}, Action={moves})" : "variable.set(Name=%none%, Value=1)");

        // asked twice: what a cache kept of the first answers the second
        for (var i = 0; i < 2; i++)
        {
            using var answer = await Client.GetAsync(Url(server, "/page"));

            await Assert.That(((int)answer.StatusCode, await answer.Content.ReadAsStringAsync())).IsEqualTo((302, ""));
            await Assert.That(answer.Headers.Location?.ToString()).IsEqualTo("/login");
            if (where != "in the page's goal") await Assert.That(answer.Headers.GetValues("Set-Cookie").Single()).StartsWith("a=b;");
            await Until(() => IsThere("log.txt") && new System.IO.FileInfo(System.IO.Path.Combine(Dir, "log.txt")).Length == 3, "what runs after the request");
            await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "log.txt"))).IsEqualTo("302");
            await Assert.That(IsThere("after.txt")).IsFalse();
            foreach (var file in new[] { "log.txt", "made.txt" }) System.IO.File.Delete(System.IO.Path.Combine(Dir, file));
        }
        // the step that failed is told, though the visitor was sent on
        await Assert.That(reported().Contains("nothing.txt")).IsEqualTo(where == "in an event after a step that fails").Because(reported());
    }

    // a goal called before the request that cancels it: the page's goal never starts
    [Test]
    public async Task ACancelledRequest_NeverStartsItsGoal()
    {
        await Saved("Guard", "variable.set(Name=%x%, Value=1)", "on.cancel(Value=\"no\")");
        await Saved("Page", "file.save(Path=\"after.txt\", Value=\"x\")", "output.write(Data=\"page\")");
        var server = await Serve(Route("/page", "Page"), On("before", "Guard"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, ""));
        await Assert.That(IsThere("after.txt")).IsFalse();
    }

    // outside a request there is no answer to say anything of; the server's own headers are not a step's to say
    [Test]
    public async Task AHead_IsRefused_WhereItCantBe()
    {
        await Assert.That((await Run("response.set(Status=201)")).Error?.Key).IsEqualTo("NoRequest");

        await Saved("Page", "response.set(Header={\"Content-Length\": \"1\"})");
        await Saved("Odd", "response.set(Status=101)");
        var server = await Serve(Route("/page", "Page"), Route("/odd", "Odd"));
        await Assert.That((await Get(server, "/page")).Status).IsEqualTo(500);
        await Assert.That((await Get(server, "/odd")).Status).IsEqualTo(500);
    }

    // an error is not the page that failed: what that said of its answer doesn't go with it
    [Test]
    public async Task AnError_TakesNothingOfThePagesHead()
    {
        await Saved("Page", "response.set(Status=201, Header={\"Cache-Control\": \"public\"})", "response.cookie(Name=\"a\", Value=\"b\")", "error.throw(Message=\"no\", Status=409)");
        var server = await Serve(Route("/page", "Page"));

        var raw = await RawGet(server, "/page");

        await Assert.That(Status(raw)).IsEqualTo(409);
        await Assert.That(raw).DoesNotContain("Cache-Control").And.DoesNotContain("Set-Cookie").And.Contains("no");
    }

    // a file is what its format is, whole
    [Test]
    public async Task AFile_IsSentAsItsFormat()
    {
        var bytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 made up").Concat(new byte[] { 0, 255, 200 }).ToArray();
        await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(Dir, "terms.pdf"), bytes);
        await Saved("Page", "file.read(Path=\"terms.pdf\"); output.write(Data=%!data%)");
        var server = await Serve(Route("/page", "Page"));

        using var answer = await Client.GetAsync(Url(server, "/page"));

        await Assert.That(answer.Content.Headers.ContentType?.ToString()).IsEqualTo("application/pdf");
        await Assert.That((await answer.Content.ReadAsByteArrayAsync()).SequenceEqual(bytes)).IsTrue();
    }

    // what a template rendered is its characters, whatever format it is in: an svg is a picture, and never a file's name
    [Test]
    public async Task ARenderedSvg_IsSentAsItsCharacters()
    {
        await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, "seal.svg"), "<svg><text>{{ name }}</text></svg>");
        await Saved("Page", "ui.render(Template=\"seal.svg\", Parameter=[{name: \"a<b\"}]); output.write(Data=%!data%)");
        await Saved("Kept", "ui.render(Template=\"seal.svg\", Parameter=[{name: \"a<b\"}]); file.save(Path=\"kept.svg\", Value=%!data%)");
        var server = await Serve(Route("/page", "Page"), Route("/kept", "Kept"));

        using var answer = await Client.GetAsync(Url(server, "/page"));
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("<svg><text>a&lt;b</text></svg>");
        await Assert.That(answer.Content.Headers.ContentType?.MediaType).IsEqualTo("image/svg+xml");

        await Assert.That((await Get(server, "/kept")).Status).IsEqualTo(200);
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "kept.svg"))).IsEqualTo("<svg><text>a&lt;b</text></svg>");
    }
}
