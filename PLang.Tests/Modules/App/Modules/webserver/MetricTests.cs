using Metric = global::app.module.webserver.type.metric.@this;
using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a server and each of its routes count of what they answer. Times are handed to the numbers themselves,
/// and a clock the test moves says how old they are.</summary>
public class MetricTests : ServerFixture
{
    private readonly Clock _clock = new();

    // ten requests with known times: count, error, p50, p90, p95, p99 within a quarter of the true one, max exact, in ms
    [Test]
    public async Task TenKnownTimes_GiveTheirNumbers()
    {
        var metric = Made();
        // in no order, and far apart, so a percentile is one of them
        double[] times = [37.5, 0.4, 900, 3, 12, 150, 1.5, 6.25, 71, 4321.5];
        foreach (var (index, time) in times.Index()) metric.Count(System.TimeSpan.FromMilliseconds(time), isError: index % 5 == 0);

        foreach (var span in new[] { metric.Hour, metric.Day })
        {
            await Assert.That((span.Count.ToInt32(), span.Error.ToInt32())).IsEqualTo((10, 2));
            await Assert.That(span.P50!.ToDouble()).IsBetween(12 * 0.75, 12 * 1.25);
            await Assert.That(span.P90!.ToDouble()).IsBetween(900 * 0.75, 900 * 1.25);
            await Assert.That(span.P95!.ToDouble()).IsBetween(4321.5 * 0.75, 4321.5 * 1.25);
            await Assert.That(span.P99!.ToDouble()).IsBetween(4321.5 * 0.75, 4321.5 * 1.25);
            await Assert.That(span.Max!.ToDouble()).IsEqualTo(4321.5);
        }
        // whatever a time is, up to the longest a route may be given, what is said of it is within a quarter
        for (var time = 0.06; time < 86_400_000; time *= 1.07)
        {
            var one = Made();
            one.Count(System.TimeSpan.FromMilliseconds(time), false);
            one.Count(System.TimeSpan.FromMilliseconds(time * 2), false);
            await Assert.That(one.Hour.P50!.ToDouble()).IsBetween(time * 0.75, time * 1.25);
        }
    }

    // over http: what is answered is fed to the numbers
    [Test]
    public async Task ARequestOverHttp_IsCounted()
    {
        await Saved("Page", "timer.sleep(Duration=\"50ms\")", "output.write(Data=\"the page\")");
        var server = await Serve(Route("/page", "Page"));
        await Assert.That((await Get(server, "/page")).Status).IsEqualTo(200);
        await Until(() => server.Metric.Hour.Count.ToInt32() == 1, "the count");

        foreach (var span in new[] { server.Metric.Hour, server.Metric.Day, (await Of(server, "/page"))!.Hour })
        {
            await Assert.That((span.Count.ToInt32(), span.Error.ToInt32())).IsEqualTo((1, 0));
            await Assert.That(span.Max!.ToDouble()).IsBetween(50, 20_000);
            await Assert.That(span.P95!.ToDouble()).IsBetween(span.Max.ToDouble() * 0.75, span.Max.ToDouble());
        }
        // as a step reads it, and writes it out
        await App.actor.list.User.Context.Variable.Set("server", server);
        Listen();
        await (await Run("output.write(Data=%server.metric.hour%)")).IsSuccess();
        await Assert.That(Output).Contains("\"count\":1").And.Contains("\"p95\":");
    }

    // each status counts; only 500 and over are an error
    [Test]
    [Arguments(200, false)]
    [Arguments(302, false)]
    [Arguments(404, false)]
    [Arguments(401, false)]
    [Arguments(500, true)]
    [Arguments(503, true)]
    public async Task EachStatusCounts_AndFrom500IsAnError(int status, bool isError)
    {
        await Saved("Page", status switch
        {
            200 => "output.write(Data=\"the page\")",
            302 => "response.redirect(Url=\"/else\")",
            500 => "file.read(Path=\"none.txt\")",
            _ => $"error.throw(Message=\"no\", Status={status})",
        });
        var server = await Serve(Route("/page", "Page"));

        await Assert.That((await Get(server, "/page")).Status).IsEqualTo(status);
        await Until(() => server.Metric.Hour.Count.ToInt32() == 1, "the count");
        await Assert.That(server.Metric.Hour.Error.ToInt32()).IsEqualTo(isError ? 1 : 0);
        await Assert.That((await Of(server, "/page"))!.Hour.Error.ToInt32()).IsEqualTo(isError ? 1 : 0);
    }

    // files, an address with no route and a redirect to the one address are not in the server's numbers; a static route
    // has its own
    [Test]
    [Arguments("a file")]
    [Arguments("an address with no route")]
    [Arguments("a redirect to the one address")]
    public async Task WhatIsntAGoals_IsNotInTheServersNumbers(string asked)
    {
        Put("a.txt", "a file");
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await ServeAt("plang.test", [Static("/a.txt"), Route("/page", "Page")]);
        var (path, host, status) = asked switch
        {
            "a file" => ("/a.txt", "plang.test", 200),
            "an address with no route" => ("/none", "plang.test", 404),
            _ => ("/page", "www.plang.test", 308),
        };
        await Assert.That(Status(await Raw(server, $"GET {path} HTTP/1.1", $"Host: {host}", "Connection: close"))).IsEqualTo(status);
        // what is counted after it is all there is
        await Assert.That(Status(await Raw(server, "GET /page HTTP/1.1", "Host: plang.test", "Connection: close"))).IsEqualTo(200);
        await Until(() => server.Metric.Hour.Count.ToInt32() == 1, "the count");

        await Assert.That((await Of(server, "/page"))!.Hour.Count.ToInt32()).IsEqualTo(1);
        if (asked == "a file") await Until(() => Of(server, "/a.txt").Result!.Hour.Count.ToInt32() == 1, "the file's count");
        else await Assert.That((await Of(server, "/a.txt"))!.Hour.Count.ToInt32()).IsEqualTo(0);
        await Assert.That(await Of(server, "/none")).IsNull();
    }

    // route["/product/%id%"] counts every product; ["/order"] the GET's, ["POST /order"] the POST's; an address with no
    // route is said as any missing member is
    [Test]
    [Arguments("/product/%id%")]
    [Arguments("/order")]
    [Arguments("POST /order")]
    [Arguments("/nothing")]
    public async Task ARouteIsAskedByTheAddressTheStepWrote(string address)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Read", $"variable.set(Name=%count%, Value=%!webserver.route[\"{address}\"].metric.hour.count%)", "output.write(Data=%count%)");
        await Saved("Missing", "variable.set(Name=%count%, Value=%!webserver.nothing.metric.hour.count%)", "output.write(Data=%count%)");
        var server = await Serve(Route("/order", "Page", ", Method=\"POST\", Unsigned=true"), Route("/product/%id%", "Page"), Route("/order", "Page"),
            Route("/read", "Read"), Route("/missing", "Missing"));
        await Get(server, "/product/5");
        await Get(server, "/product/6");
        await Get(server, "/order");
        for (var i = 0; i < 3; i++) await Send(server, "POST", "/order");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 6, "the counts");

        // the step's own variable, set or not, says nothing of it: %id% is a part of the route's name
        await App.actor.list.User.Context.Variable.Set("server", server);
        var ran = await Run($"variable.set(Name=%count%, Value=%server.route[\"{address}\"].metric.hour.count%)");
        if (address == "/nothing")
        {
            // as any member that isn't there is
            var missing = await Run("variable.set(Name=%count%, Value=%server.nothing.metric.hour.count%)");
            await Assert.That((ran.Success, ran.Error?.Key)).IsEqualTo((missing.Success, missing.Error?.Key));
            await Assert.That((await Get(server, "/read")).Status).IsEqualTo((await Get(server, "/missing")).Status);
            return;
        }
        await Assert.That(ran.Success).IsTrue().Because(Why(ran));
        var count = address switch { "/product/%id%" => "2", "/order" => "1", _ => "3" };
        await Assert.That(await Held("count")).IsEqualTo(count);
        await Assert.That(await Get(server, "/read")).IsEqualTo((200, count));
    }

    // an hour and a minute later: gone from hour, still in day; a day and an hour later: gone from both
    [Test]
    [Arguments(61, false, true)]
    [Arguments(25 * 60, false, false)]
    public async Task WhatIsOld_IsLetGo(int minutesLater, bool inHour, bool inDay)
    {
        var metric = Made();
        for (var i = 0; i < 3; i++) metric.Count(System.TimeSpan.FromMilliseconds(10), i == 0);
        _clock.Go(minutesLater * 60);

        await Assert.That((metric.Hour.Count.ToInt32(), metric.Hour.Error.ToInt32())).IsEqualTo(inHour ? (3, 1) : (0, 0));
        await Assert.That((metric.Day.Count.ToInt32(), metric.Day.Error.ToInt32())).IsEqualTo(inDay ? (3, 1) : (0, 0));
        await Assert.That(metric.Day.Max?.ToDouble()).IsEqualTo(inDay ? 10d : null);
        // one that comes now is there, beside what is left
        metric.Count(System.TimeSpan.FromMilliseconds(20), false);
        await Assert.That((metric.Hour.Count.ToInt32(), metric.Day.Count.ToInt32())).IsEqualTo((1, inDay ? 4 : 1));
    }

    // what is counted for a day and more is held in no more room than a day's
    [Test]
    public async Task TheLastHour_IsNeverShortOfWhatCameInIt()
    {
        var metric = Made();
        for (var minute = 0; minute < 30 * 60; minute++)
        {
            metric.Count(System.TimeSpan.FromMilliseconds(minute % 50 + 1), false);
            await Assert.That(metric.Hour.Count.ToInt32()).IsBetween(System.Math.Min(minute + 1, 59), 60);
            await Assert.That(metric.Day.Count.ToInt32()).IsBetween(System.Math.Min(minute + 1, 24 * 60 - 1), 25 * 60);
            _clock.Go(60);
        }
    }

    // nothing asked yet: count 0, p50 and max empty
    [Test]
    public async Task NothingAskedYet_CountsZero_AndHasNoTimes()
    {
        var server = await Serve(Static("/a.txt"));
        foreach (var span in new[] { server.Metric.Hour, server.Metric.Day, (await Of(server, "/a.txt"))!.Day })
        {
            await Assert.That((span.Count.ToInt32(), span.Error.ToInt32())).IsEqualTo((0, 0));
            await Assert.That(new[] { span.P50, span.P90, span.P95, span.P99, span.Max }.All(each => each is null)).IsTrue();
        }
        await App.actor.list.User.Context.Variable.Set("server", server);
        Listen();
        foreach (var member in new[] { "p50", "max" })
            await (await Run($"condition.if(Left=%server.metric.hour.{member}%, Operator=\"isempty\") {{ output.write(Data=\"{member} is empty.\") }}")).IsSuccess();
        await Assert.That(Output).Contains("p50 is empty.").And.Contains("max is empty.");
    }

    // the setup runs again: the numbers go on, for a route in both
    [Test]
    public async Task ASetupAgain_KeepsTheNumbers()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Configure", Route("/page", "Page"), Route("/less", "Page"));
        Goes(_clock);
        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))");
        await started.IsSuccess();
        var server = (Server)(await started.Value())!;
        await Get(server, "/page");
        await Get(server, "/less");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 2, "the counts");

        // twice, so the numbers go on through one nobody asked anything of
        foreach (var more in new[] { "/one", "/two" })
        {
            var setup = server.Setup;
            await Saved("Configure", Route("/page", "Page"), Route(more, "Page"));
            _clock.Go(2);
            await Get(server, "/none");
            await Until(() => !ReferenceEquals(server.Setup, setup), "the new setup");
        }
        await Assert.That((await Of(server, "/page"))!.Hour.Count.ToInt32()).IsEqualTo(1);
        await Get(server, "/page");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 3, "the count");
        await Assert.That((await Of(server, "/page"))!.Hour.Count.ToInt32()).IsEqualTo(2);
        await Assert.That(await Of(server, "/less")).IsNull();
    }

    // a request that came to the setup before is counted by the route in its place now, also when it is the first there
    [Test]
    public async Task ARequestOfTheSetupBefore_IsCountedByTheRouteInItsPlace()
    {
        var go = await Waits("Wait");
        await Saved("Slow", "file.save(Path=\"runs.txt\", Value=\"x\")", "goal.call(Name=\"Wait\")", "output.write(Data=\"slow\")");
        await Saved("Configure", Route("/slow", "Slow"));
        Goes(_clock);
        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))");
        await started.IsSuccess();
        var server = (Server)(await started.Value())!;
        var slow = Get(server, "/slow");
        await Until(() => IsThere("runs.txt"), "the slow page");

        var setup = server.Setup;
        await Saved("Configure", Route("/slow", "Slow"), Route("/more", "Slow"));
        _clock.Go(2);
        await Get(server, "/none");
        await Until(() => !ReferenceEquals(server.Setup, setup), "the new setup");
        go.SetResult();
        await Assert.That((await slow).Status).IsEqualTo(200);
        await Until(() => server.Metric.Hour.Count.ToInt32() == 1, "the count");
        await Assert.That((await Of(server, "/slow"))!.Hour.Count.ToInt32()).IsEqualTo(1);
    }

    // 10,000 routes hold nothing for numbers when none is asked; less than 1 KB each when each was asked once
    [Test, NotInParallel]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TenThousandRoutes_HoldLittleForTheirNumbers(bool asked)
    {
        const int count = 10_000;
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await Serve(Route("/page", "Page"));
        var routes = new List<global::app.module.webserver.type.route.@this>();
        for (var i = 0; i < count; i++)
        {
            var route = new global::app.module.webserver.type.route.@static.@this(server, new($"/product/{i}", App.type.list), null);
            routes.Add(route);
            server.Add(route, Ctx);
        }
        var numbers = typeof(global::app.module.webserver.type.route.place.@this).GetField("_metric", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var before = Held();
        if (asked) foreach (var route in routes) route.Count(System.TimeSpan.FromMilliseconds(12), false);
        // another route's are its own
        else for (var i = 0; i < 100; i++) await Get(server, "/page");

        await Assert.That(routes.Count(route => numbers.GetValue(route.Place) != null)).IsEqualTo(asked ? count : 0);
        await Assert.That(Held() - before).IsLessThan(asked ? count * 1024L : count * 24L);
        System.GC.KeepAlive(routes);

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

    // 10,000 requests from many threads: count is exact
    [Test]
    public async Task ManyThreads_CountExactly()
    {
        var metric = Made();
        await Task.WhenAll(Enumerable.Range(0, 20).Select(thread => Task.Run(() =>
        {
            for (var i = 0; i < 500; i++)
            {
                metric.Count(System.TimeSpan.FromMilliseconds(thread + 1), i % 10 == 0);
                // the minute turns, and somebody asks, while they count
                if (i % 100 == 0) _clock.Go(60);
                if (i % 50 == 0) _ = metric.Day;
            }
        })));
        await Assert.That((metric.Day.Count.ToInt32(), metric.Day.Error.ToInt32())).IsEqualTo((10_000, 1_000));
        await Assert.That(metric.Day.Max!.ToDouble()).IsEqualTo(20d);
    }

    // refused before anything of it runs (no signature, another website's page, a method the address doesn't take, too much
    // sent): counted nowhere; a goal's own 401 is
    [Test]
    [Arguments("no signature", 401, 0)]
    [Arguments("another website's page", 403, 0)]
    [Arguments("a method it doesn't take", 405, 0)]
    [Arguments("too much", 413, 0)]
    [Arguments("a goal that throws 401", 401, 1)]
    public async Task WhatIsRefusedBeforeItRuns_IsntCounted(string asked, int status, int count)
    {
        await Saved("Page", asked == "a goal that throws 401" ? "error.throw(Message=\"no\", Status=401)" : "output.write(Data=\"the page\")");
        await Saved("Other", "output.write(Data=\"other\")");
        var server = await Serve(Route("/page", "Page", ", Method=\"POST\"" + (asked == "no signature" ? "" : ", Unsigned=true")), Route("/other", "Other"));

        using var body = new ByteArrayContent(new byte[asked == "too much" ? 20_000 : 10]);
        await Assert.That((await Send(server, asked == "a method it doesn't take" ? "PUT" : "POST", "/page", body,
            asked == "another website's page" ? ["Origin: https://else.test"] : [])).Status).IsEqualTo(status);
        await Get(server, "/other");
        await Until(() => server.Metric.Hour.Count.ToInt32() == count + 1, "the counts");
        await Assert.That((await Of(server, "POST /page"))!.Hour.Count.ToInt32()).IsEqualTo(count);
    }

    // a route put in the place of another goes on with its numbers, also on the running server over the setup's; one
    // removed and added again starts over
    [Test]
    [Arguments("put in its place", 1)]
    [Arguments("removed and added again", 0)]
    public async Task ARouteInThePlaceOfAnother_GoesOnWithItsNumbers(string how, int count)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Other", "output.write(Data=\"the other\")");
        var server = await Serve(Route("/page", "Page"));
        await App.actor.list.User.Context.Variable.Set("server", server);
        await Get(server, "/page");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 1, "the count");

        for (var time = 0; time < 2; time++)
        {
            if (how != "put in its place") await (await Run("route.remove(Path=\"/page\", Webserver=%server%)")).IsSuccess();
            await (await Run(Route("/page", "Other", ", Webserver=%server%"))).IsSuccess();
            await Assert.That((await Of(server, "/page"))!.Hour.Count.ToInt32()).IsEqualTo(count);
        }
        await Assert.That((await Get(server, "/page")).Body).IsEqualTo("the other");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 2, "the count");
        await Assert.That((await Of(server, "/page"))!.Hour.Count.ToInt32()).IsEqualTo(count + 1);
    }

    // routes from a table are added again each time it changes: one whose place was taken is let go, and the numbers go on
    [Test, NotInParallel]
    [Arguments("the setup has the address too")]
    [Arguments("only the running server has it")]
    public async Task ARouteWhosePlaceWasTaken_IsLetGo(string who)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await Serve(Route(who.StartsWith("the setup") ? "/page" : "/other", "Page"));
        await App.actor.list.User.Context.Variable.Set("server", server);
        var routes = await Added(server, 20);

        await Until(() =>
        {
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            return routes.Count(each => each.TryGetTarget(out _)) <= 1;
        }, "the routes to be let go");
        await Assert.That((await Of(server, "/page"))!.Hour.Count.ToInt32()).IsEqualTo(20);
    }

    // `count` routes added to the running server at one address, one after the other, each asked once.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private async Task<List<System.WeakReference<global::app.module.webserver.type.route.@this>>> Added(Server server, int count)
    {
        var routes = new List<System.WeakReference<global::app.module.webserver.type.route.@this>>();
        for (var i = 0; i < count; i++)
        {
            await (await Run(Route("/page", "Page", ", Webserver=%server%"))).IsSuccess();
            var route = (await server.Route.Get(new global::app.data.@this("route", server.Route, context: Ctx), "/page", isIndex: true)).Peek();
            ((global::app.module.webserver.type.route.@this)route!).Count(System.TimeSpan.FromMilliseconds(1), false);
            routes.Add(new((global::app.module.webserver.type.route.@this)route!));
        }
        return routes;
    }

    // the GET is the setup's and the POST was added once the server ran, or the other way: each is asked for as if one
    // had added both; at one address and method the running server's is the one
    [Test]
    [Arguments("GET", "POST")]
    [Arguments("POST", "GET")]
    public async Task ARouteIsAskedByItsAddress_WhoeverAddedIt(string setup, string running)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        await Saved("Other", "output.write(Data=\"the other\")");
        string Of(string method, string goal, string more = "") => Route("/order", goal, $", Method=\"{method}\", Unsigned=true{more}");
        var server = await Serve(Of(setup, "Page"));
        await App.actor.list.User.Context.Variable.Set("server", server);
        await (await Run(Of(running, "Page", ", Webserver=%server%"))).IsSuccess();
        await Get(server, "/order");
        for (var i = 0; i < 3; i++) await Send(server, "POST", "/order");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 4, "the counts");

        await Assert.That(await Count("/order")).IsEqualTo(1);
        await Assert.That(await Count("GET /order")).IsEqualTo(1);
        await Assert.That(await Count("POST /order")).IsEqualTo(3);
        // the running server's own, over the setup's
        await (await Run(Of("GET", "Other", ", Webserver=%server%"))).IsSuccess();
        await Assert.That((await Get(server, "/order")).Body).IsEqualTo("the other");
        await Until(() => server.Metric.Hour.Count.ToInt32() == 5, "the count");
        await Assert.That(await Count("/order")).IsEqualTo(2);

        async Task<int> Count(string address) => (await this.Of(server, address))!.Hour.Count.ToInt32();
    }

    // a file sent to a slow visitor: its time in the numbers is until it began to go out
    [Test]
    public async Task AFilesTime_IsUntilItBeginsToGoOut()
    {
        PutBig("film.bin", 300_000);
        var server = await Serve(Static("/film.bin"));
        var answer = await Asked(server, "GET", "/film.bin", sending: () => Task.Delay(300));

        await Assert.That(answer.Status).IsEqualTo(200);
        var hour = (await Of(server, "/film.bin"))!.Hour;
        await Assert.That(hour.Count.ToInt32()).IsEqualTo(1);
        await Assert.That(hour.Max!.ToDouble()).IsLessThan(300);
    }

    private Metric Made() => new(_clock, App.type.list[typeof(Metric)]);

    // The numbers of the route at `address`, as a step asks for them; null when there is none.
    private async Task<Metric?> Of(Server server, string address)
    {
        var routes = new global::app.data.@this("route", server.Route, context: Ctx);
        return (await server.Route.Get(routes, address, isIndex: true)).Peek() is global::app.module.webserver.type.route.@this route ? route.Metric : null;
    }
}
