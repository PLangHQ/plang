namespace Bench.mode.db.listener;

/// <summary>Where a goal's <c>write out</c> goes: it notes the time and the bytes so far at the first write since
/// <see cref="Listen"/>, which is when the program has its first row.</summary>
internal sealed class @this : Stream
{
    private meter.@this _meter = new();

    /// <summary>What it took to the first write.</summary>
    internal cost.@this? Heard { get; private set; }

    internal void Listen() => (_meter, Heard) = (new(), null);

    /// <summary>It is <paramref name="app"/>'s user's output channel from now on.</summary>
    internal void Register(global::app.@this app)
    {
        var channel = app.actor.list.User.Channel;
        channel.Register(new global::app.channel.type.stream.@this(channel, global::app.channel.list.@this.Output, this,
            global::app.channel.ChannelDirection.Output, ownsStream: false) { Mime = "text/plain" });
    }

    private void Note() => Heard ??= new(_meter.Elapsed.TotalMicroseconds, _meter.All);

    public override void Write(byte[] buffer, int offset, int count) => Note();
    public override void Write(ReadOnlySpan<byte> buffer) => Note();
    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => 0;
    public override long Position { get => 0; set { } }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) => 0;
    public override long Seek(long offset, SeekOrigin origin) => 0;
    public override void SetLength(long value) { }
}
