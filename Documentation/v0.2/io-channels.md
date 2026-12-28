# Channels

Channels are PLang's per-actor I/O primitive. Every read, write, and prompt at runtime flows through a named channel, and channels are **redirectable** — a user can re-register `output` to a file, point `debug` at an in-memory buffer in a test, or back any name with a goal that runs on every write.

> **Predecessor:** an earlier `app.io.IO` / `app.io.Channel` shape was replaced on `runtime2-channels`. Naming and structure below reflect the current code.

## Shape at a glance

```
App
├── System (Actor)        ─┬── Channels  (app.channel.@this — registry per actor)
├── Service (Actor)        │     ├── "output"   → Channel.Stream.@this   (stdout)
└── User (Actor)           │     ├── "error"    → Channel.Stream.@this   (stderr)
                           │     ├── "input"    → Channel.Stream.@this   (stdin)
                           │     ├── "debug"    → Channel.Stream.@this   (Debug.Write target)
                           │     └── "logger"   → Channel.Goal.@this     (user-registered)
                           └── Serializers (content-type → serializer)
```

Three actors, three independent registries. The entry point (PlangConsole today; future PlangWeb) wires the four default-named channels on each actor before user code runs. The app's `Start()` enforces this (`PLang/app/this.cs:513-519`) — boot fails with `MissingRequiredChannelAtBoot` if any of `output`/`error`/`input` is absent.

## The registry: `app.channel.@this`

Per-actor. Pure registry — Register / Get / Remove / Resolve. **Choreography (the actual write/read/ask paths) lives on `Channel.@this`**, not here.

```csharp
public sealed class @this : IAsyncDisposable
{
    public const string Output = "output";
    public const string Error  = "error";
    public const string Input  = "input";
    public const string Debug  = "debug";
    public static readonly string[] Defaults = [Output, Error, Input];

    public Channel.@this? Get(string name);
    public Channel.@this? Resolve(string? name);  // null/empty → "output"
    public void Register(Channel.@this channel);
    public Task<bool> RemoveAsync(string name);
    public Channel.@this GetOrCreate(string name, Func<Channel.@this> factory);
    public bool Contains(string name);
    public IEnumerable<string> ChannelNames { get; }
    public IEnumerable<Channel.@this> All { get; }

    public Data.@this Verify();              // boot invariant: Defaults all registered
    public @this Snapshot();                 // shallow copy — same instances, new dict

    // Convenience (most callers prefer the typed surface on Channel.Stream.@this directly):
    public Task<Data.@this> WriteAsync(string channelName, Data.@this data, string? type = null, CancellationToken ct = default);
    public Task<Data.@this> WriteTextAsync(string channelName, string text, CancellationToken ct = default);
    public Task<Data.@this> ReadChannelAsync<T>(string channelName, CancellationToken ct = default);
    public Task<Data.@this> ReadTextAsync(string channelName, CancellationToken ct = default);
    public Channel.@this CreateMemoryChannel(string name, ChannelDirection dir = ChannelDirection.Bidirectional);  // tests
}
```

Reach the registry from an actor: `actor.Channels`. Every channel registered is stamped with the owning actor — events bound to that channel run with that actor's `Context`.

### Direction enforcement

`Resolve` / `Get` return the channel; the registry's `WriteAsync` / `ReadChannelAsync` overloads gate on direction (write fails on `Input`-only, read fails on `Output`-only) and surface `ChannelReadOnly` / `ChannelWriteOnly` Data errors. The default console pair is intentionally direction-split: `output` is write-only, `input` is read-only. See [Interactive prompts](#interactive-prompts) below.

## The channel: `app.channel.Channel.@this`

Abstract base. Carries config (Buffer, Timeout, Mime, Encoding, Encryption, Signing), wires the public `WriteAsync` / `ReadAsync` / `Ask` to the abstract `Write` / `Read` / `Ask` hooks that concretes implement, and runs the channel-event lifecycle (Before/After Read/Write, OnAsk). The public orchestrators carry the `Async` suffix; the hooks are bare verbs. `Encryption` and `Signing` are members nothing fills and nothing uses: a channel can't encrypt or sign with a key of its own, and `channel.set` refuses a step that names one.

```csharp
public abstract class @this : IAsyncDisposable, IDisposable
{
    public string Name { get; init; }
    public ChannelDirection Direction { get; init; }     // Input | Output | Bidirectional
    public long Buffer { get; init; } = 4096;
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);
    public string Mime { get; init; } = "text/plain";
    public string Encoding { get; init; } = "utf-8";
    public string? Encryption { get; init; }
    public string? Signing { get; init; } = "auto";
    public bool IsOpen { get; protected set; }
    public DateTime Created { get; }
    public IDictionary<string, object> Metadata { get; }

    public virtual bool CanRead  { get; }                // IsOpen && Direction != Output
    public virtual bool CanWrite { get; }                // IsOpen && Direction != Input

    public abstract Task<Data.@this> Write(Data.@this data, CancellationToken ct = default);
    public abstract Task<Data.@this> Read(CancellationToken ct = default);
    public abstract Task<Data.@this> Ask(modules.output.ask action, CancellationToken ct = default);

    public virtual Task<Data.@this> WriteAsync(Data.@this data, CancellationToken ct = default);
    public virtual Task<Data.@this> ReadAsync(CancellationToken ct = default);
    public virtual Task<Data.@this> AskAsync(modules.output.ask action, CancellationToken ct = default);
}
```

`WriteAsync` is the public entry — it fires `BeforeWrite` (a throw aborts the write; `AfterWrite` is suppressed), invokes the abstract `Write` hook, then fires `AfterWrite` (always — handler throws are swallowed; original outcome stands). Same shape for `ReadAsync` / `AskAsync`.

### Subtypes

```
Channel.@this (abstract)
├── Channel.Session.@this (abstract)    kept-open, stateful: Ask blocks until answer
│   ├── Channel.Stream.@this            wraps System.IO.Stream (stdin/stdout/stderr/file/memory)
│   └── Channel.Goal.@this              writes invoke a goal; %!data% available inside
└── Channel.Message.@this (abstract)    one-shot: Ask returns Suspend, callback resumes
                                        (Web channel will extend Message when shipped)
```

External developers picking a base for a custom transport choose **Session** for kept-open connections and **Message** for one-shot (suspend/resume via callback). The split is structural — there is no `Channel.Web` yet, but its base is reserved.

#### `Channel.Stream.@this`

Wraps a `System.IO.Stream`. Concretes for stdin/stdout/stderr (handed in at boot, `ownsStream: false`), HTTP response bodies, file streams, and `MemoryStream` for tests.

```csharp
public sealed class @this : Session.@this
{
    public System.IO.Stream Stream { get; }
    public Serializers.@this Serializers { get; init; }

    public static @this Input(string name, Stream stream, bool ownsStream = false);
    public static @this Output(string name, Stream stream, bool ownsStream = false);
    public static @this Memory(string name, ChannelDirection direction = Bidirectional);

    public Task<byte[]> ReadAllBytesAsync(CancellationToken ct = default);
    public Task<string> ReadAllTextAsync(CancellationToken ct = default);
    public Task         WriteBytesAsync(byte[] data, CancellationToken ct = default);
    public Task         WriteTextAsync(string text, CancellationToken ct = default);
}
```

`Ask` writes the prompt then `await reader.ReadLineAsync()` with `ResolveEncoding()` and `leaveOpen: true`, gated by per-channel `Timeout`. Works on bidirectional streams (memory, HTTP session). Does **not** work across the split console pair — see below.

#### `Channel.Goal.@this`

Writes invoke a PLang goal. The Data lands in the goal as `%!data%`. The
channel captures the registering actor; while the goal body runs on the
current async context, the channel's private `AsyncLocal<bool> _executing`
is `true` and `IsExecuting` reads it. The registry's `Get(name)` treats
an executing goal-channel as not-found:

```csharp
public channel.@this? Get(string name)
{
    if (!_channels.TryGetValue(name, out var channel)) return null;
    if (channel is channel.goal.@this g && g.IsExecuting) return null;
    return channel;
}
```

Source: `PLang/app/channel/type/goal/this.cs`, `PLang/app/channel/list/this.cs`.

So a goal-channel body like

```plang
Logger
- write out %!data% to log.txt
```

cannot re-enter itself: `write out` resolves `"output"`, which (if Logger
is registered *as* `"output"`) reports back as not-found and surfaces
`ChannelNotFound`. Sibling and late-registered channels stay visible —
the guard is per-channel, not a registry-wide overlay. Cycle A→B→A
breaks at the second hop: A sets A.IsExecuting=true, A's body writes to
B (B is free), B sets B.IsExecuting=true, B's body writes to A — A is
now executing, so the lookup fails with `ChannelNotFound`.

The fall-back semantics ("recurse into the *original* `output` stream
silently") that the deleted foundational-snapshot mechanism implied are
gone. A goal-channel author who wants fan-out — write to the original
stream AND a side-effect — registers the goal-channel under a fresh
name and the original `"output"` stays intact; the user goal writes to
both names explicitly.

**`%!data%` inside a goal-channel:** the goal's first `%!data%` is the written value, in a frame for the run, so the writer's own `%!data%` stays as it was. Every action's answer replaces `%!data%`, so after the first step it holds what that step answered. **A goal that needs the message in more than one step keeps it first** (`set` writes into the writer's variables, so the name is one the program can spare):

```plang
VerbBasedAnswerer
- set %access% = %!data%      /// stable snapshot of the channel input
- if %access% contains 'write' then return "y"
- if %access% contains 'read'  then return "a"
- return "n"
```

The Logger one-liner above works because it reads `%!data%` exactly once.

#### A stream channel reads the value before it holds the stream

A stream channel writes one message at a time. It reads the value first (a variable or a template settled and opened, `channel/type/stream/this.cs`, `Write`) and holds the stream only while the bytes leave, so what the read runs (an event, a permission question) can write to the same channel. A value written by naming a variable is signed by whoever writes it out, not with the signature the variable holds (`callbacks.md`).

#### A channel's events

A channel has no events of its own. An event bound on a channel's moment (`%!channel.audit.on.write%`) lives on the actor that bound it (`events.md`), and the channel's list of them is made on its first ask. An event does not run inside its own run in a flow (`context.Enter`).

## The four default-named channels

```
"output"   write-only by default  user-facing program output
"error"    write-only by default  user-visible errors; Debug.Write fallback
"input"    read-only  by default  stdin / interactive answers
"debug"    bidirectional          --debug diagnostic stream (Debug.Write)
```

`output` / `error` / `input` are in `Defaults` and **cannot be removed** — `channel.remove "output"` returns `ChannelInvariantViolation`. To redirect them, use `channel.set` to replace the backing. `debug` is not in `Defaults`; it can be added or removed freely.

The console's format is a channel setting, `%!app.channel.setting.format%` (`--channel.setting.format=…`, default `txt`): `txt` for a person at a terminal, `plang` for a program that runs this plang, `json`, and `bin`, a value's own bytes written raw with no newline after them. `bin` to a terminal is by design: it is chosen by the user's own flag or row, and what the bytes do to the terminal is the user's to decide.

`app.module.debug.Write(...)` resolves the System actor's `debug` channel falling back to `error`. It is gated on `IsEnabled` (set by `--debug`); production code calls it freely without checking. Full rule on when to use which surface: see `good_to_know.md` "Console.* Is Banned in Production C#".

## Actor channel resolution

```csharp
public sealed class app.actor.@this
{
    public app.channel.list.@this Channels { get; }     // the direct registry, no overlay
}
```

There is no overlay layer. `Actor.Channels` is the per-actor registry
and every resolution goes through it directly. Goal-channel recursion
isolation is the channel's responsibility (`Channel.Goal.@this.IsExecuting`
+ the `Get`-side branch above), not the actor's.

A historical `FoundationalChannels` boot snapshot plus
`PushChannelsOverride` / `FreezeFoundational` plus `app.channel.list.@this.Snapshot`
existed in earlier builds. That mechanism shipped a bug: anything
registered after the snapshot was invisible to writes from inside a
goal-channel body — e.g. a `"builder"` channel registered at the top of
`Build.goal` couldn't be reached from `EmitBuildEvent.goal`. The
mechanism is deleted; `IsExecuting` is the replacement. Full incident:
`.bot/builder-ergonomics/foundational-channels-snapshot-bug.md`.

## PLang surface

Two actions in the `channel` module:

```plang
- set channel "logger" call Logger
- set channel "audit" call AuditLog, buffer: 65536, timeout: PT30S
- set output channel as MyOutputGoal
- set system input channel as InputGoal
- remove channel "logger"
```

**`channel.set`** registers (or replaces — always upserts) a goal-backed channel on the current actor or an explicitly-named one. Direction precedence: an explicit `direction:` parameter wins; otherwise the channel name `"input"` / `"output"` decides; otherwise `Bidirectional`. Optional config: `buffer`, `timeout` (ISO 8601 like `PT30S`), `mime`, `encoding`. A step that names `encryption` or `signing` fails with `EncryptNotSupported` or `SignNotSupported` (501) before anything is registered, so a channel already standing under the name stays (`channel/type/goal/this.cs`, `Create`).

A write to a goal-backed channel runs its goal the way `goal.call` runs one, in the writer's flow: the context the written value carries (`data.Context`), so a parallel iteration's write is its own and a variable never crosses flows. The goal gets the written value as its first `%!data%`; a written failure (an error channel) is that too, with where it failed on it (`%!data.message%`, `%!data.key%`, `%!data.goal.name%`, `%!data.step.text%`). The channel's actor runs it through `context.Run(actor, then)` (`actor/context/this.cs:77`, the one door): right there when the writer is the channel's own actor, else in a child context with a fresh memory, ended with the run, so no actor reads another's variables. A failure of the goal is the write's answer, whole (an `AppException` keeps its Error; anything else is a `GoalChannelError` holding `Error.FromException`).

A channel is born of its actor's channels: every channel type's constructor takes its list, and its actor is the list's (`channel/this.cs`). There is no channel without a list, and nothing stamps an actor on it later.

The referenced goal must be **public** — a top-level goal in its own `.goal` file under the app's goal directory. `channel.set` resolves the name via `GetGoalAsync` which walks `App.Goals`; private sub-goals nested under another goal (defined below a `Start` in the same file) aren't discoverable by name. Put the answerer in its own file: `MyAnswerer.goal` next to `Start.goal`, with `MyAnswerer` as the first non-comment line.

**`channel.remove`** unregisters. Refused for `output`/`error`/`input` (the boot invariant); use `channel.set` to replace their backing instead.

Every PLang `write` step resolves through the channels registry. `write out` resolves the channel named `"output"` on the current actor; `write to "logger"` resolves `"logger"`.

## Interactive prompts

The default console pair is direction-split (`output` write-only, `input` read-only). `Channel.Stream.Ask` writes-then-reads on a single bidirectional stream — works for memory and HTTP-session channels, **not** across the console pair. Two-call pattern from C#:

```csharp
var output = User.Channels.Get(global::app.channel.@this.Output) as Channel.Stream.@this;
var input  = User.Channels.Get(global::app.channel.@this.Input)  as Channel.Stream.@this;

await output.WriteTextAsync($"Create new app? (y/n): ");
using var reader = new StreamReader(input.Stream, leaveOpen: true);
var answer = (await reader.ReadLineAsync())?.Trim().ToLowerInvariant();
```

`Console.IsInputRedirected` (the TTY gate — *whether* to prompt at all) stays — that's a query, not a write.

## Code examples

### C# — write through the actor's channel

```csharp
// User-facing chatter — output channel
await app.CurrentActor.Channels.WriteTextAsync(
    global::app.channel.@this.Output,
    $"  Saved {goal.Name} ({elapsed.TotalSeconds:F1}s){Environment.NewLine}");

// Diagnostic — Debug.Write (gated on --debug, falls back to error)
await context.App.Debug.Write($"=== Goal '{goalName}' completed ==={Environment.NewLine}");
```

### C# — register a memory channel for tests

The redirection model is exactly how tests capture stderr in the channels world. `Console.SetError(...)` no longer works — the `error` channel was registered with `Console.OpenStandardError()` at boot, capturing that Stream reference. Re-pointing `Console.Error` later doesn't affect the captured Stream.

```csharp
var captured = app.System.Channels.CreateMemoryChannel(
    global::app.channel.@this.Error,
    Channel.ChannelDirection.Bidirectional);
// ... run code under test ...
captured.Stream.Position = 0;
var stderr = await captured.ReadAllTextAsync();
```

### PLang — wrap `output` with a side-effect via a fan-out channel

```plang
Start
- set channel "logger" call Logger
- write 'hello' to logger        /// goes to log.txt, then to output

Logger
- append %!data% to log.txt
- write out %!data%              /// "output" is not the channel that fired us, so this is fine
```

Inside `Logger`, `IsExecuting` is true only for the `"logger"` channel.
`write out %!data%` resolves `"output"` — a different channel, not
guarded — and reaches stdout normally.

The pattern "redirect `output` and recurse back into the original
stdout from the body" no longer works: registering `Logger` *as*
`"output"` would make `write out` inside `Logger` surface
`ChannelNotFound`. If you want both effects, keep `"output"` as stdout
and add a sibling channel (above), or have the body write directly to
file/stderr/stream rather than recursing through `"output"`.

## `channel.read` — the single read boundary

Every read enters through one verb on the base channel. `StampReadAsync(byte[] raw)` decides what the bytes are *from the channel's `Mime`* and produces a [lazy](data-internals.md#lazy-materialization--_raw-materialize-forcematerialize) `Data` — the value materializes through the [reader registry](type-system.md#reader-registry--apptypereaderthis-the-read-side-mirror) on first touch.

```
                    channel  — the I/O layer: a stream + Mime + serializer
                       │   every read enters here
      ┌────────────────┼────────────────┐
   file             http            stream / session / message / event / goal / noop
(fs-backed,    (http-backed,      (the existing kinds)
 Mime from      bidirectional,
 extension)     Mime from C-Type)
      └────────────────┼────────────────┘
                       ▼
                 channel.read                       ← the ONE boundary
                       │   StampReadAsync stamps (type, kind) from Mime;
                       │   produces lazy Data. When Mime is the application/plang
                       │   transport, the bytes are the Data container — the
                       │   serializer reconstructs the Data (whose own value
                       │   slot stays lazy via Wire.Read).
                       ▼
   Data { raw, type, kind, value: lazy, properties }
```

**Two stamping branches.**

- `Mime` resolves to the `application/plang` *container* — recognised by **which serializer owns the Mime**, not by name match. The container is deserialized; the reconstructed Data's value slot defers through `Wire.Read` (see [wire passthrough](wire-serialization.md#wire-passthrough--rawuntouched--emitrawverbatim)). Sibling MIMEs that share the prefix but aren't the container (e.g. `application/plang-goal`, a goal source) fall through to value stamping — no per-extension special-casing.
- Otherwise `Mime` names a *value*. `StampType` maps it to `(type, kind)` via shape-based `Format.TypeFromMime` — `application/json` → `(object, json)`, `text/csv` → `(table, csv)`, `image/png` → `(image, png)`. Text shapes keep the raw as a decoded string (no utf-8 re-encode tax on the common path); binary shapes keep `byte[]`. `text/plain` and unset Mime stamp `(text, null)`; `application/octet-stream` and any unknown Mime stamp `(bytes, null)`.

**file and url are references, not channels.** `read X` lands a `file` or `url` reference (`path.Read`); its value is its content, read through the path's gate on first touch and decoded by the format its extension (or the response `Content-Type`) names, the same `kind.Decode` a channel read takes. Nothing converts at read time. `http.response.@this` dissolves into plain Data: body is the lazy value (type/kind from `Content-Type`), and status / headers / duration become Data **properties** (read with `!` — `%response!status%`, `%response!content-type%`). A property read never materializes the body.

```plang
- get http https://api/...      write to %response%
- if %response!status% == 200    /// property read — body untouched
    - write out %response.name%  /// body materializes: raw → json → .name
```

**Access-driven resolution.** The kind of access decides materialization — nothing sniffs content. `%x%` and `write out %x%` go through `ScalarValue` (text raw stays a string, byte raw decodes utf-8 strict). `%x.field%` materializes through the known type's reader. `as <type>` reads toward that type. `%x!prop%` reads `Data.Properties` only. If the type is unknown and navigation is attempted, the surface returns a typed error asking for `as <type>` — never a silent json/xml guess.

## Roadmap

- **Stage 9 — cross-device migration.** A prototyped `Channel.Migrate` / `MigrationEnvelope` surface was removed before merge after security review (the envelope had PKI-shape fields but a keyless integrity hash; receive side was undesigned). The combination is still on the roadmap — see `Documentation/Runtime2/cool.md` "Channels that migrate across devices". Resurrection happens fresh under Stage 9 transport: real Ed25519 envelope, designed-in permission gate on Variables-snapshot exposure, designed-in receive handshake.
- **Web channel.** `Channel.Message.@this` is the reserved base; AskCore returns a Suspend sentinel resumed by callback when the answer arrives.

## Relationships

- The channels registry uses [Serializers](serializers.md) for content-type routing on `Stream` channels.
- All channel I/O returns [`Data`](goal-result.md) — `Success`/`Error`, never throws across the boundary.
- Channel events plug into the same [event](events.md) events that goal/step events use; an event on a channel's moment (`%!channel.audit.on.write%`) lives on the actor that bound it, in `actor.event`, and the channel's list of them is made on its first ask.
- Each [Actor](contexts.md) owns one `Channels` instance; goal-channels capture the actor at register time so events run with the right `Context`.
- The Console.* discipline rule for production C# lives in `Documentation/v0.2/good_to_know.md` "Console.* Is Banned in Production C#".
