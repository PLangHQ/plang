using System.Collections.Concurrent;
using app;
using app.error;
namespace app.channel.list;

/// <summary>
/// Per-actor channel registry. Pure registry — Register / Remove, and selection: <c>this[name]</c> (a miss
/// throws — the defaults, which <see cref="Verify"/> guarantees) and <see cref="Get"/> (a miss is null — a
/// user-named channel). Choreography (writes, reads, serializer routing) lives on <see cref="channel.@this"/>.
///
/// Standard role-channels ("output", "error", "input") are NOT auto-registered here —
/// the entry point (PlangConsole) registers them via navigation.
/// App.Run enforces the invariant that every actor that performs I/O has
/// all three before user code runs.
/// </summary>
public sealed class @this : global::app.type.item.@this, IAsyncDisposable,
    global::app.type.item.setting.ISetting<global::app.channel.setting.@this>
{
    // The channels by name, made on the list's first use — with the console's standard ones when the list was born
    // with them (an actor that never writes makes none).
    private ConcurrentDictionary<string, channel.@this>? _rows;
    private readonly object _gate = new();
    // whether the list's first rows are the console's standard channels: as the app's origin answers, at its birth
    private readonly bool _console;
    private readonly app.@this _app;

    // The channels by name, as they are now: made, wired, on the first use — the one door every other reads through.
    private ConcurrentDictionary<string, channel.@this> Rows
    {
        get
        {
            if (System.Threading.Volatile.Read(ref _rows) is { } rows) return rows;
            lock (_gate)
            {
                if (_rows is { } made) return made;
                var channels = new ConcurrentDictionary<string, channel.@this>(StringComparer.OrdinalIgnoreCase);
                if (_console) Wire(channels, interactiveInput: false);
                System.Threading.Volatile.Write(ref _rows, channels);
                return channels;
            }
        }
    }

    /// <summary>Wires the console's standard channels now, under the names not yet registered: output and error to the
    /// process's streams; input to real stdin when <paramref name="interactiveInput"/> (the one terminal owner, the CLI),
    /// else an empty stream that reads as EOF, so a prompt nothing answers fails fast instead of blocking.</summary>
    internal void Wire(bool interactiveInput) => Wire(Rows, interactiveInput);

    // The console's standard channels into <paramref name="channels"/>, under the names not yet there. The console
    // writes and reads in the channel setting's format (%!app.channel.setting.format%): text for a person at a terminal,
    // plang's own for a program that runs this plang (--channel.setting.format=plang).
    private void Wire(ConcurrentDictionary<string, channel.@this> channels, bool interactiveInput)
    {
        if (!channels.ContainsKey(Output))
            channels.TryAdd(Output, new type.console.@this(this, Output, Console.OpenStandardOutput(), ChannelDirection.Output));
        if (!channels.ContainsKey(Error))
            channels.TryAdd(Error, new type.console.@this(this, Error, Console.OpenStandardError(), ChannelDirection.Output));
        if (!channels.ContainsKey(Input))
            channels.TryAdd(Input, interactiveInput
                ? new type.console.@this(this, Input, Console.OpenStandardInput(), ChannelDirection.Input)
                : type.stream.@this.Memory(this, Input, ChannelDirection.Input));
    }

    /// <summary>
    /// The owning App. Child channels navigate via <c>Channel.Channels.App</c>
    /// to reach app-level surfaces without going through Actor — Service-owned
    /// Channels have no Actor.
    /// </summary>
    public app.@this App => _app;

    /// <summary>
    /// The actor this collection belongs to, born with it: the actor of every channel born of it, whose events fire in
    /// its context. Null for Service-owned Channels (Service is not an Actor).
    /// </summary>
    internal global::app.actor.@this? Actor { get; }

    public const string Output = "output";
    public const string Error = "error";
    public const string Input = "input";
    public const string Debug = "debug";

    /// <summary>
    /// The three pre-registered channel names. Removal is refused for these;
    /// boot enforces all three are present via <see cref="Verify"/>. Just names —
    /// no separate "role channel" type. <c>write</c> with no channel argument
    /// resolves to the channel named <c>"output"</c>; error writes to
    /// <c>"error"</c>; reads from <c>"input"</c>.
    /// </summary>
    public static readonly string[] Defaults = [Output, Error, Input];

    /// <summary>The channels of <paramref name="actor"/> — or of a Service, which is no actor (null).</summary>
    public @this(app.@this app, global::app.actor.@this? actor) : this(app, actor, console: false) { }

    /// <summary>The channels of <paramref name="actor"/>, whose first rows, when <paramref name="console"/>, are the
    /// console's standard channels, wired at the list's first use with an input that reads as EOF (no shared stdin); over
    /// <paramref name="under"/>, the channels of the actor that made its app, when there is one: a name this list holds
    /// none of is that list's, and what it registers stays its own.</summary>
    internal @this(app.@this app, global::app.actor.@this? actor, bool console, @this? under = null) : base(app.type.list[typeof(@this)])
    {
        _app = app;
        Actor = actor;
        _console = console;
        _under = under;
    }

    // the channels this list reads a name through when it holds none of it: its app's maker's actor's; null for none
    private readonly @this? _under;

    /// <summary>
    /// Boot invariant: every name in <see cref="Defaults"/> must be registered.
    /// Returns Ok or a Data error with key <c>MissingRequiredChannelAtBoot</c>.
    /// Replaces the role-channel enforcement that lived in App.EnsureRoleChannels.
    /// </summary>
    public data.@this Verify()
    {
        // the result is born in the owning actor's context, or the system's for a Service's channels
        var context = Actor?.Context ?? _app.actor.list.System.Context;
        foreach (var name in Defaults)
        {
            if (!Contains(name))
                return context.Error(new ServiceError(
                    $"Channel '{name}' not registered. Default channels ({string.Join(", ", Defaults)}) must be wired before goals run.",
                    "MissingRequiredChannelAtBoot", 500));
        }
        return context.Ok();
    }

    /// <summary>
    /// A failure nothing waits for (a goal called without waiting, a callback run outside the step loop): shown on these
    /// channels' <c>error</c> — the actor's own, where it shows its errors. When that channel can't take it (its own
    /// write failed — a goal channel whose goal fails too), both go to the system actor's <c>error</c> channel: an error is
    /// never lost. The end of the line, so it answers nothing.
    /// </summary>
    public async Task Report(data.@this failed)
    {
        var shown = Get(Error) is { } error ? await error.WriteAsync(failed) : null;
        if (shown is { Success: true }) return;
        // the last line: the system's error channel — these are the system's, there is no further one
        var system = _app.actor.list.System.Channel;
        if (ReferenceEquals(system, this) || system.Get(Error) is not { } last) return;
        await last.WriteAsync(failed);
        if (shown != null) await last.WriteAsync(shown);
    }

    /// <summary>
    /// The channel registered under <paramref name="name"/> that takes writes now (<see cref="channel.@this.Available"/>),
    /// or null — a user-named channel's miss is the caller's result to make. Sibling and late-registered
    /// channels stay visible. A name this list holds none of is the one under's.
    /// </summary>
    public channel.@this? Get(string name)
        => Rows.TryGetValue(name, out var channel) ? (channel.Available ? channel : null) : _under?.Get(name);

    /// <summary>Makes <paramref name="channel"/>, one born of these channels, reached here by its name.</summary>
    public void Register(channel.@this channel)
    {
        Born(channel);
        Rows[channel.Name] = channel;
    }

    /// <summary>Registers <paramref name="channel"/>, one born of these channels, in place of the one by its name,
    /// which is disposed after — one write, so the name always resolves (a default channel is replaced this way, never
    /// left out).</summary>
    public async Task Set(channel.@this channel)
    {
        Born(channel);
        channel.@this? old = null;
        Rows.AddOrUpdate(channel.Name, channel, (_, previous) => { old = previous; return channel; });
        if (old != null && !ReferenceEquals(old, channel)) await old.DisposeAsync();
    }

    // Only a channel born of these channels is named here: one of another actor's is plang itself broken.
    private void Born(channel.@this channel)
    {
        if (!ReferenceEquals(channel.Channels, this))
            throw new InvalidOperationException($"channel '{channel.Name}' was born of another actor's channels; it is registered only where it was born");
    }

    /// <summary>Removes the channel named <paramref name="name"/>. A default channel can't be — the boot invariant
    /// needs it; its backing is replaced with <see cref="Set"/> — and one not registered is NotFound.</summary>
    public async Task<data.@this> Remove(string name, global::app.actor.context.@this context)
    {
        if (Defaults.Any(d => string.Equals(d, name, StringComparison.OrdinalIgnoreCase)))
            return context.Error(new ServiceError(
                $"Channel '{name}' is a default channel and cannot be removed (use channel.set to replace its backing).",
                "ChannelInvariantViolation", 400));
        if (!Rows.TryRemove(name, out var channel))
            return context.Error(new ServiceError($"Channel '{name}' not found", "ChannelNotFound", 404));
        await channel.DisposeAsync();
        return context.Ok();
    }

    /// <summary>Whether a channel goes by <paramref name="name"/> here: this list's own, or the one under's.</summary>
    public bool Contains(string name) => Rows.ContainsKey(name) || _under?.Contains(name) == true;

    /// <summary>Index by name. Throws on miss — index-miss is a hard error.</summary>
    public channel.@this this[string name]
        => Get(name) ?? throw new KeyNotFoundException($"No channel named '{name}'.");

    /// <summary>The open channel of the C# class <paramref name="clrType"/>, whatever name it is under;
    /// null when there is none. What a channel IS, beside where it writes (its name). Asked without making the rows:
    /// a list never used holds no channel registered on it. The channel this list registered of the class: the list
    /// under it is never read.</summary>
    public channel.@this? this[System.Type clrType]
        => System.Threading.Volatile.Read(ref _rows)?.Values.FirstOrDefault(c => c.IsOpen && clrType.IsInstanceOfType(c));

    /// <summary>Every channel by its name here: this list's own, then the one under's by the names this list holds none
    /// of.</summary>
    public IEnumerable<channel.@this> list
    {
        get
        {
            var rows = Rows;
            foreach (var channel in rows.Values) yield return channel;
            if (_under is null) yield break;
            foreach (var channel in _under.list)
                if (!rows.ContainsKey(channel.Name)) yield return channel;
        }
    }

    /// <summary>One step down: the list's own members first, then a channel by name —
    /// <c>%!app.actor["user"].channel.output%</c> is the channel a program binds its events on.</summary>
    public override async System.Threading.Tasks.ValueTask<global::app.data.@this> Get(global::app.data.@this parent, string key)
    {
        var member = await base.Get(parent, key);
        if (member.IsInitialized) return member;
        return Get(key) is { } channel ? new global::app.data.@this(key, channel, parent: parent) : member;
    }

    public async ValueTask DisposeAsync()
    {
        // a list never used made no channel, so it has none to dispose
        if (System.Threading.Volatile.Read(ref _rows) is not { } channels) return;
        foreach (var channel in channels.Values)
            await channel.DisposeAsync();
        channels.Clear();
    }
}
