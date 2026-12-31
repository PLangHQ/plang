namespace PLang.Tests.App.Modules.webserver;

/// <summary>Events on a file, the pattern they are written with, and a file a goal writes out.</summary>
public class FileEventTests : ServerFixture
{
    // 100 files with no event on their address, under a `before request` with no address and an event on another one: no
    // app is made, and LoadUser doesn't run
    [Test, NotInParallel]
    public async Task AFileWithNoEventOnItsAddress_MakesNoApp()
    {
        for (var i = 0; i < 100; i++) Put($"img/{i}.png", $"file {i}");
        Put("other/a.png", "other");
        await Saved("LoadUser", "file.append(Path=\"ran.txt\", Value=\"x\")");
        await Saved("Other", "file.append(Path=\"other.txt\", Value=\"x\")");
        var server = await Serve(Static("/**"), On("before", "LoadUser"), On("before", "Other", "/other/**"));

        for (var i = 0; i < 100; i++) await Assert.That(await Get(server, $"/img/{i}.png")).IsEqualTo((200, $"file {i}"));

        await Assert.That(IsThere("ran.txt")).IsFalse();
        // a file takes less than two births of an app, and one that made an app would take that and one more: halfway
        var born = await Took(async () => await server.Setup.Make(new Answer()).DisposeAsync());
        await Assert.That(await Took(() => Asked(server, "GET", "/img/1.png"))).IsLessThan(born * 9 / 4);
        // with one, all that is bound runs, and an app is made for it
        await Assert.That(await Get(server, "/other/a.png")).IsEqualTo((200, "other"));
        await Assert.That(IsThere("ran.txt") && IsThere("other.txt")).IsTrue();
        await Assert.That(await Took(() => Asked(server, "GET", "/other/a.png"))).IsGreaterThan(born * 9 / 4);

        // the bytes `work` allocates, on whatever thread, at its least of twenty
        static async Task<long> Took(System.Func<Task> work)
        {
            var least = long.MaxValue;
            for (var i = 0; i < 20; i++)
            {
                var before = System.GC.GetTotalAllocatedBytes(precise: true);
                await work();
                least = System.Math.Min(least, System.GC.GetTotalAllocatedBytes(precise: true) - before);
            }
            return least;
        }
    }

    // the guard does nothing: sent; redirects: 302; throws with 403: 403; cancels as its last step: not sent
    [Test]
    [Arguments("does nothing", 200)]
    [Arguments("redirects", 302)]
    [Arguments("throws 403", 403)]
    [Arguments("cancels", null)]
    public async Task TheGuardOnAFile_DecidesWhatIsSent(string guard, int? status)
    {
        Put("video/film.mp4", "the film");
        await Saved("Guard", guard switch
        {
            "does nothing" => "variable.set(Name=%x%, Value=1)",
            "redirects" => "response.redirect(Url=\"/login\")",
            "throws 403" => "error.throw(Message=\"not yours\", Status=403)",
            _ => "on.cancel(Value=\"no\")",
        });
        var server = await Serve(Static("/video/*"), On("before", "Guard", "/video/**"));

        using var answer = await Ask(server, "/video/film.mp4");
        var body = await answer.Content.ReadAsStringAsync();

        if (status != null) await Assert.That((int)answer.StatusCode).IsEqualTo(status.Value);
        await Assert.That(body).IsEqualTo(guard switch { "does nothing" => "the film", "throws 403" => "not yours", _ => "" });
        if (guard == "redirects") await Assert.That(Header(answer, "Location")).IsEqualTo("/login");
        // nothing of the file is in an answer that isn't it
        if (guard != "does nothing") await Assert.That(Header(answer, "ETag")).IsNull();
    }

    // the guard runs for each, every time
    [Test]
    [Arguments("a 304")]
    [Arguments("a part")]
    [Arguments("a HEAD")]
    [Arguments("//video//film.mp4")]
    [Arguments("/VIDEO/film.mp4")]
    [Arguments("/video%2Ffilm.mp4")]
    [Arguments("/x/../video/film.mp4")]
    [Arguments("/video/film.mp4/")]
    public async Task TheGuard_RunsHoweverTheFileIsAskedFor(string asked)
    {
        Put("video/film.mp4", "the film");
        await Saved("Guard", "file.append(Path=\"ran.txt\", Value=\"x\")", "error.throw(Message=\"not yours\", Status=403)");
        await Saved("Let", "file.append(Path=\"ran.txt\", Value=\"x\")");
        // a 304, a part and a HEAD are what the file is sent as, so there the guard lets it be
        var isLet = asked.StartsWith("a ");
        var server = await Serve(Static("/**", "30d"), On("before", isLet ? "Let" : "Guard", "/video/**"));
        var raw = "";

        for (var ask = 1; ask <= 2; ask++)
        {
            raw = await Raw(server, [$"{(asked == "a HEAD" ? "HEAD" : "GET")} {(isLet ? "/video/film.mp4" : asked)} HTTP/1.1", "Host: localhost", "Connection: close",
                .. asked == "a 304" ? new[] { "If-None-Match: *" } : asked == "a part" ? ["Range: bytes=4-7"] : []]);

            await Assert.That(IsThere("ran.txt")).IsTrue().Because(raw);
            await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "ran.txt"))).IsEqualTo(new string('x', ask)).Because(raw);
        }

        await Assert.That(Status(raw)).IsEqualTo(asked switch { "a 304" => 304, "a part" => 206, "a HEAD" => 200, _ => 403 });
        await Assert.That(raw).DoesNotContain("the film");
    }

    // `before request to /product/%id%` and `/product/%id%(number)` run for /product/5, and for /product/abc too
    [Test]
    [Arguments("/product/%id%", "/product/5")]
    [Arguments("/product/%id%", "/product/abc")]
    [Arguments("/product/%id%(number)", "/product/5")]
    [Arguments("/product/%id%(number)", "/product/abc")]
    public async Task APatternWithAValue_CoversWhatItsRouteWould(string pattern, string asked)
    {
        await Saved("Guard", "output.write(Data=\"guarded, \")");
        await Saved("Page", "output.write(Data=\"page\")");
        var server = await Serve(Route("/product/%name%", "Page"), Route("/product", "Page"), Route("/product/%name%/more", "Page"), On("before", "Guard", pattern));

        await Assert.That(await Get(server, asked)).IsEqualTo((200, "guarded, page"));
        // it covers one name, as its route does
        await Assert.That(await Get(server, "/product")).IsEqualTo((200, "page"));
        await Assert.That(await Get(server, asked + "/more")).IsEqualTo((200, "page"));
    }

    // {id}, a % alone, a ?: refused, the error naming what is wrong
    [Test]
    [Arguments("/product/{id}", "{")]
    [Arguments("/product/%", "%")]
    [Arguments("/product/?", "?")]
    public async Task APatternThatCouldCoverNothing_IsRefused_NamingIt(string pattern, string named)
    {
        await Saved("Guard", "output.write(Data=\"guarded, \")");
        await Saved("Configure", On("before", "Guard", pattern));

        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))");

        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Key).IsEqualTo("PatternRefused").Because(started.Error.Message);
        // the name that is wrong, and the sign in it
        await Assert.That(started.Error.Message).Contains($"'{pattern["/product/".Length..]}'").And.Contains(named);
    }

    // which addresses a pattern with stars covers, the folder it names among them
    [Test]
    [Arguments("/a/*", "/a", true)]
    [Arguments("/a/*", "/a/b", true)]
    [Arguments("/a/*", "/a/b/c", false)]
    [Arguments("/a/**/c", "/a/c", true)]
    [Arguments("/a/**/c", "/a/b/c/b/c", true)]
    [Arguments("/a/**/c", "/a/b", false)]
    [Arguments("/a/b*", "/a/BC", true)]
    [Arguments("/a/b*", "/a/c", false)]
    public async Task APatternWithAStar_CoversWhatItNames(string pattern, string asked, bool runs)
    {
        await Saved("Guard", "output.write(Data=\"guarded, \")");
        await Saved("Page", "output.write(Data=\"page\")");
        var server = await Serve(Route("/%a%", "Page"), Route("/%a%/%b%", "Page"), Route("/%a%/%b%/%c%", "Page"),
            Route("/%a%/%b%/%c%/%d%/%e%", "Page"), On("before", "Guard", pattern));

        await Assert.That(await Get(server, asked)).IsEqualTo((200, runs ? "guarded, page" : "page"));
    }

    // `set response header` in the guard is on the file's answer
    [Test]
    public async Task AHeaderTheGuardSets_IsOnTheFilesAnswer()
    {
        Put("video/film.mp4", "the film");
        await Saved("Guard", "response.set(Header={\"X-Made-Up\": \"yes\", \"Cache-Control\": \"no-store\"})");
        var server = await Serve(Static("/video/*"), On("before", "Guard", "/video/**"));

        using var answer = await Ask(server, "/video/film.mp4");

        await Assert.That(Header(answer, "X-Made-Up")).IsEqualTo("yes");
        // what a goal said of it stands
        await Assert.That(Header(answer, "Cache-Control")).IsEqualTo("no-store");
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo("the film");
    }

    // `after request to /video/**` runs when the file has been sent, with its status and duration
    [Test]
    public async Task AfterRequest_RunsWhenTheFileIsSent_WithStatusAndDuration()
    {
        const long length = 40L << 20;
        PutBig("video/film.mp4", length);
        await Saved("Log", "file.save(Path=\"log.txt\", Value=\"%!event!item.status% %!event!item.duration%\")");
        var server = await Serve(Static("/video/*"), On("after", "Log", "/video/**"));

        using (var answer = await Ask(server, "/video/film.mp4"))
        {
            await using var stream = await answer.Content.ReadAsStreamAsync();
            await stream.ReadExactlyAsync(new byte[1000]);
            await Task.Delay(1100);
            // it is still being sent
            await Assert.That(IsThere("log.txt")).IsFalse();
            await stream.CopyToAsync(System.IO.Stream.Null);
        }

        await Until(() => IsThere("log.txt") && System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "log.txt")).Contains(' '), "the goal after the request");
        var log = System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "log.txt")).Split(' ', 2);
        await Assert.That(log[0]).IsEqualTo("200");
        // the seconds it took to be fetched are in it
        await Assert.That(log[1]).Matches("^[1-9][0-9.]* ?s").Because(log[1]);
    }

    // the file's sending throws, or takes longer than all the time there is: what the guard started on its own has what was
    // left of the request's time when the sending began, no less and no more
    [Test]
    [Arguments("throws")]
    [Arguments("is slow")]
    public async Task WhatTheGuardStarted_HasWhatIsLeftOfTheTime_HoweverTheSendingEnds(string sending)
    {
        Put("video/film.mp4", "the film");
        await Saved("Work", "timer.sleep(Duration=\"4s\")", "file.save(Path=\"within.txt\", Value=\"x\")", "timer.sleep(Duration=\"2s\")", "file.save(Path=\"over.txt\", Value=\"x\")");
        await Saved("Guard", "goal.call(Name=\"Work\", Parallel=true)", "timer.sleep(Duration=\"2s\")");
        var server = await Serve("variable.set(Name=%!webserver.setting.request.timeout%, Value=\"3s\")", Static("/video/*"), On("before", "Guard", "/video/**"));

        // two of the three seconds are the guard's: the work is cut at 3 when the sending takes no time, at 5 when it takes 2
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await Asked(server, "GET", "/video/film.mp4", sending: async () =>
        {
            if (sending == "throws") throw new System.IO.IOException("made up");
            await Task.Delay(2000);
        });

        await Assert.That(clock.Elapsed).IsLessThan(System.TimeSpan.FromSeconds(sending == "throws" ? 3.9 : 5.9));
        await Assert.That(IsThere("within.txt")).IsEqualTo(sending == "is slow");
        await Task.Delay(1500);
        await Assert.That(IsThere("over.txt")).IsFalse();
    }

    // a goal writes out a big file: not held in memory
    [Test, NotInParallel]
    public async Task ABigFileAGoalWritesOut_IsNotHeld()
    {
        const long length = 200L << 20;
        PutBig("film.mp4", length);
        await Saved("Page", "file.read(Path=\"film.mp4\"); output.write(Data=%!data%)");
        var server = await Serve(Route("/film", "Page"));
        await Read(server, "/film");

        var (allocated, sent) = await Read(server, "/film");

        await Assert.That(sent).IsEqualTo(length);
        await Assert.That(allocated).IsLessThan(8L << 20);
    }

    // asked for a part: the part; after something else has been written: the whole file; with status 201 set before
    // it: the whole file with 201
    [Test]
    [Arguments("a part asked for", 206)]
    [Arguments("after another write", 200)]
    [Arguments("status 201 before it", 201)]
    public async Task AFileAGoalWritesOut_AnswersAsAsked(string how, int status)
    {
        Put("film.mp4", "the film");
        const string write = "file.read(Path=\"film.mp4\"); output.write(Data=%!data%)";
        await Saved("Page", how switch
        {
            "after another write" => ["output.write(Data=\"first, \")", write],
            "status 201 before it" => ["response.set(Status=201)", write],
            _ => [write],
        });
        var server = await Serve(Route("/film", "Page"));

        using var answer = await Ask(server, "/film", "GET", "Range: bytes=4-7");

        await Assert.That((int)answer.StatusCode).IsEqualTo(status);
        await Assert.That(await answer.Content.ReadAsStringAsync()).IsEqualTo(how switch { "a part asked for" => "film", "after another write" => "first, the film", _ => "the film" });
        await Assert.That(Header(answer, "Content-Range")).IsEqualTo(status == 206 ? "bytes 4-7/8" : null);
    }

    // a goal or a .env the goal chose itself is sent
    [Test]
    [Arguments("Start.goal")]
    [Arguments(".env")]
    public async Task AGoalMayWriteOutAGoalOrADotFile(string name)
    {
        Put(name, "Start\n- write out \"made up\"\n");
        await Saved("Page", $"file.read(Path=\"{name}\"); output.write(Data=%!data%)");
        var server = await Serve(Route("/page", "Page"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "Start\n- write out \"made up\"\n"));
    }

    // a file outside the app is refused: nothing of it is in the answer
    [Test]
    public async Task AFileOutsideTheApp_AGoalWritesOut_IsRefused()
    {
        await Rooted();
        var outside = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang-outside-" + System.Guid.NewGuid().ToString("N") + ".mp4");
        await System.IO.File.WriteAllTextAsync(outside, "not yours");
        try
        {
            await Saved("Page", $"file.read(Path=\"/{outside}\"); output.write(Data=%!data%)");
            var reported = Reported();
            var server = await Serve(Route("/page", "Page"));

            var raw = await RawGet(server, "/page");

            await Assert.That(Status(raw)).IsEqualTo(500);
            await Assert.That(raw).DoesNotContain("not yours").And.DoesNotContain(outside);
            await Until(() => reported().Contains(outside), "the refusal on the error channel");
        }
        finally { System.IO.File.Delete(outside); }
    }

    // `before request` means every request, and never makes an app for a file; `before request to /**` names all of them
    [Test]
    public async Task AGuardOnEveryAddress_GuardsAFile_BesideOneWithNone()
    {
        Put("a.txt", "a");
        await Saved("Load", "file.append(Path=\"ran.txt\", Value=\"load \")");
        await Saved("Guard", "file.append(Path=\"ran.txt\", Value=\"guard\")");
        var server = await Serve(Static("/**"), On("before", "Load"), On("before", "Guard", "/**"));

        await Assert.That(await Get(server, "/a.txt")).IsEqualTo((200, "a"));

        await Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(Dir, "ran.txt"))).IsEqualTo("load guard");
    }
}
