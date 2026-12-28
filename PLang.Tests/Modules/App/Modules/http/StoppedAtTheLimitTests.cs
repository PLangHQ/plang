using System.Net;
using app.module.http;
using app.module.http.code;

namespace PLang.Tests.App.Modules.http;

/// <summary>An answer over its size limit is stopped at the limit, not taken whole and then refused; a line of a stream
/// has the same limit. A stream's goal that fails is reported where the step's own errors are.</summary>
public class StoppedAtTheLimitTests : variable.NeverSetFixture
{
    // a body with no line break, far past the limit, counting what was taken of it
    private sealed class Long(long length) : System.IO.Stream
    {
        public long Taken { get; private set; }
        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = (int)System.Math.Min(count, length - Taken);
            System.Array.Fill(buffer, (byte)'a', offset, read);
            Taken += read;
            return read;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new System.NotSupportedException();
        public override long Position { get => Taken; set => throw new System.NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new System.NotSupportedException();
        public override void SetLength(long value) => throw new System.NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new System.NotSupportedException();
    }

    private sealed class Wire(HttpContent content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
    }

    private void Answers(HttpContent content)
    {
        App.Code.Register<IHttp>(new Default(new Wire(content)) { Name = "wire" });
        App.Code.SetDefault<IHttp>("wire");
    }

    [Test]
    [Arguments("http.request(Url=\"http://api.test/big\", Unsigned=true, MaxResponseSize=100000)")]
    [Arguments("http.request(Url=\"http://api.test/big\", Unsigned=true, MaxResponseSize=100000, OnStream=goal.call(Name=\"Chunk\"))")]
    [Arguments("http.request(Url=\"http://api.test/big\", Unsigned=true, MaxResponseSize=100000, StreamAs=\"SSE\", OnStream=goal.call(Name=\"Chunk\"))")]
    public async Task AnAnswerOverTheLimit_IsStoppedAtIt(string step)
    {
        var body = new Long(20_000_000);
        var content = new StreamContent(body);
        content.Headers.ContentType = new("text/plain");
        Answers(content);
        await Goal("Chunk", "variable.set(Name=%seen%, Value=true)");

        var result = await Run(step);

        await Assert.That(result.Error?.Key).IsEqualTo("ResponseTooLarge").Because(result.Error?.Message ?? "it went on");
        await Assert.That(body.Taken).IsLessThan(300_000);
    }

    // each kind of line break ends a line, wherever the answer is cut as it arrives, and the last line needs none
    [Test]
    public async Task AStreamsLines_EndAtAnyBreak()
    {
        var word = new string('é', 5000);
        Answers(new StringContent(word + "\r\none\rtwo\n\nþrír", System.Text.Encoding.UTF8, "text/plain"));
        await Goal("Chunk", "list.add(ListName=%all%, Value=%chunk%)");

        var result = await Run("variable.set(Name=%all%, Value=[])",
            "http.request(Url=\"http://api.test/lines\", Unsigned=true, OnStream=goal.call(Name=\"Chunk\"))");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        var all = (global::app.type.item.list.@this)await (await Ctx.Variable.Get("all")).Value();
        await Assert.That(string.Join("|", all.Items(Ctx).Select(row => row.Peek().ToString()))).IsEqualTo(word + "|one|two|þrír");
    }

    [Test]
    public async Task AStreamsGoalThatFails_IsReportedOnTheStepsOwnErrorChannel()
    {
        Answers(new StringContent("one\n", System.Text.Encoding.UTF8, "text/plain"));
        using var user = Listening(App.actor.list.User);
        using var system = Listening(App.actor.list.System);
        await Goal("Chunk", "error.throw(Message=\"the chunk is no good\")");

        await Run("http.request(Url=\"http://api.test/lines\", Unsigned=true, OnStream=goal.call(Name=\"Chunk\"))");

        await Assert.That(System.Text.Encoding.UTF8.GetString(user.ToArray())).Contains("the chunk is no good");
        await Assert.That(System.Text.Encoding.UTF8.GetString(system.ToArray())).DoesNotContain("the chunk is no good");
    }

    // a message over its size is left out, and said where the step's own errors are; the stream goes on
    [Test]
    public async Task AStreamsMessageOverItsSize_IsReportedOnTheStepsOwnErrorChannel()
    {
        Answers(new StringContent($"data: {new string('a', 200)}\n\ndata: small\n\n", System.Text.Encoding.UTF8, "text/event-stream"));
        using var user = Listening(App.actor.list.User);
        using var system = Listening(App.actor.list.System);
        await Goal("Chunk", "variable.set(Name=%seen%, Value=%chunk%)");

        var result = await Run("http.request(Url=\"http://api.test/events\", Unsigned=true, MaxSSEBufferSize=100, OnStream=goal.call(Name=\"Chunk\"))");

        await Assert.That(result.Success).IsTrue().Because(Why(result));
        await Assert.That((await (await Ctx.Variable.Get("seen")).Value()).ToString()).IsEqualTo("small");
        await Assert.That(System.Text.Encoding.UTF8.GetString(user.ToArray())).Contains("maximum buffer size of 100 ");
        await Assert.That(system.Length).IsEqualTo(0);
    }

    // what the actor's error channel is told
    private static System.IO.MemoryStream Listening(global::app.actor.@this actor)
    {
        var told = new System.IO.MemoryStream();
        actor.Channel.Register(new global::app.channel.type.stream.@this(actor.Channel, "error", told, global::app.channel.ChannelDirection.Output));
        return told;
    }
}
