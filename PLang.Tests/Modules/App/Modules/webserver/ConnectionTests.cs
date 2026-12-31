using System.Net;
using System.Net.Sockets;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>How many connections a server holds, and what it keeps of them.</summary>
public class ConnectionTests : ServerFixture
{
    private const string Ask1 = "GET /page HTTP/1.1\r\nHost: plang.test\r\n\r\n";

    // connection.concurrent 2: a third visitor is closed with no answer; once one leaves, the next is answered
    [Test]
    public async Task OverTheConnectionLimit_IsClosed_UntilOneLeaves()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await ServeAt("plang.test", [Setting("connection.concurrent", "2"), Route("/page", "Page")]);
        var port = server.Port.ToInt32();

        using var first = await Visit(port);
        using var second = await Visit(port);
        await Assert.That(await Says(first)).StartsWith("HTTP/1.1 200");
        await Assert.That(await Says(second)).StartsWith("HTTP/1.1 200");
        for (var i = 0; i < 3; i++)
        {
            using var third = await Visit(port);
            await Assert.That(await Says(third)).IsEqualTo("");
        }
        // those who are in stay
        await Assert.That(await Says(first)).StartsWith("HTTP/1.1 200");

        second.Close();
        await IsAnswered(port);
    }

    // a value one of the numbers can't be: the step that sets it fails
    [Test]
    [Arguments("http.port", "70000")]
    [Arguments("http.port", "-1")]
    [Arguments("connection.concurrent", "0")]
    [Arguments("connection.concurrent", "-5")]
    [Arguments("request.concurrent", "0")]
    [Arguments("request.concurrent", "1.5")]
    public async Task ANumberTheSettingCantBe_FailsTheStep(string path, string value)
    {
        var set = await Run(Setting(path, value));

        await Assert.That(set.Success).IsFalse();
        await Assert.That(set.Error!.Message).Contains(value);
    }

    // one count for both ports: one on each, and neither takes a third
    [Test]
    public async Task TheConnectionLimit_IsForBothPortsTogether()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await ServeSecure([Setting("connection.concurrent", "2"), Setting("http.port", "0"), Route("/page", "Page")]);

        var (secure, _, _) = await Secure(server.Port.ToInt32());
        // that port closes when it has answered, so neither asks anything. Which of the two is counted first is the server's
        // to say: the other is closed, with nothing said
        using var one = await Visit(server.Http!.Port.ToInt32());
        using var other = await Visit(server.Http.Port.ToInt32());
        var heard = new[] { one, other }.Select(async visitor => await visitor.GetStream().ReadAsync(new byte[1])).ToList();
        var closed = await Task.WhenAny(heard).WaitAsync(System.TimeSpan.FromSeconds(10));
        await Assert.That(await closed).IsEqualTo(0);
        await Assert.That(heard.Count(each => each.IsCompleted)).IsEqualTo(1);
        await Assert.That(async () => await Secure(server.Port.ToInt32())).Throws<System.IO.IOException>();

        await secure.DisposeAsync();
        await IsAnswered(server.Http.Port.ToInt32());
    }

    // held memory after 3,000 https connections, each a new one, against after 300: doesn't grow
    [Test, NotInParallel]
    public async Task HeldMemory_DoesntGrowWithTheConnections()
    {
        await Saved("Page", "output.write(Data=\"the page\")");
        var server = await ServeSecure([Route("/page", "Page")]);

        await Many(300);
        var before = Held();
        await Many(2700);
        var grown = Held() - before;

        // a connection that left even its smallest objects behind (1 kb of them) is over this
        await Assert.That(grown).IsLessThan(1_350_000L).Because($"2,700 connections left {grown:N0} bytes");

        async Task Many(int count)
        {
            for (var sent = 0; sent < count; sent += 20)
                foreach (var raw in await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => RawSecure(server, "GET /page HTTP/1.1", "Host: plang.test", "Connection: close"))))
                    if (Status(raw) != 200) Assert.Fail(raw);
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

    private static async Task<TcpClient> Visit(int port)
    {
        var visitor = new TcpClient();
        await visitor.ConnectAsync(IPAddress.Loopback, port);
        return visitor;
    }

    // what comes back at once for a request on `visitor`'s connection, which stays open; nothing when it is closed
    private static async Task<string> Says(TcpClient visitor)
    {
        var bytes = new byte[8192];
        try
        {
            await visitor.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes(Ask1));
            var count = await visitor.GetStream().ReadAsync(bytes).AsTask().WaitAsync(System.TimeSpan.FromSeconds(10));
            var said = System.Text.Encoding.ASCII.GetString(bytes, 0, count);
            // the rest of this answer, so the next one is read by itself
            while (said.Contains("chunked") && !said.EndsWith("0\r\n\r\n"))
                said += System.Text.Encoding.ASCII.GetString(bytes, 0, await visitor.GetStream().ReadAsync(bytes).AsTask().WaitAsync(System.TimeSpan.FromSeconds(10)));
            return said;
        }
        catch (System.IO.IOException) { return ""; }
    }

    // the server hears that one left a moment after it did
    private static async Task IsAnswered(int port)
    {
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            using var next = await Visit(port);
            if (await Says(next) != "") return;
            if (limit.Elapsed > System.TimeSpan.FromSeconds(20)) throw new System.TimeoutException("waited 20 seconds to be let in");
            await Task.Delay(50);
        }
    }
}
