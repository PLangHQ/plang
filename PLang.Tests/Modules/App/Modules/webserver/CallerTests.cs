namespace PLang.Tests.App.Modules.webserver;

/// <summary>Who is asking: nobody, until somebody signs; and each request's caller its own.</summary>
public class CallerTests : ServerFixture
{
    // %!user.identity% and %Identity% are empty in a goal run as User and in one run as System; %MyIdentity% is the app's
    [Test]
    [Arguments("User")]
    [Arguments("System")]
    public async Task NobodySigned_TheIdentityIsEmpty_TheAppsIsItsOwn(string actor)
    {
        // the apps on this folder open one store, as on disk: the app's identity is in it
        await AsOneTest();
        var mine = await Held("MyIdentity");
        await Assert.That(mine).IsNotNull().And.IsNotEmpty();
        await Saved("Who", "output.write(Data=\"[%!user.identity%][%Identity%][%MyIdentity%]\")");
        await Saved("Page", $"goal.call(Name=\"Who\", Actor={actor.ToLowerInvariant()})");
        var server = await Serve("route.add(Path=\"/who\", Goal=goal.call(Name=\"Page\"))");

        var (status, body) = await Get(server, "/who");

        await Assert.That(status).IsEqualTo(200);
        await Assert.That(body).IsEqualTo($"[][][{mine}]");
    }

    // set %!user.identity% = "x" is refused, read only
    [Test]
    public async Task TheCallersIdentity_CantBeWritten()
    {
        await Saved("Page",
            "variable.set(Name=%!user.identity%, Value=\"x\"); on.error(Recovery=[output.write(Data=\"refused: %!error.message%\")])",
            "output.write(Data=\"[%!user.identity%]\")");
        var server = await Serve("route.add(Path=\"/who\", Goal=goal.call(Name=\"Page\"))");

        var (_, body) = await Get(server, "/who");

        await Assert.That(body).Contains("refused: ").And.Contains("identity").And.EndsWith("[]");

        var here = await Run("variable.set(Name=%!user.identity%, Value=\"x\")");
        await Assert.That(here.Success).IsFalse();
        await Assert.That(here.Error!.Message).Contains("read only").Or.Contains("read-only");
    }

    // two requests at the same time, each sending its own: neither sees the other's
    [Test]
    [Arguments("data")]
    [Arguments("cookie")]
    [Arguments("header")]
    [Arguments("ip")]
    public async Task TwoRequestsAtOnce_EachHasItsOwn(string member)
    {
        await Saved("Page", "timer.sleep(Duration=\"500ms\")", $"output.write(Data=\"{(member == "ip" ? "%!user.ip%" : $"%!user.{member}.who%")}\")");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var answers = await Task.WhenAll(Asks("one", "127.0.0.1"), Asks("two", "127.0.0.2"));

        await Assert.That(answers).IsEquivalentTo(member == "ip" ? new[] { "127.0.0.1", "127.0.0.2" } : new[] { "one", "two" });

        // each from an address of this machine's own
        async Task<string> Asks(string who, string from)
        {
            using var client = new HttpClient(new SocketsHttpHandler
            {
                UseProxy = false,
                ConnectCallback = async (context, ct) =>
                {
                    var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
                    socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Parse(from), 0));
                    await socket.ConnectAsync(context.DnsEndPoint, ct);
                    return new System.Net.Sockets.NetworkStream(socket, ownsSocket: true);
                },
            });
            using var request = new HttpRequestMessage(HttpMethod.Post, Url(server, "/page"))
                { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["who"] = who }) };
            request.Headers.Add("Cookie", "who=" + who);
            request.Headers.Add("who", who);
            using var answer = await client.SendAsync(request);
            return await answer.Content.ReadAsStringAsync();
        }
    }

    // where they call from and what they ask for are compared with a text: a goal that lets one address in is no use if
    // the two never match
    [Test]
    [Arguments("%!user.ip%", "127.0.0.1", true)]
    [Arguments("%!user.ip%", "127.0.0.2", false)]
    [Arguments("%!user.ip.ip4%", "127.0.0.1", true)]
    [Arguments("%!user.path%", "/page", true)]
    [Arguments("%!user.path%", "/Page/", true)]
    [Arguments("%!user.path%", "/other", false)]
    [Arguments("%!user.path%", "page", false)]
    public async Task WhereTheyAre_IsComparedWithAText(string caller, string text, bool same)
    {
        await Saved("Page", $"condition.if(Left={caller}, Operator=\"==\", Right=\"{text}\") {{ output.write(Data=\"same\") }}",
            $"condition.if(Left=\"{text}\", Operator=\"==\", Right={caller}) {{ output.write(Data=\" both ways\") }}");
        var server = await Serve(Route("/page", "Page"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, same ? "same both ways" : ""));
    }
}
