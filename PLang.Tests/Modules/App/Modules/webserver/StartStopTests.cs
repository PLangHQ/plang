using System.Net;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>Where a server listens, when its port opens and closes, and whose its routes, events and settings are.</summary>
public class StartStopTests : ServerFixture
{
    // no host: it listens on the loopback address only
    [Test]
    public async Task WithNoHost_ItListensOnThisMachineOnly()
    {
        await Saved("Page", "output.write(Data=\"here\")");
        var server = await Serve(Route("/", "Page"));
        var port = server.Port.ToInt32();

        await Assert.That(await Get(server, "/")).IsEqualTo((200, "here"));
        var listening = System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners()
            .Where(at => at.Port == port).Select(at => at.Address).ToList();
        await Assert.That(listening).IsNotEmpty();
        await Assert.That(listening.All(IPAddress.IsLoopback)).IsTrue().Because(string.Join(", ", listening));
        // nor by any address the machine has on a network
        foreach (var address in (await Dns.GetHostAddressesAsync(Dns.GetHostName())).Where(address => !IPAddress.IsLoopback(address)))
            await Assert.That(await Connects(address, port)).IsFalse().Because($"{address}");
    }

    [Test]
    [Arguments(true, 443)]
    [Arguments(false, 8080)]
    public async Task WithNoPort_ItIs443WithACertificate_Else8080(bool certificate, int port)
    {
        var listens = new Listens();
        await using var server = new global::app.module.webserver.type.webserver.@this(null, null,
            certificate ? global::app.type.item.path.@this.Resolve("made-up.pem", Ctx) : null,
            certificate ? global::app.type.item.path.@this.Resolve("made-up-key.pem", Ctx) : null, App.actor.list.User, listens);

        await Assert.That(listens.Port).IsEqualTo(port);
    }

    // the port a server asks its provider for, with none opened
    private sealed class Listens : global::app.module.webserver.code.IWebserver
    {
        private readonly global::app.module.webserver.code.Kestrel _kestrel = new();
        public string Name => "listens";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }
        public System.TimeProvider Clock => System.TimeProvider.System;
        public int Port { get; private set; }

        public global::app.module.webserver.type.listener.@this Listen(global::app.module.webserver.type.webserver.@this webserver, string? host, int port,
            global::app.module.webserver.type.certificate.@this? certificate)
        {
            Port = port;
            return _kestrel.Listen(webserver, host, port, certificate);
        }
    }

    // a connection to the port is refused while and after the failing `on start` goal, and no server is left to be named
    [Test]
    public async Task WhenOnStartFails_ThePortNeverOpens_AndNoServerIsLeft()
    {
        var port = Free();
        await Saved("Configure", "file.save(Path=\"in.txt\", Value=\"in\")", "timer.sleep(Duration=\"1s\")", "error.throw(Message=\"made-up\")");

        var starting = Run($"webserver.start(Port={port}, OnStart=goal.call(Name=\"Configure\"))");
        await Until(() => IsThere("in.txt"), "the on start goal");
        await Assert.That(await Connects(IPAddress.Loopback, port)).IsFalse();
        await Assert.That(starting.IsCompleted).IsFalse();

        var started = await starting;
        await Assert.That(started.Success).IsFalse();
        await Assert.That(started.Error!.Message).Contains("made-up");
        await Assert.That(await Connects(IPAddress.Loopback, port)).IsFalse();
        foreach (var named in new[] { "localhost", $"localhost:{port}" })
        {
            var stopped = await Run($"webserver.stop(Webserver=\"{named}\")");
            await Assert.That(stopped.Error?.Key).IsEqualTo("WebserverNotFound");
        }
        await Assert.That(App.actor.list.User.Task.list.Any()).IsFalse();
    }

    // another Host header than the server's: %!user.path.url% holds the server's name, never the header's
    [Test]
    public async Task TheAddressNeverTakesItsNameFromTheHostHeader()
    {
        await Saved("Page", "output.write(Data=\"[%!user.path.url%]\")");
        var server = await Serve(Route("/page", "Page"));

        var raw = await Raw(server, "GET /page?a=1 HTTP/1.1", "Host: 127.0.0.1:1", "Connection: close");

        await Assert.That(raw).Contains($"[http://localhost:{server.Port}/page?a=1]").And.DoesNotContain("127.0.0.1");
    }

    // on a real port: a request of one second is running; it is answered whole, and a new one isn't taken
    [Test]
    public async Task Stop_LetsWhatRunsFinish_AndTakesNothingNew()
    {
        var server = await Slow("1s");
        var port = server.Port.ToInt32();
        var running = Get(server, "/slow");
        await Until(() => IsThere("in.txt"), "the request to run");

        var stopping = Run("webserver.stop(Webserver=%server%)");
        var isTaken = true;
        while (isTaken && !running.IsCompleted) isTaken = await Connects(IPAddress.Loopback, port);
        await Assert.That(isTaken).IsFalse().Because("a new connection was taken as long as the request ran");
        await Assert.That(stopping.IsCompleted).IsFalse();

        await Assert.That(await running).IsEqualTo((200, "begun, done"));
        await (await stopping).IsSuccess();
        await Assert.That(await Connects(IPAddress.Loopback, port)).IsFalse();
    }

    // on a real port, stop.wait set small: a request longer than it is cut when the wait is over, and stop ends
    [Test]
    public async Task Stop_CutsWhatRunsPastTheWait()
    {
        var server = await Slow("60s", "variable.set(Name=%!webserver.setting.stop.wait%, Value=\"300ms\")");
        var running = Get(server, "/slow");
        await Until(() => IsThere("in.txt"), "the request to run");

        var time = System.Diagnostics.Stopwatch.StartNew();
        await (await Run("webserver.stop(Webserver=%server%)")).IsSuccess();

        await Assert.That(time.Elapsed).IsGreaterThanOrEqualTo(System.TimeSpan.FromMilliseconds(290));
        await Assert.That(time.Elapsed).IsLessThan(System.TimeSpan.FromSeconds(20));
        // cut: the connection breaks, or the answer ends without what comes after the wait
        string body;
        try { body = (await running).Body; }
        catch (HttpRequestException) { body = ""; }
        await Assert.That(body).DoesNotContain("done");
    }

    // a running plang process with a request in it: the request is answered, then the process ends in order
    [Test]
    [Arguments("SIGINT")]
    [Arguments("SIGTERM")]
    public async Task ASignalToPlang_AnswersTheRunningRequest_ThenEnds(string signal)
    {
        if (System.OperatingSystem.IsWindows()) { Skip.Test("a signal is sent by kill"); return; }
        await SlowPage("1s");
        await Saved("Configure", Route("/slow", "Slow"));
        await Saved("Start", "webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\")); variable.set(Name=%server%, Value=%!data%)",
            "output.write(Data=\"port %server.port%.\")");
        using var plang = Plang();
        try
        {
            var said = new System.Text.StringBuilder();
            string? port = null;
            using var limit = new System.Threading.CancellationTokenSource(System.TimeSpan.FromSeconds(60));
            while (port == null && await plang.StandardOutput.ReadLineAsync(limit.Token) is { } line)
            {
                said.AppendLine(line);
                if (System.Text.RegularExpressions.Regex.Match(line, @"port (\d+)\.") is { Success: true } match) port = match.Groups[1].Value;
            }
            await Assert.That(port).IsNotNull().Because(said + (port == null ? await plang.StandardError.ReadToEndAsync() : ""));

            var running = Client.GetStringAsync($"http://127.0.0.1:{port}/slow");
            await Until(() => IsThere("in.txt"), "the request to run");
            using (var sent = System.Diagnostics.Process.Start("kill", ["-s", signal[3..], plang.Id.ToString()])) await sent.WaitForExitAsync();

            await Assert.That(await running).IsEqualTo("begun, done");
            await plang.WaitForExitAsync(limit.Token);
            // ended by itself: a process a signal ends answers 128 and the signal's number
            await Assert.That(plang.ExitCode).IsLessThan(128);
        }
        finally { if (!plang.HasExited) plang.Kill(entireProcessTree: true); }
    }

    // on a real port: the goal that started the server has ended, and the server still answers until it is stopped
    [Test]
    public async Task TheAppStaysUp_UntilTheServerStops()
    {
        await Saved("Page", "output.write(Data=\"up\")");
        var server = await Serve(Route("/", "Page"));
        await Ctx.Variable.Set("server", server);
        var up = App.Settle();

        await Assert.That(await Get(server, "/")).IsEqualTo((200, "up"));
        await Assert.That(up.IsCompleted).IsFalse();

        await (await Run("webserver.stop(Webserver=%server%)")).IsSuccess();
        await up.WaitAsync(System.TimeSpan.FromSeconds(10));
        await Assert.That(await Connects(IPAddress.Loopback, server.Port.ToInt32())).IsFalse();
    }

    // two servers in one app: a route, an event and a setting of one are never the other's
    [Test]
    [Arguments("route")]
    [Arguments("event")]
    [Arguments("setting")]
    public async Task TwoServersInOneApp_ShareNothing(string what)
    {
        await Saved("Page", "output.write(Data=\"wait %!webserver.setting.stop.wait%\")");
        await Saved("Mark", "output.write(Data=\"marked, \")");
        var one = await Serve(Route("/page", "Page"), what switch
        {
            "route" => Route("/only", "Page"),
            "event" => On("before", "Mark"),
            _ => "variable.set(Name=%!webserver.setting.stop.wait%, Value=\"5s\")",
        });
        var other = await Serve(Route("/page", "Page"));

        var plain = await Get(other, "/page");
        await Assert.That(plain.Status).IsEqualTo(200);
        await Assert.That(plain.Body).StartsWith("wait");
        var its = await Get(one, "/page");
        switch (what)
        {
            case "route":
                await Assert.That(await Get(one, "/only")).IsEqualTo((200, plain.Body));
                await Assert.That((await Get(other, "/only")).Status).IsEqualTo(404);
                break;
            case "event":
                await Assert.That(its.Body).IsEqualTo("marked, " + plain.Body);
                break;
            default:
                await Assert.That(its.Status).IsEqualTo(200);
                await Assert.That(its.Body).IsNotEqualTo(plain.Body);
                await Assert.That((await Wait(one.App)).TotalSeconds).IsEqualTo(5);
                // neither the other's, nor the app's that started them
                await Assert.That((await Wait(other.App)).TotalSeconds).IsEqualTo(30);
                await Assert.That((await Wait(App)).TotalSeconds).IsEqualTo(30);
                break;
        }

        static async Task<System.TimeSpan> Wait(global::app.@this app)
            => (await app.actor.list.User.Context.Setting.Get<global::app.module.webserver.setting.@this>()).Stop.Wait.Value;
    }

    // `on start call Configure size=%mine%`: what it is given is read in the step that starts the server
    [Test]
    public async Task OnStart_IsGivenWhatTheStepReads()
    {
        await Saved("Configure", "file.save(Path=\"given.txt\", Value=\"%size% %text% %written%\")");
        await Ctx.Variable.Set("mine", "7");

        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\", Parameter=[{size: %mine%}, {text: \"is %mine%\"}, {written: \"9\"}]))");

        await Assert.That(started.Success).IsTrue().Because(Why(started));
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "given.txt"))).IsEqualTo("7 is 7 9");
    }

    // a variable of the starting app the step doesn't give isn't there in the goal, and no server is left
    [Test]
    public async Task OnStart_DoesNotSeeWhatItIsNotGiven()
    {
        await Saved("Configure", "file.save(Path=\"given.txt\", Value=%other%)");
        await Ctx.Variable.Set("other", "made-up");

        await Stops(await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\"))"), "%other%");
        await Assert.That(IsThere("given.txt")).IsFalse();
        await Assert.That(App.actor.list.User.Task.list.Any()).IsFalse();
    }

    // `on start call Configure size=%missing%`: the step's own missing variable, and the goal never runs
    [Test]
    public async Task OnStart_GivenAVariableNeverSet_IsTheStepsError()
    {
        await Saved("Configure", "file.save(Path=\"in.txt\", Value=\"in\")");

        await Stops(await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\", Parameter=[{size: %missing%}]))"), "%missing%");
        await Assert.That(IsThere("in.txt")).IsFalse();
    }

    // the actor the call names is read in the step too, and is the server's
    [Test]
    public async Task OnStart_RunsAsTheActorTheStepNames()
    {
        await Saved("Configure", "file.save(Path=\"who.txt\", Value=%!app.actor.current.name%)");
        await Ctx.Variable.Set("who", "system");

        var started = await Run("webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\", Actor=%who%))");

        await Assert.That(started.Success).IsTrue().Because(Why(started));
        await Assert.That((await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "who.txt"))).ToLowerInvariant()).IsEqualTo("system");
    }

    // the goal that sets the server up stops it: the port never opens, and the step says why
    [Test]
    public async Task AServerItsOnStartGoalStops_NeverOpens()
    {
        var port = Free();
        await Saved("Configure", "webserver.stop(Webserver=%!webserver%)");

        var started = await Run($"webserver.start(Port={port}, OnStart=goal.call(Name=\"Configure\"))");

        await Assert.That(started.Error?.Key).IsEqualTo("WebserverStopped").Because(Why(started));
        await Assert.That(await Connects(IPAddress.Loopback, port)).IsFalse();
        await Assert.That(App.actor.list.User.Task.list.Any()).IsFalse();
    }

    // a page that stops the server it runs in is answered whole, never waiting for itself, and the server ends
    [Test]
    public async Task APageThatStopsItsServer_IsAnswered_AndTheServerEnds()
    {
        await Saved("Bye", "webserver.stop(Webserver=%!webserver%)", "output.write(Data=\"bye\")");
        var server = await Serve(Route("/bye", "Bye"));

        await Assert.That(await Get(server, "/bye").WaitAsync(System.TimeSpan.FromSeconds(15))).IsEqualTo((200, "bye"));
        await App.Settle().WaitAsync(System.TimeSpan.FromSeconds(15));
        await Assert.That(await Connects(IPAddress.Loopback, server.Port.ToInt32())).IsFalse();
    }

    // a step that names a stopped server is refused, saying so
    [Test]
    public async Task ARouteForAStoppedServer_IsRefused()
    {
        await Saved("Page", "output.write(Data=\"here\")");
        await Ctx.Variable.Set("server", await Serve(Route("/", "Page")));
        await (await Run("webserver.stop(Webserver=%server%)")).IsSuccess();

        await Assert.That((await Run(Route("/more", "Page", ", Webserver=%server%"))).Error?.Key).IsEqualTo("WebserverStopped");
    }

    // a page that says it runs, waits, and ends its answer
    private Task SlowPage(string wait) => Saved("Slow", "output.write(Data=\"begun, \")", "file.save(Path=\"in.txt\", Value=\"in\")",
        $"timer.sleep(Duration=\"{wait}\")", "output.write(Data=\"done\")");

    // a server with that page at /slow, held by %server%
    private async Task<global::app.module.webserver.type.webserver.@this> Slow(string wait, params string[] configure)
    {
        await SlowPage(wait);
        var server = await Serve([.. configure, Route("/slow", "Slow")]);
        await Ctx.Variable.Set("server", server);
        return server;
    }

    // plang itself, run in the test's folder with a data folder of the test's own
    private System.Diagnostics.Process Plang()
    {
        var bin = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        var repo = bin;
        while (repo != null && !System.IO.File.Exists(System.IO.Path.Combine(repo.FullName, "os.targets"))) repo = repo.Parent;
        var plang = System.IO.Path.Combine(repo!.FullName, "PlangConsole", "bin", bin.Parent!.Name, bin.Name, "plang");
        // what a script starts in the background ignores SIGINT, and so does all that it starts: a terminal's program doesn't
        var isReset = System.OperatingSystem.IsLinux();
        var start = new System.Diagnostics.ProcessStartInfo(isReset ? "env" : plang, isReset ? ["--default-signal=INT", plang] : [])
        { WorkingDirectory = Dir, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        start.Environment["XDG_DATA_HOME"] = System.IO.Path.Combine(Dir, ".home");
        start.ArgumentList.Add("--app.setting.create=true");
        var process = System.Diagnostics.Process.Start(start)!;
        process.StandardInput.Close();
        return process;
    }

    // `on start call Configure in parallel`: the port would open before the goal has set anything up
    [Test]
    [Arguments("true", false)]
    [Arguments("false", true)]
    public async Task OnStartInParallel_IsRefused(string parallel, bool starts)
    {
        await Saved("Configure", "file.save(Path=\"ran.txt\", Value=\"ran\")");

        var started = await Run($"webserver.start(Port=0, OnStart=goal.call(Name=\"Configure\", Parallel={parallel}))");

        await Assert.That(started.Success).IsEqualTo(starts).Because(Why(started));
        await Assert.That(started.Error?.Key).IsEqualTo(starts ? null : "OnStartParallel");
        await Assert.That(IsThere("ran.txt")).IsEqualTo(starts);
    }
}
