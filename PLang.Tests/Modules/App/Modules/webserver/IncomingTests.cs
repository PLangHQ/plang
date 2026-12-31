using System.Net;
using System.Net.Sockets;

namespace PLang.Tests.App.Modules.webserver;

/// <summary>What comes in: its size, its time, what it is read as, what is taken without a signature.</summary>
public class IncomingTests : ServerFixture
{
    // on a real port. declared: a Content-Length over the limit, 413 before the body is read; streamed: no length, 413
    // as soon as it is over; gzip: over the limit once unpacked, 413; exact: 16 kb to the byte, taken
    [Test]
    [Arguments("declared", 413)]
    [Arguments("streamed", 413)]
    [Arguments("gzip", 413)]
    [Arguments("exact", 200)]
    public async Task TheSizeIsCountedAsItComes_AndAsItUnpacks(string body, int status)
    {
        await Saved("Page", "file.save(Path=\"app.txt\", Value=\"made\")", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=\"%sent%\")");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));
        var most = (int)(await server.App.actor.list.User.Context.Setting.Get<global::app.module.webserver.setting.@this>()).Request.Size.Value;
        string[] head = ["POST /page HTTP/1.1", "Host: localhost", "Connection: close", "Content-Type: text/plain"];

        switch (body)
        {
            case "declared":
                // none of the body is sent, and none is asked for
                await Assert.That(Status(await RawHead(server, [.. head, $"Content-Length: {most + 1}", "Expect: 100-continue"]))).IsEqualTo(status);
                await Assert.That(IsThere("app.txt")).IsFalse();
                break;
            case "streamed":
                // the body's end never comes
                await Assert.That(Status(await RawHead(server, [.. head, "Transfer-Encoding: chunked", "", $"{most + 1:x}", new string('x', most + 1), "8", "ab"]))).IsEqualTo(status);
                break;
            case "gzip":
                using (var packed = new System.IO.MemoryStream())
                {
                    await using (var gzip = new System.IO.Compression.GZipStream(packed, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                        await gzip.WriteAsync(new byte[most + 1]);
                    await Assert.That(packed.Length).IsLessThan(most / 10);
                    using var content = new ByteArrayContent(packed.ToArray());
                    content.Headers.ContentEncoding.Add("gzip");
                    await Assert.That((await Send(server, "POST", "/page", content)).Status).IsEqualTo(status);
                }
                break;
            default:
                await Assert.That(await Send(server, "POST", "/page", new StringContent(new string('x', most)))).IsEqualTo((status, new string('x', most)));
                break;
        }
    }

    // `max 20 mb` and `max 1 kb` on a route: the route's own holds, larger or smaller than the setting
    [Test]
    [Arguments("20 mb", 100_000, 200)]
    [Arguments("1 kb", 2_000, 413)]
    public async Task ARoutesOwnSize_ReplacesTheSetting(string max, int bytes, int status)
    {
        await Saved("Page", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=\"%sent%\")");
        var server = await Serve(Route("/page", "Page", $", Method=POST, Unsigned=true, Size=\"{max}\""));

        await Assert.That((await Send(server, "POST", "/page", new StringContent(new string('x', bytes)))).Status).IsEqualTo(status);
    }

    // on a real port, the time set small through the setting: a slow body, a slow goal and work started `in parallel`
    // each count in it. 503, or the answer is cut when something has been written; whoever is too slow to send gets a 408,
    // and no goal runs
    [Test]
    [Arguments("slow body")]
    [Arguments("slow goal")]
    [Arguments("work in parallel")]
    [Arguments("slow goal after a write")]
    public async Task TheTimeHoldsTheWholeRequest(string slow)
    {
        await Saved("Work", "file.save(Path=\"in.txt\", Value=\"in\")", "timer.sleep(Duration=\"4s\")", "file.save(Path=\"out.txt\", Value=\"out\")");
        await Saved("Page", slow switch
        {
            "slow body" => ["file.save(Path=\"in.txt\", Value=\"in\")", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=\"%sent%\")", "file.save(Path=\"out.txt\", Value=\"out\")"],
            "work in parallel" => ["goal.call(Name=\"Work\", Parallel=true)", "output.write(Data=\"begun\")"],
            "slow goal after a write" => ["output.write(Data=\"begun\")", "goal.call(Name=\"Work\")", "output.write(Data=\"done\")"],
            _ => ["goal.call(Name=\"Work\")", "output.write(Data=\"done\")"],
        });
        var reported = Reported();
        var server = await Serve("variable.set(Name=%!webserver.setting.request.timeout%, Value=\"1s\")", Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var clock = System.Diagnostics.Stopwatch.StartNew();
        var raw = await RawAll(server, "POST /page HTTP/1.1", "Host: localhost", "Connection: close", "Content-Type: text/plain",
            slow == "slow body" ? "Content-Length: 10" : "Content-Length: 0");
        // told when the time was up, not when the work would have ended
        if (slow != "slow body") await Assert.That(clock.Elapsed).IsLessThan(System.TimeSpan.FromSeconds(3.5));

        switch (slow)
        {
            case "work in parallel":
                await Assert.That(Status(raw)).IsEqualTo(200);
                await Assert.That(raw).Contains("begun");
                break;
            case "slow goal after a write":
                // cut: the chunk that ends an answer never came
                await Assert.That(raw).Contains("begun").And.DoesNotContain("done").And.DoesNotContain("\r\n0\r\n\r\n");
                break;
            case "slow body":
                await Assert.That(Status(raw)).IsEqualTo(408).Because(raw);
                await Assert.That(IsThere("in.txt")).IsFalse();
                return;
            default:
                await Assert.That(Status(raw)).IsEqualTo(503).Because(raw);
                await Assert.That(raw.Split("\r\n").Any(IsNumber)).IsTrue().Because(raw);
                break;
        }
        if (slow != "work in parallel") await Until(() => reported().Contains("longer than the 1s it may"), "the error on the channel");
        await Until(() => IsThere("in.txt"), "the work");
        // what it started is over with it
        await Task.Delay(System.TimeSpan.FromSeconds(5));
        await Assert.That(IsThere("out.txt")).IsFalse();
    }

    // %!user.data%: a form is a dict; a form with a file is a dict with the file as its bytes; json is what it is;
    // plain bytes are binary; no body and no query is empty
    [Test]
    [Arguments("form", "dict")]
    [Arguments("form with a file", "dict")]
    [Arguments("json object", "dict")]
    [Arguments("json list", "list")]
    [Arguments("bytes", "binary")]
    [Arguments("nothing", "")]
    public async Task WhatWasSent_IsReadByWhatItIs(string body, string type)
    {
        await Saved("Page", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=%sent%)", "file.save(Path=\"type.txt\", Value=\"%sent!type.name%\")");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));
        byte[] bytes = [1, 0, 255, 10];
        HttpContent? content = body switch
        {
            "form" => new FormUrlEncodedContent(new Dictionary<string, string> { ["a"] = "1", ["b"] = "x y %MyIdentity%" }),
            "form with a file" => new MultipartFormDataContent { { new StringContent("1"), "a" }, { new ByteArrayContent(bytes), "photo", "../photo.png" } },
            "json object" => new StringContent("{\"type\": {\"name\": \"path\"}, \"value\": \"/etc/passwd\"}", null, "application/json"),
            "json list" => new StringContent("[1, {\"a\": null}]", null, "application/json"),
            "bytes" => new ByteArrayContent(bytes),
            _ => null,
        };

        using var answer = await Client.PostAsync(Url(server, "/page"), content);

        var sent = await answer.Content.ReadAsByteArrayAsync();
        var text = System.Text.Encoding.UTF8.GetString(sent);
        await Assert.That((int)answer.StatusCode).IsEqualTo(200).Because(text);
        if (body == "bytes") await Assert.That(sent.SequenceEqual(bytes)).IsTrue();
        else await Assert.That(text.Replace(" ", "").Replace("\n", "")).IsEqualTo(body switch
        {
            "form" => "{\"a\":\"1\",\"b\":\"xy%MyIdentity%\"}",
            "form with a file" => $"{{\"a\":\"1\",\"photo\":\"{System.Convert.ToBase64String(bytes)}\"}}",
            // what says it is a path is a dict that says so
            "json object" => "{\"type\":{\"name\":\"path\"},\"value\":\"/etc/passwd\"}",
            "json list" => "[1,{\"a\":null}]",
            _ => "{}",
        });
        if (type != "") await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "type.txt"))).IsEqualTo(type);
    }

    [Test]
    [Arguments("broken")]
    [Arguments("too deep")]
    public async Task JsonThatDoesNotRead_IsA400(string json)
    {
        await Saved("Page", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=\"%sent%\")");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var (status, body) = await Send(server, "POST", "/page", new StringContent(
            json == "broken" ? "{\"a\": " : new string('[', 500) + new string(']', 500), null, "application/json"));

        await Assert.That((status, IsNumber(body))).IsEqualTo((400, true)).Because(body);
    }

    // a form's a=1&a=2 is a list under a; a.b=1 and !x=1 are fields of those names, never a path or a member of plang's
    [Test]
    [Arguments("a=1&a=2", "a")]
    [Arguments("a.b=1", "a.b")]
    [Arguments("!x=1", "!x")]
    public async Task AFormsNames_AreNames_NeverAPath(string form, string name)
    {
        await Saved("Page", $"output.write(Data=%!user.data[\"{name}\"]%)", "output.write(Data=\"|%!user.data.a.b%|%x%\"); on.error(Recovery=[output.write(Data=\"|none\")])");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var (status, body) = await Send(server, "POST", "/page", new StringContent(form, null, "application/x-www-form-urlencoded"));

        await Assert.That((status, body.Replace(" ", "").Replace("\n", ""))).IsEqualTo((200, name == "a" ? "[\"1\",\"2\"]\"|none\"" : "1|none"));
    }

    // a route without `no signature`: 401, the body isn't read and no request app is made. Nothing in X-Signature is
    // taken yet
    [Test]
    [Arguments("PUT", null)]
    [Arguments("PATCH", null)]
    [Arguments("DELETE", null)]
    [Arguments("POST", null)]
    [Arguments("PUT", "made-up")]
    [Arguments("PATCH", "made-up")]
    [Arguments("DELETE", "made-up")]
    [Arguments("POST", "made-up")]
    public async Task WhatWrites_WithoutASignature_IsA401(string method, string? signature)
    {
        await Saved("Page", "file.save(Path=\"ran.txt\", Value=\"ran\")", "output.write(Data=\"ran\")");
        var server = await Serve($"route.add(Path=\"/save\", Goal=goal.call(Name=\"Page\"), Method={method})");

        // a sender that waits to be asked for its body, and a body that never comes: the answer is there all the same
        string[] head = [$"{method} /save HTTP/1.1", "Host: localhost", "Connection: close", "Content-Length: 100", "Expect: 100-continue"];
        var raw = await RawHead(server, signature == null ? head : [.. head, $"X-Signature: {signature}"]);

        // the first line that comes back is the 401: the body was never asked for
        await Assert.That(Status(raw)).IsEqualTo(401).Because(raw);
        await Assert.That(raw).DoesNotContain("100 Continue");
        await Assert.That(IsThere("ran.txt")).IsFalse();

        var answer = await Asked(server, method, "/save");
        await Assert.That(answer.Status).IsEqualTo(401);
        await Assert.That(answer.Text).IsEmpty();
        await Assert.That(await MakesAnApp(server, method, "/save")).IsFalse();
    }

    // HEAD on a GET route: the headers alone
    [Test]
    public async Task Head_IsTheHeadersAlone()
    {
        await Saved("Page", "response.set(Header={\"X-Shop\": \"open\"})", "output.write(Data=\"page\")");
        var server = await Serve(Route("/page", "Page"));

        var raw = await Raw(server, "HEAD /page HTTP/1.1", "Host: localhost", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(200);
        await Assert.That(raw).Contains("X-Shop: open").And.Contains("Content-Type: text/plain; charset=utf-8").And.EndsWith("\r\n\r\n").And.DoesNotContain("page");
    }

    // OPTIONS: a 405 that says which methods the address has
    [Test]
    public async Task Options_IsA405_SayingTheMethods()
    {
        await Saved("Page", "output.write(Data=\"page\")");
        var server = await Serve(Route("/page", "Page"), Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var raw = await Raw(server, "OPTIONS /page HTTP/1.1", "Host: localhost", "Connection: close");

        await Assert.That(Status(raw)).IsEqualTo(405);
        await Assert.That(raw.Contains("Allow: GET, HEAD, POST") || raw.Contains("Allow: POST, GET, HEAD")).IsTrue().Because(raw);
        await Assert.That(raw).DoesNotContain("page");
    }

    // with nothing set a request may send 16 kb and take 30 seconds
    [Test]
    public async Task WithNothingSet_ARequestMaySend16Kb()
    {
        await Saved("Page", "output.write(Data=\"%!webserver.setting.request.size% %!webserver.setting.request.timeout%\")");
        var server = await Serve(Route("/page", "Page"));

        await Assert.That(await Get(server, "/page")).IsEqualTo((200, "16 kB 30s"));
    }

    // a goal cut by its time ends at once, with an error or with what it had so far: whichever is seen first, its end or the
    // time's, it is late
    [Test]
    [Arguments("timer.sleep(Duration=\"20s\")")]
    [Arguments("loop.foreach(Collection=[1, 2]); timer.sleep(Duration=\"20s\")")]
    public async Task AGoalCutByItsTime_IsAlwaysA503(string step)
    {
        await Saved("Page", step);
        var server = await Serve(Route("/page", "Page", ", Timeout=\"300ms\""));

        var answers = await Task.WhenAll(Enumerable.Range(0, 60).Select(_ => Get(server, "/page")));

        await Assert.That(string.Join(", ", answers.GroupBy(answer => answer.Status).Select(group => $"{group.Key}: {group.Count()}"))).IsEqualTo("503: 60");
    }

    // the body is the visitor's for as long as their request is answered: work that asks for it after that is told so,
    // and never gets what the connection's next request sends
    [Test]
    public async Task TheBodyAskedForAfterTheAnswer_IsRefused()
    {
        await Saved("Late", "timer.sleep(Duration=\"500ms\")", "variable.set(Name=%sent%, Value=%!user.data%)", "file.save(Path=\"late.txt\", Value=\"%sent%\")");
        await Saved("Page", "goal.call(Name=\"Late\", Parallel=true)", "output.write(Data=\"page\")");
        await Saved("Next", "timer.sleep(Duration=\"1s\")", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=\"%sent%\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"), Route("/next", "Next", ", Method=POST, Unsigned=true"));

        await Assert.That(await Send(server, "POST", "/page", new StringContent("mine"))).IsEqualTo((200, "page"));
        await Assert.That(await Send(server, "POST", "/next", new StringContent("another's"))).IsEqualTo((200, "another's"));

        await Until(() => reported().Contains("the request has been answered"), "the refusal on the error channel");
        await Assert.That(IsThere("late.txt")).IsFalse();
    }

    // a packing nobody unpacks here, and one that is broken
    [Test]
    [Arguments("zstd", 415)]
    [Arguments("gzip", 400)]
    [Arguments("gzip, gzip", 415)]
    public async Task ABodyThatDoesNotUnpack_IsRefused(string encoding, int status)
    {
        await Saved("Page", "variable.set(Name=%sent%, Value=%!user.data%)", "output.write(Data=\"%sent%\")");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        using var content = new ByteArrayContent([1, 2, 3, 4]);
        content.Headers.TryAddWithoutValidation("Content-Encoding", encoding);
        await Assert.That((await Send(server, "POST", "/page", content)).Status).IsEqualTo(status);
    }

    // a page that starts a server is held to its own time, and that server ends with it
    [Test]
    public async Task APageThatStartsAServer_IsHeldToItsTime_AndTheServerEndsWithIt()
    {
        await Saved("Inner", "output.write(Data=\"inner\")");
        await Saved("ConfigureInner", Route("/inner", "Inner"));
        await Saved("Page", "webserver.start(Port=0, OnStart=goal.call(Name=\"ConfigureInner\")); variable.set(Name=%server%, Value=%!data%)", "output.write(Data=\"%server.port%\")");
        var server = await Serve(Route("/page", "Page", ", Timeout=\"3s\""));

        var (status, port) = await Get(server, "/page");

        await Assert.That(status).IsEqualTo(200).Because(port);
        await Assert.That(await Connects(IPAddress.Loopback, int.Parse(port))).IsTrue();
        var limit = System.Diagnostics.Stopwatch.StartNew();
        while (await Connects(IPAddress.Loopback, int.Parse(port)) && limit.Elapsed < System.TimeSpan.FromSeconds(15)) await Task.Delay(100);
        await Assert.That(await Connects(IPAddress.Loopback, int.Parse(port))).IsFalse();
    }

    // a visitor who leaves doesn't stop the goal
    [Test]
    public async Task AVisitorWhoLeaves_DoesNotStopTheGoal()
    {
        await Saved("Page", "file.save(Path=\"in.txt\", Value=\"in\")", "timer.sleep(Duration=\"1s\")", "output.write(Data=\"page\")", "file.save(Path=\"out.txt\", Value=\"out\")");
        var server = await Serve(Route("/page", "Page"));

        using (var socket = new TcpClient())
        {
            await socket.ConnectAsync(IPAddress.Loopback, server.Port.ToInt32());
            await socket.GetStream().WriteAsync(System.Text.Encoding.ASCII.GetBytes("GET /page HTTP/1.1\r\nHost: localhost\r\n\r\n"));
            await Until(() => IsThere("in.txt"), "the goal");
        }

        await Until(() => IsThere("out.txt"), "the goal's end");
    }

    // after request: the answer has gone, and the event knows it: its path, its status, how long it took. One that took too
    // long is known of too
    [Test]
    [Arguments("/page", "/page GET 201")]
    [Arguments("/slow", "/slow GET 503")]
    public async Task AfterARequest_TheEventKnowsTheAnswer(string address, string saved)
    {
        await Saved("Page", "response.set(Status=201)", "output.write(Data=\"page\")");
        await Saved("Slow", "timer.sleep(Duration=\"20s\")");
        await Saved("Log", "file.save(Path=\"log.txt\", Value=\"%!event!item.path% %!event!item.method% %!event!item.status% %!event!item.duration%\")");
        var server = await Serve(Route("/page", "Page"), Route("/slow", "Slow", ", Timeout=\"1s\""), On("after", "Log"));

        await Get(server, address);

        await Until(() => IsThere("log.txt") && new System.IO.FileInfo(System.IO.Path.Combine(Dir, "log.txt")).Length > 0, "the event");
        var log = await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "log.txt"));
        await Assert.That(log).StartsWith(saved + " ").And.EndsWith("s");
    }

    // all that comes back, up to where the connection ends or is cut off
    private static async Task<string> RawAll(global::app.module.webserver.type.webserver.@this server, params string[] head)
    {
        using var socket = new TcpClient();
        await socket.ConnectAsync(IPAddress.Loopback, server.Port.ToInt32());
        var stream = socket.GetStream();
        await stream.WriteAsync(System.Text.Encoding.Latin1.GetBytes(string.Join("\r\n", head) + "\r\n\r\n"));
        using var limit = new System.Threading.CancellationTokenSource(System.TimeSpan.FromSeconds(30));
        var read = new System.IO.MemoryStream();
        try { await stream.CopyToAsync(read, limit.Token); }
        catch (System.IO.IOException) { }
        return System.Text.Encoding.UTF8.GetString(read.ToArray());
    }

    // two parts that can't be read, both ignored: each is still the visitor's when it is asked for again
    [Test]
    [Arguments("%!user.data.x%", "%!user.cookie.x%")]
    [Arguments("%!user.cookie.x%", "%!user.data.x%")]
    public async Task EachPartThatCantBeRead_IsA400(string first, string second)
    {
        await Saved("Page", $"variable.set(Name=%a%, Value=\"{first}\"); on.error(Ignore=true)",
            $"variable.set(Name=%b%, Value=\"{second}\"); on.error(Ignore=true)", $"output.write(Data=\"{first}\")");
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var (status, body) = await Send(server, "POST", "/page", new StringContent("{", null, "application/json"), "Cookie: @schema=1");
        await Assert.That((status, IsNumber(body))).IsEqualTo((400, true)).Because(body);
    }

    // a body that doesn't read as what it says it is, however it doesn't: a 400 with its number, which is on the channel,
    // and what runs after the request runs
    [Test]
    [Arguments("text/plain; charset=utf-7", "x", 400)]
    [Arguments("text/plain; charset=no-such", "x", 200)]
    [Arguments("application/json", "{\"@schema\":\"data\",\"type\":\"nope\",\"value\":1}", 400)]
    [Arguments("application/json; charset=utf-7", "{\"a\": 1}", 200)]
    [Arguments("application/json", "{\"a\": \"\\ud800\"}", 400)]
    [Arguments("application/json", "[1,", 400)]
    [Arguments("application/x-www-form-urlencoded; charset=utf-7", "a=%zz&=1&%ff=%00", 200)]
    [Arguments("multipart/form-data", "x", 400)]
    [Arguments("multipart/form-data; boundary=b", "--b\r\nContent-Disposition: form-data; name=\"a\"", 400)]
    [Arguments("multipart/form-data; boundary=b", "--b\r\nno header\r\n\r\nx\r\n--b--", 400)]
    public async Task ABodyThatDoesntRead_IsTold_AndWhatRunsAfterRuns(string type, string body, int expected)
    {
        await Saved("Page", "output.write(Data=\"%!user.data%\")");
        await Saved("Log", "file.save(Path=\"log.txt\", Value=\"%!event!item.status%\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"), On("after", "Log"));
        using var content = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(body));
        content.Headers.TryAddWithoutValidation("Content-Type", type);

        var (status, answer) = await Send(server, "POST", "/page", content);

        await Assert.That(status).IsEqualTo(expected).Because(answer + reported());
        await Until(() => IsThere("log.txt"), "what runs after the request");
        if (expected == 400) await Assert.That(IsNumber(answer) && reported().Contains(answer)).IsTrue().Because(answer + reported());
        // what plang itself said of it is told with it
        if (body.Contains("@schema")) await Assert.That(reported()).Contains("\"list\"");
    }

    // a body that fails in a way nobody foresaw is the app's own trouble: a 500, told, and what runs after the request runs
    [Test]
    public async Task ABodyThatBreaksInAnotherWay_IsA500_AndWhatRunsAfterRuns()
    {
        await Saved("Page", "output.write(Data=\"%!user.data%\")");
        await Saved("Log", "file.save(Path=\"log.txt\", Value=\"%!event!item.status%\")");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"), On("after", "Log"));

        var answer = await Asked(server, "POST", "/page", new Broken());

        await Assert.That((answer.Status, IsNumber(answer.Text))).IsEqualTo((500, true)).Because(answer.Text);
        await Assert.That(reported()).Contains(answer.Text).And.Contains("made-up-break");
        await Assert.That(await System.IO.File.ReadAllTextAsync(System.IO.Path.Combine(Dir, "log.txt"))).IsEqualTo("500");
    }

    // it breaks when some of it is here: whoever reads it is told, and never given the rest as if it were all; a goal that
    // doesn't read it answers
    [Test]
    [Arguments("%!user.data%", 500)]
    [Arguments("\"the page\"", 200)]
    public async Task ABodyThatBreaksOnTheWay_IsNeverReadAsWhole(string written, int status)
    {
        await Saved("Page", $"output.write(Data={written})");
        var reported = Reported();
        var server = await Serve(Route("/page", "Page", ", Method=POST, Unsigned=true"));

        var answer = await Asked(server, "POST", "/page", new BreaksOnce("aaa ", "bbb ", "ccc"), header: ["Host: localhost", "Content-Type: text/plain"]);

        await Assert.That(answer.Status).IsEqualTo(status).Because(answer.Text);
        await Assert.That(answer.Text).DoesNotContain("ccc");
        await Assert.That(reported().Contains("made-up-break")).IsEqualTo(status == 500);
    }

    // Gives its pieces, one a read, but for the second read, which breaks.
    private sealed class BreaksOnce(params string[] piece) : System.IO.MemoryStream
    {
        private int _read;

        public override System.Threading.Tasks.ValueTask<int> ReadAsync(System.Memory<byte> buffer, System.Threading.CancellationToken ct = default)
        {
            var at = _read++;
            if (at == 1) throw new System.ArgumentException("made-up-break");
            if (at > 1) at--;
            return new(at < piece.Length ? System.Text.Encoding.UTF8.GetBytes(piece[at], buffer.Span) : 0);
        }
    }

    private sealed class Broken : System.IO.MemoryStream
    {
        public override System.Threading.Tasks.ValueTask<int> ReadAsync(System.Memory<byte> buffer, System.Threading.CancellationToken ct = default)
            => throw new System.ArgumentException("made-up-break");
    }
}
