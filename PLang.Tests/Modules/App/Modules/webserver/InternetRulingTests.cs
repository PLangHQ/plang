using Microsoft.AspNetCore.Server.Kestrel.Core;
using Server = global::app.module.webserver.type.webserver.@this;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>What a server on the internet also holds to: this machine's names, backups of what is never sent, another
/// server's key, and connections that say nothing.</summary>
public class InternetRulingTests : ServerFixture
{
    // https for this machine only: no Strict-Transport-Security
    [Test]
    [Arguments("localhost")]
    [Arguments("127.0.0.1")]
    public async Task HttpsForThisMachine_SaysNoStrictTransportSecurity(string host)
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await ServeSecure([Route("/page", "Page")], host: host);

        var raw = await RawSecure(server, "GET /page HTTP/1.1", $"Host: {host}", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(200).Because(raw);
        await Assert.That(Header(raw, "Strict-Transport-Security")).IsNull();
        await Assert.That(Header(raw, "X-Content-Type-Options")).IsEqualTo("nosniff");
    }

    // under /**: a backup of a key, a goal or a .pr is never sent; a backup of anything else is
    [Test]
    [Arguments("privkey.pem.bak", 404)]
    [Arguments("key.pem~", 404)]
    [Arguments("Start.goal.old", 404)]
    [Arguments("Start.goal.bak~", 404)]
    [Arguments("a.pr.tmp", 404)]
    [Arguments("privkey.pem.orig", 404)]
    [Arguments("key.pem.save", 404)]
    [Arguments("PRIVKEY.PEM.BAK", 404)]
    [Arguments("notes.bak", 200)]
    public async Task ABackupOfWhatIsNeverSent_IsNeverSent(string name, int status)
    {
        Put(name, "the made up words of it");
        Put("img/" + name, "the made up words of it");
        var server = await Serve(Static("/**"));

        foreach (var address in new[] { "/" + name, "/img/" + name })
        {
            var (got, body) = await Get(server, address);
            await Assert.That(got).IsEqualTo(status).Because(address);
            await Assert.That(body.Contains("made up")).IsEqualTo(status == 200);
        }
    }

    // a second server of the same app, under /**: the first one's key, called tls.txt, is a 404
    [Test]
    public async Task AnotherServersKey_IsNeverSent()
    {
        var certificate = new MadeCertificate();
        Put("first.txt", certificate.Text);
        Put("tls.txt", certificate.Key);
        Put("note.txt", "a note");
        var started = await StartSecure([], "first.txt", "tls.txt");
        await Assert.That(started.Success).IsTrue().Because(Why(started));

        var second = await Serve(Static("/**"));

        var (status, body) = await Get(second, "/tls.txt");
        await Assert.That(status).IsEqualTo(404);
        await Assert.That(certificate.IsIn(body)).IsFalse();
        await Assert.That(await Get(second, "/note.txt")).IsEqualTo((200, "a note"));
    }

    // a connection that says nothing is closed after what the setting says, on each port: the setting is 30 s, looked at
    // and not waited for
    [Test]
    [Arguments("the https port")]
    [Arguments("the plain port")]
    public async Task ASilentConnection_HasThirtySeconds(string port)
    {
        var server = await ServeSecure([Setting("http.port", "0")]);

        object listener = port == "the https port" ? Held(server, "_listener") : Held(server.Http!, "_listener");
        var limits = ((KestrelServer)Held(listener, "_server")).Options.Limits;

        await Assert.That(limits.KeepAliveTimeout).IsEqualTo(System.TimeSpan.FromSeconds(30));
        await Assert.That(limits.RequestHeadersTimeout).IsEqualTo(System.TimeSpan.FromSeconds(30));

        static object Held(object holder, string field)
            => holder.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(holder)!;
    }

    // the plain port closes the connection when it has answered
    [Test]
    public async Task ThePlainPort_ClosesWithItsAnswer()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await ServeSecure([Setting("http.port", "0"), Route("/page", "Page")]);

        foreach (var host in new[] { "plang.test", "another.test" })
        {
            using var visitor = new System.Net.Sockets.TcpClient();
            await visitor.ConnectAsync(System.Net.IPAddress.Loopback, server.Http!.Port.ToInt32());
            // one that asks to keep the connection: what it reads has an end only when the server closes it
            await visitor.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes($"GET /page HTTP/1.1\r\nHost: {host}\r\nConnection: keep-alive\r\n\r\n"));
            using var reader = new System.IO.StreamReader(visitor.GetStream());
            var raw = await reader.ReadToEndAsync().WaitAsync(System.TimeSpan.FromSeconds(15));

            await Assert.That(Status(raw)).IsEqualTo(host == "plang.test" ? 308 : 421).Because(raw);
        }
    }
}
