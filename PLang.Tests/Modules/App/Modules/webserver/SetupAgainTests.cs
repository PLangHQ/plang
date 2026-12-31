namespace PLang.Tests.App.Modules.webserver;

/// <summary>The <c>on start</c> goal taken again when it changes, while the server runs. A change is a new <c>.pr</c> written
/// whole between two requests.</summary>
public class SetupAgainTests : ServerFixture
{
    private readonly Clock _clock = new();

    // all of it holds from one request on, within a second or two; an event runs once for a request, and a setting taken
    // out is what it was before anybody set it
    [Test]
    [Arguments("a route more")]
    [Arguments("a route less")]
    [Arguments("another goal for a route")]
    [Arguments("another before request")]
    [Arguments("a setting taken out")]
    public async Task AChangedSetup_IsTaken(string change)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Other", "output.write(Data=\"the other\")");
        await Saved("One", "file.append(Path=\"one.txt\", Value=\"x\")");
        await Saved("Two", "file.append(Path=\"two.txt\", Value=\"x\")");
        await Saved("Size", "output.write(Data=%!webserver.setting.request.size%)");
        string[] always = [Route("/size", "Size"), On("before", "One"), Setting("request.size", "\"20 kb\""), Route("/page", "Page")];
        await Saved("Configure", [.. always, Route("/less", "Page")]);
        var server = await Started("Configure");
        await Assert.That(await Get(server, "/less")).IsEqualTo((200, "the page"));
        await Assert.That((await Get(server, "/size")).Body).IsEqualTo("20 kB");

        await Saved("Configure", change switch
        {
            "a route more" => [.. always, Route("/less", "Page"), Route("/more", "Other")],
            "a route less" => always,
            "another goal for a route" => [.. always, Route("/less", "Other")],
            "another before request" => [Route("/size", "Size"), On("before", "Two"), Route("/page", "Page"), Route("/less", "Page")],
            _ => [Route("/size", "Size"), On("before", "One"), Route("/page", "Page"), Route("/less", "Page")],
        });
        await Taken(server);

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "the page"));
        await Assert.That((await Get(server, "/more")).Status).IsEqualTo(change == "a route more" ? 200 : 404);
        await Assert.That((await Get(server, "/less")).Status).IsEqualTo(change == "a route less" ? 404 : 200);
        await Assert.That((await Get(server, "/less")).Body).IsEqualTo(change switch
        { "a route less" => "", "another goal for a route" => "the other", _ => "the page" });
        await Assert.That((await Get(server, "/size")).Body).IsEqualTo(change is "another before request" or "a setting taken out" ? "16 kB" : "20 kB");

        var (one, two) = (Ran("one.txt"), Ran("two.txt"));
        await Get(server, "/page");
        await Assert.That((Ran("one.txt") - one, Ran("two.txt") - two)).IsEqualTo(change == "another before request" ? (0, 1) : (1, 0));
    }

    // a goal the setup calls built anew: it runs again. One only a page calls: it doesn't, and the page has the new goal
    [Test]
    [Arguments("a goal the setup calls", true)]
    [Arguments("a goal only a page calls", false)]
    public async Task OnlyAGoalThatRanInTheSetup_RunsItAgain(string goal, bool again)
    {
        await Saved("Inner", "output.write(Data=\"old\")");
        await Saved("Page", "goal.call(Name=\"Inner\")");
        await Saved("Routes", Route("/page", "Page"));
        await Saved("Configure", "file.append(Path=\"ran.txt\", Value=\"x\")", "goal.call(Name=\"Routes\")");
        var server = await Started("Configure");
        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "old"));

        if (again)
        {
            await Saved("Routes", Route("/page", "Page"), Route("/more", "Page"));
            await Taken(server);
            await Assert.That((await Get(server, "/more")).Status).IsEqualTo(200);
        }
        else
        {
            await Saved("Inner", "output.write(Data=\"new\")");
            await Until(async () => (await Get(server, "/page")).Body == "new", "the page's new goal");
            var setup = server.Setup;
            await Asked(server);
            await Assert.That(ReferenceEquals(server.Setup, setup)).IsTrue();
        }
        await Assert.That(Ran("ran.txt")).IsEqualTo(again ? 2 : 1);
    }

    // the old one answers, the error channel says why once for each change, and once it is put right the new one is taken
    [Test]
    [Arguments("it throws")]
    [Arguments("its .pr doesn't read")]
    [Arguments("its .pr is gone")]
    public async Task ASetupThatFails_LeavesTheOldOne_UntilItIsPutRight(string broken)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Route("/page", "Page"));
        var reported = Reported();
        var server = await Started("Configure");
        var pr = System.IO.Path.Combine(Dir, ".build", "configure.pr");

        for (var time = 1; time <= 2; time++)
        {
            if (broken == "it throws") await Saved("Configure", Route("/new", "Page"), $"error.throw(Message=\"no good {time}\")");
            else if (broken == "its .pr doesn't read") await System.IO.File.WriteAllTextAsync(pr, "{" + new string(' ', time));
            // gone, it can be gone once
            else if (time == 1) System.IO.File.Delete(pr);
            else break;

            await Until(async () => { _clock.Go(2); await Get(server, "/page"); return Times(reported()) == time; }, () => "the error channel, which has: " + reported());
            await Assert.That(await Get(server, "/page")).IsEqualTo((200, "the page"));
            await Assert.That((await Get(server, "/new")).Status).IsEqualTo(404);
            // asked again with nothing changed, it says no more
            await Asked(server);
            await Asked(server);
            await Assert.That(Times(reported())).IsEqualTo(time).Because(reported());
            if (broken == "it throws") await Assert.That(reported()).Contains($"no good {time}");
        }

        await Saved("Configure", Route("/page", "Page"), Route("/new", "Page"));
        await Taken(server);
        await Assert.That((await Get(server, "/new")).Status).IsEqualTo(200);
        await Assert.That((await Get(server, "/page")).Status).IsEqualTo(200);

        int Times(string said) => said.Split("the server stays as it was").Length - 1;
    }

    // a goal the new setup calls isn't there, or its file doesn't read: once that one is put right, the setup is taken,
    // though the setup's goal is as it was
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ASetupThatCallsWhatCantBeRead_IsTaken_OnceThatOneIsPutRight(bool isThere)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Route("/page", "Page"));
        var reported = Reported();
        var server = await Started("Configure");

        if (isThere)
        {
            await Saved("Routes", Route("/new", "Page"));
            await System.IO.File.WriteAllTextAsync(System.IO.Path.Combine(Dir, ".build", "routes.pr"), "{");
        }
        await Saved("Configure", Route("/page", "Page"), "goal.call(Name=\"Routes\")");
        await Until(async () => { _clock.Go(2); await Get(server, "/page"); return reported().Contains("the server stays as it was"); }, () => "the error channel, which has: " + reported());

        await Saved("Routes", Route("/new", "Page"));
        await Taken(server);
        await Assert.That((await Get(server, "/new")).Status).IsEqualTo(200);
    }

    // many requests while it changes: it runs once; no 404 for a route in both; never the new route without the new
    // before request; none waits for the setup
    [Test]
    public async Task ManyRequestsWhileItChanges_SeeOneSetupOrTheOther_AndNoneWaits()
    {
        await Saved("OldGuard", "response.set(Header={\"X-Guard\": \"old\"})");
        await Saved("NewGuard", "response.set(Header={\"X-Guard\": \"new\"})");
        await Saved("Old", "output.write(Data=\"old\")");
        await Saved("New", "output.write(Data=\"new\")");
        await Saved("Configure", On("before", "OldGuard"), Route("/both", "Old"));
        var server = await Started("Configure");

        // the new one stands in the middle of its run until it is let go, with its route and not yet its guard
        await Saved("Configure", "file.append(Path=\"ran.txt\", Value=\"x\")", Route("/both", "New"), Route("/more", "New"),
            "goal.call(Name=\"Wait\")", On("before", "NewGuard"));
        var go = await Waits("Wait");
        var seen = new System.Collections.Concurrent.ConcurrentBag<(string Page, int Status, string? Guard, string Body)>();
        using var stop = new System.Threading.CancellationTokenSource();
        var asking = Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
                foreach (var page in new[] { "/both", "/more" })
                {
                    _clock.Go(0.1);
                    using var answer = await Ask(server, page);
                    seen.Add((page, (int)answer.StatusCode, Header(answer, "X-Guard"), await answer.Content.ReadAsStringAsync()));
                }
        })));
        await Until(() => IsThere("ran.txt"), "the new setup to run");
        // none waits for it: they are answered while it stands
        var count = seen.Count;
        await Until(() => seen.Count > count + 200, "answers while the setup runs");
        await Assert.That(seen.Any(each => each.Body == "new")).IsFalse();
        go.SetResult();
        await Until(() => seen.Any(each => each.Body == "new"), "the new setup");
        count = seen.Count;
        await Until(() => seen.Count > count + 200, "answers after it");
        await stop.CancelAsync();
        await asking;

        await Assert.That(Ran("ran.txt")).IsEqualTo(1);
        var all = seen.Distinct().OrderBy(each => each.ToString()).ToList();
        // a 404 has no guard: nothing of the app's runs for it
        await Assert.That(all).IsEquivalentTo(new (string, int, string?, string)[]
        { ("/both", 200, "old", "old"), ("/both", 200, "new", "new"), ("/more", 404, null, ""), ("/more", 200, "new", "new") });
    }

    // a request running while it changes ends with the events and settings it began with, after request too
    [Test]
    public async Task ARequestThatRuns_EndsWithTheSetupItBeganWith()
    {
        await Saved("OldAfter", "file.append(Path=\"old.txt\", Value=\"x\")");
        await Saved("NewAfter", "file.append(Path=\"new.txt\", Value=\"x\")");
        var go = await Waits("Wait");
        await Saved("Slow", "file.save(Path=\"runs.txt\", Value=\"x\")", "goal.call(Name=\"Wait\")", "output.write(Data=%!webserver.setting.request.size%)");
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Setting("request.size", "\"20 kb\""), On("after", "OldAfter", "/slow"), Route("/slow", "Slow"), Route("/page", "Page"));
        var server = await Started("Configure");

        var slow = Get(server, "/slow");
        await Until(() => IsThere("runs.txt"), "the slow page");
        await Saved("Configure", Setting("request.size", "\"30 kb\""), On("after", "NewAfter", "/slow"), Route("/slow", "Slow"), Route("/page", "Page"));
        await Taken(server);
        go.SetResult();

        await Assert.That(await slow).IsEqualTo((200, "20 kB"));
        await Until(() => IsThere("old.txt"), "the old after request");
        await Assert.That(IsThere("new.txt")).IsFalse();
        await Assert.That(await Get(server, "/slow")).IsEqualTo((200, "30 kB"));
        await Until(() => IsThere("new.txt"), "the new after request");
        await Assert.That(Ran("old.txt")).IsEqualTo(1);
    }

    // what the old setup started in parallel is stopped once the last of its requests has ended; the new setup's runs
    [Test]
    public async Task WhatTheOldSetupStarted_IsStopped_AfterItsLastRequest()
    {
        var go = await Waits("Wait");
        await Saved("Slow", "file.save(Path=\"runs.txt\", Value=\"x\")", "goal.call(Name=\"Wait\")", "output.write(Data=\"slow\")");
        await Saved("Page", "output.write(Data=\"the page\")");
        var (old, @new) = (0, 0);
        await Runs("Old", async context => { while (true) { await Task.Delay(10, context.CancellationToken); old++; } });
        await Runs("New", async context => { while (true) { await Task.Delay(10, context.CancellationToken); @new++; } });
        string[] routes = [Route("/slow", "Slow"), Route("/page", "Page")];
        await Saved("Configure", [.. routes, "goal.call(Name=\"Old\", Parallel=true)"]);
        var server = await Started("Configure");
        await Until(() => old > 0, "the old one's work");

        var slow = Get(server, "/slow");
        await Until(() => IsThere("runs.txt"), "the slow page");
        await Saved("Configure", [.. routes, "goal.call(Name=\"New\", Parallel=true)"]);
        await Taken(server);
        await Until(() => @new > 0, "the new one's work");
        // a request of the old one still runs, so what it started does too
        var before = old;
        await Until(() => old > before, "the old one's work to go on");

        go.SetResult();
        await Assert.That(await slow).IsEqualTo((200, "slow"));
        await Until(async () =>
        {
            var (oldWas, newWas) = (old, @new);
            await Until(() => @new > newWas + 5, "the new one's work to go on");
            return old == oldWas;
        }, "the old one's work to stop");
    }

    // a route added on the running server stays, by the app and by a page's goal; at the setup's address it is the one
    // that answers; a setup's route removed on the running server is back
    [Test]
    [Arguments("added by the app")]
    [Arguments("added by a page's goal")]
    [Arguments("added at an address the setup has")]
    [Arguments("a setup's route removed")]
    public async Task WhatWasDoneOnTheRunningServer_AfterASetupAgain(string done)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Other", "output.write(Data=\"the other\")");
        await Saved("Adds", Route("/added", "Other"));
        await Saved("Configure", Route("/page", "Page"), Route("/add", "Adds"));
        var server = await Started("Configure");
        await App.actor.list.User.Context.Variable.Set("server", server);

        await Assert.That(await (done switch
        {
            "added by the app" => Done(Route("/added", "Other", ", Webserver=%server%")),
            "added by a page's goal" => Asks("/add"),
            "added at an address the setup has" => Done(Route("/page", "Other", ", Webserver=%server%")),
            _ => Done("route.remove(Path=\"/page\", Webserver=%server%)"),
        })).IsTrue();
        await Held(isAgain: false);

        await Saved("Configure", Route("/page", "Page"), Route("/add", "Adds"), Route("/more", "Page"));
        await Taken(server);
        await Assert.That((await Get(server, "/more")).Status).IsEqualTo(200);
        await Held(isAgain: true);

        async Task Held(bool isAgain)
        {
            var (address, answer) = done switch
            {
                "added at an address the setup has" => ("/page", (200, "the other")),
                "a setup's route removed" => ("/page", isAgain ? (200, "the page") : (404, "")),
                _ => ("/added", (200, "the other")),
            };
            await Assert.That(await Get(server, address)).IsEqualTo(answer);
        }

        async Task<bool> Done(string step) => (await Run(step)) is var ran && ran.Success ? true : throw new System.Exception(Why(ran));
        async Task<bool> Asks(string page) => (await Get(server, page)).Status == 200;
    }

    // on start call X size=%size%, %size% another by then: the setup is given what it was given at the start
    [Test]
    public async Task TheSetupAgain_IsGivenWhatItWasGivenAtTheStart()
    {
        await Saved("Page", "output.write(Data=%!webserver.setting.request.size%)");
        await Saved("Configure", "variable.set(Name=%!webserver.setting.request.size%, Value=%size%)", Route("/page", "Page"));
        await App.actor.list.User.Context.Variable.Set("wanted", "20 kb");
        var server = await Started("Configure", ", Parameter=[{size: %wanted%}]");
        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "20 kB"));

        await App.actor.list.User.Context.Variable.Set("wanted", "30 kb");
        await Saved("Configure", "variable.set(Name=%!webserver.setting.request.size%, Value=%size%)", Route("/page", "Page"), Route("/more", "Page"));
        await Taken(server);
        await Assert.That(await Get(server, "/more")).IsEqualTo((200, "20 kB"));
    }

    // another http.port or connection.concurrent: the error channel says it takes a restart and the server goes on; the
    // same as before: nothing
    [Test]
    [Arguments("http.port", true)]
    [Arguments("connection.concurrent", true)]
    [Arguments("the same as before", false)]
    public async Task WhatIsReadAsThePortsOpen_TakesARestart_AndIsSaid(string setting, bool said)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        string[] now = [Setting("http.port", "0"), Setting("connection.concurrent", "50"), Route("/page", "Page")];
        await Saved("Configure", now);
        Goes(_clock);
        var certificate = new MadeCertificate();
        Put("certificate.pem", certificate.Text);
        Put("key.pem", certificate.Key);
        var started = await Run("webserver.start(Host=\"plang.test\", Port=0, Certificate=\"certificate.pem\", Key=\"key.pem\", OnStart=goal.call(Name=\"Configure\"))");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        var server = (global::app.module.webserver.type.webserver.@this)(await started.Value())!;
        var reported = Reported();

        now[0] = Setting("http.port", setting == "http.port" ? Free().ToString() : "0");
        now[1] = Setting("connection.concurrent", setting == "connection.concurrent" ? "60" : "50");
        await Saved("Configure", [.. now, Route("/more", "Page")]);
        await Taken(server, () => RawSecure(server, "GET /page HTTP/1.1", "Host: plang.test", "Connection: close"));

        await Assert.That(reported().Contains("takes a restart")).IsEqualTo(said).Because(reported());
        if (said) await Assert.That(reported()).Contains(setting);
        await Assert.That(Status(await RawSecure(server, "GET /more HTTP/1.1", "Host: plang.test", "Connection: close"))).IsEqualTo(200);
        await Assert.That(Status(await RawHead(server.Http!.Port.ToInt32(), "GET /page HTTP/1.1", "Host: plang.test"))).IsEqualTo(308);
    }

    // the new setup stops the server: it stops
    [Test]
    public async Task ASetupAgainThatStopsTheServer_StopsIt()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Route("/page", "Page"));
        var reported = Reported();
        var server = await Started("Configure");

        await Saved("Configure", Route("/page", "Page"), "webserver.stop(Webserver=%!webserver%)");
        await Until(async () =>
        {
            if (server.HasEnded) return true;
            _clock.Go(2);
            try { await Get(server, "/page"); }
            catch (HttpRequestException) { }
            return false;
        }, () => "the server to stop, which said: " + reported());
        await Until(async () => !await Connects(System.Net.IPAddress.Loopback, server.Port.ToInt32()), "the port to close");
        await Assert.That(reported()).IsEqualTo("");
    }

    // held memory after 200 changes, against after 20: doesn't grow
    [Test, NotInParallel]
    public async Task HeldMemory_DoesntGrowWithChanges()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Route("/page", "Page"));
        var server = await Started("Configure");
        // the same two, one after the other, so what the files hold is the same
        await Changes(20);
        var before = Held();
        await Changes(180);
        var grown = Held() - before;

        // a setup left behind is an app: 35 kb of it
        await Assert.That(grown).IsLessThan(180 * 17_000L).Because($"180 changes left {grown:N0} bytes");

        async Task Changes(int count)
        {
            for (var i = 0; i < count; i++)
            {
                await Saved("Configure", i % 2 == 0 ? [Route("/page", "Page"), Route("/more", "Page")] : [Route("/page", "Page")]);
                _clock.Go(2);
                var setup = server.Setup;
                await Until(async () => { await Get(server, "/page"); return !ReferenceEquals(server.Setup, setup); }, $"change {i}");
                if (await Get(server, "/more") is var (status, _) && status != (i % 2 == 0 ? 200 : 404)) Assert.Fail($"change {i}: {status}");
            }
        }

        static long Held()
        {
            var least = long.MaxValue;
            for (var i = 0; i < 3; i++)
            {
                System.GC.Collect();
                System.GC.WaitForPendingFinalizers();
                least = System.Math.Min(least, System.GC.GetTotalMemory(forceFullCollection: true));
            }
            return least;
        }
    }

    // the setup changes, and what is asked then is a file, or an address with no route yet: it runs again, and the next
    // request there is answered by the new route
    [Test]
    [Arguments("/a.txt", 200)]
    [Arguments("/new", 404)]
    public async Task WhateverIsAsked_AsksWhetherTheSetupChanged(string asked, int status)
    {
        Put("a.txt", "a file");
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Static("/a.txt"));
        var server = await Started("Configure");
        var setup = server.Setup;

        await Saved("Configure", Static("/a.txt"), Route("/new", "Page"));
        _clock.Go(2);
        // the one that asks is answered as before
        await Assert.That((await Get(server, asked)).Status).IsEqualTo(status);
        await Until(() => !ReferenceEquals(server.Setup, setup), "the new setup");
        await Assert.That(await Get(server, "/new")).IsEqualTo((200, "the page"));
    }

    // The server started on a free port by a step that calls `goal`, on disk already, with the `options` that follow.
    private async Task<global::app.module.webserver.type.webserver.@this> Started(string goal, string options = "")
    {
        Goes(_clock);
        var started = await Run($"webserver.start(Port=0, OnStart=goal.call(Name=\"{goal}\"{options}))");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        return (global::app.module.webserver.type.webserver.@this)(await started.Value())!;
    }

    // Asks until the server is set up anew.
    private async Task Taken(global::app.module.webserver.type.webserver.@this server, System.Func<Task>? ask = null)
    {
        var setup = server.Setup;
        await Until(async () =>
        {
            _clock.Go(2);
            await (ask?.Invoke() ?? Get(server, "/page"));
            return !ReferenceEquals(server.Setup, setup);
        }, "the new setup");
    }

    // Asks for as long as the server asks its goals once more.
    private async Task Asked(global::app.module.webserver.type.webserver.@this server)
    {
        _clock.Go(2);
        await Get(server, "/page");
        await Task.Delay(300);
    }

    private static Task Until(System.Func<Task<bool>> there, string what) => Until(there, () => what);

    private static async Task Until(System.Func<Task<bool>> there, System.Func<string> what)
    {
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (!await there())
        {
            if (limit.Elapsed > System.TimeSpan.FromSeconds(20)) throw new System.TimeoutException($"waited 20 seconds for {what()}");
            await Task.Delay(20);
        }
    }

    // How many times what appends to `file` ran.
    private int Ran(string file)
    {
        var path = System.IO.Path.Combine(Dir, file);
        if (!System.IO.File.Exists(path)) return 0;
        using var stream = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
        return (int)stream.Length;
    }
}
