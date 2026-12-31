using System.Diagnostics;
using System.Text;

namespace Bench.mode.web;

/// <summary>What a web server answers under load: this process asks one in another (<see cref="server.@this"/>), over http
/// and https, by so many visitors at a time, each asking again as soon as it has its answer. A line for each:
/// answers a second / p50 / p95 / p99 in ms / the server's highest memory in MB / how many were not a 200. Then the
/// connections that say nothing: how many are open, how many still are after a while, what they hold, and whether a page is
/// answered beside them.
/// <para><c>BENCH_AT</c> is how many at a time (<c>1 16 64 256</c>), <c>BENCH_ASK</c> what is asked (<c>text page post
/// file</c>; <c>wait</c> is a goal that sleeps 100 ms), <c>BENCH_OVER</c> <c>http https</c>, <c>BENCH_SECONDS</c> how long
/// each is measured (2), <c>BENCH_SILENT</c> the silent connections (9,999; 0 is none), and <c>BENCH_CONCURRENT</c> the
/// server's <c>request.concurrent</c>, its own default when not given.</para></summary>
internal sealed class @this(setting.@this setting) : mode.@this(setting)
{
    internal override async Task<int> Run()
    {
        var whole = new meter.@this();
        // stdout is the line of its ports; what it writes to stderr goes where this one's does
        using var server = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "webserver")
            { RedirectStandardInput = true, RedirectStandardOutput = true })!;
        try
        {
            var said = await server.StandardOutput.ReadLineAsync() ?? throw new InvalidOperationException("the server said no port: see its error above");
            var port = said.Split(' ').Select(each => each.Split('=')).ToDictionary(each => each[0], each => int.Parse(each[1]));
            var failed = 0;
            foreach (var over in Words("BENCH_OVER", "http https"))
                foreach (var ask in Words("BENCH_ASK", "text page post file"))
                    foreach (var at in Words("BENCH_AT", "1 16 64 256").Select(int.Parse))
                        failed += await Load(server, over, port[over], ask, at);
            if (int.Parse(Words("BENCH_SILENT", "9999")[0]) is > 0 and var silent)
                foreach (var over in Words("BENCH_OVER", "http https")) await Silent(server, over, port[over], silent);
            Say($"seconds={whole.Elapsed.TotalSeconds:F0}");
            return failed == 0 ? 0 : 1;
        }
        finally
        {
            server.StandardInput.Close();
            if (!server.WaitForExit(15_000)) server.Kill();
        }
    }

    private static string[] Words(string name, string otherwise)
        => (Environment.GetEnvironmentVariable(name) is { Length: > 0 } said ? said : otherwise).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private async Task<int> Load(Process server, string over, int port, string ask, int at)
    {
        var request = Request(ask);
        var visitor = new List<visitor.@this>();
        for (var i = 0; i < at; i++) visitor.Add(await web.visitor.@this.Open(port, over == "https"));
        try
        {
            // what comes first is made once: it isn't in the numbers
            await Asked(visitor, request, TimeSpan.FromSeconds(0.5));
            await File.WriteAllTextAsync($"/proc/{server.Id}/clear_refs", "5");
            var clock = Stopwatch.StartNew();
            var (time, failed) = await Asked(visitor, request, TimeSpan.FromSeconds(double.Parse(Words("BENCH_SECONDS", "2")[0], System.Globalization.CultureInfo.InvariantCulture)));
            var seconds = clock.Elapsed.TotalSeconds;
            time.Sort();
            Say($"{ask}_{over}_{at}={time.Count / seconds:F0}/{Of(0.5):F2}/{Of(0.95):F2}/{Of(0.99):F2}/{Memory(server, "VmHWM"):F0}/{failed}");
            return failed;

            double Of(double share) => time[Math.Max(0, (int)Math.Ceiling(share * time.Count) - 1)];
        }
        finally { foreach (var each in visitor) each.Dispose(); }
    }

    // Each visitor asks, one after another, until the time is up: how long each answer took, in ms, and how many were no 200.
    private static async Task<(List<double> Time, int Failed)> Asked(List<visitor.@this> visitor, byte[] request, TimeSpan length)
    {
        var clock = Stopwatch.StartNew();
        var all = await Task.WhenAll(visitor.Select(each => Task.Run(async () =>
        {
            var (time, failed) = (new List<double>(), 0);
            while (clock.Elapsed < length)
            {
                var start = Stopwatch.GetTimestamp();
                if (await each.Ask(request) != 200) failed++;
                time.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            return (time, failed);
        })));
        return (all.SelectMany(each => each.time).ToList(), all.Sum(each => each.failed));
    }

    private async Task Silent(Process server, string over, int port, int count)
    {
        var (held, memory) = (await Held(server), Memory(server, "VmRSS"));
        var visitor = new List<visitor.@this>();
        var clock = Stopwatch.StartNew();
        try
        {
            foreach (var some in Enumerable.Range(0, count).Chunk(64))
                visitor.AddRange(await Task.WhenAll(some.Select(_ => web.visitor.@this.Open(port, over == "https"))));
            var opened = clock.Elapsed.TotalSeconds;
            var (full, most) = (await Held(server), Memory(server, "VmRSS"));
            await Task.Delay(TimeSpan.FromSeconds(3));
            using var one = await web.visitor.@this.Open(port, over == "https");
            var ask = Stopwatch.StartNew();
            var status = await one.Ask(Request("text"));
            Say($"silent_{over}={count}/{visitor.Count(each => each.IsOpen)}/{opened:F1}/{(full - held) * 1024 / count:F1}/{(most - memory) * 1024 / count:F1}/{status}/{ask.Elapsed.TotalMilliseconds:F1}");
        }
        finally { foreach (var each in visitor) each.Dispose(); }
    }

    // What the server's own heap holds once it has collected, in MB.
    private static async Task<double> Held(Process server)
    {
        await server.StandardInput.WriteLineAsync("held");
        await server.StandardInput.FlushAsync();
        return double.Parse((await server.StandardOutput.ReadLineAsync())!.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture);
    }

    // What the system says of the server's memory, in MB: VmRSS as it is, VmHWM the highest since it was last cleared.
    private static double Memory(Process server, string name)
        => double.Parse(File.ReadLines($"/proc/{server.Id}/status").First(line => line.StartsWith(name)).Split(' ', StringSplitOptions.RemoveEmptyEntries)[^2]) / 1024;

    private static byte[] Request(string ask)
    {
        if (ask != "post") return Encoding.Latin1.GetBytes($"GET /{(ask == "file" ? "file.bin" : ask)} HTTP/1.1\r\nHost: localhost\r\n\r\n");
        var body = $$"""{"name":"a product","list":[""";
        for (var id = 0; body.Length < Bench.mode.web.server.@this.Size - 60; id++) body += (id == 0 ? "" : ",") + $$"""{"id":{{id}},"name":"product number {{id}}"}""";
        body += "]}";
        return Encoding.Latin1.GetBytes($"POST /post HTTP/1.1\r\nHost: localhost\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\n\r\n{body}");
    }
}
