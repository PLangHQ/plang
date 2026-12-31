using System.Net;
using System.Net.Sockets;
using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>The plain port, and <c>www.</c>: both only send to the one https address.</summary>
public class PlainPortTests : ServerFixture
{
    private const string AnyPlain = "variable.set(Name=%!webserver.setting.http.port%, Value=0)";

    // a server on https with a plain port beside it, whose page leaves a file behind
    private async Task<Server> ServeBoth(params string[] configure)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"the page\")");
        return await ServeSecure([AnyPlain, Route("/a/b", "Page"), Route("/post", "Page", ", Method=POST, Unsigned=true"), .. configure]);
    }

    // 308 to https://plang.test:<port> with the path and query as they came; a POST's body isn't read
    [Test]
    [Arguments("GET", "/a/b?x=1&y=%20")]
    [Arguments("HEAD", "/a/b?x=1&y=%20")]
    [Arguments("GET", "/no/route")]
    [Arguments("POST", "/a/b")]
    public async Task ThePlainPort_Sends308_ToTheSamePathAndQuery(string method, string target)
    {
        var server = await ServeBoth();

        // the body it says it has is never sent: whoever read it would wait
        var head = await RawHead(server.Http!.Port.ToInt32(), [$"{method} {target} HTTP/1.1", "Host: plang.test", .. method == "POST" ? new[] { "Content-Length: 1000000" } : []])
            .WaitAsync(System.TimeSpan.FromSeconds(5));

        await Assert.That(Status(head)).IsEqualTo(308).Because(head);
        await Assert.That(Header(head, "Location")).IsEqualTo($"https://plang.test:{server.Port}{target}");
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }

    // written to a socket: never sent to another host than the server's own
    [Test]
    [Arguments("//evil.test/x")]
    [Arguments("/\\evil.test")]
    [Arguments("http://evil.test/x")]
    public async Task ThePlainPort_NeverSendsToAnotherHost(string target)
    {
        var server = await ServeBoth();

        var head = await RawHead(server.Http!.Port.ToInt32(), $"GET {target} HTTP/1.1", "Host: plang.test");

        await Assert.That(Status(head)).IsEqualTo(target.StartsWith("http") ? 421 : Header(head, "Location") == null ? 400 : 308).Because(head);
        if (Header(head, "Location") is { } location)
        {
            await Assert.That(location).StartsWith($"https://plang.test:{server.Port}/");
            await Assert.That(new System.Uri(location).Host).IsEqualTo("plang.test");
        }
    }

    // an address that doesn't read: 400
    [Test]
    public async Task OnThePlainPort_AnAddressThatDoesntRead_Is400()
    {
        var server = await ServeBoth();

        foreach (var target in new[] { "/a/%ZZ", "/a%00b" })
        {
            var head = await RawHead(server.Http!.Port.ToInt32(), $"GET {target} HTTP/1.1", "Host: plang.test");

            await Assert.That(Status(head)).IsEqualTo(400).Because(target + "\n" + head);
            await Assert.That(Header(head, "Location")).IsNull();
        }
    }

    // asked by another name, in its Host or in its first line: 421, and sent nowhere
    [Test]
    [Arguments("/a/b", "evil.test")]
    [Arguments("http://evil.test/a/b", "plang.test")]
    public async Task OnThePlainPort_AnotherName_Is421(string target, string host)
    {
        var server = await ServeBoth();

        var head = await RawHead(server.Http!.Port.ToInt32(), $"GET {target} HTTP/1.1", $"Host: {host}");

        await Assert.That(Status(head)).IsEqualTo(421).Because(head);
        await Assert.That(Header(head, "Location")).IsNull();
    }

    // with before request, before request to /**, and after request bound: none runs, and no app is made
    [Test]
    public async Task ARedirectToHttps_RunsNoEvent_AndMakesNoApp()
    {
        await Saved("Seen", "file.save(Path=\"seen.txt\", Value=\"seen\")");
        var server = await ServeBoth(On("before", "Seen"), On("before", "Seen", "/**"), On("after", "Seen"));

        foreach (var target in new[] { "/a/b", "/no/route" })
        {
            var head = await RawHead(server.Http!.Port.ToInt32(), $"GET {target} HTTP/1.1", "Host: plang.test");
            await Assert.That(Status(head)).IsEqualTo(308).Because(head);
            // the request in hand came over http
            await Assert.That(await MakesAnApp(server, "GET", target, "Host: plang.test")).IsFalse();
        }

        await Assert.That(IsThere("seen.txt")).IsFalse();
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }

    // port 443: 80; port 8443: none; port 8443 with the setting: the setting's; no certificate: none. Asked of a made up
    // IWebserver, so no test needs port 80
    [Test]
    [Arguments(443, true, null, 80)]
    [Arguments(8443, true, null, null)]
    [Arguments(8443, true, 8081, 8081)]
    [Arguments(8080, false, null, null)]
    public async Task WhichPlainPortIsAskedFor(int port, bool certificate, int? setting, int? plain)
    {
        var listens = new Listens();
        await App.Code.Register<global::app.module.webserver.code.IWebserver>(listens).IsSuccess();
        await App.Code.SetDefault<global::app.module.webserver.code.IWebserver>(listens.Name).IsSuccess();
        var made = new MadeCertificate();
        Put("certificate.pem", made.Text);
        Put("key.pem", made.Key);
        await Saved("Configure", setting == null ? "variable.set(Name=%x%, Value=1)" : Setting("http.port", $"{setting}"));

        var started = await Run($"webserver.start(Host=\"plang.test\", Port={port}, {(certificate ? "Certificate=\"certificate.pem\", Key=\"key.pem\", " : "")}OnStart=goal.call(Name=\"Configure\"))");

        await Assert.That(started.Success).IsTrue().Because(Why(started));
        var server = (Server)(await started.Value())!;
        await Assert.That(listens.Asked).IsEquivalentTo(plain == null ? [(port, certificate)] : new[] { (port, certificate), (plain.Value, false) });
        await Assert.That(server.Http?.Port.ToInt32()).IsEqualTo(plain);
    }

    // which ports a server asks for, and none of them opened
    private sealed class Listens : global::app.module.webserver.code.IWebserver
    {
        public string Name => "listens";
        public bool IsBuiltIn { get; set; }
        public string? Source { get; set; }
        public System.TimeProvider Clock => System.TimeProvider.System;
        public List<(int Port, bool Secure)> Asked { get; } = [];

        public global::app.module.webserver.type.listener.@this Listen(Server webserver, string? host, int port,
            global::app.module.webserver.type.certificate.@this? certificate)
        {
            Asked.Add((port, certificate != null));
            return new Listener(port);
        }

        private sealed class Listener(int port) : global::app.module.webserver.type.listener.@this
        {
            public override int Port => port;
            public override Task<global::app.data.@this> Open(global::app.actor.context.@this context) => Task.FromResult(context.Ok());
            public override Task Close(System.Threading.CancellationToken cut) => Task.CompletedTask;
        }
    }

    // the server runs, and the error channel names the port
    [Test]
    public async Task ATakenPlainPort_TheServerRuns_AndItIsSaid()
    {
        using var taken = new TcpListener(IPAddress.IPv6Any, 0);
        taken.Server.DualMode = true;
        taken.Start();
        var port = ((IPEndPoint)taken.LocalEndpoint).Port;
        await Saved("Page", "output.write(Data=\"the page\")");
        var reported = Reported();
        var server = await ServeSecure([Setting("http.port", $"{port}"), Route("/page", "Page")]);

        await Assert.That(server.Http).IsNull();
        await Assert.That(reported()).Contains($"{port}");
        var raw = await RawSecure(server, "GET /page HTTP/1.1", "Host: plang.test", "Connection: close");
        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
    }

    // %server.http.port% is the port that was opened; a server with no plain port has no %server.http%
    [Test]
    public async Task AProgramReadsThePlainPort()
    {
        var both = await ServeBoth();
        await Ctx.Variable.Set("both", both);
        await Ctx.Variable.Set("one", await Serve(Route("/a/b", "Page")));

        await (await Run("file.save(Path=\"port.txt\", Value=\"%both.http.port%\")")).IsSuccess();
        await (await Run("file.save(Path=\"none.txt\", Value=\"[%one.http%]\")")).IsSuccess();

        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "port.txt"))).IsEqualTo($"{both.Http!.Port}");
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "none.txt"))).IsEqualTo("[]");
    }

    // a server that has a plain port is written as any value is, whichever step takes it out
    [Test]
    [Arguments("server.json", "%both%")]
    [Arguments("server.plang", "%both%")]
    [Arguments("http.json", "%both.http%")]
    [Arguments("written out", "%both%")]
    public async Task AServerWithBothPorts_IsWritten(string to, string value)
    {
        var output = new System.IO.MemoryStream();
        var user = App.actor.list.User;
        user.Channel.Register(new global::app.channel.type.stream.@this(user.Channel, global::app.channel.list.@this.Output, output,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "application/json" });
        var both = await ServeBoth();
        await Ctx.Variable.Set("both", both);

        await (await Run(to == "written out" ? $"output.write(Data={value})" : $"file.save(Path=\"{to}\", Value={value})")).IsSuccess();

        var written = to == "written out" ? System.Text.Encoding.UTF8.GetString(output.ToArray()) :await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, to));
        await Assert.That(written).Matches($"\"port\": ?{both.Http!.Port}\\b");
        if (value != "%both%") return;
        await Assert.That(written).Matches($"\"port\": ?{both.Port}\\b");
        await Assert.That(written).Contains("plang.test");
    }

    // both ports are closed
    [Test]
    public async Task Stop_ClosesBothPorts()
    {
        var server = await ServeBoth();
        var ports = new[] { server.Port.ToInt32(), server.Http!.Port.ToInt32() };
        foreach (var port in ports) await Assert.That(await Connects(IPAddress.Loopback, port)).IsTrue();

        await (await Run("webserver.stop(Webserver=\"plang.test\")")).IsSuccess();

        foreach (var port in ports) await Assert.That(await Connects(IPAddress.Loopback, port)).IsFalse();
    }

    // over https, written to a socket: 308 to the server's own host, the path and query kept
    [Test]
    [Arguments("plang.test", "www.plang.test")]
    [Arguments("plang.test", "WWW.Plang.Test:<port>")]
    [Arguments("www.plang.test", "plang.test")]
    public async Task OverHttps_WwwOrNot_Is308_ToTheServersHost(string host, string asked)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"the page\")");
        var server = await ServeSecure([Route("/a/b", "Page")], host: host);

        var raw = await RawSecure(server, "GET /a/b?x=1&y=%20 HTTP/1.1", $"Host: {asked.Replace("<port>", $"{server.Port}")}", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(308).Because(raw);
        await Assert.That(Header(raw, "Location")).IsEqualTo($"https://{host}:{server.Port}/a/b?x=1&y=%20");
        await Assert.That(IsThere("ran.txt")).IsFalse();
    }
}
