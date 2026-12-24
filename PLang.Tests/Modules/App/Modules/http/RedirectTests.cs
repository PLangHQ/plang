using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.http;

/// <summary>plang follows a redirect itself, as .NET's own client does: the same requests reach the server, and the same
/// answer comes back. .NET is asked here, on the same server, so what is compared is what it does.</summary>
public class RedirectTests
{
    // A server of raw connections: each request's own lines as they came, and an answer the test chose for its path.
    private sealed class Server : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly Func<string, string> _answer;
        public List<string> Requests { get; } = [];
        public string Address { get; }

        public Server(Func<string, string> answer)
        {
            _answer = answer;
            _listener.Start();
            Address = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
            _ = Accept();
        }

        private async Task Accept()
        {
            while (true)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(); }
                catch (Exception ex) when (ex is ObjectDisposedException or SocketException) { return; }
                _ = Serve(client);
            }
        }

        private async Task Serve(TcpClient client)
        {
            using var _ = client;
            var stream = client.GetStream();
            var text = new StringBuilder();
            var buffer = new byte[8192];
            int end;
            while ((end = text.ToString().IndexOf("\r\n\r\n", StringComparison.Ordinal)) < 0)
            {
                var read = await stream.ReadAsync(buffer);
                if (read == 0) return;
                text.Append(Encoding.Latin1.GetString(buffer, 0, read));
            }
            var head = text.ToString()[..end];
            var length = head.Split("\r\n").Where(line => line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                .Select(line => int.Parse(line.Split(':')[1])).FirstOrDefault();
            while (text.Length < end + 4 + length) text.Append(Encoding.Latin1.GetString(buffer, 0, await stream.ReadAsync(buffer)));
            // the test runner's own tracing goes with every request, new each time
            var lines = head.Split("\r\n").Where(line => !new[] { "baggage:", "traceparent:", "tracestate:", "correlation-context:", "request-id:" }
                .Any(tracing => line.StartsWith(tracing, StringComparison.OrdinalIgnoreCase))).ToArray();
            lock (Requests) Requests.Add(string.Join(" | ", lines.Take(1).Concat(lines.Skip(1).Order(StringComparer.OrdinalIgnoreCase))
                .Append(text.ToString()[(end + 4)..])));
            var answer = _answer(lines[0].Split(' ')[1]);
            await stream.WriteAsync(Encoding.Latin1.GetBytes($"HTTP/1.1 {answer}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));
        }

        public void Dispose() => _listener.Stop();
    }

    public static IEnumerable<Func<(string, int, string)>> Hops()
    {
        foreach (var method in new[] { "GET", "POST", "PUT", "DELETE", "HEAD" })
            foreach (var status in new[] { 300, 301, 302, 303, 304, 305, 307, 308 })
                yield return () => (method, status, "/end");
        // an address that isn't http is left out on purpose: .NET speaks http to its host, plang doesn't follow it
        // (SensitiveRedirectTests.ARedirectToWhatIsNotHttp_IsTheAnswer)
        foreach (var location in new[] { "{0}/end?a=1#new", "end", "//127.0.0.1/none-listens", "?q=1", "", "/loop", "/no-location", "{0}/a%20b" })
            yield return () => ("GET", 302, location);
    }

    [Test]
    [MethodDataSource(nameof(Hops))]
    public async Task IsFollowed_AsDotNetFollows(string method, int status, string location)
    {
        using var server = new Server(path => path switch
        {
            "/start" when location == "/no-location" => $"{status} Moved",
            "/start" => $"{status} Moved\r\nLocation: {location}",
            "/loop" => "302 Moved\r\nLocation: /loop",
            _ => "200 OK",
        });
        // the server's own address, wherever the location names it
        var named = location.Replace("{0}", server.Address);
        using var redirecting = named == location ? null : new Server(path => path == "/start" ? $"{status} Moved\r\nLocation: {named}" : "200 OK");
        var start = (redirecting ?? server).Address + "/start#old";

        var (theirs, theirAnswer) = await Seen(server, redirecting, () => DotNet(method, start));
        var (ours, ourAnswer) = await Seen(server, redirecting, () => Plang(method, start));

        await Assert.That(ours).IsEqualTo(theirs);
        await Assert.That(ourAnswer).IsEqualTo(theirAnswer);
    }

    private static async Task<(string, string)> Seen(Server server, Server? other, Func<Task<string>> ask)
    {
        server.Requests.Clear();
        other?.Requests.Clear();
        var answer = await ask();
        return (string.Join(" --- ", (other?.Requests ?? []).Concat(server.Requests)), answer);
    }

    private static HttpRequestMessage Request(string method, string url)
    {
        var request = new HttpRequestMessage(new System.Net.Http.HttpMethod(method), url);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer mine");
        request.Headers.TryAddWithoutValidation("X-Mine", "one");
        request.Headers.TryAddWithoutValidation("Host", "named.test");
        if (method is "POST" or "PUT")
        {
            request.Content = new ByteArrayContent("\"body\""u8.ToArray());
            request.Content.Headers.TryAddWithoutValidation("Content-Type", "application/json; charset=utf-8");
            request.Content.Headers.TryAddWithoutValidation("Content-Language", "is");
        }
        return request;
    }

    private static async Task<string> DotNet(string method, string url)
    {
        using var client = new HttpClient(new SocketsHttpHandler { MaxAutomaticRedirections = 10 });
        var request = Request(method, url);
        try
        {
            using var response = await client.SendAsync(request);
            return $"{(int)response.StatusCode} {request.RequestUri} {request.Method}";
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException or UriFormatException) { return "failed"; }
    }

    private static async Task<string> Plang(string method, string url)
    {
        await using var app = global::PLang.Tests.Parent.App(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plang_redirect_" + Guid.NewGuid().ToString("N")[..8])).Compact();
        var context = app.actor.list.System.Context;
        var action = new request(context)
        {
            Url = (global::app.type.item.text.@this)url,
            Unsigned = (global::app.type.item.@bool.@this)true,
            Method = new global::app.data.@this("Method", method, context: context).As<global::app.type.item.choice.@this<global::app.module.http.HttpMethod>>(),
            Header = new global::app.data.@this("Header", new Dictionary<string, object>
                {
                    ["Authorization"] = "Bearer mine", ["X-Mine"] = "one", ["Host"] = "named.test", ["Content-Language"] = "is",
                }, context: context).As<global::app.type.item.dict.@this>(),
        };
        if (method is "POST" or "PUT")
            action = new request(context) { Url = action.Url, Unsigned = action.Unsigned, Method = action.Method, Header = action.Header,
                Body = new global::app.data.@this("Body", "body", context: context) };
        var answer = await new global::app.goal.step.action.composed.@this(action, context).Start(context);
        return answer.Properties["Status"] is not global::app.type.item.status.@this status ? "failed" : $"{status.Code} {answer.Properties["Url"]} {answer.Properties["Method"]}";
    }
}
