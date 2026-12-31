namespace PLang.Tests.App.Modules.webserver;

/// <summary>A body still arriving may hold at most half of <c>request.concurrent</c>.</summary>
public class SlowUploadTests : ServerFixture
{
    private int _arriving;

    // A server that reads 1 kb before a turn is taken, with a route that takes more than that, and a page.
    private async Task<global::app.module.webserver.type.webserver.@this> Uploads(int concurrent, string wait, string timeout = "60s")
    {
        await Runs("Arriving", _ => { System.Threading.Interlocked.Increment(ref _arriving); return Task.CompletedTask; });
        await Saved("Upload", "goal.call(Name=\"Arriving\")", "file.append(Path=\"sent.txt\", Value=%!user.data%)", "output.write(Data=\"taken\")");
        await Saved("Page", "output.write(Data=\"the page\")");
        return await Serve(Setting("request.concurrent", $"{concurrent}"), Setting("request.wait", $"\"{wait}\""), Setting("request.size", "\"1 kb\""),
            Route("/upload", "Upload", $", Method=POST, Unsigned=true, Size=\"1 mb\", Timeout=\"{timeout}\""), Route("/page", "Page"));
    }

    // One that has sent more than is read ahead, and not all of it.
    private static (Line Body, Task<Answer> Answered) Send(global::app.module.webserver.type.webserver.@this server, Answer? answer = null)
    {
        var body = new Line(4096);
        return (body, Asked(server, "POST", "/upload", body, answer: answer));
    }

    // on a route with a larger max, more than half arriving: the next waits request.wait and gets a 503; a page is
    // answered meanwhile
    [Test]
    [Arguments(4, 2)]
    [Arguments(5, 2)]
    public async Task UploadsStillArriving_HoldHalfTheTurns_AndPagesKeepTheRest(int concurrent, int places)
    {
        var server = await Uploads(concurrent, "1s");
        var arriving = Enumerable.Range(0, places).Select(_ => Send(server)).ToList();
        await Until(() => _arriving == places, "as many as may arrive at once");

        var waited = System.Diagnostics.Stopwatch.StartNew();
        var next = Send(server);
        await Task.Delay(200);
        await Assert.That(next.Answered.IsCompleted).IsFalse();
        await Assert.That(await Get(server, "/page").WaitAsync(System.TimeSpan.FromSeconds(10))).IsEqualTo((200, "the page"));
        // one that is here whole is no such body
        await Assert.That((await Asked(server, "POST", "/upload", new System.IO.MemoryStream(new byte[100]))).Text).IsEqualTo("taken");

        var refused = await next.Answered;
        await Assert.That(refused.Status).IsEqualTo(503);
        await Assert.That(refused.Of("Retry-After")).IsEqualTo("1");
        await Assert.That(waited.Elapsed).IsGreaterThan(System.TimeSpan.FromSeconds(0.9));
        await Assert.That(_arriving).IsEqualTo(places + 1);

        foreach (var (body, _) in arriving) body.End();
        foreach (var (_, answered) in arriving) await Assert.That((await answered).Text).IsEqualTo("taken");
    }

    // such a body arrives whole, or its request ends: its place is free for the next
    [Test]
    [Arguments("it arrives whole")]
    [Arguments("the visitor leaves")]
    [Arguments("its time is up")]
    public async Task APlaceIsFreeAgain(string how)
    {
        // more than there are places, each of which would be lost
        var server = await Uploads(4, "60s", how == "its time is up" ? "2s" : "60s");
        for (var round = 1; round <= 2; round++)
        {
            var before = _arriving;
            var first = Send(server);
            var second = Send(server);
            await Until(() => _arriving == before + 2, "both places to be taken");
            // who waits for a place has the time their route gives, so where that is short nobody waits beside
            var waits = how == "its time is up" ? default : Send(server);

            switch (how)
            {
                case "it arrives whole":
                    first.Body.End();
                    await Assert.That((await first.Answered).Text).IsEqualTo("taken");
                    second.Body.End();
                    break;
                case "the visitor leaves":
                    first.Body.Break();
                    await Assert.That((await first.Answered).Status).IsEqualTo(400);
                    second.Body.Break();
                    break;
                default:
                    await Assert.That((await first.Answered).Status).IsEqualTo(503);
                    break;
            }
            await second.Answered;
            if (waits.Body == null) continue;
            await Until(() => _arriving == before + 3, "the one that waited");
            waits.Body.End();
            await Assert.That((await waits.Answered).Text).IsEqualTo("taken");
        }
    }

    // a body that has come whole holds no place, though its goal runs on
    [Test]
    public async Task ABodyHereWhole_HoldsNoPlace_WhileItsGoalRuns()
    {
        var read = 0;
        var go = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Runs("Works", async context => { System.Threading.Interlocked.Increment(ref read); await go.Task.WaitAsync(context.CancellationToken); });
        await Saved("Work", "variable.set(Name=%sent%, Value=%!user.data%)", "file.save(Path=\"sent.txt\", Value=%sent%)", "goal.call(Name=\"Works\")", "output.write(Data=\"worked\")");
        var server = await Serve(Setting("request.concurrent", "3"), Setting("request.wait", "\"60s\""), Setting("request.size", "\"1 kb\""),
            Route("/upload", "Work", ", Method=POST, Unsigned=true, Size=\"1 mb\", Timeout=\"60s\""));

        var asked = new List<Task<Answer>>();
        for (var i = 1; i <= 2; i++)
        {
            var (body, answered) = Send(server);
            body.End();
            asked.Add(answered);
            await Until(() => read == i, "its goal to work on what it was sent, beside the one before");
        }

        go.SetResult();
        foreach (var each in asked) await Assert.That((await each).Text).IsEqualTo("worked");
    }

    // half, rounded down, at least 1: with request.concurrent 1 and with 3, one upload runs
    [Test]
    [Arguments(1)]
    [Arguments(3)]
    public async Task HalfRoundedDown_AtLeastOne_UploadRuns(int concurrent)
    {
        var server = await Uploads(concurrent, "60s");

        var (body, answered) = Send(server);
        await Until(() => _arriving == 1, "the upload to run");
        var next = Send(server);
        await Task.Delay(300);
        await Assert.That(_arriving).IsEqualTo(1);

        body.End();
        await Assert.That((await answered).Text).IsEqualTo("taken");
        next.Body.End();
        await Assert.That((await next.Answered).Text).IsEqualTo("taken");
    }

    /// <summary>A body that gives <paramref name="length"/> bytes at once, then nothing until it ends or breaks.</summary>
    private sealed class Line(int length) : System.IO.Stream
    {
        private readonly TaskCompletionSource _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _left = length;

        public void End() => _end.TrySetResult();

        public void Break() => _end.TrySetException(new System.IO.IOException("the visitor left"));

        public override async System.Threading.Tasks.ValueTask<int> ReadAsync(System.Memory<byte> buffer, System.Threading.CancellationToken ct = default)
        {
            if (_left == 0) { await _end.Task.WaitAsync(ct); return 0; }
            var read = System.Math.Min(_left, buffer.Length);
            buffer.Span[..read].Fill((byte)'a');
            _left -= read;
            return read;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, System.Threading.CancellationToken ct)
            => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new System.NotSupportedException();
        public override long Position { get => throw new System.NotSupportedException(); set => throw new System.NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new System.NotSupportedException();
        public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new System.NotSupportedException();
        public override void SetLength(long value) => throw new System.NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new System.NotSupportedException();
        public override void Flush() { }
    }
}
