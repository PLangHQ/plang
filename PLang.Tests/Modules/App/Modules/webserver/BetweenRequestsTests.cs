namespace PLang.Tests.App.Modules.webserver;

/// <summary>Nothing of one request is there for the next, and the server holds no more for having answered many.</summary>
public class BetweenRequestsTests : ServerFixture
{
    // a variable one request sets, and %user% from LoadUser, are not there in the next
    [Test]
    [Arguments("a variable")]
    [Arguments("what LoadUser set")]
    public async Task WhatOneRequestSets_TheNextDoesNotSee(string set)
    {
        var isLoaded = set == "what LoadUser set";
        await Saved("LoadUser", "variable.set(Name=%kept%, Value=\"made-up\")");
        await Saved("Sets", isLoaded ? "variable.set(Name=%other%, Value=1)" : "variable.set(Name=%kept%, Value=\"made-up\")", "output.write(Data=%kept%)");
        await Saved("Reads", "output.write(Data=%kept%)");
        var server = await Serve("route.add(Path=\"/set\", Goal=goal.call(Name=\"Sets\"))", "route.add(Path=\"/read\", Goal=goal.call(Name=\"Reads\"))",
            On("before", "LoadUser", isLoaded ? "/set" : "/none"));

        await Assert.That(await Get(server, "/set")).IsEqualTo((200, "made-up"));
        // the step's missing variable: the page fails, and nothing of what the other set is in the answer
        var (status, body) = await Get(server, "/read");
        await Assert.That((status, IsNumber(body))).IsEqualTo((500, true)).Because(body);
        await Assert.That((await server.App.actor.list.User.Context.Variable.Get("kept")).IsInitialized).IsFalse();
        await Assert.That(await IsSet("kept")).IsFalse();
    }

    // `cache for 10 min` on a page's step: two requests run it twice (a request's cache is its own)
    [Test]
    public async Task ACachedStepInAPage_RunsForEachRequest()
    {
        await Saved("Count", "file.append(Path=\"ran.txt\", Value=\"x\")", "goal.return(Data=\"counted\")");
        await Saved("Page", "goal.call(Name=\"Count\"); on.cache(Duration=\"10m\", Key=\"page\")", "goal.call(Name=\"Count\"); on.cache(Duration=\"10m\", Key=\"page\")",
            "output.write(Data=\"page\")");
        var server = await Serve(Route("/page", "Page"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "page"));
        // kept within the request: its second ask is answered from the cache
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "ran.txt"))).IsEqualTo("x");
        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "page"));
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "ran.txt"))).IsEqualTo("xx");
    }

    // on a real port: what is held after 3,000 requests is what was held after 300
    [Test, NotInParallel]
    public async Task HeldMemory_DoesNotGrowWithRequests()
    {
        await Saved("Page", "variable.set(Name=%x%, Value=\"made-up\")", "output.write(Data=%x%)");
        var server = await Serve("route.add(Path=\"/page\", Goal=goal.call(Name=\"Page\"))");

        await Many(300);
        var before = Held();
        await Many(2700);
        var grown = Held() - before;

        // a request that left even its smallest objects behind (1 kb of them) is over this
        await Assert.That(grown).IsLessThan(1_350_000L).Because($"2,700 requests left {grown:N0} bytes");

        async Task Many(int count)
        {
            for (var sent = 0; sent < count; sent += 20)
                foreach (var (status, body) in await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Get(server, "/page"))))
                    if (status != 200 || body != "made-up") Assert.Fail($"{status}: {body}");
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

    // %!webserver% in a request's app is the server, and %!webserver.setting.request.size% there is its setting
    [Test]
    [Arguments("%!webserver%")]
    [Arguments("%!webserver.setting.request.size%")]
    public async Task InARequestsApp_WebserverIsTheServer(string variable)
    {
        await Saved("Page", $"variable.set(Name=%x%, Value={variable})", "output.write(Data=\"%x%\")",
            "route.add(Path=\"/later\", Goal=goal.call(Name=\"Later\"), Webserver=%!webserver%)");
        await Saved("Later", "output.write(Data=\"later\")");
        var server = await Serve("variable.set(Name=%!webserver.setting.request.size%, Value=\"20 kb\")",
            "route.add(Path=\"/page\", Goal=goal.call(Name=\"Page\"))");

        var (status, body) = await Get(server, "/page");

        await Assert.That(status).IsEqualTo(200).Because(body);
        if (variable == "%!webserver%") await Assert.That(body).Contains("\"localhost\"").And.Contains($"{server.Port}");
        else await Assert.That(body).IsEqualTo("20 kB");
        // the server itself, not one like it: what the page added to it answers
        await Assert.That(await Get(server, "/later")).IsEqualTo((200, "later"));
    }
}
