using System.Net;
using System.Net.Sockets;
using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>How many requests run at once: <c>request.concurrent</c> and <c>request.wait</c>.</summary>
public class ConcurrentTests : ServerFixture
{
    // those the page /long/%name% has begun for, in their order; it ends when its name is let go
    private readonly List<string> _ran = [];
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, TaskCompletionSource> _go = new();

    private readonly Clock _clock = new();

    // two at a time and three that run long: two run, the third when one ends, and those that wait go in the order they came
    [Test]
    public async Task OverTheLimit_Waits_AndGoesInTheOrderItCame()
    {
        var server = await Limited(2);
        var asked = new[] { "a", "b", "c", "d", "e" }.ToDictionary(name => name, name => Asked(server, "GET", $"/long/{name}"));
        await Until(() => Ran.Length == 2, "two to run");
        await Task.Delay(300);
        await Assert.That(Ran.Order()).IsEquivalentTo(["a", "b"]);

        // b first: whoever waits goes when anybody ends
        foreach (var (ends, runs) in new[] { ("b", "c"), ("a", "d"), ("d", "e") })
        {
            Go(ends);
            await Assert.That((await asked[ends]).Text).IsEqualTo(ends);
            await Until(() => Ran.Contains(runs), $"{runs} to run once {ends} has ended");
            await Task.Delay(100);
            await Assert.That(Ran[^1]).IsEqualTo(runs);
        }
        foreach (var name in new[] { "c", "e" })
        {
            Go(name);
            await Assert.That((await asked[name]).Text).IsEqualTo(name);
        }
    }

    // nobody ends within request.wait: 503 with Retry-After: 1, no goal, no app, and an error in the numbers
    [Test]
    public async Task WaitingTooLong_Is503_RunsNothing_AndCountsAsAnError()
    {
        await Runs("Guard", async context => { lock (_ran) _ran.Add("guard"); });
        var server = await Waiting(1, "50ms", On("before", "Guard", "/guarded"), Route("/guarded", "Page"));
        var reported = Reported();
        var asked = Asked(server, "GET", "/long/a");
        await Until(() => Ran.Length == 1, "the one that runs");

        var raw = await Raw(server, "GET /long/b HTTP/1.1", "Host: localhost", "Connection: close");
        await Assert.That((Status(raw), Header(raw, "Retry-After"))).IsEqualTo((503, "1"));
        await Assert.That((await Get(server, "/guarded")).Status).IsEqualTo(503);
        await Assert.That(Ran).IsEquivalentTo(["a"]);
        await Assert.That(raw.Split("\r\n").Any(line => IsNumber(line) && reported().Contains(line))).IsTrue().Because(raw + reported());
        await Until(() => server.Metric.Hour.Error.ToInt32() == 2, "the errors");
        await Assert.That(server.Metric.Hour.Count.ToInt32()).IsEqualTo(2);
        await Assert.That(await MakesAnApp(server, "GET", "/long/b")).IsFalse();

        Go("a");
        await Assert.That((await asked).Status).IsEqualTo(200);
        // it is said of the one that couldn't be taken only
        raw = await Raw(server, "GET /page HTTP/1.1", "Host: localhost", "Connection: close");
        await Assert.That((Status(raw), Header(raw, "Retry-After"))).IsEqualTo((200, null));
    }

    // all turns taken: these need none and are answered at once
    [Test]
    [Arguments("a file with no event on it")]
    [Arguments("an address with no route")]
    [Arguments("a post from another website's page")]
    public async Task WhatRunsNoGoal_WaitsForNoTurn(string asked)
    {
        Put("a.txt", "a file");
        var server = await Limited(1, Static("/a.txt"), Route("/post", "Page", ", Method=POST, Unsigned=true"));
        _ = Asked(server, "GET", "/long/a");
        await Until(() => Ran.Length == 1, "the one that runs");
        // one that needs a turn does wait
        var waits = Get(server, "/page");

        var answer = asked switch
        {
            "a file with no event on it" => Get(server, "/a.txt"),
            "an address with no route" => Get(server, "/none"),
            _ => Send(server, "POST", "/post", null, "Origin: https://else.test"),
        };
        var status = asked switch { "a file with no event on it" => 200, "an address with no route" => 404, _ => 403 };
        await Assert.That((await answer.WaitAsync(System.TimeSpan.FromSeconds(10))).Status).IsEqualTo(status);
        await Assert.That(waits.IsCompleted).IsFalse();
        Go("a");
        await Assert.That((await waits).Status).IsEqualTo(200);
    }

    // films with a guard, going out to slow visitors: a page is answered, since a turn is held while the guard runs only
    [Test]
    public async Task AFileBeingSent_HoldsNoTurn()
    {
        PutBig("film.bin", 300_000);
        await Runs("Guard", async context => { lock (_ran) _ran.Add("guard"); });
        await Runs("Log", async context => { lock (_ran) _ran.Add("log"); });
        var server = await Limited(2, Static("/film.bin"), On("before", "Guard", "/film.bin"), On("after", "Log", "/film.bin"));
        var line = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sending = 0;
        var films = Enumerable.Range(0, 3).Select(_ => Asked(server, "GET", "/film.bin", sending: () =>
        {
            System.Threading.Interlocked.Increment(ref sending);
            return line.Task;
        })).ToList();
        await Until(() => sending == 3, "three films to go out, one more than there are turns");
        await Assert.That((await Get(server, "/page").WaitAsync(System.TimeSpan.FromSeconds(10))).Status).IsEqualTo(200);

        // what runs after it is a goal: it waits for a turn, for as long as it takes
        var asked = new[] { "a", "b" }.Select(name => Asked(server, "GET", $"/long/{name}")).ToList();
        await Until(() => Ran.Length == 5, "both turns to be taken");
        line.SetResult();
        await Task.Delay(400);
        await Assert.That(Ran).DoesNotContain("log");
        Go("a");
        foreach (var film in films) await Assert.That((await film).Status).IsEqualTo(200);
        await Until(() => Ran.Count(each => each == "log") == 3, "what runs after each");
        Go("b");
        await Task.WhenAll(asked);
        await Both(server);
    }

    // a visitor who leaves while waiting, a server that stops while some wait: their goal never runs, and those who wait
    // get a 503
    [Test]
    [Arguments("the visitor leaves")]
    [Arguments("the server stops")]
    public async Task ARequestThatStopsWaiting_NeverRunsItsGoal(string why)
    {
        var server = await Limited(1);
        await App.actor.list.User.Context.Variable.Set("server", server);
        // over the port, so the server knows of it as it stops
        var runs = Get(server, "/long/a");
        await Until(() => Ran.Length == 1, "the one that runs");
        var answer = new Answer();
        var waits = Asked(server, "GET", "/long/b", answer: answer);

        if (why == "the visitor leaves")
        {
            var last = Asked(server, "GET", "/long/c");
            answer.HasLeft = true;
            Go("a");
            await waits;
            // the turn that came to it went on to the next
            await Until(() => Ran.Length == 2, "the next to run");
            Go("c");
            await Assert.That((await last).Status).IsEqualTo(200);
            await Assert.That(Ran).IsEquivalentTo(["a", "c"]);
            await Assert.That(server.Metric.Hour.Count.ToInt32()).IsEqualTo(2);
            return;
        }
        var reported = Reported();
        var stopped = Run("webserver.stop(Webserver=%server%)");
        await Assert.That((await waits.WaitAsync(System.TimeSpan.FromSeconds(10))).Status).IsEqualTo(503);
        await Assert.That(runs.IsCompleted).IsFalse();
        Go("a");
        await Assert.That((await runs).Status).IsEqualTo(200);
        await (await stopped).IsSuccess();
        // a server that stops is no trouble of the app's
        await Assert.That(reported()).IsEqualTo("");
        await Assert.That(Ran).IsEquivalentTo(["a"]);
    }

    // the turn is given back: when the goal throws, when it is cut for its time, when what it started in parallel ends
    [Test]
    [Arguments("it throws")]
    [Arguments("its time is up")]
    [Arguments("work in parallel")]
    public async Task TheTurn_IsGivenBack(string how)
    {
        await Saved("Throws", "error.throw(Message=\"no\", Status=500)");
        await Saved("Starts", "goal.call(Name=\"Wait\", Parallel=true)", "output.write(Data=\"started\")");
        var server = await Limited(1, Route("/throws", "Throws"), Route("/cut/%name%", "Long", ", Timeout=\"300ms\""), Route("/starts/%name%", "Starts"));

        // more than there are turns, each of which would be lost
        for (var i = 0; i < 3; i++)
            switch (how)
            {
                case "it throws":
                    await Assert.That((await Get(server, "/throws")).Status).IsEqualTo(500);
                    break;
                case "its time is up":
                    await Assert.That((await Get(server, $"/cut/{i}")).Status).IsEqualTo(503);
                    await Assert.That(Ran.Length).IsEqualTo(i + 1);
                    break;
                default:
                    await Assert.That(await Get(server, $"/starts/{i}")).IsEqualTo((200, "started"));
                    await Until(() => Ran.Length == i + 1, "the work");
                    // the visitor has their answer, and the work still has the turn
                    var waits = Get(server, "/page");
                    await Task.Delay(300);
                    await Assert.That(waits.IsCompleted).IsFalse();
                    Go($"{i}");
                    await Assert.That((await waits).Status).IsEqualTo(200);
                    break;
            }
        await Assert.That((await Get(server, "/page").WaitAsync(System.TimeSpan.FromSeconds(10))).Status).IsEqualTo(200);
    }

    // a request that waits as the setup changes runs by the one it came to, its guard before its page, though the new one
    // has neither
    [Test]
    public async Task ARequestThatWaitsAsTheSetupChanges_RunsItsGuardAndItsPage()
    {
        await Runs("Guard", async context => { lock (_ran) _ran.Add("guard"); });
        string[] all = [Setting("request.concurrent", "1"), Setting("request.wait", "\"60s\""), Route("/long/%name%", "Long")];
        await Long();
        await Saved("Configure", [.. all, On("before", "Guard", "/secret/**"), Route("/secret/%name%", "Long")]);
        var server = await Started();

        var runs = Asked(server, "GET", "/long/a");
        await Until(() => Ran.Length == 1, "the one that runs");
        var secret = Asked(server, "GET", "/secret/b");
        await Saved("Configure", all);
        await Taken(server);
        await Assert.That((await Get(server, "/secret/c")).Status).IsEqualTo(404);
        await Assert.That(Ran).IsEquivalentTo(["a"]);

        Go("a");
        Go("b");
        await Assert.That((await secret).Text).IsEqualTo("b");
        await Assert.That((await runs).Text).IsEqualTo("a");
        await Assert.That(string.Join(" ", Ran)).IsEqualTo("a guard b");
    }

    // two run of the two that may: a new setup says one, and the next waits until both have ended; it says three, and a
    // third that waits already runs at once
    [Test]
    [Arguments(1)]
    [Arguments(3)]
    public async Task ANewLimit_HoldsFromTheNewSetupOn(int concurrent)
    {
        string[] all = [Setting("request.wait", "\"60s\""), Route("/long/%name%", "Long")];
        await Long();
        await Saved("Configure", [Setting("request.concurrent", "2"), .. all]);
        var server = await Started();
        var asked = new[] { "a", "b", "c", "d" }.ToDictionary(name => name, name => Asked(server, "GET", $"/long/{name}"));
        await Until(() => Ran.Length == 2, "two to run");

        await Saved("Configure", [Setting("request.concurrent", $"{concurrent}"), .. all]);
        await Taken(server);
        if (concurrent == 3) await Until(() => Ran.Length == 3, "the third to run");
        await Task.Delay(200);
        await Assert.That(Ran.Length).IsEqualTo(concurrent == 3 ? 3 : 2);
        if (concurrent == 1)
        {
            Go("a");
            await asked["a"];
            await Task.Delay(300);
            await Assert.That(Ran.Length).IsEqualTo(2);
            Go("b");
            await Until(() => Ran.Length == 3, "the next, once both have ended");
            await Task.Delay(200);
            await Assert.That(Ran[2..]).IsEquivalentTo(["c"]);
        }
        foreach (var name in asked.Keys) Go(name);
        foreach (var each in asked.Values) await Assert.That((await each).Status).IsEqualTo(200);
    }

    // one that sends a byte at a time has no turn: a page is answered beside it. When its time is up it gets a 408: no goal,
    // no app, and nothing in the numbers
    [Test]
    public async Task ASlowSender_HoldsNoTurn()
    {
        await Runs("Guard", async context => { lock (_ran) _ran.Add("guard"); });
        var server = await Limited(2, On("before", "Guard", "/post"), Route("/post", "Page", ", Method=POST, Unsigned=true, Timeout=\"3s\""));
        var runs = Asked(server, "GET", "/long/a");
        await Until(() => Ran.Length == 1, "the one that runs");

        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, server.Port.ToInt32());
        var stream = socket.GetStream();
        await stream.WriteAsync("POST /post HTTP/1.1\r\nHost: localhost\r\nContent-Length: 1000\r\n\r\n"u8.ToArray());
        using var end = new System.Threading.CancellationTokenSource();
        var sending = Task.Run(async () =>
        {
            try { while (true) { await stream.WriteAsync("x"u8.ToArray(), end.Token); await Task.Delay(100, end.Token); } }
            catch (System.Exception ex) when (ex is System.OperationCanceledException or System.IO.IOException) { }
        });
        await Task.Delay(500);
        await Assert.That((await Get(server, "/page").WaitAsync(System.TimeSpan.FromSeconds(2))).Status).IsEqualTo(200);

        using var reader = new System.IO.StreamReader(stream);
        await Assert.That(Status((await reader.ReadLineAsync().WaitAsync(System.TimeSpan.FromSeconds(20)))!)).IsEqualTo(408);
        await end.CancelAsync();
        await sending;
        await Assert.That(Ran).IsEquivalentTo(["a"]);
        Go("a");
        await runs;
        await Until(() => server.Metric.Hour.Count.ToInt32() == 2, "the counts");
        await Assert.That(server.Metric.Hour.Error.ToInt32()).IsEqualTo(0);
    }

    // a route that takes more than the server's own size gets all of it, to the byte, whether it was read before its turn or
    // with it; one byte more than it takes, and no goal runs, or it is told where it reads it
    [Test]
    [Arguments(10_000)]
    [Arguments(16_000)]
    [Arguments(16_001)]
    [Arguments(100_000)]
    public async Task WhatIsSent_IsReadWhole(int length)
    {
        var bytes = new byte[length];
        new System.Random(length).NextBytes(bytes);
        byte[]? got = null;
        await Runs("Keep", async context => got = ((global::app.type.item.binary.@this)(await (await context.Variable.Get("sent")).Value())!).Value);
        await Saved("Post", "variable.set(Name=%sent%, Value=%!user.data%)", "goal.call(Name=\"Keep\")");
        var server = await Limited(1, Route("/post", "Post", ", Method=POST, Unsigned=true, Size=\"1 mb\""));

        foreach (var chunked in new[] { false, true })
        {
            got = null;
            using var content = new ByteArrayContent(bytes);
            using var request = new HttpRequestMessage(HttpMethod.Post, Url(server, "/post")) { Content = content };
            request.Headers.TransferEncodingChunked = chunked;
            using var answer = await Client.SendAsync(request);
            await Assert.That((int)answer.StatusCode).IsEqualTo(200);
            await Assert.That(got!.AsSpan().SequenceEqual(bytes)).IsTrue();
        }
    }

    private string[] Ran { get { lock (_ran) return [.. _ran]; } }

    private void Go(string name) => Of(name).TrySetResult();

    private TaskCompletionSource Of(string name)
        => _go.GetOrAdd(name, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));

    // The goals of /long/%name% and /page.
    private async Task Long()
    {
        await Runs("Wait", async context =>
        {
            var name = (await context.Variable.Get("name")).Peek()!.ToString()!;
            lock (_ran) _ran.Add(name);
            await Of(name).Task.WaitAsync(context.CancellationToken);
        });
        await Saved("Long", "goal.call(Name=\"Wait\")", "output.write(Data=%name%)");
        await Saved("Page", "output.write(Data=\"the page\")");
    }

    // A server that runs `concurrent` at once, whose others wait for as long as a test takes.
    private Task<Server> Limited(int concurrent, params string[] more) => Waiting(concurrent, "60s", more);

    private async Task<Server> Waiting(int concurrent, string wait, params string[] more)
    {
        await Long();
        return await Serve([Setting("request.concurrent", $"{concurrent}"), Setting("request.wait", $"\"{wait}\""),
            Route("/long/%name%", "Long"), Route("/page", "Page"), .. more]);
    }

    // Both turns are there again.
    private async Task Both(Server server)
    {
        var last = new[] { "y", "z" }.Select(name => Asked(server, "GET", $"/long/{name}")).ToList();
        await Until(() => Ran.Contains("y") && Ran.Contains("z"), "both turns to be there again");
        Go("y");
        Go("z");
        await Task.WhenAll(last);
    }

    private async Task<Server> Started()
    {
        Goes(_clock);
        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))");
        await Assert.That(started.Success).IsTrue().Because(Why(started));
        return (Server)(await started.Value())!;
    }

    // The server has the new setup: it asks for one when it is asked anything.
    private async Task Taken(Server server)
    {
        var setup = server.Setup;
        _clock.Go(2);
        await Get(server, "/none");
        await Until(() => !ReferenceEquals(server.Setup, setup), "the new setup");
    }
}
